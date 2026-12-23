"""Read the serialized resources and compare them with owned source geometry.

Not a TS3 runtime/animation claim: catches corrupted indices/UVs/skin, stale
native texture/preset references, wrong route transforms and blocked booth
entry before packaging.
"""
import io,json,hashlib,subprocess,sys,struct
from pathlib import Path
import numpy as np
from animation_retarget import BASE,rotate,multiply,SkeletonRig
from s3py.helpers import FNV32
from native_animation_slots import read_slots,slot_local
from build_clothing_objects import original
from build_trade_objects import skeleton
from gmdc_tools import load_resource

O=BASE/'local_ts3_clothing_objects';T=BASE/'build/object_tools';checks=0
def check(ok,message):
 global checks
 if not ok:raise AssertionError(message)
 checks+=1
def world(rig,overrides=None):
 overrides=overrides or{}
 cache={}
 def pose(bone):
  if bone.name in cache:return cache[bone.name]
  q=np.array(bone.orientation);p=np.array(bone.position)+np.array(overrides.get(bone.name,[0,0,0]))
  if bone.parent is not None:
   pp,qq=pose(bone.parent);p=pp+rotate(qq,p);q=multiply(qq,q)
  cache[bone.name]=(p,q);return p,q
 for b in rig.bones:pose(b)
 return{FNV32.hash(b.name):cache[b.name]for b in rig.bones}
