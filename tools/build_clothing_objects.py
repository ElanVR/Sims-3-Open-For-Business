"""Original owned TS2 clothing rack, empty rack, fitting booth and parcel.

Preserves source triangles, normals, UV tile interpolation, joint palettes and
inverse binds. Native TS3 envelopes are private copies; no EA/retail resources
are overridden. Source baked shadow quads are intentionally not rendered.
"""
import hashlib,io,json,struct,subprocess,sys
from pathlib import Path
import numpy as np
from PIL import Image
from animation_retarget import BASE,rotate,multiply,inverse,unit,euler,COORDINATES
from build_trade_objects import skeleton
import build_trade_objects as trade
import build_restaurant_models as restaurant
from s3py.animation.rig import SkeletonRig,Bone
from s3py.helpers import FNV32
from gmdc_tools import load_resource
sys.path.insert(0,str(BASE))
from package_mod import fnv

A=BASE/'research/clothing/assets';N=BASE/'research/clothing/native';O=BASE/'local_ts3_clothing_objects';T=BASE/'build/object_tools'
AXIS=euler([-90,0,0])
def native_front(label):return label.startswith(('ClothingRack','ClothingDressRack','FittingBooth'))
def axes(label):return COORDINATES if native_front(label)else AXIS

SPECS=[
 ('ClothingRack','ClothingRackValue_cres','ClothingRackValue_tslocator_gmdc',2500),
 ('ClothingRackEmpty','ClothingRackValue_cres','ClothingRackValueEmpty_tslocator_gmdc',0),
 ('ClothingRackPremium','clothingRackExpensive_cres','clothingRackExpensive_tslocator_gmdc',5000),
 ('ClothingRackPremiumEmpty','clothingRackExpensive_cres','clothingRackExpensiveEmpty_tslocator_gmdc',0),
 ('ClothingDressRack','clothingRackValueDresses_cres','clothingRackValueDresses_tslocator_gmdc',2500),
 ('ClothingDressRackEmpty','clothingRackValueDresses_cres','ClothingRackValueEmpty_tslocator_gmdc',0),
 ('ClothingDressRackPremium','clothingRackExpensiveDresses_cres','clothingRackExpensiveDresses_tslocator_gmdc',5000),
 ('ClothingDressRackPremiumEmpty','clothingRackExpensiveDresses_cres','clothingRackExpensiveEmpty_tslocator_gmdc',0),
 ('FittingBooth','clothingBoothColonial_cres','clothingBoothColonial_tslocator_gmdc',690),
 ('FittingBoothModern','clothingBoothDesigner_cres','clothingBoothDesigner_tslocator_gmdc',370),
 ('ClothingParcel','pileClothe_cres','pileClothe_clothe_rot_gmdc',0),
 ('ClothingStepStool','stepStool_cres','stepStool_root_rot_gmdc',0),
]
def sha(p):return hashlib.sha256(p.read_bytes()).hexdigest()
def original(name):
 rows=json.loads((A/'assets.json').read_text(encoding='utf8'))
 candidates=[r for r in rows if r['name'].lower()==name.lower()]
 if not candidates:raise ValueError('Missing original '+name)
 return A/candidates[-1]['file']
def clothing_texture(name):
 raw=original(name).read_bytes();marker=b'\x0bcSGResource\0\0\0\0\x02\0\0\0';p=raw.index(marker)+len(marker);p+=1+raw[p]
 w,h,fmt,levels=struct.unpack_from('<4I',raw,p)
 if fmt in [4,5]:return trade.texture(name)
 # Original stepStool texture is cImageData v9 BGR24, 500x500, one inline
 # mip. Verified with OpenTS2 ScenegraphTextureAsset BGR24 conversion.
 if fmt!=2:raise ValueError('Unsupported original uncompressed TXTR')
 p+=16+4;frames,selected=struct.unpack_from('<2I',raw,p);p+=8
 if frames!=1 or selected!=0 or levels!=1:raise ValueError('RGB24 needs explicit frame/mip selection')
 p+=1+raw[p];n=struct.unpack_from('<I',raw,p)[0];p+=4
 if n!=1 or raw[p]!=0:raise ValueError('RGB24 expected one inline mip')
 p+=1;length=struct.unpack_from('<I',raw,p)[0];p+=4
 if length!=w*h*3 or p+length+8!=len(raw):raise ValueError('BGR24 exact pixel/trailer length mismatch')
 image=Image.frombytes('RGB',(w,h),raw[p:p+length],'raw','BGR');stream=io.BytesIO();image.save(stream,format='PNG');return stream.getvalue()
