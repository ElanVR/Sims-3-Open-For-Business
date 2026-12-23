"""Original Pets showcases, sixteen original presets, slots and native shadows.

Uses the existing checked exporters only as helpers. No historical main() is
called and no accepted snapshot is written. Display pets are real runtime Sims.
"""
from pathlib import Path
import sys,json,io,copy,struct,subprocess,hashlib,xml.etree.ElementTree as ET
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B/'build/clothing_python'),str(B/'tools'),str(B)]
import numpy as np
from PIL import Image
import build_salon_objects_0280 as salon
from animation_retarget import COORDINATES,rotate,multiply,inverse,unit
from s3py.animation.rig import SkeletonRig,Bone
from s3py.helpers import FNV32
from package_mod import fnv
from build_shadows_0309 import patch_primary
from dbpf import read_index,read_resource
O=Path('D:/TS3_Modding_Build/OFB/pet_shops_0_32_0');OUT=O/'assets';A=O/'research/assets';T=B/'build/object_tools'
ROWS=json.loads((A/'assets.json').read_text(encoding='utf8'));BY={r['name'].lower():Path(r['file'])for r in ROWS}
def original(n):return BY[n.lower()]
def sha(p):return hashlib.sha256(Path(p).read_bytes()).hexdigest()
def run(name,*args):return subprocess.check_output([str((O/'native'if name=='PetDisplayPhysicsTool0320'else T)/(name+'.exe'))]+list(map(str,args)),text=True)
def slot_aliases(label,source):
 p=OUT/(label+'.rig');rig=SkeletonRig();rig.read(io.BytesIO(p.read_bytes()));anchor=next(b for b in rig.bones if b.name=='transformBone');world=source.world(source.bind());routes=[]
 for name,old,container in [('RoutingSlot_0','route_displaycasepet_0_n',False),('ContainmentSlot_0','slot_displaycasepet_0',True)]:
  pos,q=world[old];pos=rotate(COORDINATES,pos);q=unit(multiply(multiply(COORDINATES,q),inverse(COORDINATES)));b=Bone(rig);b.name=name;b.parent=anchor;b.position=list(pos);b.orientation=list(q);b.flags=anchor.flags;rig.bones.append(b);b.opposite=b
  cols=np.column_stack([rotate(q,np.eye(3)[j])for j in range(3)]);routes.append(dict(slot_hash=FNV32.hash(name),bone_hash=FNV32.hash(name),matrix=list(np.column_stack([cols,pos]).reshape(-1)),position=list(pos),orientation=list(q),source=old,container=container))
 s=io.BytesIO();rig.write(s);p.write_bytes(s.getvalue());return routes
