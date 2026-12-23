"""0.37.2: lemonade stand choreography as in TS2 (supersedes fix_lemonade_seat_0372).

Seen in game (0.37.1 bench, user review):
1. Seated operator sat sideways: the TS2 seated clips (makeLemonade,
   buyLemonade-seller, cleanUp-seated, smash-smashee) are authored in the
   crate slot rotated +90 degrees (getIN end == makeLemonade start, < 3 cm).
2. Hands did not follow the pitcher/lemon/sugar while making, nor the cup to
   the mouth while drinking: every target of a TS2 arm chain names the same
   control bone and the 0.37.0 converter kept only the last one
   (tools/ik_targets_0372.py evaluates each target on its own goal bone).
3. Between phases the operator stood up beside the stand (his routing slot)
   and snapped back to the seat at the next clip: a 'Seated' state (TS2 seated
   neutral pose = getIN end = makeLemonade start) is looped while he waits.
4. The bought cup was attached to the hand slot without its TS2 grip
   (snapObjectPose o2a-lemonadeStand-rhCup-pose on R_Hand_grip): a 'cup' prop
   root plays that pose in the Sell states (from event 102) and in Sip/Icky.

Every lemonade clip is rebuilt with the 0.37.0 converter (same keys, timing,
events and graph structure); the three lemonade graph pairs gain the states/roots
above. Output: D:/TS3_Modding_Build/OFB/massage_fixes_0_37_2/animations (the
0.37.0 staging is only read). Unchanged clips are not shipped again.
"""
from pathlib import Path
import sys,json,hashlib,concurrent.futures
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B/'tools'),str(B)]
import numpy as np
import build_massage_lemonade_animations_0370 as m
from ik_targets_0372 import pose_at_targets
OLD_SEAT=('bone','slot_crate_std_0');SEAT=('bone_rz','slot_crate_std_0',90)
BASE=m.OUT;OUT=Path('D:/TS3_Modding_Build/OFB/massage_fixes_0_37_2/animations')
CUP=('glasswarePlasticCupLemonade','o2a-lemonadeStand-rhCup-pose','r_hand_grip')
SEATED_MS=1500
def sha(p):return hashlib.sha256(Path(p).read_bytes()).hexdigest()
def patch():
 m.pose_at=pose_at_targets;m.SEAT=SEAT;m.OUT=OUT
def job(j):
 patch();return m.run(j)
def scenes():
 patch();sc=m.lemonade_scenes()
 for age in'ac':
  A_=age;tag='Child'if age=='c'else'Adult'
  g='ElanvrOFBLemonadeStand'+tag;st=sc[g]
  # 3. seated neutral pose while waiting (hold at t=0 of makeLemonade = end of getIN).
  st['Seated']={'x':('body',(f'{A_}_elanvrOFB0372_{g[8:]}_Seated_x',f'{age}2o-lemonadeStand-makeLemonade',age,'x','stand',SEAT,m.E,'Seated',SEATED_MS,None,None,0))}
  # 4. the buyer's cup in the sellee's right hand (age of the buyer).
  for buyer,btag in[('a','Adult'),('c','Child')]:
   phase='Sell'+btag;d=st[phase]['x'][1][8]
   st[phase]['cup']=('prop',(f'{buyer}2o_elanvrOFB0372_{g[8:]}_{phase}_cup',CUP[0],CUP[1],'cup',phase,CUP[2],buyer,d))
  g='ElanvrOFBLemonadeDrink'+tag
  for phase,roots in sc[g].items():
   d=roots['x'][1][8];roots['cup']=('prop',(f'{A_}2o_elanvrOFB0372_{g[8:]}_{phase}_cup',CUP[0],CUP[1],'cup',phase,CUP[2],age,d))
 return sc
def seated_pose(name,anchor,t):
 w=m.actor_world(name,'a',m.anchor_of('stand',anchor),t,{});return w['pelvis'][0],w['l_foot'][0],w['r_foot'][0]
def reach(name,oname,checks):
 """TS2-space hand-to-goal distance at the contact times, with the corrected IK."""
 import copy
 from animation_retarget import rotate,multiply,inverse,unit,source_pose,Skeleton
 from build_business_scenes_0340 import dynamic
 from build_clothing_animations import high_hash
 sim=copy.deepcopy(m.anim(name));src=dynamic(sim,name[0]);sk=m.skel('lemonadeStand');oa=m.anim(oname);lookup={high_hash(n):n for n in sk.names}
 ap,aq=m.anchor_of('stand',SEAT);external=[]
 for chain in sim['targets'][0]['ik']:
  for g in chain['targets']:
   if g['type']==2:n=lookup[g['bone']];alias='ext:'+n;external.append((alias,n));g['type']=1;g['bone']=high_hash(alias)
 out=[];mem={}
 for t,hand,bone in checks:
  bones=dict(src.bones);op,_=source_pose(sk,oa,min(t,oa['duration_ms']),False);ow=sk.world(op)
  for alias,n in external:wp,wq=ow[n];bones[alias]=dict(p=rotate(inverse(aq),wp-ap),q=unit(multiply(inverse(aq),wq)),parent=None)
  act=Skeleton(bones);sp,_=pose_at_targets(act,sim,t,None,mem)
  for r in[k for k,b in act.bones.items()if b['parent']is None]:p,q=sp[r];sp[r]=(ap+rotate(aq,p),unit(multiply(aq,q)))
  out.append(dict(t=t,hand=hand,goal=bone,distance_m=float(np.linalg.norm(act.world(sp)[hand][0]-ow[bone][0]))))
 return out