def tool(name,args):
 return subprocess.check_output([str(T/(name+'.exe'))]+[str(x)for x in args],text=True)
def compile_tool(name,deps):
 subprocess.run([r'C:\Windows\Microsoft.NET\Framework\v4.0.30319\csc.exe','/nologo','/reference:System.Web.Extensions.dll','/reference:System.Core.dll','/out:'+str(T/(name+'.exe'))]+['/reference:'+str(T/(x+'.dll'))for x in deps]+[str(BASE/'tools'/(name+'.cs'))],check=True)
def groups(label,file):
 geometry=load_resource(str(file),0).nodes[0].geometry;result=[]
 mapping={
  'ClothingRack':{'surface':'clothingrackvalue_surface_surface'},
  'ClothingRackEmpty':{},
  'ClothingRackPremium':{'surface':'clothingrackexpensive_surface_shirts'},
  'ClothingRackPremiumEmpty':{'surface':'clothingrackexpensiveempty_surface'},
  'ClothingDressRack':{'surface':'clothingrackvaluedresses_surface_dresses'},
  'ClothingDressRackEmpty':{},
  'ClothingDressRackPremium':{'surface':'clothingrackexpensivedresses_surface_dresses'},
  'ClothingDressRackPremiumEmpty':{'surface':'clothingrackexpensiveempty_surface'},
  'FittingBooth':{'wood':'clothingboothcolonial_wood_brown','curtain':'clothingboothcolonial_curtain_orange'},
  'FittingBoothModern':{},
  'ClothingParcel':{},
  'ClothingStepStool':{},
 }
 for ix in geometry.index_groups:
  if any(s in ix.name.lower()for s in ['shadow','null']):continue
  material=mapping[label].get(ix.name,ix.name);props=dict(load_resource(str(original(material+'_txmt')),0).nodes[0].Mat_properties)
  for k,v in [('stdMatSpecPower','20'),('stdMatSpecCoef','0,0,0'),('stdMatAlphaBlendMode','none')]:props.setdefault(k,v)
  d=geometry.data_groups[ix.data_group_index];used=sorted({i for face in ix.indices for i in face});remap={v:i for i,v in enumerate(used)}
  result.append(dict(name=ix.name,material=material,properties=props,vertices=[list(d.vertices[i])for i in used],normals=[list(d.normals[i])for i in used],uv=[list(d.tex_coords[i])for i in used],faces=[[remap[i]for i in face]for face in ix.indices],source_indices=used,data=d,ix=ix,morph_names=geometry.morph_names,unskinned_local=geometry.inverse_transforms is None and not ix.bones))
 if not result:raise ValueError('No visible source triangles')
 return result
