"""Serialized rest and animated slot placement, against actual original deck geometry."""
from pathlib import Path
import json,io,sys,hashlib
import numpy as np
from animation_retarget import BASE as B,rotate,unit
from s3py.helpers import FNV32
from verify_commercial_assets import rig
from native_animation_slots import read_slots
from clip_verify import read_clip
from dbpf import read_index,read_resource
O=B/'local_ts3_car_display_fix';P=B/'local_ts3_commercial_objects';checks=0
def check(ok,label):
 global checks
 if not ok:raise AssertionError(label)
 checks+=1
def sha(p):return hashlib.sha256(p.read_bytes()).hexdigest()
def main():
 m=json.loads((O/'manifest.json').read_text(encoding='utf8'));baseline=Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.20.0/Elanvr_OpenForBusiness_TS3.package');index=read_index(baseline)
 check({r['type']for r in m['resources']}=={0x8eaf13de,0xd3044521},'Only rig and socket resource replaced')
 for r in m['resources']:
  entry=next(e for e in index if e[:3]==(r['type'],r['group'],r['instance']));raw=read_resource(baseline,entry);check(hashlib.sha256(raw).hexdigest()==r['previous_sha256']==sha(P/r['file']),'Exact approved original resource');check(sha(O/r['file'])==r['sha256'],'Fresh corrected resource')
 old,oldpose=rig(P/'CarDisplay.rig');new,newpose=rig(O/'CarDisplay.rig');by={b.name:b for b in new.bones};socket=by['_ctnm_0_'];check(len(new.bones)==len(old.bones)+1,'One native parking socket added');check(socket.parent.name=='turntable_rot'and socket.flags==0x23,'Socket belongs to the rotating disc with native bone flags')
 for bone in old.bones:
  other=by[bone.name];check(np.allclose(bone.position,other.position)and np.allclose(bone.orientation,other.orientation)and(bone.parent.name if bone.parent else None)==(other.parent.name if other.parent else None),'Every original source bone preserved')
 slot=read_slots((O/'CarDisplay.rslt').read_bytes())[0];native=read_slots((B/'research/shop_fixtures/native/ParkingSpace.rslt').read_bytes())[0];check(slot['name']==FNV32.hash('ContainmentSlot_0')and slot['bone']==FNV32.hash(socket.name),'Canonical native parking slot and physical bone');check(slot['flags']==native['flags'],'Native parking placement flags, no dresser rotation flags')
 point=newpose[slot['bone']][0];check(np.allclose(slot['matrix'][:,3],point,atol=1e-6),'RSLT and real rig socket agree before and after animation binding');groups=json.loads((P/'CarDisplay.json').read_text(encoding='utf8'));deck=next(g for g in groups if g['name']=='displaycarrotating_chrome');height=max(v[2]for v in deck['vertices']);check(abs(point[1]-height)<1e-6,'Native cars rest on actual deck, not TS2 car origin offset')
 animations=B/'local_ts3_commercial_animations';am=json.loads((animations/'manifest.json').read_text(encoding='utf8'));row=next(r for r in am['resources']if 'o_displayCarRotating_rotate360'in r['file']and r['type']==0x6b20c4f3)if any('o_displayCarRotating_rotate360'in r['file']for r in am['resources'])else next(r for r in am['resources']if r['type']==0x6b20c4f3 and 'rotate360'in r['file']);clip=read_clip((animations/row['file']).read_bytes());curve=next(keys for (h,kind),keys in clip['curves'].items()if h==FNV32.hash('turntable_rot')and len(keys[0][1])==4)
 for frame,value in curve:
  rotated=rotate(unit(np.array(value)),np.array(socket.position));check(abs(rotated[1]-height)<1e-5 and np.linalg.norm(rotated[[0,2]])<1e-5,'Wheel contact height held through every original rotation frame')
 check(len(curve)>100,'Actual animated curve sampled through whole revolution')
 result=dict(status='PASS',checks=checks,deck_height=height,native_slot_height=float(point[1]),rotation_samples=len(curve),native_game_executed=False);(B/'build/car_display_fix_audit.json').write_text(json.dumps(result,indent=2),encoding='utf8');print(json.dumps(result))
if __name__=='__main__':main()
