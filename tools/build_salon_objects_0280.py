"""Private TS2 OFB salon chair/props; new stage only, no historical exporter main()."""
import sys,json,io,copy,math,hashlib,struct,subprocess,xml.etree.ElementTree as ET
from pathlib import Path
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B/'build/clothing_python'),str(B/'tools'),str(B)]
import numpy as np
from PIL import Image
from compress_clothing_dds import encode
from animation_retarget import COORDINATES,euler,rotate,multiply,inverse,unit
from build_trade_objects import skeleton
import build_trade_objects as trade
import build_restaurant_models as atlas
from gmdc_tools import load_resource
from s3py.animation.rig import SkeletonRig,Bone
from s3py.helpers import FNV32
from package_mod import fnv
O=Path('D:/TS3_Modding_Build/OFB/salon_0_28_0');R=O/'research';A=R/'assets';OUT=O/'objects';T=B/'build/object_tools';N=B/'research/clothing/native';D=euler([-90,0,0]);CENTER=np.array([.5,.5,0.])
ROWS=json.loads((A/'assets.json').read_text());BY={r['name'].lower():Path(r['file'])for r in ROWS}
def original(n):return BY[n.lower()]
def sha(p):return hashlib.sha256(p.read_bytes()).hexdigest()
def run(tool,*args):return subprocess.check_output([str((O/'native'if tool=='SalonPhysicsTool0280'else T)/(tool+'.exe')),*map(str,args)],text=True)
def props(n):
 p=dict(load_resource(str(original(n+'_txmt')),0).nodes[0].Mat_properties)
 for k,v in [('stdMatSpecPower','20'),('stdMatSpecCoef','0,0,0'),('stdMatAlphaBlendMode','none')]:p.setdefault(k,v)
 return p
def add_rig(label,cres,axis,center):
 source,indices=skeleton(original(cres));world=source.world(source.bind());rig=SkeletonRig();rig.read(io.BytesIO((B/'research/retail_0_6/native/NativeSign.rig').read_bytes()));anchor=next(x for x in rig.bones if x.name=='transformBone');attachment=Bone(rig);attachment.name='OFB_attachment';attachment.parent=anchor;attachment.position=list(-rotate(axis,center));attachment.flags=anchor.flags;rig.bones.append(attachment);attachment.opposite=attachment;by={}
 for n in source.names:
  s=source.bones[n];b=Bone(rig);b.name=n;b.position=list(rotate(axis,s['p']));b.orientation=list(unit(multiply(multiply(axis,s['q']),inverse(axis))));b.parent=by.get(s['parent'],attachment);b.flags=anchor.flags;rig.bones.append(b);b.opposite=b;by[n]=b
 routes=[]
 if label=='SalonChair':
  for i,n in enumerate(['route_chairdining_0_n','route_chairsalon_0_s','route_chairdining_0_e']):
   p,q=world[n];p=rotate(axis,p-center);q=unit(multiply(multiply(axis,q),inverse(axis)));name='RoutingSlot_'+str(i);b=Bone(rig);b.name=name;b.parent=anchor;b.position=list(p);b.orientation=list(q);b.flags=anchor.flags;rig.bones.append(b);b.opposite=b;cols=np.column_stack([rotate(q,np.eye(3)[j])for j in range(3)]);routes.append(dict(slot_hash=FNV32.hash(name),bone_hash=FNV32.hash(name),matrix=list(np.column_stack([cols,p]).reshape(-1)),position=list(p),orientation=list(q),source=n))
  # Parent follows original hydraulic/rotation joint; matrix is fallback world bind.
  p,q=world['slot_chairsalon_0'];p=rotate(axis,p-center);q=unit(multiply(multiply(axis,q),inverse(axis)));name='ContainmentSlot_0';b=Bone(rig);b.name=name;b.parent=by['chair_rot'];b.position=list(rotate(axis,source.bones['slot_chairsalon_0']['p']));b.orientation=list(unit(multiply(multiply(axis,source.bones['slot_chairsalon_0']['q']),inverse(axis))));b.flags=anchor.flags;rig.bones.append(b);b.opposite=b;cols=np.column_stack([rotate(q,np.eye(3)[j])for j in range(3)]);routes.append(dict(slot_hash=FNV32.hash(name),bone_hash=FNV32.hash(name),matrix=list(np.column_stack([cols,p]).reshape(-1)),position=list(p),orientation=list(q),source='slot_chairsalon_0',container=True))
 skin=[];palette=sorted(indices);pi={v:i for i,v in enumerate(palette)}
 for ix in palette:
  n=indices[ix];p,q=world[n];p=rotate(axis,p-center);q=unit(multiply(multiply(axis,q),inverse(axis)));iq=inverse(q);cols=[rotate(iq,np.eye(3)[i])for i in range(3)];trans=-rotate(iq,p);skin.append(dict(name=n,hash=FNV32.hash(n),inverse=[float(v)for x in cols+[trans]for v in x]))
 stream=io.BytesIO();rig.write(stream);(OUT/(label+'.rig')).write_bytes(stream.getvalue());return source,indices,pi,skin,routes

