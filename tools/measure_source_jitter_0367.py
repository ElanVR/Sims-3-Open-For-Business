"""Jitter of the ORIGINAL TS2 ANIM (its own FK + authored IK on the TS2
skeleton, mapped to TS3 axes and scaled to TS3 height), with the same joints
and statistics as measure_clip_jitter_0367. Clip jitter above this is added
by a conversion. usage: measure_source_jitter_0367.py source[,peer] ..."""
import sys,math
from pathlib import Path
T=Path(__file__).resolve().parent;sys.path.insert(0,str(T))
import numpy as np
import build_business_scenes_0340 as body
from animation_retarget import COORDINATES,rotate,target_skeleton
from social_motion_source_0338 import read_anim
import reconvert_restaurant_scenes_0367 as rc
MAP={'l_hand':0,'r_hand':0,'l_forearm':0,'r_forearm':0,'head':0,'pelvis':0,'l_foot':0,'r_foot':0}
def measure(source,peer=None):
 d=rc.source_dir(source);body.A=d;anim=read_anim(d/(source+'_anim.bin'));age='c' if source.startswith('c') else 'a';src=body.dynamic(anim,age)
 peerinfo=None
 if peer:pa=read_anim(rc.source_dir(peer)/(peer+'_anim.bin'));peerinfo=(body.dynamic(pa,'c' if peer.startswith('c') else 'a'),pa)
 tgt=target_skeleton('cuRig.rig' if age=='c' else 'auRig.rig');sb=src.world(src.bind());tb=tgt.world(tgt.bind());ratio=tb['b__Head__'][0][1]/rotate(COORDINATES,sb['head'][0])[1]
 n=math.ceil(anim['duration_ms']*.03)+1;memory={};W=[]
 for f in range(n):
  t=min(anim['duration_ms'],int(f*1000/30+1/6));sp,_=body.pose_at(src,anim,t,peerinfo,memory);sw=src.world(sp)
  W.append({k:rotate(COORDINATES,sw[k][0])*ratio for k in MAP if k in sw})
 jerk=[float(np.linalg.norm(W[i+1][k]-2*W[i][k]+W[i-1][k])) for i in range(1,n-1) for k in W[0]]
 jerk=np.array(jerk) if jerk else np.zeros(1)
 return dict(source=source,frames=n,jerk_p95_mm=round(1000*float(np.percentile(jerk,95)),2),jerk_max_mm=round(1000*float(jerk.max()),1))
if __name__=='__main__':
 for a in sys.argv[1:]:
  s,_,p=a.partition(',');r=measure(s,p or None);print('%-52s fr=%3d source jerk95=%6.2fmm max=%6.1fmm'%(s,r['frames'],r['jerk_p95_mm'],r['jerk_max_mm']))
