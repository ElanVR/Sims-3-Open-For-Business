"""0.36.15: distribute the arm twist onto the TS3 twist helpers, as native TS3 clips do.

In game the restaurant customers showed twisted, "candy-wrapper" wrists and
forearms (podium menu, seated menu, water glass). The converted TS2 clips put
the whole forearm roll into b__X_Hand__ and leave the TS3 twist helpers at
their bind pose: b__X_Wrist__ (child of the forearm, skinned to the wrist) and
b__X_ShoulderTwist__ (child of the upper arm, skinned to the shoulder). The
podium loop holds the right hand 65 deg twisted with the wrist helper at 0.

Native TS3 clips (research/animations/a2o_trashPile_carry_x / c2o_..., adult
and child) animate both helpers with a fixed share of the limb twist:
  Wrist        = +0.5 x hand twist about the forearm->hand axis
  ShoulderTwist= -0.5 x upper-arm twist about the shoulder->elbow axis
(native: hand 17/-11/23/-22 -> wrist 8/-5/12/-11; upper arm 8/23/34 ->
shoulder twist -4/-10/-16). Here, per frame, both helpers are rebuilt with that
rule (twist unwrapped over time, so it never flips). Nothing else changes:
every other track, event, actor, IK table and the frame count stay identical.
usage: twist_helpers_03615.py OUTDIR in.clip [in.clip ...]
"""
import sys,io,json,math,copy,hashlib
from pathlib import Path
T=Path(__file__).resolve().parent;sys.path.insert(0,str(T))
import numpy as np
from animation_retarget import target_skeleton,multiply,inverse,unit
from s3py.helpers import FNV32
from s3py.animation import ClipResource
from clip_verify import read_clip
from restore_hand_orientation_0369 import local
RIG={'a':target_skeleton('auRig.rig'),'c':target_skeleton('cuRig.rig')}
SHARE={'Wrist':0.5,'ShoulderTwist':-0.5}
def age_of(name):return 'c' if Path(name).name.startswith('c_') else 'a'
def axis_angle(axis,deg):
 h=math.radians(deg)/2;return np.array([axis[0]*math.sin(h),axis[1]*math.sin(h),axis[2]*math.sin(h),math.cos(h)])
def signed_twist(rel,axis):
 """Signed twist (deg) of quaternion rel about unit axis (swing-twist decomposition)."""
 p=float(np.dot(np.array(rel[:3],float),axis));w=float(rel[3])
 if abs(p)<1e-12 and abs(w)<1e-12:return 0.
 return math.degrees(2*math.atan2(p,w))
def limb_twists(sk,c,n):
 bind=sk.bind();out={s:{'upper':[],'hand':[]} for s in 'LR'}
 for f in range(n):
  l=local(sk,c,f)
  for s in 'LR':
   ua=unit(np.array(bind['b__%s_Forearm__'%s][0],float));ha=unit(np.array(bind['b__%s_Hand__'%s][0],float))
   # upper arm twist in its own rest frame; hand twist in the forearm frame (as measured on native clips)
   out[s]['upper'].append(signed_twist(multiply(inverse(bind['b__%s_UpperArm__'%s][1]),l['b__%s_UpperArm__'%s][1]),ua))
   out[s]['hand'].append(signed_twist(multiply(l['b__%s_Hand__'%s][1],inverse(bind['b__%s_Hand__'%s][1])),ha))
 for s in 'LR':
  for k in out[s]:out[s][k]=list(np.degrees(np.unwrap(np.radians(np.array(out[s][k])))))
 return out
def helper_rotations(sk,c,n):
 bind=sk.bind();tw=limb_twists(sk,c,n);res={}
 for s in 'LR':
  ua=unit(np.array(bind['b__%s_Forearm__'%s][0],float));ha=unit(np.array(bind['b__%s_Hand__'%s][0],float))
  res['b__%s_ShoulderTwist__'%s]=[unit(multiply(axis_angle(ua,SHARE['ShoulderTwist']*tw[s]['upper'][f]),bind['b__%s_ShoulderTwist__'%s][1])) for f in range(n)]
  res['b__%s_Wrist__'%s]=[unit(multiply(axis_angle(ha,SHARE['Wrist']*tw[s]['hand'][f]),bind['b__%s_Wrist__'%s][1])) for f in range(n)]
 return res,tw
def apply(raw,age):
 sk=RIG[age];c=read_clip(raw);res=ClipResource();res.read(io.BytesIO(raw))
 template=max((t for t in res.clip.tracks if t.orientations is not None),key=lambda t:len(t.orientations.frames))
 n=len(template.orientations.frames)
 rots,tw=helper_rotations(sk,c,n);by_key={t.track_key:t for t in res.clip.tracks};added=[]
 for bone,qs in rots.items():
  key=FNV32.hash(bone);t=by_key.get(key)
  if t is None or t.orientations is None or len(t.orientations.frames)!=n:
   # New (or short) helper track: same curve format and frame indices as the longest orientation track.
   curve=copy.deepcopy(template.orientations)
   if t is None:
    t=copy.deepcopy(template);t.track_key=key;t.curves={};res.clip.tracks.append(t);by_key[key]=t;added.append(bone)
   t.orientations=curve
  last=None
  for fr,q in zip(t.orientations.frames,qs):
   q=unit(np.array(q,float))
   if last is not None and np.dot(last,q)<0:q=-q
   fr.data=[float(x) for x in q];last=q
 b=io.BytesIO();res.write(b);out=b.getvalue()
 stats={s:dict(hand_max=round(max(abs(x) for x in tw[s]['hand']),1),upper_max=round(max(abs(x) for x in tw[s]['upper']),1)) for s in 'LR'}
 return out,dict(frames=n,added_tracks=added,twist=stats)
def contract(raw):
 r=ClipResource();r.read(io.BytesIO(raw))
 return (sorted((e.id,round(e.time_code,3)) for e in r.event_table.events),r.actor_name,r.clip.max_frame_count)
if __name__=='__main__':
 out=Path(sys.argv[1]);out.mkdir(parents=True,exist_ok=True);rows=[]
 for p in sys.argv[2:]:
  p=Path(p);raw=p.read_bytes();new,info=apply(raw,age_of(p.name))
  assert contract(new)==contract(raw),('event/actor/frames contract',p.name)
  (out/p.name).write_bytes(new);rows.append(dict(name=p.stem,source=str(p),source_sha256=hashlib.sha256(raw).hexdigest(),sha256=hashlib.sha256(new).hexdigest(),**info))
  print('%-64s n=%4d added=%s L hand/upper %.0f/%.0f R %.0f/%.0f'%(p.name,info['frames'],info['added_tracks'] and 'shoulder' or '-',info['twist']['L']['hand_max'],info['twist']['L']['upper_max'],info['twist']['R']['hand_max'],info['twist']['R']['upper_max']))
 (out/'twist_helpers.json').write_text(json.dumps(rows,indent=1)+'\n',encoding='utf8')
