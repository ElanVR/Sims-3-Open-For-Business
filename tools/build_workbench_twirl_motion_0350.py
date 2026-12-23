"""Original child/toddler Twirl choreography in both authored route frames.

Private staging only. Uses corrected 0.33.8 curves and explicit object IK;
never substitutes an adult skeleton for a toddler or reruns old exporters.
"""
from pathlib import Path
import sys,math,json,copy,io,hashlib,concurrent.futures
import numpy as np
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B/'tools'),str(B)]
from animation_retarget import *
from social_motion_source_0338 import read_anim
from build_business_scenes_0340 import pose_at
from build_business_animations import make_clip
from build_clothing_animations import high_hash
from build_trade_objects import skeleton
from research_workbenches_0350 import O,dump
import build_workbench_objects_0350 as objects
import build_workbench_animations_0350 as motion
import build_workbench_servo_motion_0350 as graphs
OUT=O/'toy_motion';A=O/'research/animations'
PHASES={'Start':'spin-start01','Mount':'spin-start02','Slow':'spin-loopSlow','Medium1':'spin-loopMed01','Medium2':'spin-loopMed02','Fast1':'spin-loopFast01','Fast2':'spin-loopFast02','Stop':'spin-stop','Fail':'spin-stopFail','Success':'spin-stopSuccess','VomitStart':'throwup-start','VomitLoop':'throwup-loop','VomitStop':'throwup-stop'}
def sha(p):return hashlib.sha256(Path(p).read_bytes()).hexdigest()
def dynamic(anim,age):
 s=source_skeleton(str(O/'research/toddler/puSkel_controls.cres')if age=='p'else'cuSkel_controls.cres');bones=dict(s.bones)
 for c in anim['targets'][0]['channels']:
  n=c['name']
  if n not in bones and c['attribute']in(0,1):bones[n]=dict(p=np.zeros(3),q=IDENTITY.copy(),parent=n[:-3]if n.endswith('rot')else None)
 return Skeleton(bones)
def opposite(n):return('r_'+n[2:]if n.startswith('l_')else'l_'+n[2:]if n.startswith('r_')else n)
def reflect(q):return np.array([q[0],-q[1],-q[2],q[3]])
def mirror(s,pose):
 # Mirror in the actor's frame. Rest-frame correction preserves the source
 # left/right joint axes; merely negating Euler components deforms limbs.
 w=s.world(pose);rest=s.world(s.bind());out={};world={}
 for n in s.names:
  other=opposite(n);other=other if other in w else n;p,q=w[other];p=p*np.array([-1.,1.,1.]);q=unit(multiply(reflect(multiply(q,inverse(rest[other][1]))),rest[n][1]));world[n]=(p,q)
 for n in s.names:
  p,q=world[n];parent=s.bones[n]['parent']
  if parent:pp,pq=world[parent];p=rotate(inverse(pq),p-pp);q=unit(multiply(inverse(pq),q))
  out[n]=(p,q)
 return out
