"""Add a private plate worktop slot; retain every native cooking/route slot."""
import io,json,struct,hashlib,sys
from pathlib import Path
from animation_retarget import BASE,SkeletonRig,FNV32
from s3py.animation.rig import Bone
from native_animation_slots import read_slots
sys.path.insert(0,str(BASE))
from package_mod import fnv
O=BASE/'local_ts3_restaurant_pass';N=BASE/'research/restaurant_models/native';M=BASE/'local_ts3_restaurant_models'
def digest(data):return hashlib.sha256(data).hexdigest()
def chunk(slots):
 groups=[[s for s in slots if s['kind']==kind]for kind in ['route','container','effect','target','cone']]
 raw=b'RSLT'+struct.pack('<6I',4,*[len(g)for g in groups])
 for kind,group in zip(['route','container','effect','target','cone'],groups):
  for field in ['name','bone']+(['flags']if kind=='container'else[]):raw+=b''.join(struct.pack('<I',s[field])for s in group)
  for s in group:raw+=struct.pack('<12f',*s['matrix'].reshape(-1))
  if kind=='cone'and group:raise ValueError('Unsupported native cone: preserve explicitly before export')
  if group:
   offsets=[(i,s['offset'])for i,s in enumerate(group)if s['offset']is not None];raw+=struct.pack('<I',len(offsets))+b''.join(struct.pack('<I6f',i,*offset)for i,offset in offsets)
 return raw
if __name__=='__main__':
 import numpy as np
 O.mkdir(exist_ok=True);native=(N/'Stove.rslt').read_bytes();slots=read_slots(native)
 assert chunk(slots)==native[44:],'Original RSLT serialization must roundtrip'
 passkey=fnv('Elanvr.OpenForBusiness.Restaurant.Stove.Pass.RSLT');passname='ElanvrOFBRestaurantPass';routename='ElanvrOFBRestaurantPassRoute'
 rig=SkeletonRig();rig.read(io.BytesIO((M/'Stove.rig').read_bytes()));root=next(b for b in rig.bones if b.name=='transformBone')
 for name,kind,position,rotation,flags in [(passname,'container',[1,.96,.04],np.eye(3),0x40018),(routename,'route',[1,0,.75],np.diag([-1,1,-1]),0)]:
  matrix=np.column_stack((rotation,position));bone=Bone(rig);bone.name=name;bone.parent=root;bone.position=list(position);bone.orientation=[0,1,0,0]if kind=='route'else[0,0,0,1];bone.flags=root.flags;rig.bones.append(bone);bone.opposite=bone
  slots.append(dict(kind=kind,name=FNV32.hash(name),bone=FNV32.hash(name),flags=flags,matrix=matrix,offset=None))
 block=chunk(slots);header=bytearray(native[:44]);struct.pack_into('<Q',header,20,passkey);struct.pack_into('<I',header,40,len(block));rslt=bytes(header)+block
 stream=io.BytesIO();rig.write(stream);rigdata=stream.getvalue();proxy=(M/'Stove.vpxy').read_bytes();oldkey=struct.unpack_from('<Q',native,20)[0];old=struct.pack('<IIQ',0xd3044521,0,oldkey);new=struct.pack('<IIQ',0xd3044521,0,passkey);assert proxy.count(old)==1;proxy=proxy.replace(old,new)
 prior=json.loads((M/'manifest.json').read_text(encoding='utf8'));resources=[]
 for typ,group,instance,file,data in [(0x8eaf13de,0,next(r['instance']for r in prior['resources']if r['file']=='Stove.rig'),'Stove.rig',rigdata),(0x736884f1,0x18000001,next(r['instance']for r in prior['resources']if r['file']=='Stove.vpxy'),'Stove.vpxy',proxy),(0xd3044521,0,passkey,'Stove.rslt',rslt)]:
  (O/file).write_bytes(data);resources.append(dict(type=typ,group=group,instance=instance,file=file,sha256=digest(data),override=file!='Stove.rslt'))
 (O/'manifest.json').write_text(json.dumps(dict(resources=resources,pass_slot_hash=FNV32.hash(passname),route_slot_hash=FNV32.hash(routename),plate_position=[1,.96,.04],route_position=[1,0,.75],placement_mask=0x40018,native_slots_byte_preserved=True,native_bones_preserved=True,native_game_executed=False),indent=2))
 print(json.dumps(dict(resources=len(resources),new_rslt=f'{passkey:016X}',slots=len(slots),bones=len(rig.bones))))
