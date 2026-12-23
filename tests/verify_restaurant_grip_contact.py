"""Read packed CLIPs back and compare physical grip with original IK contacts."""
from pathlib import Path
import io,json,sys,numpy as np
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B/'tools'),str(B)]
from animation_retarget import Skeleton,SkeletonRig,source_skeleton,target_skeleton,rotate,multiply,COORDINATES
from s3py.helpers import FNV32
from s3py.animation.rig import BoneDelta
from clip_verify import read_clip
from dbpf import read_index,read_resource
from verify_trade_synchronization import inspect
import restaurant_scene_motion as scene
O=B/'local_ts3_restaurant_completion';manifest=json.loads((O/'manifest.json').read_text());checks=0
def check(ok,why):
 global checks
 if not ok:raise AssertionError(why)
 checks+=1
def pose(skeleton,clip,frame):
 result=skeleton.bind()
 for name,(p,q)in list(result.items()):
  for kind in (1,2):
   rows=clip['curves'].get((FNV32.hash(name),kind))
   if rows:
    value=np.array(next((v for f,v in reversed(rows)if f<=frame),rows[0][1]))
    if kind==1:p=value
    else:q=value/np.linalg.norm(value)
  result[name]=p,q
 return result
def main():
 rig=SkeletonRig();rig.read(io.BytesIO((O/'Stove.rig').read_bytes()));stove=Skeleton({b.name:dict(p=np.array(b.position),q=np.array(b.orientation),parent=b.parent.name if b.parent else None)for b in rig.bones})
 native=target_skeleton();route=stove.world(stove.bind())['ElanvrOFBRestaurantChefRoute'];original_route=scene.STOVE.world(scene.STOVE.bind())['route_stove_0_n']
 bond=BoneDelta();bond.read(io.BytesIO((B/'research/animations/afBottomPantsSkinnyLegLowRise_longnormal.bond').read_bytes()))
 old=Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.17.1/Elanvr_OpenForBusiness_TS3.package');index=read_index(old);samples=[]
 for v in (1,2,3):
  name='a2o-industrialStove-cook-version'+str(v);anim=scene.source(name);bones=dict(source_skeleton().bones)
  for c in anim['targets'][0]['channels']:
   n=c['name']
   if n not in bones and 'handcontrol'in n and c['attribute']in(0,1):bones[n]=dict(p=np.zeros(3),q=np.array([0.,0.,0.,1.]),parent=n[:-3]if n.endswith('rot')else anim['targets'][0]['name'])
  original=Skeleton(bones);attrs={(c['crc'],c['attribute']):c for c in anim['targets'][0]['channels']};names={c['crc']:c['name']for c in anim['targets'][0]['channels']}
  record=next(c for c in manifest['clips']if c['source']==name);new=read_clip((O/record['file']).read_bytes());previous=read_clip(read_resource(old,next(e for e in index if e[:3]==(record['type'],record['group'],record['instance']))))
  for frame in range(0,new['frames'],5):
   time=frame*1000/30;contacts=[]
   for chain in anim['targets'][0]['ik']:
    controller=names.get(chain['targets'][0]['translation'],'')
    if not controller.startswith(('l_hand','r_hand')):continue
    values=[(g['type'],float(np.clip(attrs[g['contact'],3]['components'][0].sample(time),0,1))if(g['contact'],3)in attrs else 1.)for g in chain['targets']]
    if sum(w for typ,w in values if typ==2)>.999:contacts.append(controller[0])
   if not contacts:continue
   world=original.world(scene.source_pose(original,anim,time)[0])
   before=native.world(pose(native,previous,frame));after=native.world(pose(native,new,frame))
   for side in contacts:
    source_grip=world[side+'_hand_grip'][0];expected=rotate(COORDINATES,original_route[0]+rotate(original_route[1],source_grip))+np.array([1.,0.,0.]);hand='b__'+side.upper()+'_Hand__';slot='b__'+side.upper()+'_Hand_slot';offset=native.bones[slot]['p']+np.array(bond.deltas[FNV32.hash(slot)].position)
    def error(w):return float(np.linalg.norm(route[0]+rotate(route[1],w[hand][0]+rotate(w[hand][1],offset))-expected))
    upper='b__'+side.upper()+'_UpperArm__';fore='b__'+side.upper()+'_Forearm__';length=np.linalg.norm(after[upper][0]-after[fore][0])+np.linalg.norm(after[fore][0]-after[hand][0])
    shoulder=route[0]+rotate(route[1],after[upper][0]);desired_wrist=expected-rotate(multiply(route[1],after[hand][1]),offset)
    unreachable=max(0,float(np.linalg.norm(desired_wrist-shoulder)-length))
    olderror,newerror=error(before),error(after)
    check(newerror<max(.006,unreachable+.002),'Packed grip must reach contact or nearest unstretched arm limit: '+str((v,side,frame,newerror,unreachable)))
    check(newerror<olderror,'Physical grip improves over installed 0.17.1 '+str((v,side,frame)))
    samples.append(dict(variant=v,side=side,frame=frame,before_m=olderror,after_m=newerror,unreachable_m=unreachable))
 check(len(samples)>15,'Original full-contact samples include real contact intervals')
 for v in (1,2,3):check(any(s['variant']==v for s in samples),'Every cooking variant covered')
 graph=inspect((O/'ElanvrOFBRestaurantCook1.jazz').read_bytes());shaker=next(p for p in graph[FNV32.hash('Start')]['plays']if p['actor']==FNV32.hash('shaker'));record=next(c for c in manifest['clips']if c['instance']==shaker['instance']);check(record['source']=='o-industrialStove-spiceShaker-lh','Variant one schedules the original LEFT prop pose')
 previous=inspect(read_resource(old,next(e for e in index if e[:3]==(0x02d5df13,0,next(r['instance']for r in manifest['resources']if r['file']=='ElanvrOFBRestaurantCook1.jazz')))))
 check(next(p for p in previous[FNV32.hash('Start')]['plays']if p['actor']==FNV32.hash('shaker'))['instance']!=shaker['instance'],'Old wrong right-hand prop is no longer scheduled')
 result=dict(status='PASS',checks=checks,samples=samples,max_before_m=max(s['before_m']for s in samples),max_after_m=max(s['after_m']for s in samples),lid_max_after_m=max(s['after_m']for s in samples if s['variant']==2 and s['side']=='l'and 85<=s['frame']<=105),native_game_executed=False,scope='Canonical CAS hand geometry and packed original contact curves; different body morphs still require TS3 validation')
 (B/'build/restaurant_grip_contact_audit.json').write_text(json.dumps(result,indent=2));print(json.dumps({k:v for k,v in result.items()if k!='samples'}))
if __name__=='__main__':main()