def make_rig(label,cres):
 axis=axes(label)
 source,indices=skeleton(cres);world=source.world(source.bind());rig=SkeletonRig();rig.read(io.BytesIO((BASE/'research/retail_0_6/native/NativeSign.rig').read_bytes()));rig.name='OFB'+label
 native_count=len(rig.bones);anchor=next(b for b in rig.bones if b.name=='transformBone');attachment=Bone(rig);attachment.name='OFB_attachment';attachment.parent=anchor;attachment.flags=anchor.flags;rig.bones.append(attachment);attachment.opposite=attachment;by={}
 for name in source.names:
  node=source.bones[name];b=Bone(rig);b.name=name;b.position=list(rotate(axis,node['p']));b.orientation=list(unit(multiply(multiply(axis,node['q']),inverse(axis))));b.parent=by.get(node['parent'],attachment);b.flags=anchor.flags;rig.bones.append(b);b.opposite=b;by[name]=b
 # Route slots use standard TS3 hashes while preserving original transforms.
 routes=[]
 if 'Rack'in label:
  names=['route_clothingrack_0_n','route_clothingrack_1_s','route_clothingrack_0_n_c','route_clothingrack_0_s_c']
 elif label.startswith('FittingBooth'):names=['route_clothingbooth_0_n','route_clothingbooth_1_n'if 'route_clothingbooth_1_n'in world else'route_clothingbooth_0_n']
 else:names=[]
 for i,name in enumerate(names):
  p,q=world[name];p=rotate(axis,p);q=unit(multiply(multiply(axis,q),inverse(axis)));slot='RoutingSlot_'+str(i)
  # COORDINATES maps TS2 +Y directly to native +Z, including approach aliases.
  rotation=np.column_stack([rotate(q,np.eye(3)[j])for j in range(3)])
  routes.append(dict(name=slot,source=name,slot_hash=FNV32.hash(slot),bone_hash=FNV32.hash(slot if label.startswith('FittingBooth')else name),matrix=list(np.column_stack([rotation,p]).reshape(-1)),position=list(p),orientation=list(q)))
  b=Bone(rig);b.name=slot;b.parent=anchor;b.position=list(p);b.orientation=list(q);b.flags=anchor.flags;rig.bones.append(b);b.opposite=b
 hashes=[FNV32.hash(b.name)for b in rig.bones]
 if len(set(hashes))!=len(hashes):raise ValueError('Duplicate object bone hash')
 stream=io.BytesIO();rig.write(stream);(O/(label+'.rig')).write_bytes(stream.getvalue())
 palette=sorted(indices);pi={v:i for i,v in enumerate(palette)};skin=[]
 for ix in palette:
  name=indices[ix];p,q=world[name];p=rotate(axis,p);q=unit(multiply(multiply(axis,q),inverse(axis)));iq=inverse(q);cols=[rotate(iq,np.eye(3)[i])for i in range(3)];translation=-rotate(iq,p);skin.append(dict(name=name,hash=FNV32.hash(name),inverse=[float(x)for v in cols+[translation]for x in v]))
 return source,indices,pi,skin,routes,native_count,rig
def split_palette(g,limit=60):
 """Keep original triangle order, bounded draw palettes, identical attributes."""
 batches=[];faces=[];palette=set()
 for face in g['faces']:
  needed={j for i in face for j in g['joints'][i]}
  if faces and len(palette|needed)>limit:batches.append(faces);faces=[];palette=set()
  faces.append(face);palette|=needed
 if faces:batches.append(faces)
 result=[]
 for n,faces in enumerate(batches):
  used=sorted({i for face in faces for i in face});mapping={v:i for i,v in enumerate(used)};part=dict(g)
  for key in ['vertices','normals','uv','source_uv','joints','weights']:
   if key in g:part[key]=[g[key][i]for i in used]
  part['faces']=[[mapping[i]for i in face]for face in faces];part['name']=g['name']+'__draw'+str(n)if len(batches)>1 else g['name'];result.append(part)
 return result
