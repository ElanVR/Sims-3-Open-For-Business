"""Original RobotGlobals motion with the hidden NPC root_grip frame baked in.

Object clips target the visible robot. Their body translations compensate for
the NPC carrier; exporting the object clips alone puts the mesh below ground.
The base-contained Start pose has no NPC. All other phases compose both ANIMs
without creating an extra Sim in TS3. The base station has a separate rig.
"""
from pathlib import Path
import sys,json,math,struct,inspect
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B/'tools'),str(B)]
import numpy as np
import build_workbench_animations_0350 as motion
from animation_retarget import COORDINATES,source_pose,source_skeleton,rotate,multiply,inverse,unit,IDENTITY
from build_trade_objects import skeleton
from build_business_animations import make_clip,rcol_chunks
import build_trade_animations as jazz
from s3py.animation import ClipResource,EventSACS
import io
from package_mod import fnv
from research_workbenches_0350 import O,dump
OUT=O/'robot_motion'
SPECS=[(14,'robotRoverHydro','7F4A54F6'),(15,'robotRoverClean','7F7A90F3'),(16,'robotHoverSentry','7F60F6CF'),(17,'robotHoverMunchie','7FF275F8')]
PHASES={'Start':0,'Off':1,'On':2,'LoopWalk':4,'LoopWalkBad':5,'PowerOn':6,'PowerOff':7,'Undock':9,'Dock':10,'LoopIdle':12}
def main():
 OUT.mkdir(exist_ok=True);motion.OUT=OUT;logic=json.loads((O/'research/original/EP3_logic.json').read_text(encoding='utf8'));resources=[];graphs=[];carrier_proof=json.loads((O/'research/robot_carrier.json').read_text(encoding='utf8'));paths={p.name.lower():p for p in motion.A.glob('*.bin')};carrier_rig=source_skeleton();prior=OUT/'manifest.json';backup=O/'research/robot_motion_uncomposed_manifest.json'
 if prior.exists()and not backup.exists():dump(backup,json.loads(prior.read_text(encoding='utf8')))
 for recipe,stem,group in SPECS:
  strings=next(r['strings']for r in logic['other']if r['group']==group and r['instance']=='0086');simstrings=next(r['strings']for r in logic['other']if r['group']==group and r['instance']=='0081');rig,_=skeleton(motion.BY[stem.lower()+'_cres']);states={'Enter':{}};phases=dict(PHASES)
  if recipe in[14,15]:phases.update(Work=19,WorkBad=20)
  for phase,index in phases.items():
   source=strings[index];path=paths[(source+'_anim.bin').lower()];anim=motion.read_anim(path);loop=phase.startswith('Loop');count=max(2,math.ceil(anim['duration_ms']*.03)+(0 if loop else 1));poses=[];carrier_source=None;carrier=None
   if phase!='Start':
    carrier_source=simstrings[index]
    if carrier_source in['','.']:carrier_source=simstrings[4]if phase=='LoopWalkBad'else carrier_proof['default_pose']
    carrier_path=paths[(carrier_source+'_anim.bin').lower()];carrier=motion.read_anim(carrier_path)
   for frame in range(count):
    time=int(frame*1000/30+1/6);original,_=source_pose(rig,anim,min(anim['duration_ms'],time),False);converted={n:(rotate(COORDINATES,p),unit(multiply(multiply(COORDINATES,q),inverse(COORDINATES))))for n,(p,q)in original.items()};attachment=(np.zeros(3),IDENTITY.copy())
    if carrier:
     cp,_=source_pose(carrier_rig,carrier,min(carrier['duration_ms'],time),False);p,q=carrier_rig.world(cp,('root_grip',))['root_grip'];attachment=(rotate(COORDINATES,p),unit(multiply(multiply(COORDINATES,q),inverse(COORDINATES))))
    converted['OFB_attachment']=attachment;poses.append(converted)
   name='a2o_elanvrOFB0350_Robot'+str(recipe)+'_'+phase;key,raw=make_clip(name,None,poses,positions=True,actor='robot');raw=jazz.add_clip_events(raw,anim);resource=ClipResource();resource.read(io.BytesIO(raw));event=EventSACS();event.id=49001;event.name='OFBRobotPoseEntered';event.time_code=0;resource.event_table.events.append(event);resource.event_table.events.sort(key=lambda e:e.time_code);stream=io.BytesIO();resource.write(stream);raw=stream.getvalue();clip=motion.save(name,raw,dict(source=source,source_sha256=motion.sha(path),recipe=recipe,phase=phase,frames=count,duration_ms=anim['duration_ms'],loop_endpoint_excluded=loop,original_string_index=index,carrier_source=carrier_source,carrier_sha256=motion.sha(carrier_path)if carrier else None,carrier_bone='root_grip'if carrier else None,carrier_slot=14 if carrier else None,carrier_schema=1,pose_enter_event=49001));resources.append(clip);states[phase]={'robot':clip}
  states['Exit']={};transitions={s:[t for t in states if t not in[s,'Enter']]for s in states};transitions['Exit']=[];code=inspect.getsource(jazz.graph);old=next(line for line in code.splitlines()if'next_states=('in line);code=code.replace(old,'        next_states=list(transitions.get(state,[]))');code=code.replace("if state!='Exit':next_states+=['Exit']","if state!='Exit'and'Exit'not in next_states:next_states+=['Exit']");scope=dict(jazz.__dict__,transitions=transitions);exec(code,scope);name='ElanvrOFB0350Robot'+str(recipe);raw=bytearray(scope['graph'](name,['robot'],states))
  for off,size in rcol_chunks(raw):
   if raw[off:off+4]==b'S_SM':marker=raw.index(b'\xef\xbe\xad\xde',off,off+size);struct.pack_into('<I',raw,marker+4,9)
   elif raw[off:off+4]==b'Play':struct.pack_into('<ff',raw,off+104,0.,0.)
  p=OUT/(name+'.jazz');p.write_bytes(raw);record=dict(type=0x02d5df13,group=0,instance=fnv(name),file=p.name,name=name,sha256=motion.sha(p),states={s:{a:v['name']for a,v in clips.items()}for s,clips in states.items()},transitions=transitions);resources.append(record);graphs.append(record)
 dump(OUT/'manifest.json',dict(version='0.35.0',resources=resources,graphs=graphs,carrier_schema=1,native_game_tested=False));print('Original utility robot motion with composed carrier:',len(resources),'resources')
if __name__=='__main__':main()
