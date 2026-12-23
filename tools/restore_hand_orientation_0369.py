"""0.36.9: keep the smooth re-converted arms but restore the accepted hand
orientation and wrist twist of the legacy restaurant clips.

In game the 0.36.7/0.36.8 clips twisted forearms (candy-wrapper skin) and
turned some hands: the 0.34 twist distribution drove the b__X_Wrist__ twist
helpers up to 180 deg on these TS2 sources, which the accepted legacy clips
never animate (0-2 deg). Per frame (TS3 space): the Wrist helpers go back to
the legacy value and the Hand's WORLD orientation becomes the legacy hand
orientation, de-spiked and temporally smoothed (orientation only: wrist positions,
contacts and every other track keep the smooth clip).
usage: restore_hand_orientation_0369.py OUTDIR sigma new.clip legacy.clip ...
"""
import sys,io,json,hashlib,math
from pathlib import Path
T=Path(__file__).resolve().parent;sys.path.insert(0,str(T))
import numpy as np
from animation_retarget import target_skeleton,multiply,inverse,unit
from s3py.helpers import FNV32
from s3py.animation import ClipResource
from clip_verify import read_clip
import smooth_legacy_clips_0367 as sm
RIG={'a':target_skeleton('auRig.rig'),'c':target_skeleton('cuRig.rig')}
def local(sk,c,f):
 pose=sk.bind()
 for n in sk.names:
  p,q=pose[n]
  for kind in (1,2):
   keys=c['curves'].get((FNV32.hash(n),kind))
   if keys:
    v=next((v for fr,v in reversed(keys) if fr<=f),keys[0][1])
    if kind==1:p=np.array(v,float)
    else:q=unit(np.array(v,float))
  pose[n]=(p,q)
 return pose
def restore(new_raw,legacy_raw,age,sigma,mode='world'):
 sk=RIG[age];nw=read_clip(new_raw);lg=read_clip(legacy_raw)
 res=ClipResource();res.read(io.BytesIO(new_raw))
 n=len(next(t for t in res.clip.tracks if t.orientations is not None).orientations.frames)
 hands={s:[] for s in 'LR'};wrists={s:[] for s in 'LR'}
 for f in range(n):
  lp=local(sk,lg,min(f,int(lg.get('frames') or n)-1));lw=sk.world(lp)
  for s in 'LR':hands[s].append(lw['b__%s_Hand__'%s][1] if mode=='world' else lp['b__%s_Hand__'%s][1]);wrists[s].append(lp['b__%s_Wrist__'%s][1])
 for s in 'LR':
  # Legacy one/two-frame hand spins (up to 180 deg) are its own vibration:
  # remove them with a 5-frame running median before the light smoothing.
  hands[s]=list(sm.despike_series(hands[s],5))
  if sigma>0:hands[s]=list(sm.smooth_series(hands[s],sigma))
 # Forearm roll about its own bone axis (towards the hand) from the legacy
 # clip: direction, elbow and hand position stay those of the smooth clip.
 rolls={s:[] for s in 'LR'};axis={s:unit(np.array(sk.bones['b__%s_Hand__'%s]['p'],float)) for s in 'LR'}
 for f in range(n):
  tp=local(sk,nw,f);w=sk.world(tp);lw=sk.world(local(sk,lg,min(f,int(lg.get('frames') or n)-1)))
  for s in 'LR':
   d=multiply(inverse(w['b__%s_Forearm__'%s][1]),lw['b__%s_Forearm__'%s][1]);a=axis[s];proj=float(np.dot(d[:3],a))
   rolls[s].append(2*math.atan2(proj,d[3]))
 for s in 'LR':
  r=np.unwrap(np.array(rolls[s]));pad=np.concatenate([np.repeat(r[:1],2),r,np.repeat(r[-1:],2)])
  r=np.array([np.median(pad[i:i+5]) for i in range(len(r))])
  k=np.exp(-0.5*(np.arange(-4,5)/1.5)**2);k/=k.sum();pad=np.concatenate([np.repeat(r[:1],4),r,np.repeat(r[-1:],4)])
  rolls[s]=[float((pad[i:i+9]*k).sum()) for i in range(len(r))]
 out={}
 for f in range(n):
  tp=local(sk,nw,f)
  for s in 'LR':
   a=axis[s];h=rolls[s][f]/2;tw=np.array([a[0]*math.sin(h),a[1]*math.sin(h),a[2]*math.sin(h),math.cos(h)])
   p,q=tp['b__%s_Forearm__'%s];tp['b__%s_Forearm__'%s]=(p,unit(multiply(q,tw)));out.setdefault('b__%s_Forearm__'%s,[]).append(tp['b__%s_Forearm__'%s][1])
  w=sk.world(tp)
  for s in 'LR':
   fq=w['b__%s_Forearm__'%s][1];out.setdefault('b__%s_Hand__'%s,[]).append(unit(multiply(inverse(fq),hands[s][f])) if mode=='world' else unit(np.array(hands[s][f],float)))
   out.setdefault('b__%s_Wrist__'%s,[]).append(unit(np.array(wrists[s][f],float)))
 for t in res.clip.tracks:
  name=next((b for b in out if FNV32.hash(b)==t.track_key),None)
  if name is None or t.orientations is None:continue
  last=None
  for fr,q in zip(t.orientations.frames,out[name]):
   if last is not None and np.dot(last,q)<0:q=-q
   fr.data=[float(x) for x in q];last=q
 b=io.BytesIO();res.write(b);return b.getvalue()
def wrist_p95(sk,raw):
 c=read_clip(raw);v=[]
 for f in range(0,int(c.get('frames') or 1),2):
  w=sk.world(local(sk,c,f))
  for s in 'LR':
   d=multiply(inverse(sk.bones['b__%s_Hand__'%s]['q']),multiply(inverse(w['b__%s_Forearm__'%s][1]),w['b__%s_Hand__'%s][1]));v.append(2*math.degrees(math.acos(min(1,abs(float(d[3]))))))
 return float(np.percentile(v,95))
if __name__=='__main__':
 out=Path(sys.argv[1]);sigma=float(sys.argv[2]);out.mkdir(parents=True,exist_ok=True);a=sys.argv[3:];rows=[]
 for nw,lg in zip(a[::2],a[1::2]):
  age='c' if Path(nw).name.startswith('c_') else 'a';legacy=Path(lg).read_bytes();lim=wrist_p95(RIG[age],legacy)+15
  # World hand orientation keeps props/contacts; if it bends the wrist beyond
  # the accepted legacy range on this forearm, use the legacy hand-to-forearm.
  raw=restore(Path(nw).read_bytes(),legacy,age,sigma,'world');mode='world'
  if wrist_p95(RIG[age],raw)>lim:raw=restore(Path(nw).read_bytes(),legacy,age,sigma,'local');mode='local'
  p=out/Path(nw).name;p.write_bytes(raw);rows.append(dict(name=p.stem,mode=mode,sha256=hashlib.sha256(raw).hexdigest()));print(p.name,mode)
 (out/'restored.json').write_text(json.dumps(rows,indent=1))
