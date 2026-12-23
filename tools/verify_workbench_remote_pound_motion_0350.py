"""Read the packed original pounding clips, age/grip frames and retry events.

Native hand contact, SACS choreography and rendering still require TS3.
"""
import io,json,re
import numpy as np
from research_workbenches_0350 import B,O,dump
from animation_retarget import *
from social_motion_source_0338 import read_anim
from clip_verify import read_clip
from s3py.animation import ClipResource
from s3py.animation.rig import BoneDelta,SkeletonRig
from s3py.helpers import FNV32
from build_trade_objects import skeleton
from verify_workbench_twirl_motion_0350 import pose
import build_workbench_objects_0350 as factory
OUT=O/'remote_pound_motion';COUNT=0

def check(ok,message):
 global COUNT
 COUNT+=1
 if not ok:raise AssertionError(message)

def grip_error(age,row,rig,source,bondfile,omit=False):
 bond=BoneDelta();bond.read(io.BytesIO(bondfile.read_bytes()));delta=bond.deltas[FNV32.hash('b__L_Hand_slot')];hand=source_skeleton('cuSkel_controls.cres'if age=='c'else'auSkel_controls.cres').bones['l_hand_grip'];clip=read_clip((OUT/row['file']).read_bytes());anim=read_anim(O/'research/animations'/(row['source']+'_anim.bin'));error=0.
 for frame in range(clip['frames']):
  local=pose(rig,clip,frame)
  if omit:local['OFB_attachment']=(np.zeros(3),IDENTITY.copy())
  actual=rig.world(local);sp,_=source_pose(source,anim,min(anim['duration_ms'],int(frame*1000/30+1/6)),False)
  for name,(p,q)in source.world(sp).items():
   wanted=hand['p']+rotate(hand['q'],p);got=np.array(delta.position)+rotate(np.array(delta.orientation),actual[name][0]);error=max(error,float(np.linalg.norm(wanted-got)))
 return error

def main():
 rows=json.loads((OUT/'manifest.json').read_text(encoding='utf8'))['resources'];frames=0;maxroot=0.;maxfoot=0.;maxlower=0.;maxgrip=0.;events={}
 for row in rows:
  if row['type']!=0x6b20c4f3 or row.get('prop'):continue
  age=row['source_age'];src=source_skeleton('cuSkel_controls.cres'if age=='c'else'auSkel_controls.cres');rig=target_skeleton('cuRig.rig'if age=='c'else'auRig.rig');anim=read_anim(O/'research/animations'/(row['source']+'_anim.bin'));clip=read_clip((OUT/row['file']).read_bytes())
  for frame in range(clip['frames']):
   sp,_=source_pose(src,anim,min(anim['duration_ms'],int(frame*1000/30+1/6)),False);sw=src.world(sp);packed=pose(rig,clip,frame);w=rig.world(packed);wanted=rotate(COORDINATES,sw['root_rot'][0]);got,q=packed['b__ROOT_bind__'];error=float(np.linalg.norm((wanted-got)[[0,2]]));maxroot=max(maxroot,error);maxlower=max(maxlower,float(wanted[1]-got[1]));check(error<.009,'Actor root remains in original standing frame');check(abs(float(np.dot(q,unit(multiply(COORDINATES,sw['root_rot'][1])))))>.99999,'Root orientation stays in the native actor basis')
   for side in'LR':
    wanted=rotate(COORDINATES,sw[side.lower()+'_foot_ikctr'][0]);error=float(np.linalg.norm(wanted-w['b__'+side+'_Foot__'][0]));maxfoot=max(maxfoot,error);check(error<.009,'Native feet retain original contact goals')
   frames+=1
  raw=ClipResource();raw.read(io.BytesIO((OUT/row['file']).read_bytes()));actual=[(e.id,e.time_code)for e in raw.event_table.events];expected=[(int(re.search(r'^event=(\d+)',e['text'],re.M)[1]),e['time_ms']/1000)for e in anim['events']if e['type']==1005];check(len(actual)==len(expected)and all(a[0]==b[0]and abs(a[1]-b[1])<.00001 for a,b in zip(actual,expected)),'Original script event IDs, multiplicity and times survive packing');events[row['source']]=actual
  if row['source'].endswith('-loop'):check(sum(e[0]==200 for e in actual)==1,'Exactly one off attempt per loop, not one for each duplicate event= field')
 native=SkeletonRig();native.read(io.BytesIO((O/'accessories/WorkbenchRemote.rig').read_bytes()));rig=Skeleton({b.name:dict(p=np.array(b.position),q=unit(np.array(b.orientation)),parent=b.parent.name if b.parent else None)for b in native.bones});source,_=skeleton(factory.BY['tvaccessoryremote_cres']);negative=[]
 for age,label,bond in [('a','Adult',B/'research/animations/afBottomPantsSkinnyLegLowRise_longnormal.bond'),('c','Child',O/'research/child_remote/cuBottomShortsPEnormal.bond')]:
  graph=next(r for r in rows if r['name']=='ElanvrOFB0350RemotePound'+label);prop=next(r for r in rows if r['name']==graph['states']['Start']['remote']);check(prop['grip']=='l_hand_grip'and prop['grip_age']==age,'Left-hand calibration matches actor age');error=grip_error(age,prop,rig,source,bond);maxgrip=max(maxgrip,error);check(error<.004,'Serialized remote prop matches original local left-hand frame');check(grip_error(age,prop,rig,source,bond,True)>.02,'Reject missing hand calibration');negative.append('omitted_'+label.lower()+'_grip')
  check(graph['states']['Loop']==graph['states']['Loop2'],'Alternating finite loop states play identical original clips');check('Loop'not in graph['transitions']['Loop']and not graph['transitions']['Exit'],'No same-state replay or terminal restart')
 dump(O/'tests/remote_pound_motion_verification.json',dict(status='PASS',checks=COUNT,body_frames=frames,max_horizontal_root_error_m=maxroot,max_native_leg_accommodation_m=maxlower,max_foot_goal_error_m=maxfoot,max_local_grip_error_m=maxgrip,script_events=events,negative_controls=negative,native_game_executed=False,scope='Serialized age-specific skeletal clips, source root/foot goals, left-hand prop frame, script events and finite graph transitions. Runtime controller has separate boundary tests; native SACS/render/skin contact unverified.'))
 print('Remote pound packed motion PASS:',COUNT,'checks;',frames,'body frames; errors:',maxroot,maxfoot,maxgrip)
if __name__=='__main__':main()
