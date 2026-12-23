"""Original repair of both robot bases, isolated from accepted scene assets.

RobotGlobals 2014 routes to global radial SLOT 0 (1..3, optimal 1), not the
robot launch slot. The body uses authored self IK; no extra slot turn/rebase.
"""
import sys,inspect,math
from pathlib import Path
import numpy as np
from research_workbenches_0350 import B,O,dump
import build_business_scenes_0340 as body
import build_workbench_animations_0350 as motion
import build_workbench_servo_motion_0350 as graphs
from animation_retarget import COORDINATES,source_pose,rotate,multiply,inverse,unit,IDENTITY
from build_trade_objects import skeleton
from build_business_animations import make_clip
import build_trade_animations as events
OUT=O/'robot_repair_motion'

def main():
 OUT.mkdir(exist_ok=True);body.OUT=OUT;body.A=O/'research/animations';motion.OUT=OUT;graphs.OUT=OUT
 scope=dict(body.__dict__);code=inspect.getsource(body.convert).replace('elanvrOFB0340_','elanvrOFB0350_RobotRepair_').replace("count=math.ceil(anim['duration_ms']*.03)+1","count=max(2,math.ceil(anim['duration_ms']*.03)+1)");exec(code,scope);convert=scope['convert'];resources=[];actors={}
 for phase,suffix in [('Start','start'),('Loop','loop'),('Stop','stop')]:
  r=convert((dict(source='a2o-baseStation-repair-'+suffix,source_age='a',target_age='a',role='x',scaled_original=False),None));actors[phase]=r;resources.append(r)
 tool=motion.prop_clip('RobotRepair','Hold','tool','accessoryToolsScrewDriver','o2a-baseStation-repair-screwdriver','r_hand_grip');resources.append(tool)
 for kind,stem in [('Rover','robotBaseStationRover'),('Hover','robotBaseStationHover')]:
  rig,_=skeleton(motion.BY[stem.lower()+'_cres']);states={}
  for phase,suffix in [('Start','start'),('Loop','loop'),('Stop','stop')]:
   source='o2a-baseStation-repair-'+suffix;path=motion.A/(source+'_anim.bin');anim=motion.read_anim(path);count=max(2,math.ceil(anim['duration_ms']*.03)+1);poses=[]
   for frame in range(count):
    p,_=source_pose(rig,anim,min(anim['duration_ms'],int(frame*1000/30+1/6)),False);native={n:(rotate(COORDINATES,t),unit(multiply(multiply(COORDINATES,q),inverse(COORDINATES))))for n,(t,q)in p.items()};native['OFB_attachment']=(np.zeros(3),IDENTITY.copy());poses.append(native)
   name='a2o_elanvrOFB0350_RobotRepair_'+kind+'_'+phase;_,raw=make_clip(name,None,poses,positions=True,actor='station');raw=events.add_clip_events(raw,anim);record=motion.save(name,raw,dict(source=source,source_sha256=motion.sha(path),frames=count,phase=phase,kind=kind,source_cres=stem+'_cres',actor='station',source_center=[0.,0.,0.]));resources.append(record);states[phase]=dict(x=actors[phase],station=record,tool=tool)
  states['Loop2']=dict(states['Loop']);resources.append(graphs.graph('ElanvrOFB0350RobotRepair'+kind,states,['x','station','tool']))
 dump(OUT/'manifest.json',dict(version='0.35.0',resources=resources,native_game_tested=False,exporter_sha256=motion.sha(__file__),original_action='7F9BFA55:2014',route_contract='Global SLOT 0 radial 1..3, optimal 1, face target',ages=['teen','adult','elder'],limitations=['Original skeletal animation and screwdriver only; TS2 audio/facial morphs not converted.']))
 print('Robot repair motion:',len(resources),'resources')

if __name__=='__main__':main()
