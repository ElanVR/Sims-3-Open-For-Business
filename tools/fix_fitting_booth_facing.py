"""Correct only TS3 routing aliases/RSLT headings; preserve source bones."""
from pathlib import Path
import hashlib,io,json,struct,sys
import numpy as np
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B/'tools'),str(B)]
from build_clothing_objects import original,AXIS
from build_trade_objects import skeleton
from animation_retarget import rotate,multiply,inverse,unit
from s3py.animation.rig import SkeletonRig
from s3py.helpers import FNV32
O=B/'local_ts3_clothing_objects'
def digest(raw):return hashlib.sha256(raw).hexdigest()
def main():
 m=json.loads((O/'manifest.json').read_text(encoding='utf8'));proof=[]
 for obj in m['objects']:
  label=obj['label']
  if label not in ('FittingBooth','FittingBoothModern'):continue
  source,_=skeleton(Path(obj['source_cres']));world=source.world(source.bind())
  rp=O/(label+'.rig');sp=O/(label+'.rslt');oldrig=rp.read_bytes();oldslots=sp.read_bytes();rig=SkeletonRig();rig.read(io.BytesIO(oldrig));by={b.name:b for b in rig.bones};raw=bytearray(oldslots)
  p=raw.index(b'RSLT');version,*counts=struct.unpack_from('<6I',raw,p+4);count=counts[0]
  if count!=2 or any(counts[1:]):raise ValueError('Unexpected booth slot table')
  p+=28;rows=[]
  for i,route in enumerate(obj['routes']):
   source_p,source_q=world[route['source']];position=rotate(AXIS,source_p);oldq=unit(multiply(multiply(AXIS,source_q),inverse(AXIS)));q=unit(multiply(oldq,np.array([0.,1.,0.,0.])));desired=rotate(AXIS,rotate(source_q,np.array([0.,1.,0.])))
   if np.dot(rotate(oldq,np.array([0.,0.,1.])),desired)>-.999:raise ValueError('Source slot is not the confirmed 180 degree mismatch')
   bone=by[route['name']]
   if np.max(np.abs(np.array(bone.position)-position))>1e-6:raise ValueError('Do not move approach point')
   bone.orientation=list(q);rotation=np.column_stack([rotate(q,np.eye(3)[j])for j in range(3)]);matrix=np.column_stack([rotation,position]).reshape(-1)
   struct.pack_into('<I',raw,p+count*4+i*4,FNV32.hash(route['name']));struct.pack_into('<12f',raw,p+count*8+i*48,*matrix)
   route.update(bone_hash=FNV32.hash(route['name']),matrix=list(matrix),position=list(position),orientation=list(q))
   rows.append(dict(slot=route['name'],position=list(position),old_forward=list(rotate(oldq,np.array([0.,0.,1.]))),source_forward=list(desired),new_forward=list(rotate(q,np.array([0.,0.,1.])))))
  out=io.BytesIO();rig.write(out);newrig=out.getvalue();rp.write_bytes(newrig);sp.write_bytes(raw)
  for resource in m['resources']:
   if resource['file']in(rp.name,sp.name):resource['sha256']=digest((O/resource['file']).read_bytes())
  proof.append(dict(label=label,rig_previous_sha256=digest(oldrig),slots_previous_sha256=digest(oldslots),rig_sha256=digest(newrig),slots_sha256=digest(raw),routes=rows))
 if len(proof)!=2:raise ValueError('Expected two fitting booth models')
 m['facing_fix']=proof
 if 'exporter_sha256'in m:m['exporter_sha256']['build_clothing_objects.py']=digest((B/'tools/build_clothing_objects.py').read_bytes())
 (O/'manifest.json').write_text(json.dumps(m,indent=2),encoding='utf8');print(json.dumps(proof,indent=2))
if __name__=='__main__':main()
