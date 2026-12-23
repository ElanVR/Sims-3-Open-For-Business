import sys,io,json,hashlib,struct,subprocess
from pathlib import Path
import numpy as np
B=Path(__file__).resolve().parents[1];sys.path.insert(0,str(B/'tools'))
from animation_retarget import SkeletonRig,FNV32
from native_animation_slots import read_slots
from dbpf import read_index,read_resource
O=B/'local_ts3_restaurant_pass';M=B/'local_ts3_restaurant_models';N=B/'research/restaurant_models/native';m=json.loads((O/'manifest.json').read_text());checks=0
def check(ok,label):
 global checks
 if not ok:raise AssertionError(label)
 checks+=1
for r in m['resources']:check(hashlib.sha256((O/r['file']).read_bytes()).hexdigest()==r['sha256'],'Packed pass resource hash')
old=SkeletonRig();old.read(io.BytesIO((M/'Stove.rig').read_bytes()));new=SkeletonRig();new.read(io.BytesIO((O/'Stove.rig').read_bytes()));check(len(new.bones)==len(old.bones)+2,'Only two service bones added')
for a,b in zip(old.bones,new.bones):check(a.name==b.name and a.flags==b.flags and np.allclose(a.position,b.position)and np.allclose(a.orientation,b.orientation)and (a.parent.name if a.parent else None)==(b.parent.name if b.parent else None),'Existing native and original skin bone preserved '+a.name)
a=read_slots((N/'Stove.rslt').read_bytes());b=read_slots((O/'Stove.rslt').read_bytes());check(len(b)==len(a)+2,'Only service containment/route slots added')
for x in a:
 y=next(y for y in b if y['name']==x['name']and y['kind']==x['kind']);check(x['bone']==y['bone']and x['flags']==y['flags']and np.array_equal(x['matrix'],y['matrix'])and x['offset']==y['offset'],'Every native cooking/FX/route slot unchanged')
slot=next(s for s in b if s['name']==m['pass_slot_hash']);route=next(s for s in b if s['name']==m['route_slot_hash']);check(slot['kind']=='container'and slot['flags']==0x40018,'Worktop uses real native food placement mask rather than burner mask 0x1')
pkg=Path('D:/The Sims 3 Ultimate Collection/The Sims 3/GameData/Shared/Packages/DeltaBuild0.package');entry=next(e for e in read_index(pkg)if e[:3]==(0xd3044521,0,0x91879e2752d62aeb));donor=read_slots(read_resource(pkg,entry));check(any(s['name']==FNV32.hash('ContainmentSlotFoodPrepBase')and s['flags']==slot['flags']for s in donor),'Plate placement mask matches installed native counter food slot')
for s in [slot,route]:
 bone=next(b for b in new.bones if FNV32.hash(b.name)==s['bone']);check(np.allclose(bone.position,s['matrix'][:,3]),'Service rig bone and actual RSLT translation agree');check(bone.parent.name=='transformBone'and bone.flags==0x23,'Service bones have native root/enabled flags')
check(route['kind']=='route'and np.allclose(route['matrix'][:,3],[1,0,.75]),'Waiter routes to right worktop, distinct from chef stove route')
exe=B/'build/object_tools/RestockMeshTool.exe';inspect=lambda p:json.loads(subprocess.check_output([str(exe),'inspect',str(p)],text=True));oldrefs=[r for c in inspect(M/'Stove.vpxy')['chunks']for r in c['refs']];newrefs=[r for c in inspect(O/'Stove.vpxy')['chunks']for r in c['refs']];check([r for r in oldrefs if r['type']!=0xd3044521]==[r for r in newrefs if r['type']!=0xd3044521],'Every visual/footprint/proxy reference preserved');rsltkey=next(r for r in m['resources']if r['file']=='Stove.rslt');check(any(r['type']==rsltkey['type']and r['instance']==rsltkey['instance']for r in newrefs),'Proxy actually resolves private pass RSLT')
source=(B/'src/RestaurantNative.cs').read_text(encoding='utf8');check('PutDownInSlot(Actor,pass,RestaurantStove.PassSlot,true)'in source and 'PutDownInSlot(Actor,(ISurface)stove,RestaurantStove.PassSlot,true)'in source,'Both cooking and retries target the same worktop and force its actual route');check('Actor.GetObjectInRightHand()!=plate'in source,'Handoff confirms release from chef hand');check('RestaurantChefDuty.Release(chef)'in source,'Station wait yields normally before real work');duty=(B/'src/RestaurantChefDuty.cs').read_text(encoding='utf8');check('StandardEntry(false)'in duty,'Idle chef does not reserve whole stove against waiter pickup');check('Slot.RoutingSlot_1'in duty and 'EmployeeDuty.UrgentNeed(Actor)'in duty and 'SocializationAllowed(Sim a,Sim b){return false;}'in duty,'Chef idle uses cooking station, needs break, no unrelated social');check('RestaurantChefDuty.Maintain(session)'in(B/'src/RestaurantFlow.cs').read_text(),'Coordinator returns chef to station after work');check('Slots.Hash("ElanvrOFBRestaurantPass")'in(B/'src/RestaurantStove.cs').read_text(),'Runtime surface identifies actual packed pass slot')
report=dict(status='PASS',checks=checks,native_game_executed=False,resources=len(m['resources']),old_slots_preserved=len(a));(B/'build/restaurant_pass_audit.json').write_text(json.dumps(report,indent=2));print(json.dumps(report))
