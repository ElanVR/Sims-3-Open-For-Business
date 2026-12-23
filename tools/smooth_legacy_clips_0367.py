"""0.36.7: remove per-frame IK solve noise from legacy restaurant CLIPs whose
pose must be kept (seated menu/glass/drop reaction, cook, tray pick-up).

The legacy exporter solved every frame independently: wrists, forearms and
knees jump between neighbouring solutions (angular jerk p95 up to 33 deg per
frame^2). The same CLIP resource is read and written back; events, actor,
IK info, positions and every other track stay byte-for-byte equivalent. Only
the rotations of the noisy limb bones get a small temporal Gaussian filter
(hemisphere-aligned quaternions, edge-replicated, renormalised).
usage: smooth_legacy_clips_0367.py OUTDIR sigma file.clip ...  (sigma>=3: odd running-median width)
"""
import sys,io,json,math,hashlib
from pathlib import Path
T=Path(__file__).resolve().parent;sys.path.insert(0,str(T))
import numpy as np
from animation_retarget import target_skeleton
from s3py.helpers import FNV32
from s3py.animation import ClipResource
LIMBS=[s+'_'+b for s in('b__L','b__R') for b in('Clavicle__','UpperArm__','UpperArmTwist__','Forearm__','ForearmTwist__','Hand__','Thigh__','Calf__','Foot__','Toe__')]
LIMBS+=[s+'_'+f+str(i)+'__' for s in('b__L','b__R') for f in('Thumb','Index','Mid','Ring','Pinky') for i in range(3)]
HASHES={FNV32.hash(n):n for n in LIMBS}
def kernel(sigma):
 r=max(1,int(math.ceil(3*sigma)));w=np.exp(-0.5*(np.arange(-r,r+1)/sigma)**2);return r,w/w.sum()
def smooth_series(q,sigma):
 q=np.array(q,float)
 for i in range(1,len(q)):
  if np.dot(q[i],q[i-1])<0:q[i]=-q[i]
 r,w=kernel(sigma);pad=np.concatenate([np.repeat(q[:1],r,0),q,np.repeat(q[-1:],r,0)]);out=np.zeros_like(q)
 for i in range(len(q)):
  v=(pad[i:i+2*r+1]*w[:,None]).sum(0);out[i]=v/np.linalg.norm(v)
 return out
def despike_series(q,width):
 # Component-wise running median on hemisphere-aligned quaternions: a
 # monotonic run (genuine fast motion) is returned unchanged, an isolated
 # one-frame reversal (independent per-frame IK solution) is removed.
 q=np.array(q,float)
 for i in range(1,len(q)):
  if np.dot(q[i],q[i-1])<0:q[i]=-q[i]
 r=width//2;pad=np.concatenate([np.repeat(q[:1],r,0),q,np.repeat(q[-1:],r,0)]);out=np.zeros_like(q)
 for i in range(len(q)):
  v=np.median(pad[i:i+width],axis=0);out[i]=v/np.linalg.norm(v)
 return out
def smooth(raw,sigma):
 clip=ClipResource();clip.read(io.BytesIO(raw));touched=0
 for track in clip.clip.tracks:
  if track.track_key not in HASHES or track.orientations is None or len(track.orientations.frames)<3:continue
  frames=track.orientations.frames;q=despike_series([f.data for f in frames],int(sigma)) if sigma>=3 else smooth_series([f.data for f in frames],sigma)
  for f,v in zip(frames,q):f.data=[float(x) for x in v]
  touched+=1
 s=io.BytesIO();clip.write(s);return s.getvalue(),touched
if __name__=='__main__':
 out=Path(sys.argv[1]);sigma=float(sys.argv[2]);out.mkdir(parents=True,exist_ok=True);rows=[]
 for a in sys.argv[3:]:
  p=Path(a);raw=p.read_bytes();new,n=smooth(raw,sigma);(out/p.name).write_bytes(new)
  rows.append(dict(name=p.stem,file=p.name,source=str(p),sha256_before=hashlib.sha256(raw).hexdigest(),sha256=hashlib.sha256(new).hexdigest(),tracks_smoothed=n,sigma=sigma))
  print(p.name,'tracks',n)
 (out/'smoothed.json').write_text(json.dumps(rows,indent=1))
