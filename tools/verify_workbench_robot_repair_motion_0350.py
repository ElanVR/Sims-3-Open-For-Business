"""Read packed repair CLIPs against both original bases and the original grip.

Native rendering, skin contact and routing are not exercised by this check.
"""
import io,json
import numpy as np
from research_workbenches_0350 import B,O,dump
from animation_retarget import *
from social_motion_source_0338 import read_anim
from build_trade_objects import skeleton
from clip_verify import read_clip
from s3py.animation import ClipResource
from s3py.animation.rig import SkeletonRig,BoneDelta
from s3py.helpers import FNV32
from verify_workbench_twirl_motion_0350 import pose
import build_workbench_objects_0350 as factory
COUNT=0
def check(ok,text):
 global COUNT
 COUNT+=1
 if not ok:raise AssertionError(text)
def native(path):
 r=SkeletonRig();r.read(io.BytesIO(path.read_bytes()));return Skeleton({b.name:dict(p=np.array(b.position),q=unit(np.array(b.orientation)),parent=b.parent.name if b.parent else None)for b in r.bones})
def main():
 rows=json.loads((O/'robot_repair_motion/manifest.json').read_text(encoding='utf8'))['resources'];maxobj=0.;maxroot=0.;maxlower=0.;maxfoot=0.;frames=0;events={}
 for row in rows:
  if row['type']!=0x6b20c4f3:continue
  clip=read_clip((O/'robot_repair_motion'/row['file']).read_bytes());anim=read_anim(O/'research/animations'/(row['source']+'_anim.bin'))
  if row.get('actor')=='station':
   original,_=skeleton(factory.BY[row['source_cres'].lower()]);rig=native(O/'assets'/('CraftHydroBot.rig'if row['kind']=='Rover'else'CraftSentryBot.rig'))
   for frame in range(clip['frames']):
    p,_=source_pose(original,anim,min(anim['duration_ms'],int(frame*1000/30+1/6)),False);source=original.world(p);actual=rig.world(pose(rig,clip,frame))
    for name,(p,q)in source.items():
     error=float(np.linalg.norm(actual[name][0]-rotate(COORDINATES,p)));maxobj=max(maxobj,error);check(error<.009,'Packed base joint matches original repair pose')
    frames+=1
  elif row.get('source_age')=='a':
   rig=target_skeleton('auRig.rig');original=source_skeleton()
   for frame in range(clip['frames']):
    p,_=source_pose(original,anim,min(anim['duration_ms'],int(frame*1000/30+1/6)),False);sw=original.world(p);packed=pose(rig,clip,frame);expected=rotate(COORDINATES,sw['root_rot'][0]);actual,q=packed['b__ROOT_bind__'];error=float(np.linalg.norm((expected-actual)[[0,2]]));maxroot=max(maxroot,error);lower=float(expected[1]-actual[1]);maxlower=max(maxlower,lower);check(error<.009,'No extra horizontal repair slot rebase');check(-.003<lower<.04,'Only the small native leg-length accommodation changes root height');check(abs(float(np.dot(q,unit(multiply(COORDINATES,sw['root_rot'][1])))))>.99999,'Actor root preserves the original orientation in the native skeleton basis')
    world=rig.world(packed)
    for side in'LR':
     wanted=rotate(COORDINATES,sw[side.lower()+'_foot_ikctr'][0]);error=float(np.linalg.norm(wanted-world['b__'+side+'_Foot__'][0]));maxfoot=max(maxfoot,error);check(error<.009,'Packed feet retain original ground-contact goals without stretching native legs')
   raw=ClipResource();raw.read(io.BytesIO((O/'robot_repair_motion'/row['file']).read_bytes()));events[row['source']]=[e.id for e in raw.event_table.events]
 check(121 in events['a2o-baseStation-repair-start'],'Original screwdriver appearance event survives conversion');check(122 in events['a2o-baseStation-repair-stop'],'Original screwdriver removal event survives conversion')
 prop=next(r for r in rows if r.get('role')=='tool');rig=native(O/'accessories/WorkbenchScrewdriver.rig');source,_=skeleton(factory.BY['accessorytoolsscrewdriver_cres']);clip=read_clip((O/'robot_repair_motion'/prop['file']).read_bytes());anim=read_anim(O/'research/animations'/(prop['source']+'_anim.bin'));bond=BoneDelta();bond.read(io.BytesIO((B/'research/animations/afBottomPantsSkinnyLegLowRise_longnormal.bond').read_bytes()));delta=bond.deltas[FNV32.hash('b__R_Hand_slot')];hand=source_skeleton().bones['r_hand_grip'];maxgrip=0.
 for frame in range(clip['frames']):
  p,_=source_pose(source,anim,min(anim['duration_ms'],int(frame*1000/30+1/6)),False);actual=rig.world(pose(rig,clip,frame))
  for name,(p,q)in source.world(p).items():
   wanted=hand['p']+rotate(hand['q'],p);got=np.array(delta.position)+rotate(np.array(delta.orientation),actual[name][0]);error=float(np.linalg.norm(wanted-got));maxgrip=max(maxgrip,error);check(error<.004,'Repair screwdriver uses native calibrated hand frame')
 for row in rows:
  if row['type']!=0x02d5df13:continue
  check(row['states']['Loop']==row['states']['Loop2'],'Alternating finite loop states retain identical source actors');check('Loop'not in row['transitions']['Loop'],'No unsupported self replay');check(not row['transitions']['Exit'],'Terminal exit')
 dump(O/'tests/robot_repair_motion_verification.json',dict(status='PASS',checks=COUNT,object_frames=frames,max_object_joint_error_m=maxobj,max_actor_horizontal_root_error_m=maxroot,max_native_leg_accommodation_m=maxlower,max_foot_goal_error_m=maxfoot,max_local_tool_grip_error_m=maxgrip,script_events=events,native_game_executed=False,scope='Serialized bases versus original object poses, actor horizontal roots/orientation/foot-contact goals, grip and script events. Native skin contact, SACS choreography and render remain unverified.'))
 print('Robot repair packed motion PASS:',COUNT,'checks;',frames,'base frames; errors:',maxobj,maxroot,maxfoot,maxgrip)
if __name__=='__main__':main()