def build_weights(label,source,indices,pi,skin,rig,gs):
 axis=axes(label)
 world=source.world(source.bind());by={b.name:b for b in rig.bones};controls=[];cache={}
 for g in gs:
  d,ix=g.pop('data'),g.pop('ix');used=g.pop('source_indices');morph_names=g.pop('morph_names');local=g.pop('unskinned_local');joints=[];weights=[]
  bind='clothe_rot'if label=='ClothingParcel'else'root_rot'
  if local:
   bp,bq=world[bind];g['vertices']=[list(rotate(bq,np.array(v))+bp)for v in g['vertices']];g['normals']=[list(rotate(bq,np.array(v)))for v in g['normals']]
  for i in used:
   if ix.bones:
    js=[j for j in (d.bones[i]if d.bones else[0])if j!=255];ws=list(d.weights[i])if d.weights else[1.]
    if len(ws)<len(js):ws.append(1-sum(ws))
    ws=ws[:len(js)];total=sum(ws)
    if total<=0:raise ValueError('Empty original joint weight')
    base=[pi[ix.bones[j]]for j in js];weight=[v/total for v in ws]
   else:base=[pi[next(k for k,v in indices.items()if v==bind)]];weight=[1.]
   deltas=[]
   if d.keys and not label.endswith('Empty'):
    for slot,key in enumerate(d.keys[i]):
     if slot>=len(d.dVerts)or not d.dVerts[slot]or not key:continue
     delta=np.array(d.dVerts[slot][i])
     if np.linalg.norm(delta)<1e-7:continue
     if key>=len(morph_names):raise ValueError('Original morph key outside named palette')
     target,channel=morph_names[key]
     if not target or not channel:raise ValueError('Morph displacement without named target')
     deltas.append((target,channel,tuple(float(v)for v in delta)))
   if deltas:
    replaced=[]
    for parent_index in base:
     parent_name=skin[parent_index]['name'];signature=(parent_name,tuple(deltas))
     if signature not in cache:
      name='OFB_morph_'+str(len(controls)).zfill(4);b=Bone(rig);b.name=name;b.parent=by[parent_name];b.flags=by[parent_name].flags;rig.bones.append(b);b.opposite=b
      # Identity rest transform shares its original parent's inverse bind.
      index=len(skin);skin.append(dict(name=name,hash=FNV32.hash(name),inverse=list(skin[parent_index]['inverse'])));cache[signature]=index
      pq=unit(multiply(multiply(axis,world[parent_name][1]),inverse(axis)))
      controls.append(dict(bone_name=name,parent_source_bone=parent_name,deltas=[dict(target=t,channel=c,translation=list(rotate(inverse(pq),rotate(axis,np.array(v)))))for t,c,v in deltas]))
     replaced.append(cache[signature])
    base=replaced
   joints.append(base);weights.append(weight)
  g['joints']=joints;g['weights']=weights
 result=[part for g in gs for part in split_palette(g)]
 hashes=[FNV32.hash(b.name)for b in rig.bones]
 if len(set(hashes))!=len(hashes):raise ValueError('Morph control bone hash collision')
 stream=io.BytesIO();rig.write(stream);(O/(label+'.rig')).write_bytes(stream.getvalue())
 return result,controls
