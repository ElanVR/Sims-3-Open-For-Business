"""0.37.2: TS2 IK chains whose targets share one control bone.

The TS2 lemonade clips drive each arm with one chain of several targets
(r_handcontrol1_noxyzoffset on a body bone, slot_pitcher_ik, slot_lemon_ik,
...) that all name the SAME control bone; contact channels switch between them.
build_business_scenes_0340.pose_at re-parents the control bone once per target,
so only the last target survived (a body bone) and the hands never followed the
pitcher, lemon or sugar (seen in game, 0.37.1 bench).

pose_at_targets keeps pose_at unchanged for controls used by a single target and,
for a shared control, evaluates it per target: world(goal bone) * local(control).
The accepted pose_at module is not modified (other shipped clips depend on it).
"""
import math
import numpy as np
from animation_retarget import rotate,multiply,inverse,unit,source_pose,Skeleton
from build_clothing_animations import high_hash
import build_business_scenes_0340 as base
def _world_of(world,pose,parent_name,control):
 wp,wq=world[parent_name];lp,lq=pose[control];return wp+rotate(wq,np.array(lp)),unit(multiply(wq,np.array(lq)))
def pose_at_targets(src,anim,t,peer,memory):
 if peer:return base.pose_at(src,anim,t,peer,memory)
 target=anim['targets'][0];names={high_hash(n):n for n in src.names};names.update({c['crc']:c['name']for c in target['channels']});attrs={(c['name'],c['attribute']):c for c in target['channels']};bones={n:dict(b)for n,b in src.bones.items()}
 uses={}
 for c in target['ik']:
  for g in c['targets']:
   if g['type']==1:uses.setdefault(names[g['translation']],set()).add(g['bone'])
 shared={n for n,v in uses.items()if len(v)>1}
 for c in target['ik']:
  for g in c['targets']:
   assert g['actor']==0 and g['type']in(0,1,2)
   if g['type']==2:continue
   if g['type']==1 and names[g['translation']]not in shared:bones[names[g['translation']]]['parent']=names[g['bone']]
 rig=Skeleton(bones);pose,_=source_pose(rig,anim,t,False);rest=rig.world(rig.bind())
 for c in target['ik']:
  wc=attrs.get((names.get(c['weight']),4));w=float(np.clip(wc['components'][0].sample(t),0,1))if wc else 1.
  if w<=0:continue
  world=rig.world(pose);pts=[];qs=[];ws=[]
  foot=names[c['begin']].endswith('_thigh')
  contact_memory=memory.setdefault('contact_rotations',{}).setdefault(c['name'],{})
  for target_index,g in enumerate(c['targets']):
   if g['type']==2:continue
   cc=attrs.get((names.get(g['contact']),3));cw=float(np.clip(cc['components'][0].sample(t),0,1))if cc else 1.
   if cw<=0:continue
   control=names[g['translation']]
   if g['type']==1 and control in shared:cp,cq=_world_of(world,pose,names[g['bone']],control)
   else:cp,cq=world[control]
   r2=names[g['rotation2']]if g['rotation2']else control
   if r2==control:q=cq
   elif g['type']==1 and r2 in shared:q=_world_of(world,pose,names[g['bone']],r2)[1]
   else:q=world[r2][1]
   if foot:q=unit(multiply(q,multiply(inverse(rest[control][1]),rest[names[c['end']]][1])))
   if len(c['targets'])>1:
    previous=contact_memory.get(target_index,qs[0]if qs else q)
    if np.dot(previous,q)<0:q=-q
    contact_memory[target_index]=q.copy()
   pts.append(cp);qs.append(q);ws.append(cw)
  if not ws:
   g=c['targets'][0];control=names[g['translation']]
   if g['type']!=0:raise ValueError('Missing peer with no authored model-space fallback')
   pts=[world[control][0]];qs=[world[names[g['rotation2']]][1]if g['rotation2']else world[control][1]];ws=[1.]
  total=sum(ws);ws=[v/total for v in ws];goal=sum(p*v for p,v in zip(pts,ws));q=qs[0];used=ws[0]
  for r,v in zip(qs[1:],ws[1:]):q=unit(q*used+r*v);used+=v
  if c['strategy']==0x09f9e87e:
   begin=names[c['begin']];end=names[c['end']];delta=goal-world[begin][0];pole=world[names[c['twist']]][0]-world[begin][0];L=float(pose[end][0][1]);d=float(np.linalg.norm(delta));cross=np.cross(pole,delta)
   if d*d>L*L and np.linalg.norm(cross)>1e-8:
    x=unit(cross);y=unit(np.cross(delta,x));z=delta/d;th=math.asin(max(0,min(1,L/d)));ct,st=math.cos(th),math.sin(th)
    parent=rig.bones[begin]['parent'];local=unit(multiply(inverse(world[parent][1]),base.axes_quaternion(x,y*ct+z*st,z*ct-y*st)))
    pose[begin]=(pose[begin][0],base.nlerp(pose[begin][1],local,w))
   continue
  assert c['strategy']==0x48ee7a41
  base.solve_source_chain(rig,pose,names[c['begin']][0],foot,goal,world[names[c['twist']]][0],q,w,memory)
 return {n:pose[n]for n in src.names},[]
