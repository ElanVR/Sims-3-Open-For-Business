"""Resolve original mouth/megaphone IK and physical knee planes, Rally only."""
from pathlib import Path
import sys,json,hashlib,inspect,math
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B/'tools'),str(B)]
import numpy as np
from animation_retarget import Skeleton,source_pose,retarget,solve,unit,rotate,multiply,blend,COORDINATES
from build_trade_objects import skeleton
from build_clothing_animations import high_hash
from ts2_anim import decode
import build_trade_animations as motion
O=Path('D:/TS3_Modding_Build/OFB/retail_service_fixes_0_33_6');A=Path('D:/TS3_Modding_Build/OFB/perk_interactions_0_33_4/research/scene');OUT=O/'rally'
PROP,_=skeleton(A/'accessoryMegaphone_cres.bin');PROP_ANIM=decode((A/'o2a-megaphone-rally-rHand-pose_anim.bin').read_bytes());METRICS=[]
def sha(p):return hashlib.sha256(Path(p).read_bytes()).hexdigest()
def rally_pose(src,anim,time):
 target=anim['targets'][0];names={high_hash(n):n for n in src.names};names.update({c['crc']:c['name']for c in target['channels']});byattr={(c['name'],c['attribute']):c for c in target['channels']};bones={n:dict(v)for n,v in src.bones.items()}
 prop_pose,_=source_pose(PROP,PROP_ANIM,0,False);prop_names={high_hash(n):'megaphone:'+n for n in PROP.names}
 for n,b in PROP.bones.items():bones['megaphone:'+n]=dict(p=prop_pose[n][0],q=prop_pose[n][1],parent='megaphone:'+b['parent']if b['parent']else'r_hand_grip')
 for chain in target['ik']:
  for goal in chain['targets']:
   if goal['actor']!=0:raise ValueError('Unexpected nonlocal rally actor')
   if goal['type']not in [0,1,2]:raise ValueError('Unknown original IK coordinate space')
   if goal['type']:
    controller=names[goal['translation']];reference=(names if goal['type']==1 else prop_names).get(goal['bone']);assert reference in bones,(controller,goal)
    bones[controller]['parent']=reference
 rig=Skeleton(bones);pose,_=source_pose(rig,anim,time,False);results=[]
 # Original order matters: feet, right hand at mouth, then left hand at the
 # megaphone. The prop follows the solved right grip in the same source scene.
 for chain in target['ik']:
  world=rig.world(pose);first=chain['targets'][0];controller=names[first['translation']];side=controller[0];foot='_foot_'in controller;positions=[];rotations=[];weights=[]
  root_contact=byattr.get(('root_trans',3))
  if foot and root_contact is not None and root_contact['components'][0].sample(time)<=0:continue
  for goal in chain['targets']:
   name=names[goal['translation']];rotation=names.get(goal['rotation2'])if goal['rotation2']else name
   positions.append(world[name][0]);rotations.append(world[rotation][1]);contact=byattr.get((names.get(goal['contact']),3))if goal['contact']else byattr.get((name+'_a',3))
   weights.append(float(np.clip(contact['components'][0].sample(time),0,1))if contact else 1/len(chain['targets']))
  total=sum(weights)
  if total<=1e-10:continue
  normalized=[w/total for w in weights];wanted=sum(p*w for p,w in zip(positions,normalized));rotation=rotations[0];used=normalized[0]
  for q,w in zip(rotations[1:],normalized[1:]):
   if w>0:rotation=blend(rotation,q,w/(used+w));used+=w
  # ContactIk is the original animated positional influence. WeightIk is
  # not a second multiplier: these rally chains set it to0 while ContactIk
  # switches between model-space and mouth/prop targets.
  weight=1
  start,mid,end=(side+'_thigh',side+'_calf',side+'_foot')if foot else(side+'_upperarm',side+'_forearm',side+'_hand');pole=names.get(chain['twist'],side+('_foot_ikpole'if foot else'_hand_ikpole'))
  result=solve(rig,pose,start,mid,end,wanted,world[pole][0],rotation,min(1,total)*weight,rotation_weight=weight);result.update(resolved_rally_space=True,limb='foot'if foot else'hand',targets=[g['type']for g in chain['targets']]);results.append(result)
 METRICS.append(dict(source=anim['name'],time_ms=time,resolved_spaces=[r['targets']for r in results],max_source_ik_error_m=max([0]+[r['error']for r in results])));return pose,results
def physical_feet(src,tgt,sp):
 out,_=retarget(src,tgt,sp,feet=False);sw=src.world(sp);tw=tgt.world(out);lower=0
 for side in 'lr':
  arm='b__'+side.upper()+'_';a=tw[arm+'Thigh__'][0];b=tw[arm+'Calf__'][0];c=tw[arm+'Foot__'][0];goal=rotate(COORDINATES,sw[side+'_foot'][0]);length=np.linalg.norm(a-b)+np.linalg.norm(b-c);horizontal=np.linalg.norm((a-goal)[[0,2]]);vertical=math.sqrt(max(0,(length-1e-5)**2-horizontal**2));lower=max(lower,a[1]-goal[1]-vertical)
 if lower>0:
  p,q=out['b__ROOT_bind__'];p=p.copy();p[1]-=lower;out['b__ROOT_bind__']=(p,q)
 results=[]
 for side in 'lr':
  arm='b__'+side.upper()+'_';end=arm+'Foot__';wanted=tgt.world(out,(end,))[end][1];a=sw[side+'_thigh'][0];b=sw[side+'_calf'][0];c=sw[side+'_foot'][0];axis=unit(c-a);hint=b-a-axis*np.dot(b-a,axis)
  if np.linalg.norm(hint)<1e-9:hint=np.array([1.,0.,0.])
  results.append(solve(tgt,out,arm+'Thigh__',arm+'Calf__',end,rotate(COORDINATES,c),rotate(COORDINATES,b+unit(hint)*.5),wanted))
 return out,results
def main():
 OUT.mkdir(exist_ok=True);motion.A=A;motion.OUT=OUT;motion.CACHE={};motion.RESOURCES=[];motion.CLIPS=[];motion.CONVERSION_FINGERPRINT=sha(__file__)
 code=inspect.getsource(motion.body_clip).replace('source_pose(src,anim,','rally_pose(src,anim,').replace('retarget(src,tgt,sp)','physical_feet(src,tgt,sp)');motion.rally_pose=rally_pose;motion.physical_feet=physical_feet;exec(code,motion.__dict__)
 for suffix in ['start','loop1','loop2','loop3','stop']:motion.body_clip('a2o-megaphone-rally-'+suffix,'x')
 old=json.loads(Path('D:/TS3_Modding_Build/OFB/perk_interactions_0_33_4/scene/manifest.json').read_text(encoding='utf8'));prior={r['instance']:r for r in old['resources']};assert len(motion.RESOURCES)==5 and all(r['instance']in prior and r['sha256']!=prior[r['instance']]['sha256']for r in motion.RESOURCES)
 (OUT/'manifest.json').write_text(json.dumps(dict(version='0.33.6',resources=motion.RESOURCES,clips=motion.CLIPS,source_frame_metrics=METRICS,old_resources=[prior[r['instance']]for r in motion.RESOURCES],unchanged='object rig, mesh, grip pose and original graph/event timing',native_game_executed=False),indent=2),encoding='utf8');print('Rally:5 original body clips; resolved mouth/prop IK and source knee planes;',len(METRICS),'frames.')
if __name__=='__main__':main()
