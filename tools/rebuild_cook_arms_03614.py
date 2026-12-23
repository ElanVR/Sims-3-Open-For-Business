"""0.36.14: cook v1-v3 arms without the T-pose.

Bench run 20261202_121126 (in-game, chef side camera): during cook v2/v3 the
chef held both arms straight out (the TS2 reference pose) for ~2 s while
covering the plate, and the right arm stuck out stiffly in other segments.

Cause: since 0.36.8 the cook CLIPs are the 0.34 re-conversion. It poses the
stove at rest, so the right hand's stove targets (slot_bottle1 /
slot_pan1_lid, animated by the stove's own clip) end up out of reach, and in
some model-space frames it also leaves the arm at the source reference pose.
0.36.8 (fix_cook_contact_0367.py) re-solved only the LEFT arm, with the RIGHT
chain's contact weights. The accepted legacy clips (local_ts3_restaurant_completion)
resolve every target on the animated stove and never show the T (hands at the
hips on the first/last frame, on the bottle/lid/pan in between), but vibrate.

Here, for every frame and BOTH arms, the arm of the current smooth CLIP is
re-solved onto the legacy hand path: hand positions de-spiked (5-frame median)
and smoothed (Gaussian), hand orientation the same way, elbow pole from the
smoothed legacy elbow. While the ORIGINAL ANIM declares that hand's own
stove contact (type-2 weight of ITS chain: pan handle, bottle, lid), the goal
follows the exact legacy hand path instead, blended by that weight, so the
grips stay where the legacy clip had them. Then restore_hand_orientation_0369.restore puts back the
legacy wrist helpers and forearm roll (no candy-wrapper forearms). Body, legs,
clavicles, fingers, root, events, actor and frame count stay those of the
installed CLIP.
usage: rebuild_cook_arms_03614.py OUTDIR sigma base.clip legacy.clip [base legacy ...]
"""
import sys,io,json,hashlib,math
from pathlib import Path
T=Path(__file__).resolve().parent;sys.path.insert(0,str(T))
import numpy as np
from animation_retarget import target_skeleton,solve,unit
from s3py.helpers import FNV32
from s3py.animation import ClipResource
from clip_verify import read_clip
import smooth_legacy_clips_0367 as sm
from restore_hand_orientation_0369 import local,restore
SK=target_skeleton('auRig.rig')
def smooth_points(v,sigma):
 v=np.array(v,float);pad=np.concatenate([np.repeat(v[:2],1,0)[:1].repeat(2,0),v,v[-1:].repeat(2,0)])
 med=np.array([np.median(pad[i:i+5],axis=0) for i in range(len(v))])
 r=max(1,int(math.ceil(3*sigma)));k=np.exp(-0.5*(np.arange(-r,r+1)/sigma)**2);k/=k.sum()
 pad=np.concatenate([med[:1].repeat(r,0),med,med[-1:].repeat(r,0)])
 return np.array([(pad[i:i+2*r+1]*k[:,None]).sum(0) for i in range(len(v))])
def contact_weights(source,n):
 """Per side, the fraction of that hand chain's IK weight on stove (type 2) targets."""
 from measure_cook_contact_0367 import read_anim,B
 a=read_anim(B/'research/restaurant_completion/animations'/(source+'_anim.bin'));t=a['targets'][0]
 cn={c['crc']:c['name'] for c in t['channels']};at={(c['crc'],c['attribute']):c for c in t['channels']};out={}
 for chain in t['ik']:
  ctl=cn.get(chain['targets'][0]['translation'],'')
  if not ctl.endswith(('handcontrol0','handcontrol1')) and '_hand' not in ctl:continue
  side=ctl[0].upper();w=[]
  for f in range(n):
   tm=min(a['duration_ms'],int(f*1000/30+1/6))
   vals=[(g['type'],float(np.clip(at[(g['contact'],3)]['components'][0].sample(tm),0,1)) if (g['contact'],3) in at else 1.) for g in chain['targets']]
   tot=sum(v for _,v in vals);w.append(sum(v for ty,v in vals if ty==2)/tot if tot else 0.)
  out[side]=np.array(w)
 return out