def recolors(label,groups,keys,species):
 frames=['lightwood','medwood','whitewood','stainlesssteel'];patterns=['blue','red','yellow','black'];variants=[]
 for frame in frames:
  for color in patterns:
   gs=copy.deepcopy(groups)
   for g in gs:
    g['uv']=copy.deepcopy(g['source_uv'])
    if 'pattern' in g['name']:mat='displaycasepet'+species+'_'+species+'pattern_'+species+color
    elif g['name'].startswith('frame'):mat='displaycasepetcat_frame_'+frame
    else:continue
    g['material']=mat;g['properties']=salon.props(mat)
   n=len(variants);name=label+'.swatch'+str(n);size=salon.make_atlas(gs,name);assert [g['uv']for g in gs]==[g['uv']for g in groups]
   texture=keys['Texture']if n==0 else fnv('Elanvr.OpenForBusiness.PetShops.'+name+'.Texture');variants.append(dict(id=n,texture=f'{texture:016X}',file=name+'.dds',sha256=sha(OUT/(name+'.dds')),frame=frame,pattern=color))
 assert len({v['sha256']for v in variants})==16
 prefix='ElanvrOFB_'+label;xmlkey=fnv('Elanvr.OpenForBusiness.PetShops.'+label+'.Complate');group=keys['Model']&0xffffffff
 parts=['ofbPart.'+label+'.'+str(i)for i,g in enumerate(groups)if g['properties'].get('stdMatAlphaBlendMode','none')not in ['blend','additive']]
 root=ET.Element('complate',dict(name='OFBOriginalAtlas',typeConverter='Medator.ComplateConverter, Medator'));variables=ET.SubElement(root,'variables');ET.SubElement(variables,'param',dict(type='texture',name='Atlas',default='',uiCategory='Textures'))
 for p in ET.parse(B/'research/catalog_repairs/ObjectRgbMask.xml').getroot().find('variables'):
  if p.get('name','').startswith('Pattern A'):
   p=copy.deepcopy(p)
   if p.get('name')=='Pattern A Tiling':p.set('default','1,1')
   variables.append(p)
 for part in parts:
  p=ET.SubElement(root,'texturePart',dict(part=part,uniqueTextureSpace='false'));d=ET.SubElement(p,'destination',dict(textureName='DiffuseMap'));ET.SubElement(d,'step',dict(type='DrawImage',texture='($Atlas)',enableFiltering='true',enableBlending='false',colorWrite='All'));ET.SubElement(d,'step',dict(type='DrawFabric',enabled='($Pattern A Enabled)',linked='($Pattern A Linked)',rotation='{0.0174532925 * ($Pattern A Rotation)}',pattern='($daeFileName)Pattern A',sourceRect='0,0,($Pattern A Tiling)',enableBlending='true',srcBlend='DestColor',dstBlend='Zero',colorWrite='Color'))
 xml=OUT/(label+'.xml');xml.write_bytes(ET.tostring(root,encoding='utf8'));spec=OUT/(label+'.presets.json');spec.write_text(json.dumps(variants));base=OUT/(label+'.objd');p0=OUT/(label+'.presetbase.objd');p1=OUT/(label+'.bound.objd');p2=OUT/(label+'.pattern.objd');run('CatalogRepairTool','catalog',base,p0,spec,f'{xmlkey:016X}','unused');run('SwatchBindingTool0251','catalog',p0,p1,prefix);run('SwatchCommitTool0252','catalog',p1,p2);base.write_bytes(p2.read_bytes())
 exports=[];bindings=[]
 for ext in ['modl','mlod']:
  source=OUT/(label+'.'+ext);mutable=OUT/(label+'.mutable.'+ext);bound=OUT/(label+'.bound.'+ext);recipe=OUT/(label+'.'+ext+'.draws.json');draws=[dict(part='ofbPart.'+label+'.'+str(i),mesh='ofbDraw.'+label+'.'+str(i),id=f'{fnv("Elanvr.OFB.PetShops.Draw."+label+str(i)):016X}',width=size[0],height=size[1],mutable='ofbPart.'+label+'.'+str(i)in parts)for i,g in enumerate(groups)];recipe.write_text(json.dumps(draws));run('RenderBindingTool0217','model',source,mutable,recipe);info=json.loads(run('SwatchBindingTool0251','model-info',mutable));rows=[]
  for m in info['materials']:
   part=next((p for p in parts if FNV32.hash(p)==m['name']),None)
   if part is None:continue
   name=prefix+'OFBOriginalAtlas_'+part+'_DiffuseMap';instance=fnv(name);rows.append(dict(material=m['index'],DiffuseMap=dict(group=group,instance=f'{instance:016X}')))
   if ext=='modl':exports.append(dict(type=0x033a1435,group=group,instance=instance,file=label+'.'+str(len(exports))+'.txtc',map='OFBOriginalAtlas_'+part+'_DiffuseMap',name=name))
   bindings.append(dict(ext=ext,part=part,instance=instance,group=group,material_index=m['index']))
  assert len(rows)==2;recipe=OUT/(label+'.'+ext+'.bindings.json');recipe.write_text(json.dumps(rows));run('SwatchBindingTool0251','model',mutable,bound,recipe);source.write_bytes(bound.read_bytes())
 presets=OUT/(label+'.preset_xml');presets.mkdir(exist_ok=True);run('SwatchCommitTool0252','presets',base,presets);pat=fnv(prefix+'Pattern A');exports.append(dict(type=0x0341acc9,group=group,instance=pat,file=label+'.pattern.txcp',map='Pattern A'));tasks=[]
 for i in range(16):
  r=dict(preset=str(presets/(str(i)+'.xml')),valid=True,roundtrip=str(OUT/(label+'.roundtrip'+str(i)+'.xml')))
  if i==0:r.update(group=group,exports=[dict(map=e['map'],file=str(OUT/e['file']))for e in exports])
  tasks.append(r)
 plan=dict(cache=[dict(instance=f'{xmlkey:016X}',file=str(xml)),dict(instance='71D5EFB6C391BC17',file=str(B/'research/catalog_repairs/SolidColor.xml'))],tasks=tasks,report=str(OUT/(label+'.native_swatch_commit.json')));path=OUT/(label+'.native_swatch_plan.json');path.write_text(json.dumps(plan));oracle=Path('D:/TS3_Modding_Build/OFB/swatch_commit_0_25_2/native/NativeDesignOracle0252.exe');subprocess.run([str(oracle),str(B/'local_refs'),str(path)],check=True)
 return dict(variants=variants,xml=dict(type=0x0333406c,group=0,instance=xmlkey,file=xml.name),exports=exports,bindings=bindings,mutable_parts=parts,invariant_parts=[g['name']for g in groups if 'glass'in g['name']],group=group,prefix=prefix)
