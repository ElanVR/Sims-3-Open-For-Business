"""Apply the refrigerator/register world frame to clothing fixtures as a whole.

No original snapshot is regenerated. Material chunks, UVs, IDs and Sim/carry
clips remain protected. Native route aliases are rebuilt from TS2 +Y facing.
"""
import io,json,struct,subprocess,sys,hashlib
from pathlib import Path
import numpy as np
from prepare_orientation_0267 import B,O,sha
sys.path[:0]=[str(B/'tools'),str(B)]
from animation_retarget import COORDINATES,rotate,multiply,inverse,unit
from build_trade_objects import skeleton
from build_orientation_0_21_5 import R,rig,clip
from s3py.animation.rig import SkeletonRig
from native_animation_slots import read_slots
from dbpf import read_index,read_resource
from s3py.helpers import FNV32
TYPES={0x01661233:'.modl',0x01d10f34:'.mlod',0x8eaf13de:'.rig',0x736884f1:'.vpxy',0xd3044521:'.rslt',0xd382bf57:'.ftpt',0x6b20c4f3:'.clip'}
def main():
 stage=json.loads((O/'manifest.json').read_text());old=Path(stage['baseline']['package']);assert sha(old)==stage['baseline']['sha256'];index={e[:3]:e for e in read_index(old)}
 before=O/'before';after=O/'after';before.mkdir(exist_ok=True);after.mkdir(exist_ok=True);rows={};commands=[];objects=[]
 def add(key,label,new=None,**extra):
  if key in rows:return rows[key]
  raw=read_resource(old,index[key]);name=label+'_'+f'{key[0]:08X}_{key[1]:08X}_{key[2]:016X}'+TYPES[key[0]];p=before/name;q=after/name;p.write_bytes(raw)
  if new is not None:q.write_bytes(new)
  else:commands.append([str(p),str(q),'rotate'])
  row=dict(type=key[0],group=key[1],instance=key[2],label=label,before='before/'+name,file='after/'+name,previous_sha256=hashlib.sha256(raw).hexdigest(),**extra);rows[key]=row;return row
 source=json.loads((B/'local_ts3_clothing_objects/manifest.json').read_text())
 for obj in source['objects']:
  label=obj['label']
  if not(label.startswith('FittingBooth')or'Rack'in label):continue
  skel,_=skeleton(__import__('pathlib').Path(obj['source_cres']));world=skel.world(skel.bind());routes=[]
  rk=(0x8eaf13de,0,obj['keys']['Model']);raw=rig(read_resource(old,index[rk]));r=SkeletonRig();r.read(io.BytesIO(raw));bones={b.name:b for b in r.bones}
  for route in obj['routes']:
   p,q=world[route['source']];p=rotate(COORDINATES,p);q=unit(multiply(multiply(COORDINATES,q),inverse(COORDINATES)))
   alias=bones[route['name']];alias.position=list(p);alias.orientation=list(q)
   matrix=np.column_stack([np.column_stack([rotate(q,np.eye(3)[j])for j in range(3)]),p])
   routes.append(dict(name=route['name'],source=route['source'],name_hash=route['slot_hash'],bone_hash=route['bone_hash'],position=p.tolist(),orientation=q.tolist(),matrix=matrix.reshape(-1).tolist()))
  stream=io.BytesIO();r.write(stream);add(rk,label,stream.getvalue())
  sk=(0xd3044521,0,obj['keys']['Slots']);raw=bytearray(read_resource(old,index[sk]));p=raw.index(b'RSLT');version,*counts=struct.unpack_from('<6I',raw,p+4);count=counts[0];assert count==len(routes)and not any(counts[1:]);base=p+28
  for n,route in enumerate(routes):
   struct.pack_into('<I',raw,base+n*4,route['name_hash']);struct.pack_into('<I',raw,base+count*4+n*4,route['bone_hash']);struct.pack_into('<12f',raw,base+count*8+n*48,*route['matrix'])
  assert all(not slot['offset']for slot in read_slots(raw));add(sk,label,bytes(raw))
  for row in source['resources']:
   key=(row['type'],row['group'],row['instance'])
   if key in rows:continue
   if row['file'].startswith(label+'.')and row['type']in TYPES:add(key,label)
  objects.append(dict(label=label,keys=obj['keys'],source_cres=obj['source_cres'],source_axis=obj['axis'],new_axis=list(COORDINATES),routes=routes))
 assert len(objects)==10
 animations=json.loads((B/'local_ts3_clothing_animations/manifest.json').read_text());labels={obj['label']for obj in objects};count=0
 for c in animations['clips']:
  if c.get('morph_bone_label')not in labels:continue
  # Only the world fixture actor. Hand-held parcels and Sim bodies keep their
  # existing actor-relative frames and contacts.
  assert c.get('source_cres')and not c.get('grip');count+=1
  for row in animations['resources']:
   if row['type']!=0x6b20c4f3 or row['file']!=c['file']:continue
   key=(row['type'],row['group'],row['instance']);add(key,c['morph_bone_label']+'_'+c['name'],clip(read_resource(old,index[key]),False),source=c['source'],object_clip=True)
 tool=B/'build/object_tools/OrientationResourceTool0215.exe';command_file=O/'commands.json';command_file.write_text(json.dumps(commands))
 result=subprocess.run([str(tool),'batch',str(command_file)],capture_output=True,text=True,check=True);(O/'native_conversion.jsonl').write_text(result.stdout)
 for row in rows.values():row['sha256']=sha(O/row['file'])
 stage.update(resources=list(rows.values()),objects=objects,world_object_clips=count,commands=commands,protected_sim_and_carry_clips=True,source_frame='COORDINATES, same frame as accepted refrigerator and cash register')
 (O/'manifest.json').write_text(json.dumps(stage,indent=2),encoding='utf8');print(json.dumps(dict(objects=len(objects),resources=len(rows),world_object_clips=count,sim_clips_changed=0),indent=2))
if __name__=='__main__':main()
