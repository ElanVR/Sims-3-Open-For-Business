"""0.37.2: seated lemonade operator facing the counter, as in TS2.

Seen in game (0.37.1): while making/selling/cleaning the operator sat sideways
on the end of the counter. The TS2 seated clips (makeLemonade,
buyLemonade-seller, cleanUp-seated, smash-smashee) are authored in a frame
rotated +90 degrees about Z from slot_crate_std_0 (the frame of
route_crate_std_0_e): with that rotation the first frame of makeLemonade is
exactly the last frame of getIN (pelvis (0,-0.032,0.707), feet towards the
customer), while 0.37.0 anchored them in the unrotated slot frame.

Only the anchor of those clips changes (slot position + Rz 90); their TS3
origin (RoutingSlot_0), timing, events and graph are unchanged, so the clip
instances and the jazz graphs keep their keys. Converted in-process with the
0.37.0 converter; output to D:/TS3_Modding_Build/OFB/massage_fixes_0_37_2/
animations (the 0.37.0 staging is only read).
"""
from pathlib import Path
import sys,json,hashlib
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B/'tools'),str(B)]
import numpy as np
import build_massage_lemonade_animations_0370 as m
from animation_retarget import rotate
OLD=('bone','slot_crate_std_0');NEW=('bone_rz','slot_crate_std_0',90)
BASE=m.OUT;OUT=Path('D:/TS3_Modding_Build/OFB/massage_fixes_0_37_2/animations')
def sha(p):return hashlib.sha256(Path(p).read_bytes()).hexdigest()
def seated_pose(name,anchor,t):
 w=m.actor_world(name,'a',m.anchor_of('stand',anchor),t,{});return w['pelvis'][0],w['l_foot'][0],w['r_foot'][0]
def main():
 # The measured contract: getIN end == makeLemonade start only with the rotated anchor.
 a=m.anim('a2o-lemonadeStand-getIN');end=seated_pose('a2o-lemonadeStand-getIN',m.E,a['duration_ms'])
 new=seated_pose('a2o-lemonadeStand-makeLemonade',NEW,0);old=seated_pose('a2o-lemonadeStand-makeLemonade',OLD,0)
 gap=lambda x:max(float(np.linalg.norm(p-q))for p,q in zip(end,x))
 assert gap(new)<0.03,('rotated seat does not continue getIN',gap(new));assert gap(old)>0.3,'old seat unexpectedly matched'
 base={r['name']:r for r in json.loads((BASE/'manifest.json').read_text(encoding='utf8'))['resources']}
 m.SEAT=NEW;scenes=m.lemonade_scenes();jobs={}
 for g,states in scenes.items():
  for s,roots in states.items():
   for role,(kind,task)in roots.items():
    if kind=='body'and task[5]==NEW:jobs[task[0]]=(kind,task)
 assert jobs,'no seated clip found'
 OUT.mkdir(parents=True,exist_ok=True);m.OUT=OUT;rows=[]
 for name,job in sorted(jobs.items()):
  old_row=base[name];r=m.run(job);assert(r['type'],r['group'],r['instance'])==(old_row['type'],old_row['group'],old_row['instance']),name
  assert r['frames']==old_row['frames'],name;assert r['sha256']!=old_row['sha256'],name+' unchanged'
  r['replaces_sha256']=old_row['sha256'];r['previous_max_hand_error_m']=old_row.get('max_hand_error_m');rows.append(r)
  print(name,'frames',r['frames'],'hand %.3f (was %.3f)'%(r['max_hand_error_m'],old_row.get('max_hand_error_m',float('nan'))),'foot %.3f'%r['max_foot_error_m'],flush=True)
 m.dump(OUT/'manifest.json',dict(version='0.37.2',resources=rows,anchor_before=list(OLD),anchor_after=list(NEW),
  contract=dict(getIN_end=[list(map(float,v))for v in end],makeLemonade_start=[list(map(float,v))for v in new],gap_m=gap(new),old_gap_m=gap(old)),native_game_executed=False))
 print('PASS seated clips',len(rows),'gap %.4f m (was %.3f m)'%(gap(new),gap(old)))
if __name__=='__main__':main()
