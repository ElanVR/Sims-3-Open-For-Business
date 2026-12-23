"""Private original EP3 stations and crafted products, in an isolated stage.

Uses established mesh/rig/compositor/shadow helpers, never their historical main.
SHPE chooses visible groups/materials; hidden GMDC groups are not rendered.
"""
from pathlib import Path
import sys,json,struct,io,copy,math,subprocess,xml.etree.ElementTree as ET
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B/'tools'),str(B)]
import numpy as np
import build_salon_objects_0280 as mesh
import build_pet_display_assets_0320 as modern
from animation_retarget import COORDINATES,rotate,multiply,inverse,unit
from gmdc_tools import load_resource
from s3py.animation.rig import SkeletonRig,Bone
from s3py.helpers import FNV32
from package_mod import fnv
from research_workbenches_0350 import O,dump
from PIL import Image
from compress_clothing_dds import encode
OUT=O/'assets';A=O/'research/assets';ROWS=json.loads((A/'assets.json').read_text(encoding='utf8'));BY={r['name'].lower():Path(r['file'])for r in ROWS}
def original(n):return BY[n.lower()]
def run(name,*args):return mesh.run(name,*args)
def atlas(groups,label):
 # Crop to the actual UV region, preserving source texel density. A one-row
 # atlas padded to powers of two needs 16M texels for the toy bench, mostly
 # empty; this shelf pack fits its full-resolution visible maps in 4M.
 pad=4;tiles=[]
 for index,g in enumerate(groups):
  props=g['properties'];tex=props.get('stdMatBaseTextureName');diff=[float(x)for x in props.get('stdMatDiffCoef','1,1,1').split(',')[:3]]
  if tex:
   image=Image.open(io.BytesIO(mesh.trade.texture(tex+'_txtr'))).convert('RGBA');pixels=np.array(image);pixels[:,:,:3]=np.clip(pixels[:,:,:3].astype(float)*np.array(diff)/.8,0,255).astype('uint8');image=Image.fromarray(pixels)
  else:image=Image.new('RGBA',(16,16),tuple(round(min(1,c/.8)*255)for c in diff)+(round(float(props.get('stdMatUntexturedDiffAlpha','1'))*255),))
  uv=np.array(g['uv']);scale=np.array(image.size);lo=np.floor(uv.min(axis=0)*scale).astype(int);hi=np.ceil(uv.max(axis=0)*scale).astype(int);hi=np.maximum(hi,lo+1);span=hi-lo
  assert max(span/scale)<=16
  # Repeat original pixels for UV outside [0,1], then crop without resampling.
  xx=np.arange(lo[0],hi[0])%image.width;yy=np.arange(lo[1],hi[1])%image.height;tile=Image.fromarray(np.array(image)[yy[:,None],xx[None,:]]);tiles.append(dict(index=index,tile=tile,lo=lo,scale=scale,props=props))
 order=sorted(tiles,key=lambda r:(-r['tile'].height,-r['tile'].width,r['index']));best=None
 for width in [512,1024,2048,4096]:
  shelves=[];layout={};height=0
  for r in order:
   w,h=r['tile'].width+2*pad,r['tile'].height+2*pad
   if w>width:break
   shelf=next((s for s in shelves if s['h']>=h and s['x']+w<=width),None)
   if shelf is None:shelf=dict(x=0,y=height,h=h);shelves.append(shelf);height+=h
   layout[r['index']]=(shelf['x']+pad,shelf['y']+pad);shelf['x']+=w
  else:
   height=2**math.ceil(math.log2(max(1,height)))
   if width*height<=8*1024*1024 and(best is None or width*height<best[0]):best=(width*height,width,height,layout)
 if best is None:raise ValueError('Atlas exceeds 8M source-resolution texels: '+label)
 _,w,h,layout=best;merged=Image.new('RGBA',(w,h))
 for r in tiles:
  x,y=layout[r['index']];tile=r['tile'];pixels=np.pad(np.array(tile),((pad,pad),(pad,pad),(0,0)),mode='edge');merged.paste(mesh.atlas.apply_material_alpha(Image.fromarray(pixels),r['props']),(x-pad,y-pad));g=groups[r['index']];g['source_uv']=g['uv'];g['uv']=[[(x+u*r['scale'][0]-r['lo'][0])/w,(y+v*r['scale'][1]-r['lo'][1])/h]for u,v in g['uv']]
 merged.save(OUT/(label+'.png'));(OUT/(label+'.dds')).write_bytes(encode(merged));return w,h
