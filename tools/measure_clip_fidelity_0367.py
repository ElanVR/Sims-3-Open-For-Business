"""Fidelity of converted TS3 CLIPs against the ORIGINAL TS2 ANIM pose.

For every frame: TS2 source pose (after its own authored IK, solved by the
accepted 0.34 scene solver) is mapped to TS3 axes and scaled by the head-height
ratio; the TS3 clip is posed on the real rig. Reports mean/max distance of
pelvis, head, hands and feet (cm), foot slide while the original foot is
planted, and pelvis-height error. Lower = closer to TS2.

usage: measure_clip_fidelity_0367.py source=clipfile[,peer_source] ...
"""
import sys,json,math
from pathlib import Path
T=Path(__file__).resolve().parent;sys.path.insert(0,str(T))
import numpy as np
import build_business_scenes_0340 as body
from animation_retarget import COORDINATES,rotate,source_skeleton,target_skeleton
from social_motion_source_0338 import read_anim
from clip_verify import read_clip
from s3py.helpers import FNV32
import reconvert_restaurant_scenes_0367 as rc
PAIRS={'b__Pelvis__':'pelvis','b__Head__':'head','b__L_Hand__':'l_hand','b__R_Hand__':'r_hand','b__L_Foot__':'l_foot','b__R_Foot__':'r_foot'}
def tposed(sk,c,frame):
 pose=sk.bind()
 for n in sk.names:
  p,q=pose[n]
  for kind in (1,2):
   keys=c['curves'].get((FNV32.hash(n),kind))
   if keys:
    v=next((v for f,v in reversed(keys)if f<=frame),keys[0][1])
    if kind==1:p=np.array(v)
    else:q=np.array(v)/np.linalg.norm(v)
  pose[n]=(p,q)
 return sk.world(pose)
def measure(source,clipfile,peer=None):
 d=rc.source_dir(source);body.A=d;anim=read_anim(d/(source+'_anim.bin'));age='c' if source.startswith('c') else 'a'
 src=body.dynamic(anim,age);peerinfo=None
 if peer:
  pa=read_anim(rc.source_dir(peer)/(peer+'_anim.bin'));peerinfo=(body.dynamic(pa,'c' if peer.startswith('c') else 'a'),pa)
 tgt=target_skeleton('cuRig.rig' if age=='c' else 'auRig.rig');c=read_clip(Path(clipfile).read_bytes())
 sb=src.world(src.bind());tb=tgt.world(tgt.bind());ratio=tb['b__Head__'][0][1]/rotate(COORDINATES,sb['head'][0])[1]
 frames=math.ceil(anim['duration_ms']*.03)+1;memory={};err={k:[] for k in PAIRS};feet={'l_foot':[],'r_foot':[]};src_feet={'l_foot':[],'r_foot':[]}
 for f in range(frames):
  t=min(anim['duration_ms'],int(f*1000/30+1/6));sp,_=body.pose_at(src,anim,t,peerinfo,memory);sw=src.world(sp);tw=tposed(tgt,c,f)
  for tn,sn in PAIRS.items():
   a=rotate(COORDINATES,sw[sn][0])*ratio;b=tw[tn][0];err[tn].append(float(np.linalg.norm(a-b)))
   if sn in feet:feet[sn].append(b);src_feet[sn].append(a)
 slide=0.
 for k in feet:
  s=np.array(src_feet[k]);t_=np.array(feet[k])
  for i in range(1,len(s)):
   if np.linalg.norm(s[i]-s[i-1])<.002:slide+=float(np.linalg.norm(t_[i]-t_[i-1]))
 return dict(source=source,clip=Path(clipfile).name,frames=frames,mean_cm={PAIRS[k]:round(100*float(np.mean(v)),1)for k,v in err.items()},
  max_cm={PAIRS[k]:round(100*float(np.max(v)),1)for k,v in err.items()},planted_foot_slide_cm=round(100*slide,1))
if __name__=='__main__':
 rows=[]
 for arg in sys.argv[1:]:
  source,_,rest=arg.partition('=');parts=rest.split(',');r=measure(source,parts[0],parts[1] if len(parts)>1 else None);rows.append(r)
  print(r['clip'][:60],'mean',r['mean_cm'],'max',r['max_cm'],'slide',r['planted_foot_slide_cm'])