def geometry(meshes,source,indices,pi,center):
 world=source.world(source.bind());groups=[]
 for mesh,bind,materials in meshes:
  geo=load_resource(str(original(mesh)),0).nodes[0].geometry
  for ix in geo.index_groups:
   if any(s in ix.name.lower()for s in ['shadow','null']):continue
   mat=materials.get(ix.name,ix.name);data=geo.data_groups[ix.data_group_index];used=sorted({i for f in ix.indices for i in f});remap={v:i for i,v in enumerate(used)};ps=[];ns=[];js=[];ws=[]
   for i in used:
    p=np.array(data.vertices[i]);n=np.array(data.normals[i])
    if not ix.bones and geo.inverse_transforms is None:bp,bq=world[bind];p=rotate(bq,p)+bp;n=rotate(bq,n)
    ps.append(list(p-center));ns.append(list(n))
    if ix.bones:
     jj=[j for j in (data.bones[i]if data.bones else[0])if j!=255];ww=list(data.weights[i])if data.weights else[1.]
     if len(ww)<len(jj):ww.append(1-sum(ww))
     ww=ww[:len(jj)];total=sum(ww);assert total>0;jj=[pi[ix.bones[j]]for j in jj];ww=[x/total for x in ww]
    else:jj=[pi[next(k for k,v in indices.items()if v==bind)]];ww=[1.]
    js.append(jj);ws.append(ww)
   groups.append(dict(name=ix.name+'_'+str(len(groups)),material=mat,properties=props(mat),vertices=ps,normals=ns,uv=[list(data.tex_coords[i])for i in used],faces=[[remap[i]for i in f]for f in ix.indices],joints=js,weights=ws,source_mesh=mesh,source_sha256=sha(original(mesh))))
 return groups

def make_atlas(groups,label):
 size=atlas.atlas(groups,label);p=OUT/(label+'.dds');p.write_bytes(encode(Image.open(OUT/(label+'.png')).convert('RGBA')));return size

