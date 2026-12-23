"""Frame-by-frame jitter of TS3 CLIPs as the engine would sample them.

Per clip, on the real rig, every frame (30 Hz):
 - quaternion sign flips between consecutive stored keys of a bone (the
   engine interpolates through the long arc -> a visible spin/jump);
 - joint jerk: magnitude of the second difference of world positions of
   hands, elbows, head, pelvis, feet (m/frame^2), 95th percentile and max;
 - angular jerk of bone rotations (deg/frame^2).
usage: measure_clip_jitter_0367.py file.clip ...
"""
import sys,json,math
from pathlib import Path
T=Path(__file__).resolve().parent;sys.path.insert(0,str(T))
import numpy as np
from clip_verify import read_clip
from animation_retarget import target_skeleton
from s3py.helpers import FNV32
RIG={'a':target_skeleton('auRig.rig'),'c':target_skeleton('cuRig.rig')}
WATCH=['b__L_Hand__','b__R_Hand__','b__L_Forearm__','b__R_Forearm__','b__Head__','b__Pelvis__','b__L_Foot__','b__R_Foot__']
def frames(c):return max(1,int(c.get('frames')or max((k[-1][0]for k in c['curves'].values()),default=1)))
def posed(sk,c,frame):
 # Linear interpolation between keys, as a renderer would sample sub-keys.
 pose=sk.bind()
 for n in sk.names:
  p,q=pose[n]
  for kind in (1,2):
   keys=c['curves'].get((FNV32.hash(n),kind))
   if not keys:continue
   prev=keys[0]
   for k in keys:
    if k[0]>frame:break
    prev=k
   nxt=next((k for k in keys if k[0]>frame),prev)
   a=np.array(prev[1],float);b=np.array(nxt[1],float);t=0. if nxt[0]==prev[0] else (frame-prev[0])/(nxt[0]-prev[0])
   if kind==2:v=(1-t)*a+t*b;v=v/np.linalg.norm(v);q=v   # raw lerp: a sign flip shows as a collapse
   else:p=(1-t)*a+t*b
  pose[n]=(p,q)
 return sk.world(pose)
def flips(c):
 n=0;bones=0
 for (h,kind),keys in c['curves'].items():
  if kind!=2:continue
  f=sum(1 for a,b in zip(keys,keys[1:]) if np.dot(a[1],b[1])<0)
  if f:bones+=1;n+=f
 return n,bones
def measure(path):
 c=read_clip(Path(path).read_bytes());age='c' if Path(path).name.startswith('c_') else 'a';sk=RIG[age];nf=frames(c)
 W=[posed(sk,c,f) for f in range(nf)]
 jerk=[];ang=[]
 for i in range(1,nf-1):
  for b in WATCH:
   d2=W[i+1][b][0]-2*W[i][b][0]+W[i-1][b][0];jerk.append(float(np.linalg.norm(d2)))
   q0,q1,q2=W[i-1][b][1],W[i][b][1],W[i+1][b][1]
   a1=2*math.degrees(math.acos(min(1,abs(float(np.dot(q0,q1))))));a2=2*math.degrees(math.acos(min(1,abs(float(np.dot(q1,q2))))))
   ang.append(abs(a2-a1))
 f,b=flips(c);jerk=np.array(jerk) if jerk else np.zeros(1);ang=np.array(ang) if ang else np.zeros(1)
 keys=sum(len(k) for k in c['curves'].values())
 return dict(clip=Path(path).name,frames=nf,keys=keys,sign_flips=f,flip_bones=b,jerk_p95_mm=round(1000*float(np.percentile(jerk,95)),2),jerk_max_mm=round(1000*float(jerk.max()),1),ang_p95_deg=round(float(np.percentile(ang,95)),2),ang_max_deg=round(float(ang.max()),1))
if __name__=='__main__':
 for a in sys.argv[1:]:
  r=measure(a);print('%-64s fr=%3d keys=%5d flips=%3d(%2d bones) jerk95=%5.2fmm max=%6.1fmm ang95=%5.2f max=%6.1f'%(r['clip'][:64],r['frames'],r['keys'],r['sign_flips'],r['flip_bones'],r['jerk_p95_mm'],r['jerk_max_mm'],r['ang_p95_deg'],r['ang_max_deg']))