def shadows(label,model):
 records=[];evidence=[];template=B/'research/retail_0_6/native/01D10F34_18010000_0000000018D0EFEE.bin'
 for ext,group in [('mlod',0x18010000),('modl',0x18010001)]:
  p=OUT/(label+'.'+ext);audit=json.loads(run('ShadowResourceTool0311','inspect',p));raw,stats=patch_primary(p.read_bytes(),audit,model)
  # Solar LODs are selected independently of camera distance. 0.30.10 fixed
  # both endpoints to native float.MaxValue; the older helper predates it.
  from build_business_animations import rcol_chunks
  raw=bytearray(raw)
  for offset,length in rcol_chunks(raw):
   if raw[offset:offset+4]==b'MODL':
    for i in range(2):struct.pack_into('<II',raw,offset+length-40+i*20+12,0x7f7fffff,0x7f7fffff)
  p.write_bytes(raw)
  target=OUT/(label+'.sun'+str(group)+'.mlod');batch=OUT/(label+'.shadow'+ext+'.txt');batch.write_text('|'.join([str(p),str(template),str(target),f'{model:016X}',f'{group:08X}']),encoding='utf8');run('ShadowResourceTool0311','shadow-batch',batch);records.append(dict(type=0x01d10f34,group=group,instance=model,file=target.name,sha256=sha(target)));evidence.append(dict(primary=ext,shadow=target.name,**stats))
 return records,evidence