def shapes(stem):
 result={}
 for r in ROWS:
  n=r['name'].lower()
  if not(n.startswith(stem.lower()+'_')and n.endswith('_shpe')):continue
  raw=Path(r['file']).read_bytes();pos=raw.find(b'_gmnd')+5
  if pos<5:continue
  count=struct.unpack_from('<I',raw,pos)[0];pos+=4
  for i in range(count):
   size=raw[pos];pos+=1;part=raw[pos:pos+size].decode('ascii');pos+=size;size=raw[pos];pos+=1;mat=raw[pos:pos+size].decode('ascii').split('!')[-1];pos+=size+9
   if not any(x in part.lower()for x in ['shadow','null']):result[part]=mat
  assert pos==len(raw)
 return result
def geometry(stem,source,indices,pi,center):
 maps=shapes(stem);groups=[]
 for r in ROWS:
  n=r['name']
  if not(n.lower().startswith(stem.lower()+'_')and n.lower().endswith('_gmdc')):continue
  geo=load_resource(r['file'],0).nodes[0].geometry
  # The SHPE is the native visibility contract, including an unused secondary
  # refrigerator surface named "unknown" which must never become a new draw.
  geo.index_groups[:]=[ix for ix in geo.index_groups if ix.name in maps]
  if not geo.index_groups:continue
  bind=n[len(stem)+1:-5];bind=bind if bind in source.bones else 'root_rot'if 'root_rot'in source.bones else indices[min(indices)]
  world=source.world(source.bind())
  for ix in geo.index_groups:
   mat=maps[ix.name];data=geo.data_groups[ix.data_group_index];used=sorted({i for f in ix.indices for i in f});remap={v:i for i,v in enumerate(used)};ps=[];ns=[];js=[];ws=[]
   for i in used:
    p=np.array(data.vertices[i]);normal=np.array(data.normals[i])
    if not ix.bones and geo.inverse_transforms is None:bp,bq=world[bind];p=rotate(bq,p)+bp;normal=rotate(bq,normal)
    ps.append(list(p-center));ns.append(list(normal))
    if ix.bones:
     jj=[j for j in(data.bones[i]if data.bones else[0])if j!=255];ww=list(data.weights[i])if data.weights else[1.]
     if len(ww)<len(jj):ww.append(1-sum(ww))
     ww=ww[:len(jj)];total=sum(ww);assert total>0;jj=[pi[ix.bones[j]]for j in jj];ww=[x/total for x in ww]
    else:jj=[pi[next(k for k,v in indices.items()if v==bind)]];ww=[1.]
    js.append(jj);ws.append(ww)
   groups.append(dict(name=ix.name+'_'+str(len(groups)),source_part=ix.name,material=mat,properties=mesh.props(mat),vertices=ps,normals=ns,uv=[list(data.tex_coords[i])if i<len(data.tex_coords)else[0.,0.]for i in used],faces=[[remap[i]for i in f]for f in ix.indices],joints=js,weights=ws,source_mesh=n,source_sha256=mesh.sha(original(n))))
 return groups
