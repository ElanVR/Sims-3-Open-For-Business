"""Elevated native parking socket, inheriting the original rotating bone."""
from pathlib import Path
import io,json,sys,hashlib
import numpy as np
from animation_retarget import BASE as B
from s3py.animation.rig import SkeletonRig,Bone
from s3py.helpers import FNV32
from native_animation_slots import read_slots
import build_commercial_objects as c
O=B/'local_ts3_car_display_fix';P=B/'local_ts3_commercial_objects';N=B/'research/shop_fixtures/native'
def sha(p):return hashlib.sha256(p.read_bytes()).hexdigest()
def main():
 O.mkdir(exist_ok=True);obj=next(o for o in json.loads((P/'manifest.json').read_text(encoding='utf8'))['objects']if o['label']=='CarDisplay');rig=SkeletonRig();rig.read(io.BytesIO((P/'CarDisplay.rig').read_bytes()));rig.name='OFBCarDisplay';turn=next(b for b in rig.bones if b.name=='turntable_rot')
 groups=json.loads((P/'CarDisplay.json').read_text(encoding='utf8'));deck=next(g for g in groups if g['name']=='displaycarrotating_chrome');height=max(v[2]for v in deck['vertices']);assert .73<height<.75
 native=SkeletonRig();native.read(io.BytesIO((N/'ParkingSpace.rig').read_bytes()));basis=next(b for b in native.bones if b.name=='_ctnm_0_');assert not any(b.name==basis.name for b in rig.bones)
 socket=Bone(rig);socket.name=basis.name;socket.flags=basis.flags;socket.parent=turn;socket.position=[0,height,0];socket.orientation=[0,0,0,1];rig.bones.append(socket);socket.opposite=socket;stream=io.BytesIO();rig.write(stream);(O/'CarDisplay.rig').write_bytes(stream.getvalue())
 parking=next(r for r in read_slots((N/'ParkingSpace.rslt').read_bytes())if r['kind']=='container');row=c.route('ContainmentSlot_0',socket.name,(0,height,0),container=True);row['flags']=parking['flags'];(O/'CarDisplay.slots.json').write_text(json.dumps([row]),encoding='utf8')
 c.tool('FixturePhysicsTool','slots',c.N/'Dresser_8DA50A85609E4ACC.rslt',O/'CarDisplay.rslt',f"{obj['keys']['Slots']:016X}",O/'CarDisplay.slots.json')
 resources=[]
 for type,key,file in [(0x8eaf13de,obj['keys']['Model'],'CarDisplay.rig'),(0xd3044521,obj['keys']['Slots'],'CarDisplay.rslt')]:resources.append(dict(type=type,group=0,instance=key,file=file,sha256=sha(O/file),previous_sha256=sha(P/file)))
 m=dict(resources=resources,height=height,original_ts2_car_origin_height=.711,source_deck_mesh=deck['source'],source_deck_sha256=deck['source_sha256'],native_parking_slot_flags=parking['flags'],parent_bone='turntable_rot',vehicle_bone=socket.name,old_visuals_unchanged=True,in_game_tested=False);(O/'manifest.json').write_text(json.dumps(m,indent=2),encoding='utf8');print('Car display native socket at',height,'m; native parking flags',hex(parking['flags']))
if __name__=='__main__':main()
