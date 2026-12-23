import sys,json,numpy as np
from pathlib import Path
B=Path(__file__).resolve().parents[2];sys.path[:0]=[str(B/'tools'),str(B)]
import restaurant_scene_motion as s
from animation_retarget import Skeleton,source_skeleton,rotate,multiply,inverse
a=s.source('a2o-industrialStove-cook-version2');bones=dict(source_skeleton().bones)
for c in a['targets'][0]['channels']:
 n=c['name']
 if n not in bones and 'handcontrol'in n and c['attribute']in(0,1):bones[n]=dict(p=np.zeros(3),q=np.array([0.,0.,0.,1.]),parent=n[:-3]if n.endswith('rot')else a['targets'][0]['name'])
sk=Skeleton(bones);names={c['crc']:c['name']for c in a['targets'][0]['channels']};names.update(s.HASHES)
attrs={(c['crc'],c['attribute']):c for c in a['targets'][0]['channels']}
def val(key,attr,t):
 c=attrs.get((key,attr));return [round(v.sample(t),4)for v in c['components']]if c else None
chain=next(c for c in a['targets'][0]['ik']if names.get(c['targets'][0]['translation'],'').startswith('l_hand'))
print('CHAIN',chain)
for t in range(0,9000,500):
 fk,_=s.fk_pose(sk,a,t,False);pose,results=s.source_pose(sk,a,t);w=sk.world(pose);r=s.external('a2o-industrialStove-cook-version2',t)
 targets=[]
 for target in chain['targets']:
  targets.append(dict(type=target['type'],bone=s.STOVE_HASHES.get(target['bone']),translation=names.get(target['translation']),rotation=names.get(target['rotation']),rotation2=names.get(target['rotation2']),offset=val(target['translation'],1,t),rot=val(target['rotation'],0,t),rot2=val(target['rotation2'],0,t),contact=val(target['contact'],3,t)))
 lid=r[s.crc('slot_pan1_lid_ik_surface')];grip=w['l_hand_grip'];relative=rotate(inverse(lid[1]),grip[0]-lid[0]);wrist=rotate(inverse(lid[1]),w['l_hand'][0]-lid[0])
 print(json.dumps(dict(t=t,targets=targets,wrist_in_lid=wrist.tolist(),grip_in_lid=relative.tolist(),grip_axes_in_lid=[rotate(inverse(lid[1]),rotate(grip[1],v)).tolist()for v in np.eye(3)])))