def aliases(label,source,center,station):
 p=OUT/(label+'.rig');rig=SkeletonRig();rig.read(io.BytesIO(p.read_bytes()));anchor=next(b for b in rig.bones if b.name=='transformBone');world=source.world(source.bind());routes=[]
 routing=[n for n in source.names if n.startswith('route_')or n.startswith('slot_route_')]
 if station:routing=routing[:1]
 selected=[('RoutingSlot_'+str(i),n,False)for i,n in enumerate(routing)]
 slots=[n for n in source.names if n.startswith('slot_')]
 selected.extend(('ContainmentSlot_'+str(i),n,True)for i,n in enumerate(slots))
 # Separate aliases let temporary raw material coexist with the hidden
 # finished output; their transforms still follow the authored slot joint.
 if station:selected.extend(('ContainmentSlot_'+str(i+10),n,True)for i,n in enumerate(slots))
 for name,old,container in selected:
  pos,q=world[old];pos=rotate(COORDINATES,pos-center);q=unit(multiply(multiply(COORDINATES,q),inverse(COORDINATES)));b=Bone(rig);b.name=name;b.parent=next(x for x in rig.bones if x.name==old)if container else anchor;b.position=[0.,0.,0.]if container else list(pos);b.orientation=[0.,0.,0.,1.]if container else list(q);b.flags=anchor.flags;rig.bones.append(b);b.opposite=b;cols=np.column_stack([rotate(q,np.eye(3)[j])for j in range(3)]);routes.append(dict(slot_hash=FNV32.hash(name),bone_hash=FNV32.hash(name),matrix=list(np.column_stack([cols,pos]).reshape(-1)),position=list(pos),orientation=list(q),source=old,container=container))
 s=io.BytesIO();rig.write(s);p.write_bytes(s.getvalue());return routes
