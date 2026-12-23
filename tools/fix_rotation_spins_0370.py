"""0.36.10: remove long-way-around rotation spins from finished TS3 CLIPs.

In game (video 2026-12-02 00-16-29 and the podium photo) the podium menu hand
turned a full circle while the Sim takes the menu: in
a_elanvrOFB_podium_browse_menu_general_begin_x the right hand travels ~297 deg
in 7 frames to reach an orientation only 71 deg away (the TS2 source turns the
hand at most 4 deg/frame). The same long-way spins exist in other restaurant
clips (host seat gesture, cook, serve, tray droppee).

Per orientation track: a window [a,b] (at most MAXWIN frames) is a spin when
the same-direction turn (vector sum of the per-frame rotations) exceeds SPIN deg
and the direct a->b rotation by more than EXCESS deg, around a step > STEP deg. The window (padded by one frame) is
replaced with the shortest-path slerp between its endpoints using smoothstep
timing; every other track, frame, event and the actor are byte-for-byte kept.
usage: fix_rotation_spins_0370.py OUTDIR in1.clip [in2.clip ...]
"""
import sys,io,json,math,hashlib
from pathlib import Path
T=Path(__file__).resolve().parent;sys.path.insert(0,str(T))
import numpy as np
import animation_retarget  # noqa: puts s3py on the path
from animation_retarget import target_skeleton
from s3py.helpers import FNV32
from s3py.animation import ClipResource
MAXWIN=14;EXCESS=90.;STEP=25.;SPIN=150.
NAMES={}
for rig in ('auRig.rig','cuRig.rig'):
 for n in target_skeleton(rig).names:NAMES[FNV32.hash(n)]=n
def ang(a,b):return 2*math.degrees(math.acos(min(1.,abs(float(np.dot(a,b))))))
def slerp(a,b,t):
 if np.dot(a,b)<0:b=-b
 d=float(np.clip(np.dot(a,b),-1,1))
 if d>0.9995:q=a+(b-a)*t;return q/np.linalg.norm(q)
 th=math.acos(d);return (math.sin((1-t)*th)*a+math.sin(t*th)*b)/math.sin(th)
def rotvec(a,b):
 # rotation a->b in a's frame as axis*angle (radians), shortest hemisphere
 if np.dot(a,b)<0:b=-b
 x,y,z,w=a;ia=np.array([-x,-y,-z,w])
 x1,y1,z1,w1=ia;x2,y2,z2,w2=b
 d=np.array([w1*x2+x1*w2+y1*z2-z1*y2,w1*y2-x1*z2+y1*w2+z1*x2,w1*z2+x1*y2-y1*x2+z1*w2,w1*w2-x1*x2-y1*y2-z1*z2])
 s_=np.linalg.norm(d[:3]);th=2*math.atan2(s_,abs(d[3]))
 return np.zeros(3) if s_<1e-9 else d[:3]/s_*th*(1 if d[3]>=0 else -1)
def windows(q):
 # A spin keeps turning the same way: the vector sum of the per-frame
 # rotations is large (>SPIN) while the direct rotation a->b is far smaller.
 # Back-and-forth gestures cancel in that sum and are never touched.
 n=len(q);steps=[ang(q[i],q[i+1]) for i in range(n-1)];w=[rotvec(q[i],q[i+1]) for i in range(n-1)];found=[];i=0
 while i<n-1:
  best=None
  if steps[i]>STEP:
   for a in range(max(0,i-4),i+1):
    for b in range(i+1,min(n,a+MAXWIN+1)):
     turn=math.degrees(np.linalg.norm(np.sum(w[a:b],axis=0)));excess=turn-ang(q[a],q[b])
     if turn>SPIN and excess>EXCESS and (best is None or excess>best[2]+1e-6):best=(a,b,excess,turn)
  if best:found.append(best);i=best[1]
  else:i+=1
 return found
def fix(raw):
 res=ClipResource();res.read(io.BytesIO(raw));report=[]
 for t in res.clip.tracks:
  if t.orientations is None:continue
  frames=t.orientations.frames;q=[np.array(f.data,float) for f in frames]
  for _pass in range(3):
   ws=windows(q)
   if not ws:break
   for a,b,excess,path in ws:
    a2=max(0,a-1);b2=min(len(q)-1,b+1);qa=q[a2];qb=q[b2]
    for k in range(a2+1,b2):
     t_=(k-a2)/(b2-a2);t_=t_*t_*(3-2*t_);q[k]=slerp(qa,qb,t_)
    report.append(dict(bone=NAMES.get(t.track_key,hex(t.track_key)),first=a2,last=b2,path_deg=round(path),direct_deg=round(ang(qa,qb))))
  last=None
  for f,v in zip(frames,q):
   if last is not None and np.dot(last,v)<0:v=-v
   f.data=[float(x) for x in v];last=v
 if not report:return raw,report
 b=io.BytesIO();res.write(b);return b.getvalue(),report
if __name__=='__main__':
 out=Path(sys.argv[1]);out.mkdir(parents=True,exist_ok=True);rows=[]
 for p in sys.argv[2:]:
  raw=Path(p).read_bytes();new,rep=fix(raw);(out/Path(p).name).write_bytes(new)
  rows.append(dict(name=Path(p).stem,changed=bool(rep),spins=rep,sha256=hashlib.sha256(new).hexdigest()))
  if rep:print(Path(p).name,[(r['bone'],r['first'],r['last'],r['path_deg'],r['direct_deg']) for r in rep])
 (out/'spins.json').write_text(json.dumps(rows,indent=1))
 print('changed',sum(r['changed'] for r in rows),'of',len(rows))
