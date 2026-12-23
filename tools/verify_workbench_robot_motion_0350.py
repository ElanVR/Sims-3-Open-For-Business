"""Compare all serialized robot motion with the original two-actor scene.

TS2 attaches the mesh to root_grip of an invisible NPC. The port must bake
that frame rather than animate the visible mesh a metre below ground.
"""
import io,json,math
import numpy as np
from research_workbenches_0350 import O,dump
from animation_retarget import *
from social_motion_source_0338 import read_anim
from build_trade_objects import skeleton
from clip_verify import read_clip
from s3py.animation.rig import SkeletonRig
from verify_workbench_twirl_motion_0350 import pose
import build_workbench_objects_0350 as factory
COUNT=0
def check(v,msg):
 global COUNT
 COUNT+=1
 if not v:raise AssertionError(msg)
def native_rig(path):
 r=SkeletonRig();r.read(io.BytesIO(path.read_bytes()));return Skeleton({b.name:dict(p=np.array(b.position),q=unit(np.array(b.orientation)),parent=b.parent.name if b.parent else None)for b in r.bones})
def main():
 manifest=json.loads((O/'robot_motion/manifest.json').read_text(encoding='utf8'));accessories=json.loads((O/'accessories/manifest.json').read_text(encoding='utf8'))['objects'];paths={p.name.lower():p for p in(O/'research/animations').glob('*.bin')};carrier_rig=source_skeleton();maximum=0.;frames=0;rigs={};clips={}
 stems={14:'WorkbenchHydroBody',15:'WorkbenchCleanBody',16:'WorkbenchSentryBody',17:'WorkbenchMunchieBody'}
 for row in manifest['resources']:
  if row['type']!=0x6b20c4f3:continue
  recipe=row['recipe'];asset=next(a for a in accessories if a['label']==stems[recipe]);original,_=skeleton(factory.BY[asset['stem'].lower()+'_cres']);native=rigs.setdefault(recipe,native_rig(O/'accessories'/(asset['label']+'.rig')));clip=read_clip((O/'robot_motion'/row['file']).read_bytes());clips[recipe,row['phase']]=clip;anim=read_anim(paths[(row['source']+'_anim.bin').lower()]);carrier=read_anim(paths[(row['carrier_source']+'_anim.bin').lower()])if row.get('carrier_source')else None
  check((carrier is None)==(row['phase']=='Start'),'Only the base-contained start pose omits the NPC frame')
  for frame in range(clip['frames']):
   time=int(frame*1000/30+1/6);op,_=source_pose(original,anim,min(time,anim['duration_ms']),False);world=original.world(op);cp,cq=np.zeros(3),IDENTITY
   if carrier:sp,_=source_pose(carrier_rig,carrier,min(time,carrier['duration_ms']),False);cp,cq=carrier_rig.world(sp,('root_grip',))['root_grip']
   actual=native.world(pose(native,clip,frame))
   for name,(p,q)in world.items():
    expected=rotate(COORDINATES,cp+rotate(cq,p));error=float(np.linalg.norm(expected-actual[name][0]));maximum=max(maximum,error);check(error<.012,'Serialized robot joint includes original NPC carrier translation/rotation')
   frames+=1
 # Compare the actual visible body joint through the original snap/flip
 # boundaries. RoutingSlot_0 supplies the dock anchor, not the base origin.
 objects=json.loads((O/'assets/manifest.json').read_text(encoding='utf8'))['objects'];handoffs=[]
 for recipe,label in [(14,'CraftHydroBot'),(15,'CraftCleanBot'),(16,'CraftSentryBot'),(17,'CraftMunchieBot')]:
  obj=next(o for o in objects if o['label']==label);route=next(r for r in obj['routes']if not r['container']);contained=next(r for r in obj['routes']if r['container']);rp,rq=np.array(route['position']),np.array(route['orientation']);pp,pq=np.array(contained['position']),np.array(contained['orientation']);native=rigs[recipe];name='body_rot'if'body_rot'in native.names else'body_trans';check(name in native.names,'Robot has its actual visible body joint')
  def point(phase,last,anchor,orientation):
   clip=clips[recipe,phase];w=native.world(pose(native,clip,clip['frames']-1 if last else 0));return anchor+rotate(orientation,w[name][0])
  start=point('Start',False,pp,pq);on=point('PowerOn',False,pp,pq);powered=point('PowerOn',True,pp,pq);outstart=point('Undock',False,rp,rq);outend=point('Undock',True,rp,rq);opposite=unit(multiply(rq,np.array([0.,1.,0.,0.])));standing=point('On',False,rp,opposite);back=point('Dock',True,rp,rq);offstart=point('PowerOff',False,pp,pq);offend=point('PowerOff',True,pp,pq);errors=[float(np.linalg.norm(start-on)),float(np.linalg.norm(powered-outstart)),float(np.linalg.norm(outend-standing)),float(np.linalg.norm(back-offstart)),float(np.linalg.norm(offend-start))]
  for e in errors:check(e<.015,'Original docking/flip handoff has no spatial jump: '+str(recipe)+' '+str(errors))
  handoffs.append(dict(recipe=recipe,errors_m=errors,power_anchor='ContainmentSlot_0',launch_anchor='RoutingSlot_0',flip_after_undock=True))
 # A missing carrier must fail the same serialized/source comparison.
 negative=[];sample=clips[14,'On'];native=rigs[14];frame=0;actual=native.world(pose(native,sample,frame));broken=pose(native,sample,frame);broken['OFB_attachment']=(np.zeros(3),IDENTITY.copy());w=native.world(broken);error=float(np.linalg.norm(actual['body_rot'][0]-w['body_rot'][0]));check(error>.9,'Negative control exposes the previous missing metre of height');negative.append('omitted_hidden_npc_carrier')
 dump(O/'tests/robot_motion_verification.json',dict(status='PASS',checks=COUNT,frames=frames,max_joint_error_m=maximum,docking_handoffs=handoffs,negative_controls=negative,native_game_executed=False,scope='Every serialized robot joint against original NPC+object transforms and docking anchors; no native pathfinding/render execution'))
 print('Composed robot motion PASS:',COUNT,'checks;',frames,'frames; maximum joint error',round(maximum,5),'m')
if __name__=='__main__':main()