def presets(label,groups,keys,size):
 # Original material choices by actual SHPE part; cartesian product preserves
 # independently recolorable vase/plants or fabric/metal without sharing maps.
 mutable=[g for g in groups if g['properties'].get('stdMatAlphaBlendMode','none')not in ['blend','additive']or g['source_part']=='vase']
 choices={}
 for g in mutable:
  stem=g['material'].rsplit('_',1)[0]
  variants=sorted(n[:-5]for n in BY if n.endswith('_txmt')and n[:-5].startswith(stem+'_')and not any(w in n for w in['shadow','null','evil','_off','_on']))
  if g['material']==g['source_part']or g['material'].endswith('_'+g['source_part']):variants=[g['material']]
  # Never treat unrelated named subsets as colors of a single station part.
  if g['material']in['toybench_material','toybench_reflect','toybench_siren','craftingstationrobot_surface','craftingstationrobot_blueprint','craftflowerarranging_table','craftflowerarranging_fridge_stainless']:variants=[g['material']]
  choices[g['source_part']]=variants if g['material']in variants else[g['material']]
 import itertools
 combinations=list(itertools.product(*choices.values()))if choices else[()];default=tuple(next(g['material']for g in mutable if g['source_part']==p)for p in choices)
 if default in combinations:combinations.remove(default)
 combinations.insert(0,default);variants=[]
 for n,selection in enumerate(combinations):
  gs=copy.deepcopy(groups);by=dict(zip(choices,selection))
  for g in gs:
   g['uv']=copy.deepcopy(g['source_uv'])
   if g['source_part']in by:g['material']=by[g['source_part']];g['properties']=mesh.props(g['material'])
  name=label+'.swatch'+str(n);mesh.make_atlas(gs,name);assert[g['uv']for g in gs]==[g['uv']for g in groups];texture=keys['Texture']if n==0 else fnv('Elanvr.OpenForBusiness.Workbenches.'+name+'.Texture');variants.append(dict(id=n,texture=f'{texture:016X}',file=name+'.dds',sha256=mesh.sha(OUT/(name+'.dds')),materials=by))
 prefix='ElanvrOFB_'+label;xmlkey=fnv('Elanvr.OpenForBusiness.Workbenches.'+label+'.Complate');group=keys['Model']&0xffffffff;parts=['ofbPart.'+label+'.'+str(i)for i,g in enumerate(groups)if g in mutable]
 root=ET.Element('complate',dict(name='OFBOriginalAtlas',typeConverter='Medator.ComplateConverter, Medator'));variables=ET.SubElement(root,'variables');ET.SubElement(variables,'param',dict(type='texture',name='Atlas',default='',uiCategory='Textures'))
 for p in ET.parse(B/'research/catalog_repairs/ObjectRgbMask.xml').getroot().find('variables'):
  if p.get('name','').startswith('Pattern A'):
   p=copy.deepcopy(p)
   if p.get('name')=='Pattern A Tiling':p.set('default','1,1')
   variables.append(p)
 for part in parts:
  p=ET.SubElement(root,'texturePart',dict(part=part,uniqueTextureSpace='false'));d=ET.SubElement(p,'destination',dict(textureName='DiffuseMap'));ET.SubElement(d,'step',dict(type='DrawImage',texture='($Atlas)',enableFiltering='true',enableBlending='false',colorWrite='All'));ET.SubElement(d,'step',dict(type='DrawFabric',enabled='($Pattern A Enabled)',linked='($Pattern A Linked)',rotation='{0.0174532925 * ($Pattern A Rotation)}',pattern='($daeFileName)Pattern A',sourceRect='0,0,($Pattern A Tiling)',enableBlending='true',srcBlend='DestColor',dstBlend='Zero',colorWrite='Color'))
  ix=int(part.rsplit('.',1)[1])
  if groups[ix]['properties'].get('stdMatAlphaBlendMode')=='blend':alpha=copy.deepcopy(d);alpha.set('textureName','AlphaMap');p.append(alpha)
 xml=OUT/(label+'.xml');xml.write_bytes(ET.tostring(root,encoding='utf8'));spec=OUT/(label+'.presets.json');dump(spec,variants);base=OUT/(label+'.objd');p0=OUT/(label+'.presetbase.objd');p1=OUT/(label+'.bound.objd');p2=OUT/(label+'.pattern.objd');run('CatalogRepairTool','catalog',base,p0,spec,f'{xmlkey:016X}','unused');run('SwatchBindingTool0251','catalog',p0,p1,prefix);run('SwatchCommitTool0252','catalog',p1,p2);base.write_bytes(p2.read_bytes());exports=[];bindings=[]
 for ext in ['modl','mlod']:
  source=OUT/(label+'.'+ext);mutablefile=OUT/(label+'.mutable.'+ext);bound=OUT/(label+'.bound.'+ext);recipe=OUT/(label+'.'+ext+'.draws.json');dump(recipe,[dict(part='ofbPart.'+label+'.'+str(i),mesh='ofbDraw.'+label+'.'+str(i),id=f'{fnv("Elanvr.OFB.Workbench.Draw."+label+str(i)):016X}',width=size[0],height=size[1],mutable='ofbPart.'+label+'.'+str(i)in parts)for i,g in enumerate(groups)]);run('RenderBindingTool0217','model',source,mutablefile,recipe);info=json.loads(run('SwatchBindingTool0251','model-info',mutablefile));rows=[]
  for m in info['materials']:
   part=next((p for p in parts if FNV32.hash(p)==m['name']),None)
   if part is None:continue
   binding=dict(material=m['index']);ix=int(part.rsplit('.',1)[1]);maps=['DiffuseMap','AlphaMap']if groups[ix]['properties'].get('stdMatAlphaBlendMode')=='blend'else['DiffuseMap']
   for field in maps:
    name=prefix+'OFBOriginalAtlas_'+part+'_'+field;instance=fnv(name);binding[field]=dict(group=group,instance=f'{instance:016X}')
    if ext=='modl':exports.append(dict(type=0x033a1435,group=group,instance=instance,file=label+'.'+str(len(exports))+'.txtc',map='OFBOriginalAtlas_'+part+'_'+field,name=name))
    bindings.append(dict(ext=ext,part=part,field=field,instance=instance,group=group,material_index=m['index']))
   rows.append(binding)
  assert len(rows)==len(parts);recipe=OUT/(label+'.'+ext+'.bindings.json');dump(recipe,rows);run('WorkbenchRenderTool0350','bind',mutablefile,bound,recipe);source.write_bytes(bound.read_bytes())
 folder=OUT/(label+'.preset_xml');folder.mkdir(exist_ok=True);run('SwatchCommitTool0252','presets',base,folder);exports.append(dict(type=0x0341acc9,group=group,instance=fnv(prefix+'Pattern A'),file=label+'.pattern.txcp',map='Pattern A'));tasks=[]
 for i in range(len(variants)):
  r=dict(preset=str(folder/(str(i)+'.xml')),valid=True,roundtrip=str(OUT/(label+'.roundtrip'+str(i)+'.xml')))
  if i==0:r.update(group=group,exports=[dict(map=e['map'],file=str(OUT/e['file']))for e in exports])
  tasks.append(r)
 plan=OUT/(label+'.native_swatch_plan.json');dump(plan,dict(cache=[dict(instance=f'{xmlkey:016X}',file=str(xml)),dict(instance='71D5EFB6C391BC17',file=str(B/'research/catalog_repairs/SolidColor.xml'))],tasks=tasks,report=str(OUT/(label+'.native_swatch_commit.json'))));subprocess.run(['D:/TS3_Modding_Build/OFB/swatch_commit_0_25_2/native/NativeDesignOracle0252.exe',str(B/'local_refs'),str(plan)],check=True,stdout=subprocess.DEVNULL)
 return dict(variants=variants,xml=dict(type=0x0333406c,group=0,instance=xmlkey,file=xml.name),exports=exports,bindings=bindings,mutable_parts=parts)