def main():
 O.mkdir(exist_ok=True);trade.original=original;restaurant.original=original;restaurant.texture=clothing_texture;restaurant.O=O
 # ClothingMeshTool owns the bounded draw-palette conversion independently.
 common=['s3pi.Interfaces','s3pi.Helpers','s3pi.Settings','System.Custom']
 compile_tool('ClothingMeshTool',common+['s3pi.GenericRCOLResource','s3pi.RCOLChunks','s3pi.MeshChunks'])
 compile_tool('ClothingPhysicsTool',common+['s3pi.GenericRCOLResource','s3pi.RCOLChunks','s3pi.MeshChunks'])
 compile_tool('ClothingResourceProbe',common+['s3pi.GenericRCOLResource','s3pi.RCOLChunks','s3pi.MeshChunks'])
 compile_tool('ClothingCatalogTool',common+['s3pi.CatalogResource','s3pi.ObjKeyResource'])
 resources=[];objects=[];strings={};scenes={};morph_bones={}
 def add(t,g,k,p):resources.append(dict(type=t,group=g,instance=k,file=p.name,sha256=sha(p)))
 for label,cres_name,gmdc_name,price in SPECS:
  axis=axes(label)
  cres=original(cres_name);gmdc=original(gmdc_name);gs=groups(label,gmdc);atlas=restaurant.atlas(gs,label)
  source,indices,pi,skin,routes,native_count,rig=make_rig(label,cres)
  gs,controls=build_weights(label,source,indices,pi,skin,rig,gs)
  morph_bones[label]=dict(controls=controls,axis=list(axis),source_mesh_sha256=sha(gmdc),translation_space='TS3 local parent coordinates, already converted; do not apply D twice',lighting_limitation='Morph normal deltas remain a native shader lighting approximation; vertex motion is exact linear blend under original skin joints')
  stem='Elanvr.OpenForBusiness.Clothing.'+label;keys={k:fnv(stem+'.'+k)for k in ['Model','Texture','Footprint','Slots','OBJD','OBJK','Name','Description']};model=keys['Model'];texture=keys['Texture']
  (O/(label+'.json')).write_text(json.dumps(gs),encoding='utf8');(O/(label+'.skin.json')).write_text(json.dumps(skin),encoding='utf8');(O/(label+'.slots.json')).write_text(json.dumps(routes),encoding='utf8')
  add(0x8eaf13de,0,model,O/(label+'.rig'));add(0x00b2d882,0,texture,O/(label+'.dds'))
  donor=BASE/'research/retail_0_6/native'
  for t,group,ext,name in[(0x01661233,0x18000001,'modl','01661233_18000001_0000000018D0EFEE.bin'),(0x01d10f34,0x18000000,'mlod','01D10F34_18000000_0000000018D0EFEE.bin')]:
   target=O/(label+'.'+ext);tool('ClothingMeshTool',['convert',donor/name,O/(label+'.json'),target,f'{model:016X}',f'{texture:016X}','0','animated-register'if native_front(label)else'animated',O/(label+'.skin.json')]);add(t,group,model,target)
  ftpt=O/(label+'.ftpt');tool('ClothingPhysicsTool',['footprint',N/'Dresser_2D1880D46FE4B5A5.ftpt',ftpt,f"{keys['Footprint']:016X}",label]);add(0xd382bf57,0,keys['Footprint'],ftpt)
  rslt=O/(label+'.rslt');tool('ClothingPhysicsTool',['slots',N/'Dresser_8DA50A85609E4ACC.rslt',rslt,f"{keys['Slots']:016X}",O/(label+'.slots.json')]);add(0xd3044521,0,keys['Slots'],rslt)
  proxy=O/(label+'.vpxy');tool('ClothingPhysicsTool',['proxy',N/'Dresser.vpxy',proxy,f'{model:016X}',f"{keys['Footprint']:016X}",f"{keys['Slots']:016X}",O/(label+'.modl')]);add(0x736884f1,0x18000001,model,proxy)
  if not label.endswith('Empty'):
   tool('ClothingCatalogTool',[N/'Dresser.objd',N/'Dresser.objk',O/label,label,f"{keys['Name']:016X}",f"{keys['Description']:016X}",f"{keys['OBJK']:016X}",price,f'{model:016X}'])
   for t,ext in[(0x319e4f1d,'objd'),(0x02dc343f,'objk')]:add(t,0,keys[ext.upper()],O/(label+'.'+ext))
  names={'ClothingRack':'Perchero de ropa — Abren Negocios','FittingBooth':'Probador colonial — Abren Negocios','ClothingParcel':'Prendas de ropa','ClothingStepStool':'Banquito infantil'}
  desc={'ClothingRack':'Perchero original de Los Sims 2. Exhibe diez unidades de ropa para comprar, regalar o probar. Mantén libre el acceso a sus dos lados; al agotarse queda el perchero vacío y puede reponerse.','FittingBooth':'Probador colonial original de Los Sims 2 con cortinas animadas. Permite probar y cambiarse la ropa de la tienda. Mantén libre su entrada para que un cliente pueda usarlo.','ClothingParcel':'Prendas reservadas por un cliente de la tienda; se abonan en la caja registradora del negocio.','ClothingStepStool':'Banquito original para que un niño pueda alcanzar la ropa del perchero.'}
  names.update(ClothingRackPremium='Perchero de ropa de lujo — Abren Negocios',ClothingDressRack='Perchero de vestidos — Abren Negocios',ClothingDressRackPremium='Perchero de vestidos de lujo — Abren Negocios',FittingBoothModern='Probador moderno — Abren Negocios')
  for variant in ['ClothingRackPremium','ClothingDressRack','ClothingDressRackPremium']:desc[variant]='Perchero original de Los Sims 2. Exhibe '+('quince'if 'Premium'in variant else'diez')+' unidades de ropa y permite probar, comprar o regalar prendas. El mobiliario permanece en la tienda al agotarse y puede reponerse.'
  desc['FittingBoothModern']='Probador moderno original de Los Sims 2 con cortinas animadas. Mantén libre su entrada para que tus clientes puedan probar la ropa.'
  if label in names:strings[stem+'.Name']=names[label];strings[stem+'.Description']=desc[label]
  objects.append(dict(label=label,name='ElanvrOFB'+label,script_class='Sims3.Gameplay.Objects.ElanvrBusiness.'+label,keys=keys,price=price,visible_in_catalog=not label.endswith('Empty')and label not in ['ClothingParcel','ClothingStepStool'],requires_expansion=None,catalog_category='Storage / Dressers',source_cres=str(cres),source_mesh=str(gmdc),source_cres_sha256=sha(cres),source_mesh_sha256=sha(gmdc),axis=list(axis),placement=[0,0,0],atlas=list(atlas),native_bones=native_count,original_bones=len(source.names),morph_control_bones=len(controls),source_triangle_count=sum(len(g['faces'])for g in gs),groups=[dict(name=g['name'],material=g['material'],faces=len(g['faces']))for g in gs],routes=routes))
  world=source.world(source.bind());scenes[label]=dict(source_cres=str(cres),bones=[b.name for b in rig.bones],axis=list(axis),placement=[0,0,0],world={n:dict(p=list(rotate(axis,p)),q=list(unit(multiply(multiply(axis,q),inverse(axis)))))for n,(p,q)in world.items()})
 maps=[o for o in objects if not o['label'].endswith('Empty')];ngmp=O/'ClothingObjects.ngmp';ngmp.write_bytes(struct.pack('<II',1,len(maps))+b''.join(struct.pack('<QQ',fnv(o['name']),o['keys']['OBJD'])for o in maps));add(0xf3a38370,0,fnv('Elanvr.OpenForBusiness.Clothing.Objects.ProductMap'),ngmp)
 (O/'rig_scenes.json').write_text(json.dumps(scenes,indent=2),encoding='utf8')
 (O/'morph_bones.json').write_text(json.dumps(morph_bones,indent=2),encoding='utf8')
 (O/'manifest.json').write_text(json.dumps(dict(resources=resources,objects=objects,strings=strings,status='Original mesh/skin/resources verified locally; TS3 placement and rendered animation require runtime testing.',in_game_tested=False,source_policy='Original owned TS2 assets, private TS3 catalog and physics envelopes, no baked shadow subsets or native visual overrides.'),indent=2,ensure_ascii=False),encoding='utf8')
 aliases={'RackModel':'ClothingRack','RackEmptyModel':'ClothingRackEmpty','BoothModel':'FittingBooth','ParcelModel':'ClothingParcel','StepStoolModel':'ClothingStepStool'}
 aliases.update(RackPremiumModel='ClothingRackPremium',RackPremiumEmptyModel='ClothingRackPremiumEmpty',DressRackModel='ClothingDressRack',DressRackEmptyModel='ClothingDressRackEmpty',DressRackPremiumModel='ClothingDressRackPremium',DressRackPremiumEmptyModel='ClothingDressRackPremiumEmpty',BoothModernModel='FittingBoothModern')
 model_map={o['label']:o['keys']['Model']for o in objects}
 code='// Generated by tools/build_clothing_objects.py from private model keys.\nnamespace Elanvr.OpenForBusiness { public static class ClothingModels {\n'
 code+='\n'.join(' public static readonly ulong '+name+'='+str(model_map[label])+'UL;'for name,label in aliases.items())
 code+='\n} }\n';(BASE/'src/ClothingModels.cs').write_text(code,encoding='utf8')
 subprocess.run([sys.executable,str(BASE/'tools/compress_clothing_dds.py')],check=True)
 print(json.dumps(dict(resources=len(resources),objects=[dict(label=o['label'],triangles=o['source_triangle_count'],original_bones=o['original_bones'])for o in objects])))
if __name__=='__main__':main()
