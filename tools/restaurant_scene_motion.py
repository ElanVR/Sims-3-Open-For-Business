"""Restaurant scene IK references, isolated from validated retail exporters.

CRC is the original non-reflected CRC32, seed ffffffff, no final xor.
Every object-relative target is resolved against its animated CRES reference.
"""
from pathlib import Path
import json,numpy as np
from animation_retarget import Skeleton,source_skeleton,source_pose as fk_pose,solve,rotate,multiply,inverse,unit,euler,blend
from build_trade_objects import skeleton
from ts2_anim import decode
B=Path(__file__).resolve().parents[1]
A=B/'research/restaurant_completion/animations'
def crc(name):
 value=0xffffffff
 for b in name.lower().encode('ascii'):
  value^=b<<24
  for _ in range(8):value=((value<<1)^0x04c11db7 if value&0x80000000 else value<<1)&0xffffffff
 return value
def original(folder,name):
 path=B/folder;rows=json.loads((path/'assets.json').read_text())
 return path/next(r['file']for r in rows if r['name'].lower()==name.lower())
STOVE,_=skeleton(original('research/restaurant_models/assets','stoveRestaurant_cres'))
TRAY,_=skeleton(original('research/restaurant_completion/assets','accessoryRestaurantTray_cres'))
HASHES={crc(n):n for n in source_skeleton().names}
STOVE_HASHES={crc(n):n for n in STOVE.names}
TRAY_HASHES={crc(n):n for n in TRAY.names}
def source(name):return decode((A/(name+'_anim.bin')).read_bytes())
def external(name,time,bodyworld=None):
 if 'industrialStove-cook-version' in name:
  obj=STOVE;anim=source('o2a-'+name.split('-',1)[1]);pose,_=fk_pose(obj,anim,min(time,anim['duration_ms']),False)
  route='route_stove_0_n';offset=np.zeros(3);hashes=STOVE_HASHES
 elif name=='a2o-servingTray-pickUp':
  if time>=833 and bodyworld is not None:
   anim=source('o2a-servingTray-pickUp-inHand');pose,_=fk_pose(TRAY,anim,min(time-833,anim['duration_ms']),False)
   hp,hq=bodyworld['r_hand_grip'];world=TRAY.world(pose)
   return {h:(hp+rotate(hq,world[n][0]),unit(multiply(hq,world[n][1])))for h,n in TRAY_HASHES.items()}
  obj=TRAY;anim=source('o-industrialStove-tray-counter');pose,_=fk_pose(obj,anim,0,False)
  route='route_counter_std_0_n';offset=STOVE.world(STOVE.bind())['slot_counter_std_0'][0];hashes=TRAY_HASHES
 else:raise ValueError('No external CRES reference for '+name)
 p,q=STOVE.world(STOVE.bind())[route]
 # The original stove routes already face the worktop (Z half-turn).
 # Preserve that source actor frame; a second half-turn moves the goal behind it.
 iq=inverse(q)
 return {h:(rotate(iq,v[0]+offset-p),unit(multiply(iq,v[1])))for h,n in hashes.items()for v in [obj.world(pose)[n]]}
def source_pose(skeleton_,anim,time,ik=True):
 if not ik:return fk_pose(skeleton_,anim,time,False)
 channels=anim['targets'][0]['channels'];lookup={c['crc']:c['name']for c in channels};lookup.update(HASHES)
 attrs={(c['name'],c['attribute']):c for c in channels}
 pose,_=fk_pose(skeleton_,anim,time,False);world=skeleton_.world(pose)
 def sample(hash_,attribute,default):
  c=attrs.get((lookup.get(hash_),attribute))
  return np.array([v.sample(time)for v in c['components']]) if c else np.array(default)
 def scalar(hash_,attribute,default=1.):return float(np.clip(sample(hash_,attribute,[default])[0],0,1))
 results=[];references=None
 for chain in anim['targets'][0]['ik']:
  first=chain['targets'][0];control=lookup.get(first['translation'])
  if control not in pose:raise ValueError('Missing original IK controller '+str(control))
  side=control[0];limb='foot'if '_foot_'in control else'hand'
  if limb=='foot':
   # Feet have one model-space target, already handled by the established solver.
   continue
  begin,middle,end=(side+'_upperarm',side+'_forearm',side+'_hand')
  goals=[]
  for target in chain['targets']:
   name=lookup.get(target['translation']);rotation_name=lookup.get(target['rotation'])
   if name not in pose:raise ValueError('Missing target '+str(name))
   if target['type']==0:p,q=world[name]
   else:
    if target['type']==1:
     refname=lookup.get(target['bone'])
     if refname not in world:raise ValueError('Missing self reference '+hex(target['bone']))
     rp,rq=world[refname]
    elif target['type']==2:
     if references is None:references=external(anim['name'].removesuffix('_anim'),time,skeleton_.world(pose))
     if target['bone']not in references:raise ValueError('Unresolved object bone '+hex(target['bone']))
     rp,rq=references[target['bone']]
    else:raise ValueError('Unsupported restaurant IK reference type')
    p=rp+rotate(rq,sample(target['translation'],1,pose[name][0]))
    q=unit(multiply(rq,pose[rotation_name or name][1]))
   rotation2=lookup.get(target['rotation2'])
   if rotation2 in pose:q=unit(multiply(q,pose[rotation2][1]))
   contact=scalar(target['contact'],3)if target['contact']else 1.
   if contact>0:goals.append((p,q,contact,target['type']))
  total=sum(g[2]for g in goals)
  if total<=0:continue
  goal=sum(g[0]*g[2]/total for g in goals);rotation=goals[0][1];acc=goals[0][2]
  for g in goals[1:]:rotation=blend(rotation,g[1],g[2]/(acc+g[2]));acc+=g[2]
  pole=lookup.get(chain['twist'],side+'_hand_ikpole')
  if pole not in world:raise ValueError('Missing elbow pole')
  pp=world[pole][0]
  if chain['twist_bone']:
   ref=lookup.get(chain['twist_bone'])
   if ref not in world:raise ValueError('Missing twist reference')
   pp=world[ref][0]+rotate(world[ref][1],pose[pole][0])
  weight=scalar(chain['weight'],4)
  result=solve(skeleton_,pose,begin,middle,end,goal,pp,rotation,weight,rotation_weight=weight)
  result.update(control=control,limb=limb,resolved_targets=[g[3]for g in goals],weight=weight)
  results.append(result)
 # Retain established foot and lower-body solving without reapplying arm chains.
 footanim=dict(anim);footanim['targets']=[dict(anim['targets'][0],ik=[c for c in anim['targets'][0]['ik']if '_foot_'in lookup.get(c['targets'][0]['translation'],'')])]+anim['targets'][1:]
 footpose,footresults=fk_pose(skeleton_,footanim,time,True)
 for n in footpose:
  if any(n.startswith(s+'_'+part)for s in 'lr'for part in ['thigh','calf','foot','toe']):pose[n]=footpose[n]
 return pose,results+footresults

