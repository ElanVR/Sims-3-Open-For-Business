"""Compare a modified CLIP against the shipped one, frame by frame: jitter of
both (measure_clip_jitter_0367) and how far hands/head/feet/pelvis move from
the shipped pose (max and p95, cm). usage: compare_clip_motion_0367.py old new ..."""
import sys
from pathlib import Path
T=Path(__file__).resolve().parent;sys.path.insert(0,str(T))
import numpy as np
import measure_clip_jitter_0367 as mj
from clip_verify import read_clip
JOINTS=['b__L_Hand__','b__R_Hand__','b__Head__','b__Pelvis__','b__L_Foot__','b__R_Foot__']
def compare(old,new):
 a=read_clip(Path(old).read_bytes());b=read_clip(Path(new).read_bytes());age='c' if Path(old).name.startswith('c_') else 'a';sk=mj.RIG[age]
 n=min(mj.frames(a),mj.frames(b));d=[]
 for f in range(n):
  wa=mj.posed(sk,a,f);wb=mj.posed(sk,b,f);d.append(max(float(np.linalg.norm(wa[j][0]-wb[j][0]))for j in JOINTS))
 ja=mj.measure(old);jb=mj.measure(new)
 return dict(clip=Path(old).name,old=ja,new=jb,dev_max_cm=round(100*max(d),2),dev_p95_cm=round(100*float(np.percentile(d,95)),2))
if __name__=='__main__':
 args=sys.argv[1:]
 for o,nw in zip(args[::2],args[1::2]):
  r=compare(o,nw);print('%-58s jerk95 %6.2f->%6.2f mm  ang95 %5.2f->%5.2f deg  angmax %5.1f->%5.1f  dev p95 %.2f max %.2f cm'%(r['clip'][:58],r['old']['jerk_p95_mm'],r['new']['jerk_p95_mm'],r['old']['ang_p95_deg'],r['new']['ang_p95_deg'],r['old']['ang_max_deg'],r['new']['ang_max_deg'],r['dev_p95_cm'],r['dev_max_cm']))