def main():
 OUT.mkdir(parents=True,exist_ok=True);native=O/'native';native.mkdir(exist_ok=True)
 import shutil
 for d in T.glob('*.dll'):
  if not(native/d.name).exists():shutil.copyfile(d,native/d.name)
 deps=['s3pi.Interfaces','s3pi.Helpers','s3pi.Settings','System.Custom','s3pi.GenericRCOLResource','s3pi.RCOLChunks','s3pi.MeshChunks'];subprocess.run(['C:/Windows/Microsoft.NET/Framework/v4.0.30319/csc.exe','/nologo','/reference:System.Web.Extensions.dll','/reference:System.Core.dll','/out:'+str(native/'PetDisplayPhysicsTool0320.exe')]+['/reference:'+str(native/(n+'.dll'))for n in deps]+[str(B/'tools/PetDisplayPhysicsTool0320.cs')],check=True)
 salon.OUT=OUT;salon.original=original;salon.atlas.O=OUT;salon.atlas.original=original;salon.trade.original=original;salon.atlas.texture=salon.trade.texture
 resources=[];objects=[]
 for species in ['Cat','Dog']:
  label='PetShop'+species+'Display';stem='displayCasePet'+species;keys={k:fnv('Elanvr.OpenForBusiness.PetShops.'+label+'.'+k)for k in ['Model','Texture','Footprint','Slots','OBJD','OBJK','Name','Description']};model=keys['Model'];source,indices,pi,skin,_=salon.add_rig(label,stem+'_cres',COORDINATES,np.zeros(3));routes=slot_aliases(label,source)
  groups=salon.geometry([(stem+'_root_rot_gmdc','root_rot',{species.lower()+'pattern':'displaycasepet'+species.lower()+'_'+species.lower()+'pattern_'+species.lower()+'blue','frame':'displaycasepetcat_frame_lightwood','displaycasepetcat_glass':'displaycasepetcat_glass'})],source,indices,pi,np.zeros(3));size=salon.make_atlas(groups,label)
  (OUT/(label+'.json')).write_text(json.dumps(groups));(OUT/(label+'.skin.json')).write_text(json.dumps(skin));(OUT/(label+'.slots.json')).write_text(json.dumps(routes));own=[]
  def add(t,g,k,p):
   r=dict(type=t,group=g,instance=k,file=p.name,sha256=sha(p),size=p.stat().st_size);own.append(r);resources.append(r)
  add(0x8eaf13de,0,model,OUT/(label+'.rig'));add(0xb2d882,0,keys['Texture'],OUT/(label+'.dds'))
  donor=B/'research/retail_0_6/native'
  for t,g,ext,file in [(0x1661233,0x18000001,'modl','01661233_18000001_0000000018D0EFEE.bin'),(0x1d10f34,0x18000000,'mlod','01D10F34_18000000_0000000018D0EFEE.bin')]:
   target=OUT/(label+'.'+ext);run('ClothingMeshTool','convert',donor/file,OUT/(label+'.json'),target,f'{model:016X}',f'{keys["Texture"]:016X}',0,'animated-register',OUT/(label+'.skin.json'));add(t,g,model,target)
  target=OUT/(label+'.ftpt');run('PetDisplayPhysicsTool0320',salon.N/'Dresser_2D1880D46FE4B5A5.ftpt',target,f'{keys["Footprint"]:016X}');add(0xd382bf57,0,keys['Footprint'],target)
  target=OUT/(label+'.rslt');run('CommercialPhysicsTool','slots',salon.N/'Dresser_8DA50A85609E4ACC.rslt',target,f'{keys["Slots"]:016X}',OUT/(label+'.slots.json'));add(0xd3044521,0,keys['Slots'],target)
  target=OUT/(label+'.vpxy');run('CommercialPhysicsTool','proxy',salon.N/'Dresser.vpxy',target,f'{model:016X}',f'{keys["Footprint"]:016X}',f'{keys["Slots"]:016X}',OUT/(label+'.modl'));add(0x736884f1,0x18000001,model,target)
  run('CommercialCatalogTool',salon.N/'Dresser.objd',salon.N/'Dresser.objk',OUT/label,label,f'{keys["Name"]:016X}',f'{keys["Description"]:016X}',f'{keys["OBJK"]:016X}',222,f'{model:016X}',label,'floor','catalog')
  # ResourceUtils.ProductVersionToGroupId(EP5): native catalog branding and
  # ProductVersion lookup for Pets. Runtime additionally guards installation.
  for t,ext in [(0x319e4f1d,'objd'),(0x2dc343f,'objk')]:add(t,0x48000000 if ext=='objd'else 0,keys[ext.upper()],OUT/(label+'.'+ext))
  colors=recolors(label,groups,keys,species.lower())
  for v in colors['variants'][1:]:add(0xb2d882,0,int(v['texture'],16),OUT/v['file'])
  for e in [colors['xml']]+colors['exports']:add(e['type'],e['group'],e['instance'],OUT/e['file'])
  sun,audit=shadows(label,model)
  for r in sun:add(r['type'],r['group'],r['instance'],OUT/r['file'])
  for r in own:r['sha256']=sha(OUT/r['file']);r['size']=(OUT/r['file']).stat().st_size
  obj=dict(label=label,name='ElanvrOFB'+label,aliases=['ElanvrOFB'+label,'OFB_'+label],species=species,script_class='Sims3.Gameplay.Objects.ElanvrBusiness.'+label,visible_in_catalog=True,price=222,requires_expansion='EP5',catalog_group=0x48000000,keys=keys,resources=own,routes=routes,axis=list(COORDINATES),source_center=[0,0,0],source_cres=stem+'_cres',source_cres_sha256=sha(original(stem+'_cres')),source_mesh_sha256=sha(original(stem+'_root_rot_gmdc')),groups=[dict(name=g['name'],material=g['material'],faces=len(g['faces']))for g in groups],source_triangles=sum(len(g['faces'])for g in groups),swatches=colors,shadows=audit,footprint=[-.49,-.49,.49,1.49]);objects.append(obj);print(label,'complete',len(own),'resources',flush=True)
 # A hidden receipt object reuses the accepted parcel model; no pet is ever
 # cloned as merchandise or serialized into an ordinary object inventory.
 lock=json.loads((B/'.project/current_resource_lock.json').read_text(encoding='utf8'));parcel=json.loads((B/'local_ts3_clothing_objects/manifest.json').read_text(encoding='utf8'));parcel=next(o for o in parcel['objects']if o['label']=='ClothingParcel');by={(r['type'],r['group'],r['instance']):r for r in lock['resources']};label='PetSaleToken';keys={k:fnv('Elanvr.OpenForBusiness.PetShops.'+label+'.'+k)for k in ['OBJD','OBJK','Name','Description']};keys['Model']=parcel['keys']['Model'];donor=[]
 for t,ext in [(0x319e4f1d,'objd'),(0x2dc343f,'objk')]:
  k=parcel['keys'][ext.upper()];r=by[t,0,k];p=B/r['path'];assert sha(p)==r['sha256'];donor.append(p)
 run('CommercialCatalogTool',*donor,OUT/label,label,f'{keys["Name"]:016X}',f'{keys["Description"]:016X}',f'{keys["OBJK"]:016X}',0,f'{keys["Model"]:016X}',label,'floor','hidden');own=[]
 for t,ext in [(0x319e4f1d,'objd'),(0x2dc343f,'objk')]:
  p=OUT/(label+'.'+ext);r=dict(type=t,group=0,instance=keys[ext.upper()],file=p.name,sha256=sha(p),size=p.stat().st_size);own.append(r);resources.append(r)
 objects.append(dict(label=label,name='ElanvrOFB'+label,aliases=['ElanvrOFB'+label,'OFB_'+label],script_class='Sims3.Gameplay.Objects.ElanvrBusiness.'+label,visible_in_catalog=False,keys=keys,resources=own,reuses_accepted_parcel_model=True))
 aliases=[(name,obj['keys']['OBJD'])for obj in objects for name in obj['aliases']];p=OUT/'PetShopObjects.ngmp';p.write_bytes(struct.pack('<II',1,len(aliases))+b''.join(struct.pack('<QQ',fnv(name),key)for name,key in aliases));resources.append(dict(type=0xf3a38370,group=0,instance=fnv('Elanvr.OpenForBusiness.PetShops.Products'),file=p.name,sha256=sha(p),size=p.stat().st_size))
 m=dict(version='0.32.0',resources=resources,objects=objects,original_resources=str(A/'assets.json'),in_game_tested=False,limitations=['Native render, animal bounds and route/hand calibration require gameplay verification.','Displayed pet is supplied by runtime using the original containment slot; no decorative replacement animal is generated.']);(OUT/'manifest.json').write_text(json.dumps(m,ensure_ascii=False,indent=2),encoding='utf8');print('Pet display assets complete',len(resources))
if __name__=='__main__':main()