def main():
 OUT.mkdir(parents=True,exist_ok=True);mesh.OUT=OUT;mesh.original=original;mesh.atlas.O=OUT;mesh.atlas.original=original;mesh.trade.original=original;mesh.atlas.texture=mesh.trade.texture;mesh.make_atlas=atlas;modern.OUT=OUT
 deps=['s3pi.Interfaces','s3pi.Helpers','s3pi.Settings','System.Custom','s3pi.GenericRCOLResource','s3pi.RCOLChunks','s3pi.MeshChunks'];subprocess.run(['C:/Windows/Microsoft.NET/Framework/v4.0.30319/csc.exe','/nologo','/out:'+str(mesh.T/'WorkbenchPhysicsTool0350.exe')]+['/reference:'+str(mesh.T/(n+'.dll'))for n in deps]+[str(B/'tools/WorkbenchPhysicsTool0350.cs')],check=True)
 subprocess.run(['C:/Windows/Microsoft.NET/Framework/v4.0.30319/csc.exe','/nologo','/reference:System.Web.Extensions.dll','/reference:System.Core.dll','/out:'+str(mesh.T/'WorkbenchRenderTool0350.exe')]+['/reference:'+str(mesh.T/(n+'.dll'))for n in deps]+[str(B/'tools/WorkbenchRenderTool0350.cs')],check=True)
 logic=json.loads((O/'research/original/EP3_logic.json').read_text(encoding='utf8'));objects=[];resources=[]
 previous=json.loads((OUT/'progress.json').read_text(encoding='utf8'))if '--resume'in sys.argv and(OUT/'progress.json').exists()else[]
 specs=[('ToyWorkbench','toyBench','7FF12AA5',True),('RobotWorkbench','craftingStationRobot','7F380FCE',True),('FlowerWorkbench','craftFlowerArranging','7F5D4939',True),('CraftBrick','sirBrickALot','7FDDC673',False),('CraftFireTruck','toyFireTruck','7FB2BFA0',False),('CraftJackBox','jackInBox','7F074107',False),('CraftJackBoxEvil','jackInBoxEvil','7FF15457',False),('CraftKite','kiteFloor','7FBEE6CE',False),('CraftKiteEvil','kiteFloorEvil','7FB1A3CB',False),('CraftTwirl','twirlAndWobble','7FC9CFF0',False),('CraftSprinkler','waterWigglerGood','7F9BAD3A',False),('CraftSprinklerEvil','waterWigglerEvil','7F68E188',False),('CraftToyRobot','robotToy','7F15FF26',False),('CraftCleanBot','robotRoverClean','7F7A90F3',False),('CraftHydroBot','robotRoverHydro','7F4A54F6',False),('CraftMunchieBot','robotHoverMunchie','7FF275F8',False),('CraftSentryBot','robotHoverSentry','7F60F6CF',False),('CraftServo','lobotDeactivated','7FFB8474',False),('CraftDaisies','plantVaseDaisiesBouquet','7F38B13A',False),('CraftWildflowers','plantVaseWildflowerBouquet','7FDE86D3',False),('CraftTulips','plantVaseTulipsBouquet','7F5F292D',False),('CraftMixed','plantVaseMixedBouquet','7FFA8A18',False),('CraftRoses','plantVaseRoseBouquet','7F61ECAF',False),('CraftSnapdragon','plantVaseSnapdragonBouquet','7F0A24FD',False)]
 for label,stem,group,station in specs:
  if label in ['CraftCleanBot','CraftHydroBot']:stem='robotBaseStationRover'
  elif label in ['CraftSentryBot','CraftMunchieBot']:stem='robotBaseStationHover'
  prior=next((r for r in previous if r['label']==label),None)
  if prior and prior['stem']==stem and prior.get('slot_schema')==3 and(label not in ['CraftDaisies','CraftMixed','CraftSnapdragon']or prior.get('mutable_glass_schema')==1)and all((OUT/r['file']).exists()and mesh.sha(OUT/r['file'])==r['sha256']for r in prior['resources']):
   for ext in ['modl','mlod']:
    p=OUT/(label+'.'+ext);fixed=OUT/(label+'.materials.'+ext);run('WorkbenchRenderTool0350','materials',p,fixed,OUT/(label+'.json'));p.write_bytes(fixed.read_bytes())
   for r in prior['resources']:r['sha256']=mesh.sha(OUT/r['file']);r['size']=(OUT/r['file']).stat().st_size
   objects.append(prior);resources.extend(prior['resources']);print(label,'verified staged geometry reused; material contract normalized',flush=True);continue
  center=np.array([.5,0.,0.])if station else np.zeros(3);keys={k:fnv('Elanvr.OpenForBusiness.Workbenches.'+label+'.'+k)for k in ['Model','Texture','Footprint','Slots','OBJD','OBJK','Name','Description']};model=keys['Model'];source,indices,pi,skin,_=mesh.add_rig(label,stem+'_cres',COORDINATES,center);routes=aliases(label,source,center,station);gs=geometry(stem,source,indices,pi,center);assert gs;size=mesh.make_atlas(gs,label);(OUT/(label+'.json')).write_text(json.dumps(gs,separators=(',',':')),encoding='utf8');dump(OUT/(label+'.skin.json'),skin);dump(OUT/(label+'.slots.json'),routes);own=[]
  def add(t,g,k,p):
   r=dict(type=t,group=g,instance=k,file=p.name,sha256=mesh.sha(p),size=p.stat().st_size);own.append(r);resources.append(r)
  add(0x8eaf13de,0,model,OUT/(label+'.rig'));add(0xb2d882,0,keys['Texture'],OUT/(label+'.dds'));donor=B/'research/retail_0_6/native'
  for t,g,ext,file in [(0x1661233,0x18000001,'modl','01661233_18000001_0000000018D0EFEE.bin'),(0x1d10f34,0x18000000,'mlod','01D10F34_18000000_0000000018D0EFEE.bin')]:
   target=OUT/(label+'.'+ext);run('ClothingMeshTool','convert',donor/file,OUT/(label+'.json'),target,f'{model:016X}',f'{keys["Texture"]:016X}',0,'animated-register',OUT/(label+'.skin.json'));fixed=OUT/(label+'.materials.'+ext);run('WorkbenchRenderTool0350','materials',target,fixed,OUT/(label+'.json'));target.write_bytes(fixed.read_bytes());add(t,g,model,target)
  target=OUT/(label+'.ftpt');bounds=[-.99,-.49,.99,.49]if station else[-.15,-.15,.15,.15];run('WorkbenchPhysicsTool0350',mesh.N/'Dresser_2D1880D46FE4B5A5.ftpt',target,f'{keys["Footprint"]:016X}',*bounds);add(0xd382bf57,0,keys['Footprint'],target)
  target=OUT/(label+'.rslt');run('CommercialPhysicsTool','slots',mesh.N/'Dresser_8DA50A85609E4ACC.rslt',target,f'{keys["Slots"]:016X}',OUT/(label+'.slots.json'));add(0xd3044521,0,keys['Slots'],target)
  target=OUT/(label+'.vpxy');run('CommercialPhysicsTool','proxy',mesh.N/'Dresser.vpxy',target,f'{model:016X}',f'{keys["Footprint"]:016X}',f'{keys["Slots"]:016X}',OUT/(label+'.modl'));add(0x736884f1,0x18000001,model,target)
  master=next(r for r in logic['other']if r['group']==group and r['tgi'].startswith('4F424A44'));price=master['price'];run('CommercialCatalogTool',mesh.N/'Dresser.objd',mesh.N/'Dresser.objk',OUT/label,label,f'{keys["Name"]:016X}',f'{keys["Description"]:016X}',f'{keys["OBJK"]:016X}',price,f'{model:016X}',label,'floor','catalog'if station else'hidden')
  for t,ext in [(0x319e4f1d,'objd'),(0x2dc343f,'objk')]:add(t,0,keys[ext.upper()],OUT/(label+'.'+ext))
  colors=presets(label,gs,keys,size)
  for v in colors['variants'][1:]:add(0xb2d882,0,int(v['texture'],16),OUT/v['file'])
  for e in [colors['xml']]+colors['exports']:add(e['type'],e['group'],e['instance'],OUT/e['file'])
  sun,audit=modern.shadows(label,model)
  for r in sun:add(r['type'],r['group'],r['instance'],OUT/r['file'])
  for r in own:r['sha256']=mesh.sha(OUT/r['file']);r['size']=(OUT/r['file']).stat().st_size
  objects.append(dict(label=label,stem=stem,group=group,keys=keys,price=price,visible_in_catalog=station,resources=own,routes=routes,source_center=list(center),axis=list(COORDINATES),source_cres=stem+'_cres',swatches=colors,shadows=audit,source_triangles=sum(len(g['faces'])for g in gs),mutable_glass_schema=1,slot_schema=3));dump(OUT/'progress.json',objects);print(label,len(own),'resources',len(colors['variants']),'presets',flush=True)
 aliases_=[(name,obj['keys']['OBJD'])for obj in objects for name in ['OFB_'+obj['label'],'ElanvrOFB'+obj['label']]];p=OUT/'WorkbenchObjects.ngmp';p.write_bytes(struct.pack('<II',1,len(aliases_))+b''.join(struct.pack('<QQ',fnv(name),key)for name,key in aliases_));resources.append(dict(type=0xf3a38370,group=0,instance=fnv('Elanvr.OpenForBusiness.Workbenches.Products'),file=p.name,sha256=mesh.sha(p),size=p.stat().st_size));dump(OUT/'manifest.json',dict(version='0.35.0',objects=objects,resources=resources,native_game_tested=False));print('Complete',len(resources))
if __name__=='__main__':main()
