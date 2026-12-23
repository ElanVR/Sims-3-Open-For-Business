"""0.36.10: chef simmer clips standing upright instead of knees in the stove.

In game (video 2026-12-02 00-16-29, 196-214 s) the chef stirring the pot
pushes both knees forward into the TS3 stove cabinet. The TS2 original keeps
the knees bent ~43 deg with the pelvis 6 cm low (a lean into TS2's shallower
counter); TS3's stove front is deeper, so the authored bend reads as a crouch
through the furniture.

Per frame (TS3 space): raise b__ROOT_bind__ only as much as needed for the
legs to reach their CURRENT feet with a near-straight knee (hip-to-foot =
STRAIGHT x leg length), temporally smoothed; re-solve each leg onto its own
foot transform (foot position and orientation unchanged), and each arm onto
its own hand transform (hands, spoon, pot and their contacts unchanged).
Torso, head, fingers, events, actor and frame count are kept.
usage: straighten_simmer_legs_0370.py OUTDIR in.clip [...]
"""
import sys,io,json,hashlib,math
from pathlib import Path
T=Path(__file__).resolve().parent;sys.path.insert(0,str(T))
import numpy as np
from animation_retarget import target_skeleton,solve,unit
from s3py.helpers import FNV32
from s3py.animation import ClipResource
from clip_verify import read_clip
from fix_cook_contact_0367 import local_pose,TGT
STRAIGHT=.995;SIGMA=2.
LEGS=[('b__%s_Thigh__'%s,'b__%s_Calf__'%s,'b__%s_Foot__'%s) for s in 'LR']
ARMS=[('b__%s_UpperArm__'%s,'b__%s_Forearm__'%s,'b__%s_Hand__'%s) for s in 'LR']
def smooth(v,sigma):
 if sigma<=0:return np.array(v)
 r=int(3*sigma);k=np.exp(-.5*(np.arange(-r,r+1)/sigma)**2);k/=k.sum();pad=np.concatenate([np.repeat(v[:1],r),v,np.repeat(v[-1:],r)]);return np.convolve(pad,k,'valid')
def straighten(raw):
 c=read_clip(raw);res=ClipResource();res.read(io.BytesIO(raw))
 n=len(next(t for t in res.clip.tracks if t.orientations is not None).orientations.frames)
 ref=[];dy=[]
 for f in range(n):
  tp=local_pose(c,f);w=TGT.world(tp);need=0.
  for th,ca,fo in LEGS:
   L=np.linalg.norm(w[ca][0]-w[th][0])+np.linalg.norm(w[fo][0]-w[ca][0]);h=w[th][0];a=w[fo][0]
   hor=np.linalg.norm((h-a)[[0,2]]);ver=math.sqrt(max(0.,(STRAIGHT*L)**2-hor**2));need_leg=a[1]+ver-h[1]
   need=need_leg if need==0. else min(need,need_leg)
  dy.append(max(0.,need));ref.append({b:w[b] for chain in LEGS+ARMS for b in chain})
 raw_dy=np.array(dy);dy=np.minimum(np.maximum(0.,smooth(raw_dy,SIGMA)),raw_dy)  # smoothing never over-extends a leg
 out={b:[] for chain in LEGS+ARMS for b in chain};root=[];err=[]
 for f in range(n):
  tp=local_pose(c,f);p,q=tp['b__ROOT_bind__'];p=np.array(p,float);p[1]+=dy[f];tp['b__ROOT_bind__']=(p,q);root.append(p)
  for chain in LEGS+ARMS:
   up,mid,end=chain;r=solve(TGT,tp,up,mid,end,ref[f][end][0],ref[f][mid][0]+(ref[f][mid][0]-(ref[f][up][0]+ref[f][end][0])/2),ref[f][end][1]);err.append((r['error'],end,f))
  for chain in LEGS+ARMS:
   for b in chain:out[b].append(tp[b][1])
 for t in res.clip.tracks:
  if t.track_key==FNV32.hash('b__ROOT_bind__'):
   assert t.positions is not None and len(t.positions.frames)==n
   for fr,v in zip(t.positions.frames,root):fr.data=[float(x) for x in v]
   continue
  name=next((b for b in out if FNV32.hash(b)==t.track_key),None)
  if name is None or t.orientations is None:continue
  assert len(t.orientations.frames)==n,name;last=None
  for fr,q in zip(t.orientations.frames,out[name]):
   q=unit(np.array(q,float))
   if last is not None and np.dot(last,q)<0:q=-q
   fr.data=[float(x) for x in q];last=q
 b=io.BytesIO();res.write(b);return b.getvalue(),dict(raise_cm=[round(float(dy.min())*100,1),round(float(dy.max())*100,1)],ik_error_max_mm=round(max(err)[0]*1000,2),worst=[max(err)[1],max(err)[2]])
if __name__=='__main__':
 out=Path(sys.argv[1]);out.mkdir(parents=True,exist_ok=True);rows=[]
 for p in sys.argv[2:]:
  raw,info=straighten(Path(p).read_bytes());dst=out/Path(p).name;dst.write_bytes(raw)
  rows.append(dict(name=dst.stem,sha256=hashlib.sha256(raw).hexdigest(),**info));print(dst.name,info)
 (out/'straightened.json').write_text(json.dumps(rows,indent=1))