def recolors(label,groups,keys):
 xmlkey=fnv('Elanvr.OpenForBusiness.Salon.'+label+'.Complate');prefix='ElanvrOFB_'+label;group=keys['Model']&0xffffffff;parts=['ofbPart.'+label+'.'+str(i)for i in range(len(groups))];variants=[]
 for metal,fabric in [('chrome','blackleather'),('chrome','brownleather'),('brass','blackleather'),('brass','brownleather')]:
  gs=copy.deepcopy(groups)
  for g in gs:
   g['uv']=copy.deepcopy(g['source_uv'])
   typ='fabric'if 'fabric'in g['name']else'metal';mat='chairsalon_'+typ+'_'+(fabric if typ=='fabric'else metal);g['material']=mat;g['properties']=props(mat)
  n=len(variants);name=label+'.swatch'+str(n);size=make_atlas(gs,name);assert [g['uv']for g in gs]==[g['uv']for g in groups], 'Swatch atlas changed UV packing';tex=keys['Texture']if n==0 else fnv('Elanvr.OpenForBusiness.Salon.'+name+'.Texture');variants.append(dict(id=n,texture=f'{tex:016X}',file=name+'.dds',sha256=sha(OUT/(name+'.dds')),metal=metal,fabric=fabric))
 assert len({r['sha256']for r in variants})==4
 # Build compositor with actual native Pattern A schema and RGB-only fabric modulation.
 root=ET.Element('complate',dict(name='OFBOriginalAtlas',typeConverter='Medator.ComplateConverter, Medator'));variables=ET.SubElement(root,'variables');ET.SubElement(variables,'param',dict(type='texture',name='Atlas',default='',uiCategory='Textures'))
 for p in ET.parse(B/'research/catalog_repairs/ObjectRgbMask.xml').getroot().find('variables'):
  if p.get('name','').startswith('Pattern A'):
   p=copy.deepcopy(p)
   if p.get('name')=='Pattern A Tiling':p.set('default','1,1')
   variables.append(p)
 for part in parts:
  p=ET.SubElement(root,'texturePart',dict(part=part,uniqueTextureSpace='false'));dest=ET.SubElement(p,'destination',dict(textureName='DiffuseMap'));ET.SubElement(dest,'step',dict(type='DrawImage',texture='($Atlas)',enableFiltering='true',enableBlending='false',colorWrite='All'));ET.SubElement(dest,'step',dict(type='DrawFabric',enabled='($Pattern A Enabled)',linked='($Pattern A Linked)',rotation='{0.0174532925 * ($Pattern A Rotation)}',pattern='($daeFileName)Pattern A',sourceRect='0,0,($Pattern A Tiling)',enableBlending='true',srcBlend='DestColor',dstBlend='Zero',colorWrite='Color'))
 xml=OUT/(label+'.xml');xml.write_bytes(ET.tostring(root,encoding='utf8'));spec=OUT/(label+'.presets.json');spec.write_text(json.dumps(variants));base=OUT/(label+'.objd');p0=OUT/(label+'.presetbase.objd');p1=OUT/(label+'.bound.objd');p2=OUT/(label+'.pattern.objd');run('CatalogRepairTool','catalog',base,p0,spec,f'{xmlkey:016X}','unused');run('SwatchBindingTool0251','catalog',p0,p1,prefix);run('SwatchCommitTool0252','catalog',p1,p2);base.write_bytes(p2.read_bytes())
 exports=[];bindings=[]
 for ext in ['modl','mlod']:
  source=OUT/(label+'.'+ext);mutable=OUT/(label+'.mutable.'+ext);bound=OUT/(label+'.bound.'+ext);recipe=OUT/(label+'.'+ext+'.draws.json');rows=[dict(part=part,mesh='ofbDraw.'+label+'.'+str(i),id=f'{fnv("Elanvr.OFB.Salon.Draw."+label+str(i)):016X}',width=size[0],height=size[1],mutable=True)for i,part in enumerate(parts)];recipe.write_text(json.dumps(rows));run('RenderBindingTool0217','model',source,mutable,recipe);info=json.loads(run('SwatchBindingTool0251','model-info',mutable));rows=[]
  for m in info['materials']:
   part=next((part for part in parts if FNV32.hash(part)==m['name']),None)
   if part is None:continue
   name=prefix+'OFBOriginalAtlas_'+part+'_DiffuseMap';instance=fnv(name);rows.append(dict(material=m['index'],DiffuseMap=dict(group=group,instance=f'{instance:016X}')))
   if ext=='modl':exports.append(dict(type=0x033a1435,group=group,instance=instance,file=label+'.'+str(len(exports))+'.txtc',map='OFBOriginalAtlas_'+part+'_DiffuseMap',name=name))
   bindings.append(dict(ext=ext,part=part,instance=instance,group=group,material_index=m['index']))
  assert len(rows)==len(groups);recipe=OUT/(label+'.'+ext+'.bindings.json');recipe.write_text(json.dumps(rows));run('SwatchBindingTool0251','model',mutable,bound,recipe);source.write_bytes(bound.read_bytes())
 presets=OUT/'presets';presets.mkdir(exist_ok=True);run('SwatchCommitTool0252','presets',base,presets);pat=fnv(prefix+'Pattern A');exports.append(dict(type=0x0341acc9,group=group,instance=pat,file=label+'.pattern.txcp',map='Pattern A'));tasks=[]
 for i in range(4):
  row=dict(preset=str(presets/(str(i)+'.xml')),valid=True,roundtrip=str(OUT/(label+'.roundtrip'+str(i)+'.xml')))
  if i==0:row.update(group=group,exports=[dict(map=e['map'],file=str(OUT/e['file']))for e in exports])
  tasks.append(row)
 plan=dict(cache=[dict(instance=f'{xmlkey:016X}',file=str(xml)),dict(instance='71D5EFB6C391BC17',file=str(B/'research/catalog_repairs/SolidColor.xml'))],tasks=tasks,report=str(OUT/'native_swatch_commit.json'));path=OUT/'native_swatch_plan.json';path.write_text(json.dumps(plan));oracle=Path('D:/TS3_Modding_Build/OFB/swatch_commit_0_25_2/native/NativeDesignOracle0252.exe');subprocess.run([str(oracle),str(B/'local_refs'),str(path)],check=True)
 return dict(variants=variants,xml=dict(type=0x0333406c,group=0,instance=xmlkey,file=xml.name),exports=exports,bindings=bindings,group=group,prefix=prefix)

