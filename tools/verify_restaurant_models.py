"""Inspect serialized TS3 meshes, native route bones and original inverse binds.
These are file/geometry checks, not a TS3 runtime certification.
"""
import io,json,hashlib,subprocess,sys
from pathlib import Path
import numpy as np
from animation_retarget import BASE,rotate,multiply,SkeletonRig
from s3py.helpers import FNV32
O=BASE/'local_ts3_restaurant_models';N=BASE/'research/restaurant_models/native';T=BASE/'build/object_tools/RestockMeshTool.exe'
checks=0
def check(ok,message):
 global checks
 if not ok:raise AssertionError(message)
 checks+=1
def world(rig):
 cache={}
 def pose(bone):
  if bone.name in cache:return cache[bone.name]
  q=np.array(bone.orientation);p=np.array(bone.position)
  if bone.parent is not None:
   pp,qq=pose(bone.parent);p=pp+rotate(qq,p);q=multiply(qq,q)
  cache[bone.name]=(p,q);return p,q
 for b in rig.bones:pose(b)
 return {FNV32.hash(b.name):cache[b.name]for b in rig.bones}
def geometry(label,ext):return json.loads(subprocess.check_output([str(T),'geometry',str(O/(label+'.'+ext))],text=True))
def main():
 manifest=json.loads((O/'manifest.json').read_text());catalog=json.loads((BASE/'local_ts3_restaurant/manifest.json').read_text(encoding='utf8'));allkeys={(r['type'],r['group'],r['instance'])for r in manifest['resources']};details=[]
 for r in manifest['resources']:check(hashlib.sha256((O/r['file']).read_bytes()).hexdigest()==r['sha256'],'Resource checksum '+r['file'])
 for obj in manifest['objects']:
  label=obj['label'];rig=SkeletonRig();rig.read(io.BytesIO((O/(label+'.rig')).read_bytes()));native=SkeletonRig();native.read(io.BytesIO((N/(label+'.rig')).read_bytes()));poses=world(rig)
  check(len(poses)==len(rig.bones),'No bone hash collision '+label)
  for i,b in enumerate(native.bones):
   actual=rig.bones[i];check(actual.name==b.name and actual.flags==b.flags and np.allclose(actual.position,b.position) and np.allclose(actual.orientation,b.orientation) and (actual.parent.name if actual.parent else None)==(b.parent.name if b.parent else None),'Native route/food/FX bone preserved '+b.name)
  expected_faces=sum(g['faces']for g in obj['groups']);errors=[];positions=[]
  for ext in ('modl','mlod'):
   meshes=geometry(label,ext);check(sum(len(m['indices'])//3 for m in meshes)==expected_faces,'Original triangle count retained '+label+'/'+ext)
   for mesh in meshes:
    check(all(h in poses for h in mesh['joints']),'Every palette bone has a real rig')
    skin={b['hash']:np.array(b['matrix']).reshape(4,3)for b in mesh['skin_bones']}
    for v in mesh['vertices']:
     p=np.array(v['position']);normal=np.array(v['normal'][:3]);uv=np.array(v['uv'][0]);weights=np.array(v['blend_weights']);posed=np.zeros(3)
     check(np.isfinite(p).all() and np.isfinite(uv).all() and np.isfinite(normal).all(),'Finite decoded attributes')
     check(np.all(uv>=0)and np.all(uv<=1),'Tiled original UV fits private atlas')
     check(abs(weights.sum()-1)<1e-5,'Normalized packed skin weights')
     for index,w in zip(v['blend_indices'],weights):
      if w<=0:continue
      h=mesh['joints'][index];m=skin[h];local=p@m[:3]+m[3];bp,bq=poses[h];posed+=(rotate(bq,local)+bp)*w
     errors.append(float(np.linalg.norm(posed-p)));positions.append(p)
   inspection=json.loads(subprocess.check_output([str(T),'inspect',str(O/(label+'.'+ext))],text=True));check(all((m['flags']&0x18)==0 for c in inspection['chunks']for m in c['meshes']if m['faces']>0),'No donor ground/drop shadow draw flags')
  check(max(errors)<.001,'Inverse bind and hybrid rig reproduce original rest mesh '+label)
  check(any(m['shader']=='PhongAlpha'for m in geometry(label,'modl'))==(label=='HostStand'),'Transparent glass shader only on podium')
  proxy=json.loads(subprocess.check_output([str(T),'inspect',str(O/(label+'.vpxy'))],text=True));refs=[r for c in proxy['chunks']for r in c['refs']]
  for r in refs:
   if r['type']in(0x8eaf13de,0x01661233,0x01d10f34,0xd382bf57):check((r['type'],r['group'],r['instance'])in allkeys,'Private visual/physics reference resolves')
  old=json.loads(subprocess.check_output([str(T),'inspect',str(N/(label+'.vpxy'))],text=True));check([r for c in old['chunks']for r in c['refs']if r['type']==0xd3044521]==[r for r in refs if r['type']==0xd3044521],'Native RSLT reference retained')
  for index in (0,1):
   def footprint(directory):return json.loads(subprocess.check_output([str(BASE/'build/object_tools/RestaurantPhysicsTool.exe'),'inspect-footprint',str(directory/(label+'.footprint'+str(index)+'.ftpt')),'unused','0'],text=True))
   original=footprint(N);actual=footprint(O)
   check(actual['slots']==original['slots'],'Native routing reservation polygons unchanged')
   check(len(actual['body'])==len(original['body']),'Body polygon count preserved')
   for src,dst in zip(original['body'],actual['body']):
    for field in ('lower','upper','points'):
     expected=np.array(src[field],dtype=float)
     if label=='Stove':expected[...,0]=expected[...,0]*2+.5
     check(np.allclose(expected,dst[field]),'Only stove body widens to two tiles')
  p=np.array(positions);details.append(dict(object=label,faces=expected_faces,bones=len(rig.bones),rest_skin_max_error=max(errors),bounds=[p.min(0).tolist(),p.max(0).tolist()]))
 result=dict(status='PASS',checks=checks,objects=details,native_game_executed=False)
 (BASE/'build/restaurant_models_audit.json').write_text(json.dumps(result,indent=2));print(json.dumps(result))
if __name__=='__main__':main()
