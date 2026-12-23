import sys,json,io,numpy as np
from pathlib import Path
B=Path(__file__).resolve().parents[2];sys.path[:0]=[str(B/'tools'),str(B)]
from animation_retarget import Skeleton,SkeletonRig,target_skeleton,rotate,multiply,inverse,COORDINATES
from s3py.helpers import FNV32
from clip_verify import read_clip
from s3py.animation.rig import BoneDelta
import restaurant_scene_motion as s
O=B/'local_ts3_restaurant_completion';m=json.loads((O/'manifest.json').read_text())
def packed(sk,path,frame):
 c=read_clip(path.read_bytes());p=sk.bind()
 for n in p:
  h=FNV32.hash(n);pp,qq=p[n]
  for kind in (1,2):
   rows=c['curves'].get((h,kind))
   if rows:
    value=np.array(next((v for f,v in reversed(rows)if f<=frame),rows[0][1]))
    if kind==1:pp=value
    else:qq=value/np.linalg.norm(value)
  p[n]=pp,qq
 return p
rig=SkeletonRig();rig.read(io.BytesIO((O/'Stove.rig').read_bytes()));st=Skeleton({b.name:dict(p=np.array(b.position),q=np.array(b.orientation),parent=b.parent.name if b.parent else None)for b in rig.bones});sim=target_skeleton()
bond=BoneDelta();bond.read(io.BytesIO((B/'research/animations/afBottomPantsSkinnyLegLowRise_longnormal.bond').read_bytes()))
bind=st.world(st.bind());route=bind['ElanvrOFBRestaurantChefRoute']
for v in (1,2,3):
 body=next(c for c in m['clips']if c['source']=='a2o-industrialStove-cook-version'+str(v));stove=next(c for c in m['clips']if c['source']=='o2a-industrialStove-cook-version'+str(v)and not c.get('age_namespace_alias_of'))
 for f in (60,90,100,105,110,120):
  w=sim.world(packed(sim,O/body['file'],f));sw=st.world(packed(st,O/stove['file'],f));lid=sw['slot_pan1_lid_ik_surface'];wh=w['b__L_Hand__'];wh=(route[0]+rotate(route[1],wh[0]),multiply(route[1],wh[1]));delta=bond.deltas[FNV32.hash('b__L_Hand_slot')];slot=sim.bones['b__L_Hand_slot'];sp=slot['p']+np.array(delta.position);sq=multiply(slot['q'],np.array(delta.orientation));grip=wh[0]+rotate(wh[1],sp)
  print(json.dumps(dict(variant=v,frame=f,lid=lid[0].tolist(),native_wrist_in_lid=rotate(inverse(lid[1]),wh[0]-lid[0]).tolist(),native_slot_in_lid=rotate(inverse(lid[1]),grip-lid[0]).tolist(),slot_bind=slot['p'].tolist(),slot_delta=list(delta.position))))
