"""0.36.8: cook clips without vibration that still hold the fry-pan.

Start from the corrected 0.34 re-conversion (smooth, no per-frame IK noise).
While the ORIGINAL ANIM declares the left-hand contact on the stove (type 2
contact weight), re-solve only the TS3 left arm so the hand reaches the
accepted legacy clip's hand transform (which holds the pan handle within
2 cm), using the smooth clip's own elbow as pole. Outside contact the arm is
the smooth clip; the two are blended by the original contact weight.
usage: fix_cook_contact_0367.py OUTDIR version|source smooth.clip legacy.clip  (source: e.g. a2o-servingTray-pickUp)
"""
import sys,io,json,hashlib,math
from pathlib import Path
T=Path(__file__).resolve().parent;sys.path.insert(0,str(T))
import numpy as np
from animation_retarget import target_skeleton,solve,rotate,multiply,inverse,unit
from s3py.helpers import FNV32
from s3py.animation import ClipResource
from clip_verify import read_clip
import measure_cook_contact_0367 as mc
TGT=target_skeleton('auRig.rig')
def local_pose(c,frame):
 pose=TGT.bind()
 for n in TGT.names:
  p,q=pose[n]
  for kind in (1,2):
   keys=c['curves'].get((FNV32.hash(n),kind))
   if keys:
    v=next((v for f,v in reversed(keys) if f<=frame),keys[0][1])
    if kind==1:p=np.array(v,float)
    else:q=unit(np.array(v,float))
  pose[n]=(p,q)
 return pose
def fix(version,smooth_path,legacy_path):
 s=read_clip(Path(smooth_path).read_bytes());l=read_clip(Path(legacy_path).read_bytes());w=mc.contact_weights(version)
 arm='b__L_';bones=(arm+'UpperArm__',arm+'Forearm__',arm+'Hand__');solved={b:[] for b in bones};n=max(1,int(s.get('frames') or 1))
 res=ClipResource();res.read(io.BytesIO(Path(smooth_path).read_bytes()));n=len(next(t for t in res.clip.tracks if t.orientations is not None).orientations.frames)
 for f in range(n):
  tp=local_pose(s,f);cw=float(np.clip(w[f] if f<len(w) else 0.,0,1))
  if cw>1e-4:
   sw=TGT.world(tp);lw=TGT.world(local_pose(l,f))
   hp,hq=sw[arm+'Hand__'];lp,lq=lw[arm+'Hand__']
   goal=hp*(1-cw)+lp*cw
   wanted=unit(hq*(1-cw)+(lq if np.dot(hq,lq)>=0 else -lq)*cw)
   pole=sw[arm+'Forearm__'][0]+(sw[arm+'Forearm__'][0]-(sw[arm+'UpperArm__'][0]+goal)/2)*.5
   solve(TGT,tp,bones[0],bones[1],bones[2],goal,pole,wanted)
  for b in bones:solved[b].append(tp[b][1])
 for t in res.clip.tracks:
  name=next((b for b in bones if FNV32.hash(b)==t.track_key),None)
  if name is None or t.orientations is None:continue
  last=None
  for fr,q in zip(t.orientations.frames,solved[name]):
   q=unit(np.array(q,float))
   if last is not None and np.dot(last,q)<0:q=-q
   fr.data=[float(x) for x in q];last=q
 out=io.BytesIO();res.write(out);return out.getvalue()
if __name__=='__main__':
 out=Path(sys.argv[1]);v=int(sys.argv[2]) if sys.argv[2].isdigit() else sys.argv[2];out.mkdir(parents=True,exist_ok=True)
 raw=fix(v,sys.argv[3],sys.argv[4]);p=out/Path(sys.argv[3]).name;p.write_bytes(raw);print(p,hashlib.sha256(raw).hexdigest()[:12])