def run(name,args):return subprocess.check_output([str(T/(name+'.exe'))]+[str(x)for x in args],text=True)
def geometry(label,ext):return json.loads(run('ClothingMeshTool',['geometry',O/(label+'.'+ext)]))
def main():
 m=json.loads((O/'manifest.json').read_text(encoding='utf8'));morphs=json.loads((O/'morph_bones.json').read_text(encoding='utf8'));keys={(r['type'],r['group'],r['instance'])for r in m['resources']};details=[]
 check(len(keys)==len(m['resources']),'Unique private resource keys')
 for r in m['resources']:
  raw=(O/r['file']).read_bytes();check(hashlib.sha256(raw).hexdigest()==r['sha256'],'Checksum '+r['file'])
  if r['type']==0x00b2d882:
   h,w=struct.unpack_from('<2I',raw,12);levels=struct.unpack_from('<I',raw,28)[0]
   check(raw[:4]==b'DDS 'and raw[84:88]==b'DXT5','Actual native DXT5 encoding')
   check(levels==max(w,h).bit_length(),'Full source-dimension mip chain')
   size=128+sum(max(1,(max(1,w>>i)+3)//4)*max(1,(max(1,h>>i)+3)//4)*16 for i in range(levels))
   check(size==len(raw),'Every compressed mip block has the right length')
 catalogs=[json.loads(line)['data']for line in run('ObjectCatalogTool',['inspect',O]).splitlines()]
 for obj in m['objects']:
  label=obj['label'];rig=SkeletonRig();rig.read(io.BytesIO((O/(label+'.rig')).read_bytes()));poses=world(rig);check(len(poses)==len(rig.bones),'No rig hash collision')
  check(all(b.flags==0x23 for b in rig.bones),'Native animated bone flags retained')
  source=load_resource(obj['source_mesh'],0).nodes[0].geometry
  source_skel,_=skeleton(Path(obj['source_cres']));source_world=source_skel.world(source_skel.bind());axis=np.array(obj['axis'])
  source_faces=sum(len(ix.indices)for ix in source.index_groups if not any(s in ix.name.lower()for s in ['shadow','null']))
  check(source_faces==obj['source_triangle_count'],'Original visible source face count recorded')
  def source_triangles(morph_weights=None):
   result=[];morph_weights=morph_weights or{}
   for ix in source.index_groups:
    if any(s in ix.name.lower()for s in ['shadow','null']):continue
    d=source.data_groups[ix.data_group_index]
    for face in ix.indices:
     for i in face:
      v=np.array(d.vertices[i])
      if d.keys and not label.endswith('Empty'):
       for slot,key in enumerate(d.keys[i]):
        if key and slot<len(d.dVerts)and d.dVerts[slot]:v+=np.array(d.dVerts[slot][i])*morph_weights.get(tuple(source.morph_names[key]),0)
      if source.inverse_transforms is None and not ix.bones:
       bind='clothe_rot'if label=='ClothingParcel'else'root_rot';bp,bq=source_world[bind];v=rotate(bq,v)+bp
      result.append(rotate(axis,v))
   return np.array(result)
  expected=source_triangles()
  errors=[];positions=[]
  for ext in ['modl','mlod']:
   meshes=geometry(label,ext);check(sum(len(x['indices'])//3 for x in meshes)==source_faces,'Original triangles '+label+'/'+ext)
   check(all(x['shader']=='Phong'for x in meshes),'Opaque original clothes/wood materials')
   for mesh in meshes:
    check(all(h in poses for h in mesh['joints']),'Skin palette resolves in object rig')
    check(len(mesh['joints'])<=60,'Clothing draw palette bounded to sixty bones')
    skin={b['hash']:np.array(b['matrix']).reshape(4,3)for b in mesh['skin_bones']}
    parameters={p['field']:p for p in mesh['parameters']}
    check(parameters['NormalMapScale']['data']==[0],'No donor normal map distorts original material')
    check('SpecularMap'not in parameters,'No stale donor specular texture')
    for v in mesh['vertices']:
     p=np.array(v['position']);uv=np.array(v['uv'][0]);normal=np.array(v['normal'][:3]);weights=np.array(v['blend_weights']);posed=np.zeros(3)
     check(np.isfinite(p).all()and np.isfinite(uv).all()and np.isfinite(normal).all(),'Finite decoded attributes')
     check(np.all(uv>=0)and np.all(uv<=1),'Original repeated UV interpolation bounded in atlas')
     check(abs(weights.sum()-1)<1e-5,'Packed skin weight sum')
     for index,w in zip(v['blend_indices'],weights):
      if w<=0:continue
      h=mesh['joints'][index];b=skin[h];bp,bq=poses[h];posed+=(rotate(bq,p@b[:3]+b[3])+bp)*w
     errors.append(float(np.linalg.norm(posed-p)));positions.append(p)
   actual=np.array([mesh['vertices'][i]['position']for mesh in meshes for i in mesh['indices']])
   check(actual.shape==expected.shape and np.max(np.linalg.norm(actual-expected,axis=1))<.001,'Packed vertices match exact original axis conversion')
   inspect=json.loads(run('ClothingMeshTool',['inspect',O/(label+'.'+ext)]));check(all((x['flags']&0x18)==0 for c in inspect['chunks']for x in c['meshes']if x['faces']>0),'No baked/drop shadow draw flags')
  check(max(errors)<.001,'Rig/inverse bind reproduces original rest geometry '+label)
  if morphs[label]['controls']:
   targets=sorted({tuple(n)for n in source.morph_names if n[0]and n[1]})
   for sample in [0,1]:
    weights={target:(.23+.17*(i%3)if sample==0 else.81-.14*(i%4))for i,target in enumerate(targets)}
    overrides={control['bone_name']:sum((np.array(d['translation'])*weights[(d['target'],d['channel'])]for d in control['deltas']),np.zeros(3))for control in morphs[label]['controls']}
    posed=world(rig,overrides);decoded=[]
    for mesh in geometry(label,'modl'):
     skin={b['hash']:np.array(b['matrix']).reshape(4,3)for b in mesh['skin_bones']};vertices=[]
     for v in mesh['vertices']:
      p=np.array(v['position']);transformed=np.zeros(3)
      for index,w in zip(v['blend_indices'],v['blend_weights']):
       if not w:continue
       h=mesh['joints'][index];b=skin[h];bp,bq=posed[h];transformed+=(rotate(bq,p@b[:3]+b[3])+bp)*w
      vertices.append(transformed)
     decoded.extend(vertices[i]for i in mesh['indices'])
    check(np.max(np.linalg.norm(np.array(decoded)-source_triangles(weights),axis=1))<.001,'Native skin morph controls match independent original GMDC deltas')
  proxy=json.loads(run('ClothingMeshTool',['inspect',O/(label+'.vpxy')]));refs=[r for c in proxy['chunks']for r in c['refs']]
  for r in refs:
   if r['type']in[0x8eaf13de,0x01661233,0x01d10f34,0xd382bf57,0xd3044521]:check((r['type'],r['group'],r['instance'])in keys,'Private visual/physical references resolve')
  routes=read_slots((O/(label+'.rslt')).read_bytes());check(len(routes)==len(obj['routes']),'Only original approach routes, no dresser top slots')
  for slot,expected_route in zip(routes,obj['routes']):
   check(slot['kind']=='route'and slot['name']==expected_route['slot_hash']and slot['bone']==expected_route['bone_hash'],'Native route name and declared route bone')
   check(np.allclose(slot['matrix'].reshape(-1),expected_route['matrix'],atol=1e-6),'Serialized route matrix matches declared transform')
   check(slot['name']==FNV32.hash(expected_route['name']),'Slot enum hash contract')
   if label.startswith('FittingBooth'):
    sp,sq=source_world[expected_route['source']];desired=rotate(axis,rotate(sq,np.array([0.,1.,0.])));rp,rq=slot_local(slot);bp,bq=poses[slot['bone']]
    check(np.allclose(rp,rotate(axis,sp),atol=1e-6),'Booth approach location remains the exact original CRES point')
    check(np.dot(rotate(rq,np.array([0.,0.,1.])),desired)>.999999,'Native RSLT heading matches original TS2 +Y facing in TS3 coordinates')
    check(np.dot(rotate(bq,np.array([0.,0.,1.])),desired)>.999999 and np.allclose(bp,rp,atol=1e-6),'Routing alias in the actual rig agrees with RSLT heading and position')
    inward=-rp;inward[1]=0;check(np.dot(rotate(rq,np.array([0.,0.,1.])),inward)>0,'Booth slot faces into the cabin, never away from its entrance')
  ftpt=run('ClothingResourceProbe',[O/(label+'.ftpt')]);check('SlotAreas (0x0)'in ftpt,'No donor route reservation blocks entry')
  if label.startswith('FittingBooth'):check('FootprintAreas (0x4)'in ftpt,'Booth has placement plus three physical walls')
  if label in ['ClothingParcel','ClothingStepStool']:check('FootprintAreas (0x0)'in ftpt,'Interaction accessory has no pathing collision')
  if not label.endswith('Empty'):
   catalog=next(c for c in catalogs if c['name']==obj['name']);check(catalog['price']==obj['price'],'Original catalog price')
   check(bool(catalog['status']&1)==obj['visible_in_catalog'],'Catalog visibility only intended objects')
   check(catalog['rooms']&0x600==0,'No residential/community exclusion')
   check(catalog['name_guid']==obj['keys']['Name']and catalog['desc_guid']==obj['keys']['Description'],'Localized name/description key contract')
   key=json.loads(run('ObjectCatalogTool',['keyinfo',O/(label+'.objk')]));check(key['script_class']==obj['script_class'],'Factory script class')
   check({'Animation','Sacs'}.issubset({c['name']for c in key['components']}),'Native object skeletal animation capabilities')
   check(key['tgi'][0]['instance']==obj['keys']['Model'],'Original private model bound to object')
  p=np.array(positions);details.append(dict(object=label,faces=source_faces,bones=len(rig.bones),rest_skin_max_error=max(errors),bounds=[p.min(0).tolist(),p.max(0).tolist()]))
 result=dict(status='PASS',checks=checks,objects=details,native_game_executed=False)
 (BASE/'build/clothing_objects_audit.json').write_text(json.dumps(result,indent=2),encoding='utf8');print(json.dumps(result))
if __name__=='__main__':main()