def main():
 patch()
 # 1. seat contract with the corrected IK.
 a=m.anim('a2o-lemonadeStand-getIN');end=seated_pose('a2o-lemonadeStand-getIN',m.E,a['duration_ms'])
 new=seated_pose('a2o-lemonadeStand-makeLemonade',SEAT,0);old=seated_pose('a2o-lemonadeStand-makeLemonade',OLD_SEAT,0)
 gap=lambda x:max(float(np.linalg.norm(p-q))for p,q in zip(end,x))
 assert gap(new)<0.03,('rotated seat does not continue getIN',gap(new));assert gap(old)>0.3,'old seat unexpectedly matched'
 # 2. hands reach the props at the TS2 contact times (lemon squeeze, sugar, pitcher pour).
 contacts=reach('a2o-lemonadeStand-makeLemonade','o2a-lemonadeStand-makeLemonade',[(2000,'l_hand','lemon_rot'),(7000,'l_hand','sugar_rot'),(15000,'r_hand','pitcher_rot'),(16000,'r_hand','pitcher_rot')])
 assert all(c['distance_m']<0.12 for c in contacts),contacts
 sc=scenes();jobs={}
 for g,states in sc.items():
  for s,roots in states.items():
   for role,j in roots.items():jobs[j[1][0]]=j
 base=json.loads((BASE/'manifest.json').read_text(encoding='utf8'));prev={(r['type'],r['group'],r['instance']):r for r in base['resources']}
 OUT.mkdir(parents=True,exist_ok=True);done={}
 with concurrent.futures.ProcessPoolExecutor(max_workers=6,initializer=patch)as pool:
  for r in pool.map(job,list(jobs.values())):
   done[r['name']]=r;print(r['name'],r['frames'],('hand %.3f'%r['max_hand_error_m'])if'max_hand_error_m'in r else'',flush=True)
 graphs=[]
 for g,states in sc.items():graphs.append(m.graph(g,{s:{a:done[j[1][0]]for a,j in roots.items()}for s,roots in states.items()}))
 rows=[];same=[]
 for r in list(done.values())+graphs:
  key=(r['type'],r['group'],r['instance']);before=prev.get(key)
  if before is not None and before['sha256']==r['sha256']:same.append(r['name']);(OUT/r['file']).unlink();continue
  r=dict(r);r['replaces_sha256']=before['sha256']if before else None;rows.append(r)
 for t in('Adult','Child'):
  for g in('ElanvrOFBLemonadeStand'+t,'ElanvrOFBLemonadeDrink'+t):assert any(x['name']==g for x in rows),g+' graph unchanged'
 seated={r['name']:r for r in rows if'_Seated_x'in r['name']}
 assert len(seated)==2 and all(r['hold_ms']==0 and r['events_added']==[49000,m.marker('Seated',0)]for r in seated.values()),seated
 # Marker contract: every body clip of a lemonade state ends with its phase marker.
 for r in rows:
  if r.get('role')in('x','y')and not r.get('prop')and not r.get('object'):assert m.marker(r['phase'],{'x':0,'y':1}[r['role']])in r['events_added'],r['name']
 m.dump(OUT/'manifest.json',dict(version='0.37.2',resources=rows,unchanged=same,anchor_before=list(OLD_SEAT),anchor_after=list(SEAT),ik='tools/ik_targets_0372.py (shared control bones per target)',
  contract=dict(getIN_end=[list(map(float,v))for v in end],makeLemonade_start=[list(map(float,v))for v in new],gap_m=gap(new),old_gap_m=gap(old)),contacts=contacts,seated_ms=SEATED_MS,cup_pose=list(CUP),native_game_executed=False))
 print('PASS lemonade clips',len(rows),'(replaced',sum(1 for r in rows if r['replaces_sha256']),'added',sum(1 for r in rows if not r['replaces_sha256']),'unchanged',len(same),')','gap %.4f'%gap(new),[round(c['distance_m'],3)for c in contacts])
if __name__=='__main__':main()