def convert(task):
 age,side,phase=task;source=age+'2o-twirlNWobble-'+PHASES[phase];bodyfile=A/(source+'_anim.bin');assert bodyfile.exists(),source
 suffix=PHASES[phase];normal='o2'+age+'-twirlNWobble-'+suffix;normalfile=A/(normal+'_anim.bin');objectname=normal
 if side and phase in['Mount','Slow','Medium1','Medium2','Fast1','Fast2','Stop']:objectname+='-reverse'
 actualfile=A/(objectname+'_anim.bin');has_object=actualfile.exists()and not phase.startswith('Vomit')
 if has_object:assert normalfile.exists(),normal
 fingerprint=sha(__file__)+sha(B/'tools/social_motion_source_0338.py')+sha(bodyfile)
 prefix=age+'_elanvrOFB0350_Twirl'+str(side)+'_'+phase;meta=OUT/(prefix+'.json')
 if meta.exists():
  prior=json.loads(meta.read_text(encoding='utf8'))
  if prior['fingerprint']==fingerprint and all((OUT/r['file']).exists()and sha(OUT/r['file'])==r['sha256']for r in prior['resources']):return prior
 obj,_=skeleton(objects.BY['twirlandwobble_cres']);op,oq=obj.world(obj.bind())['slot_route_'+str(side)+'_n'];referencep,referenceq=obj.world(obj.bind())['slot_route_0_n'];sim=read_anim(bodyfile);src=dynamic(sim,age);target=target_skeleton(str(O/'research/toddler/puRig.rig')if age=='p'else'cuRig.rig');ob=read_anim(actualfile)if has_object else None;normalanim=read_anim(normalfile)if has_object else None;originalik=copy.deepcopy(sim['targets'][0]['ik']);hashes={high_hash(n):n for n in obj.names};external=[]
 for c in sim['targets'][0]['ik']:
  for g in c['targets']:
   if g['type']==2:
    assert normalanim is not None,(source,'object IK without an object phase');bone=hashes[g['bone']];alias='twirl:'+bone;external.append((alias,bone));g['type']=1;g['bone']=high_hash(alias)
 source_hashes={high_hash(n):n for n in src.names};active_limbs={source_hashes[c['begin']]for c in originalik};foot_ik=any(n.endswith('_thigh')for n in active_limbs)
 duration=max(sim['duration_ms'],ob['duration_ms']if ob else 0);count=max(2,math.ceil(duration*.03)+1);keep=set(mapping().values())
 for sideletter in'LR':keep.update(f'b__{sideletter}_{finger}{i}__'for finger in['Ring','Mid','Pinky','Index']for i in range(3))
 bodies=[];products=[];memory={};max_hand=0.;max_foot=0.;endpoints=[]
 for frame in range(count):
  time=min(duration,int(frame*1000/30+1/6));bones=dict(src.bones)
  if normalanim:
   refpose,_=source_pose(obj,normalanim,min(time,normalanim['duration_ms']),False);refworld=obj.world(refpose)
   for alias,bone in external:
    p,q=refworld[bone];bones[alias]=dict(p=rotate(inverse(referenceq),p-referencep),q=unit(multiply(inverse(referenceq),q)),parent=None)
  active=Skeleton(bones);sp,_=pose_at(active,sim,min(time,sim['duration_ms']),None,memory)
  if side:sp=mirror(active,sp)
  for root in[n for n,b in active.bones.items()if b['parent']is None]:p,q=sp[root];sp[root]=(op+rotate(oq,p),unit(multiply(oq,q)))
  # Seated loops animate legs with FK in BOTH age groups. A child CRES has
  # dormant foot-controller joints even when the clip does not use them;
  # their existence must not pin dangling feet to those bind-pose goals.
  tp,feet=retarget(active,target,sp,feet=foot_ik);sw=active.world(sp)
  for letter in'lr':
   limb=('r_'if side and letter=='l'else'l_'if side and letter=='r'else letter+'_')+'upperarm'
   if limb not in active_limbs:continue
   stem='b__'+letter.upper()+'_';end=stem+'Hand__';rotation=target.world(tp,(end,))[end][1];shoulder,elbow,hand=(sw[letter+'_'+n][0]for n in['upperarm','forearm','hand']);axis=unit(hand-shoulder);pole=elbow-shoulder-axis*np.dot(elbow-shoulder,axis)
   if np.linalg.norm(pole)<1e-7:pole=sw[letter+'_hand_ikpole'][0]-elbow
   result=solve(target,tp,stem+'UpperArm__',stem+'Forearm__',end,rotate(COORDINATES,hand),rotate(COORDINATES,elbow+unit(pole)*.5),rotation);max_hand=max(max_hand,result['error'])
  max_foot=max([max_foot]+[r['error']for r in feet]);np_=rotate(COORDINATES,op);nq=unit(multiply(multiply(COORDINATES,oq),inverse(COORDINATES)));p,q=tp['b__ROOT_bind__'];tp['b__ROOT_bind__']=(rotate(inverse(nq),p-np_),unit(multiply(inverse(nq),q)));bodies.append({n:tp[n]for n in target.names if n in keep})
  if ob:
   pose,_=source_pose(obj,ob,min(time,ob['duration_ms']),False);converted={n:(rotate(COORDINATES,p),unit(multiply(multiply(COORDINATES,q),inverse(COORDINATES))))for n,(p,q)in pose.items()};converted['OFB_attachment']=(np.zeros(3),IDENTITY.copy());products.append(converted)
  if frame in[0,count-1]:endpoints.append({n:list(sw[n][0])for n in['root_rot','pelvis','l_hand','r_hand','l_foot','r_foot']})
 rows=[];motion.OUT=OUT;name=prefix;key,raw=make_clip(name,target,bodies,actor='x');raw=graphs.jazz.add_clip_events(raw,sim);rows.append(motion.save(name,raw,dict(source=source,source_age=age,target_age=age,source_sha256=sha(bodyfile),frames=count,phase=phase,side=side,duration_ms=duration,max_hand_error_m=max_hand,max_foot_error_m=max_foot,active_ik_limbs=sorted(active_limbs),foot_contact_mode='IK'if foot_ik else'FK',original_ik=originalik,endpoints=endpoints)))
 if ob:
  name='a2o_'+prefix;key,raw=make_clip(name,None,products,positions=True,actor='product');raw=graphs.jazz.add_clip_events(raw,ob);rows.append(motion.save(name,raw,dict(source=objectname,source_sha256=sha(actualfile),frames=count,phase=phase,side=side,duration_ms=duration)))
 result=dict(fingerprint=fingerprint,age=age,side=side,phase=phase,resources=rows);dump(meta,result);print(prefix,count,'frames',flush=True);return result
def main():
 OUT.mkdir(exist_ok=True);tasks=[(age,side,phase)for age in['c','p']for side in[0,1]for phase in PHASES if (A/(age+'2o-twirlNWobble-'+PHASES[phase]+'_anim.bin')).exists()]
 with concurrent.futures.ProcessPoolExecutor(max_workers=2)as pool:results=list(pool.map(convert,tasks))
 rows=[];graphs.OUT=OUT
 for age in['c','p']:
  for side in[0,1]:
   states={}
   for r in results:
    if(r['age'],r['side'])!=(age,side):continue
    rows.extend(r['resources']);state={('x'if i==0 else'product'):resource for i,resource in enumerate(r['resources'])};states[r['phase']]=state
    if r['phase']in['Slow','VomitLoop']:states[r['phase']+'2']=dict(state)
   rows.append(graphs.graph('ElanvrOFB0350Twirl_'+age+str(side),states,['x','product']))
 dump(OUT/'manifest.json',dict(version='0.35.0',resources=rows,native_game_executed=False,original_routing='TS2 SLOT 7FC9CFF0:80, alternative joints 0/1',primary_mirror_schema='PJSE BhavOperandWizAnimate, flip flag in Temp3',limitations=['Skeletal choreography only; no original audio/facial morphs.','Native rendering and routing have not been executed.']))
 print('Original Twirl motion:',len(rows),'resources')
if __name__=='__main__':main()