def frames(raw):
 res=ClipResource();res.read(io.BytesIO(raw))
 return res,len(next(t for t in res.clip.tracks if t.orientations is not None).orientations.frames)
def rebuild(base_raw,legacy_raw,sigma,source):
 base=read_clip(base_raw);lg=read_clip(legacy_raw);res,n=frames(base_raw);ln=int(lg.get('frames') or n);cw=contact_weights(source,n)
 hand={s:[] for s in 'LR'};rot={s:[] for s in 'LR'};elbow={s:[] for s in 'LR'}
 for f in range(n):
  w=SK.world(local(SK,lg,min(f,ln-1)))
  for s in 'LR':
   hand[s].append(w['b__%s_Hand__'%s][0]);rot[s].append(w['b__%s_Hand__'%s][1]);elbow[s].append(w['b__%s_Forearm__'%s][0])
 for s in 'LR':
  raw=np.array(hand[s],float);k=cw[s][:,None]
  hand[s]=smooth_points(raw,sigma)*(1-k)+raw*k;elbow[s]=smooth_points(elbow[s],sigma)
  rot[s]=list(sm.smooth_series(list(sm.despike_series(rot[s],5)),sigma))
 bones={s:('b__%s_UpperArm__'%s,'b__%s_Forearm__'%s,'b__%s_Hand__'%s) for s in 'LR'}
 out={b:[] for s in 'LR' for b in bones[s]};reach=[]
 for f in range(n):
  tp=local(SK,base,f)
  for s in 'LR':
   b0,b1,b2=bones[s];w=SK.world(tp);sh=w[b0][0];goal=hand[s][f];el=elbow[s][f]
   mid=(sh+goal)/2;pole=el+(el-mid)*.5
   solve(SK,tp,b0,b1,b2,goal,pole,unit(np.array(rot[s][f],float)))
   w=SK.world(tp);L=np.linalg.norm(w[b1][0]-w[b0][0])+np.linalg.norm(w[b2][0]-w[b1][0])
   reach.append(dict(frame=f,side=s,reach=float(np.linalg.norm(goal-sh)/L),miss_mm=float(np.linalg.norm(w[b2][0]-goal)*1000)))
   for b in bones[s]:out[b].append(tp[b][1])
 for t in res.clip.tracks:
  name=next((b for b in out if FNV32.hash(b)==t.track_key),None)
  if name is None or t.orientations is None:continue
  last=None
  for fr,q in zip(t.orientations.frames,out[name]):
   q=unit(np.array(q,float))
   if last is not None and np.dot(last,q)<0:q=-q
   fr.data=[float(x) for x in q];last=q
 b=io.BytesIO();res.write(b);solved=b.getvalue()
 # Legacy wrist helpers, forearm roll and hand orientation (0.36.9 contract).
 return restore(solved,legacy_raw,'a',sigma),reach
if __name__=='__main__':
 out=Path(sys.argv[1]);sigma=float(sys.argv[2]);out.mkdir(parents=True,exist_ok=True);a=sys.argv[3:];rows=[]
 for bp,lp in zip(a[::2],a[1::2]):
  v=Path(bp).stem.split('cook_version')[1][0];raw,reach=rebuild(Path(bp).read_bytes(),Path(lp).read_bytes(),sigma,'a2o-industrialStove-cook-version'+v);dst=out/Path(bp).name;dst.write_bytes(raw)
  worst=max(reach,key=lambda r:r['miss_mm'])
  rows.append(dict(name=Path(bp).stem,base=str(bp),legacy=str(lp),sha256=hashlib.sha256(raw).hexdigest(),max_reach=max(r['reach'] for r in reach),
   max_miss_mm=worst['miss_mm'],worst=worst,p95_miss_mm=float(np.percentile([r['miss_mm'] for r in reach],95))))
  print(Path(bp).name,'max reach %.2f, hand miss p95 %.1f mm, max %.1f mm (frame %d %s)'%(rows[-1]['max_reach'],rows[-1]['p95_miss_mm'],worst['miss_mm'],worst['frame'],worst['side']))
 (out/'rebuilt.json').write_text(json.dumps(rows,indent=1)+'\n',encoding='utf8')
