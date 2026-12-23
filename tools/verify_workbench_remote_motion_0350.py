"""Check serialized remote attachments against each original age's hand frame.

This verifies the local grip/prop transform, not native hand contact or render.
"""
import io,json
import numpy as np
from research_workbenches_0350 import B,O,dump
from animation_retarget import *
from social_motion_source_0338 import read_anim
from build_trade_objects import skeleton
from clip_verify import read_clip
from s3py.animation.rig import BoneDelta,SkeletonRig
from s3py.helpers import FNV32
from verify_workbench_twirl_motion_0350 import pose
import build_workbench_objects_0350 as factory
COUNT=0

def check(v,msg):
 global COUNT
 COUNT+=1
 if not v:raise AssertionError(msg)

def error(age,row,rig,bondfile,source,broken=False):
 bond=BoneDelta();bond.read(io.BytesIO(bondfile.read_bytes()));delta=bond.deltas[FNV32.hash('b__R_Hand_slot')];dp=np.array(delta.position);dq=unit(np.array(delta.orientation));original=source_skeleton('cuSkel_controls.cres'if age=='c'else'auSkel_controls.cres');hand=original.bones['r_hand_grip'];clip=read_clip((O/'servo_motion'/row['file']).read_bytes());maximum=0.
 for frame in range(clip['frames']):
  local=pose(rig,clip,frame)
  if broken:local['OFB_attachment']=(np.zeros(3),IDENTITY.copy())
  w=rig.world(local);sp,_=source_pose(source,read_anim(O/'research/animations'/(row['source']+'_anim.bin')),min(row['frames']*1000/30,int(frame*1000/30+1/6)),False);sw=source.world(sp)
  for name,(p,q)in sw.items():
   actual=dp+rotate(dq,w[name][0]);wanted=hand['p']+rotate(hand['q'],p);maximum=max(maximum,float(np.linalg.norm(actual-wanted)))
 return maximum

def main():
 rows=json.loads((O/'servo_motion/manifest.json').read_text(encoding='utf8'))['resources'];native=SkeletonRig();native.read(io.BytesIO((O/'accessories/WorkbenchRemote.rig').read_bytes()));rig=Skeleton({b.name:dict(p=np.array(b.position),q=unit(np.array(b.orientation)),parent=b.parent.name if b.parent else None)for b in native.bones});source,_=skeleton(factory.BY['tvaccessoryremote_cres']);results=[]
 for age,graph,phase,bond in [('a','ElanvrOFB0350Remote','Remote',B/'research/animations/afBottomPantsSkinnyLegLowRise_longnormal.bond'),('c','ElanvrOFB0350RemoteChild','RemoteChild',O/'research/child_remote/cuBottomShortsPEnormal.bond')]:
  g=next(r for r in rows if r['name']==graph);actors=g['states']['Start'];body=next(r for r in rows if r['name']==actors['x']);prop=next(r for r in rows if r['name']==actors['remote']);check(body['source'].startswith(age+'2o-'),'Graph uses original age-specific actor clip');check(prop['phase']==phase and prop['grip_age']==age,'Graph uses matching hand calibration');check(g['transitions']['Start']==['Exit'],'Finite remote motion has one exit and no replay edge');maximum=error(age,prop,rig,bond,source);check(maximum<.004,'Packed remote joints match original local grip frame');results.append(dict(age=age,graph=graph,max_local_grip_error_m=maximum))
  check(error(age,prop,rig,bond,source,True)>.02,'Reject omitted hand calibration')
 dump(O/'tests/remote_motion_verification.json',dict(status='PASS',checks=COUNT,ages=results,negative_controls=['omitted_adult_attachment','omitted_child_attachment'],native_game_executed=False,scope='Independent serialized CLIP reader plus native age-specific BOND and original prop/hand frame; native retargeted hand contact, animation rendering and lifecycle require separate checks'))
 print('Remote motion PASS:',COUNT,'checks;',results)

if __name__=='__main__':main()