def main():
 OUT.mkdir(parents=True,exist_ok=True)
 native=O/'native';native.mkdir(exist_ok=True)
 import shutil
 for dll in T.glob('*.dll'):
  if not(native/dll.name).exists():shutil.copyfile(dll,native/dll.name)
 deps=['s3pi.Interfaces','s3pi.Helpers','s3pi.Settings','System.Custom','s3pi.GenericRCOLResource','s3pi.RCOLChunks','s3pi.MeshChunks'];subprocess.run([r'C:/Windows/Microsoft.NET/Framework/v4.0.30319/csc.exe','/nologo','/reference:System.Web.Extensions.dll','/reference:System.Core.dll','/out:'+str(native/'SalonPhysicsTool0280.exe')]+['/reference:'+str(native/(n+'.dll'))for n in deps]+[str(B/'tools/SalonPhysicsTool0280.cs')],check=True)
 atlas.O=OUT;atlas.original=original;trade.original=original;atlas.texture=trade.texture;objects=[];resources=[];strings={}
 specs=[('SalonChair','chairSalon_cres',[('chairSalon_tslocator_gmdc','root_rot',{'metal':'chairsalon_metal_chrome','fabric':'chairsalon_fabric_blackleather'}),('chairSalon_chair_trans_gmdc','chair_trans',{'metal':'chairsalon_metal_chrome'})],COORDINATES,CENTER,'SalonChair',1200,'Estación de cambio de imagen «Ug-No-More»','Silla de peluquería original de Los Sims2 Abren Negocios. Asigna un estilista, ajusta la tarifa y ofrece cambios de peinado y maquillaje. Las insignias de cosmetología mejoran la rapidez y reducen los errores.',True),('SalonScissors','accessoryScissors_cres',[(f'accessoryScissors_{n}_gmdc',n,{})for n in ['root_rot','bigblade_rot','smallblade_rot']],D,np.zeros(3),'SalonProp',0,'Tijeras de peluquería','Herramienta animada del estilista.',False),('SalonPowderPuff','accessoryPowderPuff_cres',[('accessoryPowderPuff_root_rot_gmdc','root_rot',{})],D,np.zeros(3),'SalonProp',0,'Borla de maquillaje','Herramienta de maquillaje del estilista.',False),('SalonHandMirror','accessoryHandMirrorLarge_cres',[('accessoryHandMirrorLarge_root_rot_gmdc','root_rot',{})],D,np.zeros(3),'SalonProp',0,'Espejo de mano de peluquería','Espejo de mano original del estilista.',False)]
 for label,cres,meshes,axis,center,script,price,title,desc,visible in specs:
  source,indices,pi,skin,routes=add_rig(label,cres,axis,center);groups=geometry(meshes,source,indices,pi,center);size=make_atlas(groups,label);stem='Elanvr.OpenForBusiness.Salon.'+label;keys={k:fnv(stem+'.'+k)for k in ['Model','Texture','Footprint','Slots','OBJD','OBJK','Name','Description']};model=keys['Model'];(OUT/(label+'.json')).write_text(json.dumps(groups));(OUT/(label+'.skin.json')).write_text(json.dumps(skin));(OUT/(label+'.slots.json')).write_text(json.dumps(routes));own=[]
  def add(t,g,k,file):
   row=dict(type=t,group=g,instance=k,file=file.name,sha256=sha(file),label=label);resources.append(row);own.append(row);return row
  add(0x8eaf13de,0,model,OUT/(label+'.rig'));add(0xb2d882,0,keys['Texture'],OUT/(label+'.dds'))
  donor=B/'research/retail_0_6/native'
  for t,g,ext,file in [(0x1661233,0x18000001,'modl','01661233_18000001_0000000018D0EFEE.bin'),(0x1d10f34,0x18000000,'mlod','01D10F34_18000000_0000000018D0EFEE.bin')]:
   target=OUT/(label+'.'+ext);run('ClothingMeshTool','convert',donor/file,OUT/(label+'.json'),target,f'{model:016X}',f'{keys["Texture"]:016X}',0,'animated-register'if visible else'animated',OUT/(label+'.skin.json'));add(t,g,model,target)
  target=OUT/(label+'.ftpt');run('SalonPhysicsTool0280','footprint',N/'Dresser_2D1880D46FE4B5A5.ftpt',target,f'{keys["Footprint"]:016X}',.495 if visible else 0,'solid');add(0xd382bf57,0,keys['Footprint'],target)
  target=OUT/(label+'.rslt');run('SalonPhysicsTool0280','slots',N/'Dresser_8DA50A85609E4ACC.rslt',target,f'{keys["Slots"]:016X}',OUT/(label+'.slots.json'));add(0xd3044521,0,keys['Slots'],target)
  target=OUT/(label+'.vpxy');run('SalonPhysicsTool0280','proxy',N/'Dresser.vpxy',target,f'{model:016X}',f'{keys["Footprint"]:016X}',f'{keys["Slots"]:016X}',OUT/(label+'.modl'));add(0x736884f1,0x18000001,model,target)
  run('CommercialCatalogTool',N/'Dresser.objd',N/'Dresser.objk',OUT/label,label,f'{keys["Name"]:016X}',f'{keys["Description"]:016X}',f'{keys["OBJK"]:016X}',price,f'{model:016X}',script,'floor','catalog'if visible else'hidden')
  for t,ext in [(0x319e4f1d,'objd'),(0x2dc343f,'objk')]:add(t,0,keys[ext.upper()],OUT/(label+'.'+ext))
  obj=dict(label=label,name='OFB_'+label,aliases=['OFB_'+label,'ElanvrOFB'+label],script_class='Sims3.Gameplay.Objects.ElanvrBusiness.'+script,visible_in_catalog=visible,price=price,keys=keys,resources=own,routes=routes,axis=list(axis),source_center=list(center),source_cres=cres,source_cres_sha256=sha(original(cres)),groups=[dict(name=g['name'],material=g['material'],faces=len(g['faces']))for g in groups],source_triangles=sum(len(g['faces'])for g in groups),strings={stem+'.Name':title,stem+'.Description':desc})
  if visible:
   color=recolors(label,groups,keys);obj['swatches']=color
   for v in color['variants'][1:]:add(0xb2d882,0,int(v['texture'],16),OUT/v['file'])
   for e in [color['xml']]+color['exports']:add(e['type'],e['group'],e['instance'],OUT/e['file'])
   for row in own:row['sha256']=sha(OUT/row['file'])
  if visible:
   original_catalog=json.loads((R/'original_catalog_languages.json').read_text(encoding='utf8'));es=[x['text']for x in original_catalog if x['lang']==6];obj['original_catalog']=dict(name=es[0],description=es[1],price=1200,source='CTSS7FD73C8F:7D0 and OBJDmasterD088BE9B');obj['strings'][stem+'.Name']=es[0];obj['strings'][stem+'.Description']=es[1]
  strings.update(obj['strings']);objects.append(obj);print(label,obj['source_triangles'],'triangles',len(own),'resources',flush=True)
 ngmp=OUT/'SalonObjects.ngmp';aliases=[(name,o['keys']['OBJD'])for o in objects for name in o['aliases']];ngmp.write_bytes(struct.pack('<II',1,len(aliases))+b''.join(struct.pack('<QQ',fnv(name),key)for name,key in aliases));resources.append(dict(type=0xf3a38370,group=0,instance=fnv('Elanvr.OpenForBusiness.Salon.Products'),file=ngmp.name,sha256=sha(ngmp)))
 m=dict(version='0.28.0',resources=resources,objects=objects,strings=strings,in_game_tested=False,source_inventory=str(R/'assets_contract.json'),native_swatch_replay=str(OUT/'native_swatch_commit.json'),limitations=['Runtime render/lighting/hand calibration still require game validation.','No original TS2 sound/facial morph resources are claimed ported.']);(OUT/'manifest.json').write_text(json.dumps(m,indent=2,ensure_ascii=False));print('SALON OBJECTS COMPLETE',len(resources))
if __name__=='__main__':main()
