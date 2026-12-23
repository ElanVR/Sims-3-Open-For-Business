"""Cook left-hand contact in TS3 space: distance between the CAS left-hand slot
(normal BOND) and the stove's slot_fry1_ik_surface, with the stove at its
_route_1_stove_N relation (0.75 m ahead, facing the Sim) posed by the shipped
stove CLIP, over the frames whose original contact weight on the stove > 0.5.
usage: measure_cook_contact_0367.py version body.clip ..."""
import sys,io,math
from pathlib import Path
T=Path(__file__).resolve().parent;sys.path.insert(0,str(T))
import numpy as np
import measure_clip_jitter_0367 as mj
from animation_retarget import rotate,multiply,Skeleton
from s3py.helpers import FNV32
from s3py.animation.rig import SkeletonRig,BoneDelta
from clip_verify import read_clip
from social_motion_source_0338 import read_anim
B=T.parent
def yaw(d):r=math.radians(d)/2;return np.array([0.,math.sin(r),0.,math.cos(r)])
rig=SkeletonRig();rig.read(io.BytesIO((B/'modules/restaurant/objects/stove/models/rig/Stove.rig').read_bytes()))
STOVE=Skeleton({b.name:dict(p=np.array(b.position),q=np.array(b.orientation),parent=b.parent.name if b.parent else None)for b in rig.bones})
BOND=BoneDelta();BOND.read(io.BytesIO((B/'research/animations/afBottomPantsSkinnyLegLowRise_longnormal.bond').read_bytes()))
def contact_weights(version):
 name=version if isinstance(version,str) else 'a2o-industrialStove-cook-version%d'%version
 a=read_anim(B/'research/restaurant_completion/animations'/(name+'_anim.bin'));t=a['targets'][0]
 cn={c['crc']:c['name'] for c in t['channels']};at={(c['crc'],c['attribute']):c for c in t['channels']}
 chain=next(c for c in t['ik'] if any(g['type']==2 for g in c['targets']));n=math.ceil(a['duration_ms']*.03)+1;w=[]
 for f in range(n):
  tm=min(a['duration_ms'],int(f*1000/30+1/6));vals=[(g['type'],float(np.clip(at[(g['contact'],3)]['components'][0].sample(tm),0,1)) if (g['contact'],3) in at else 1.) for g in chain['targets']]
  tot=sum(v for _,v in vals);w.append(sum(v for ty,v in vals if ty==2)/tot if tot else 0.)
 return w
def measure(version,clipfile):
 c=read_clip(Path(clipfile).read_bytes());sc=read_clip((B/'local_ts3_restaurant_completion'/('a2o_elanvrOFB_industrialStove_cook_version%d_stove.clip'%version)).read_bytes())
 place=(np.array([0,0,.75]),yaw(180));sk=mj.RIG['a'];dl=BOND.deltas[FNV32.hash('b__L_Hand_slot')];w=contact_weights(version);d=[]
 for f in range(min(mj.frames(c),len(w))):
  if w[f]<=.5:continue
  tw=mj.posed(sk,c,f);hp,hq=tw['b__L_Hand__'];grip=hp+rotate(hq,np.array(dl.position))
  stw=STOVE.world(mj.posed(STOVE,sc,min(f,mj.frames(sc)-1)) if False else None) if False else None
  pose=STOVE.bind()
  for n in STOVE.names:
   p,q=pose[n]
   for kind in (1,2):
    keys=sc['curves'].get((FNV32.hash(n),kind))
    if keys:
     v=next((v for ff,v in reversed(keys) if ff<=f),keys[0][1])
     if kind==1:p=np.array(v)
     else:q=np.array(v)/np.linalg.norm(v)
   pose[n]=(p,q)
  sw=STOVE.world(pose);slot=place[0]+rotate(place[1],sw['slot_fry1_ik_surface'][0])
  d.append(float(np.linalg.norm(grip-slot)))
 d=np.array(d) if d else np.array([np.nan])
 return dict(frames=len(d),median_cm=round(100*float(np.median(d)),1),p95_cm=round(100*float(np.percentile(d,95)),1),max_cm=round(100*float(np.max(d)),1))
if __name__=='__main__':
 v=int(sys.argv[1])
 for a in sys.argv[2:]:print(Path(a).parent.name,measure(v,a))
