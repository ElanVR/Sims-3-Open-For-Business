"""Private MunchieBot carry/drop phases with the original hidden NPC frame.

Reuses the already verified startup/dock clips by reference. No released or
previous robot CLIP is rewritten, and finite drops have no self-transition.
"""
import io,json,math,struct,inspect,re
import numpy as np
import build_workbench_robot_motion_0350 as base
import build_workbench_animations_0350 as motion
from research_workbenches_0350 import O,B,dump
from animation_retarget import COORDINATES,source_pose,source_skeleton,rotate,multiply,inverse,unit
from build_trade_objects import skeleton
from build_business_animations import make_clip,rcol_chunks
import build_trade_animations as jazz
from s3py.animation import ClipResource,EventSACS
from package_mod import fnv

OUT=O/'munchie_motion'
PHASES={**{'LoopCarry'+food:19+n for n,food in enumerate(['Plate','Chinese','Pizza'])},**{'Put'+food+height:25+3*h+n for h,height in enumerate(['Floor','Coffee','Table','Counter'])for n,food in enumerate(['Plate','Chinese','Pizza'])}}

def main():
 OUT.mkdir(exist_ok=True);motion.OUT=OUT;logic=json.loads((O/'research/original/EP3_logic.json').read_text(encoding='utf8'))
 source=next(r['strings']for r in logic['other']if r['group']=='7FF275F8'and r['instance']=='0086');simsource=next(r['strings']for r in logic['other']if r['group']=='7FF275F8'and r['instance']=='0081');paths={p.name.lower():p for p in motion.A.glob('*.bin')};obj,_=skeleton(motion.BY['robothovermunchie_cres']);carrier=source_skeleton();resources=[]
 prior=json.loads((O/'robot_motion/manifest.json').read_text(encoding='utf8'));old=next(r for r in prior['graphs']if r['name']=='ElanvrOFB0350Robot17');byname={r['name']:r for r in prior['resources']if 'name'in r};states={phase:{actor:byname[name]for actor,name in clips.items()}for phase,clips in old['states'].items()}
 for phase,index in PHASES.items():
  anim=motion.read_anim(paths[(source[index]+'_anim.bin').lower()]);loop=phase.startswith('Loop');count=max(2,math.ceil(anim['duration_ms']*.03)+(0 if loop else 1));carrier_name=simsource[index]
  if carrier_name in['','.']:carrier_name='a-hoverBot-onPose'
  cp=paths[(carrier_name+'_anim.bin').lower()];ca=motion.read_anim(cp);poses=[]
  for frame in range(count):
   time=int(frame*1000/30+1/6);op,_=source_pose(obj,anim,min(time,anim['duration_ms']),False);pose={n:(rotate(COORDINATES,p),unit(multiply(multiply(COORDINATES,q),inverse(COORDINATES))))for n,(p,q)in op.items()};sp,_=source_pose(carrier,ca,min(time,ca['duration_ms']),False);p,q=carrier.world(sp,('root_grip',))['root_grip'];pose['OFB_attachment']=(rotate(COORDINATES,p),unit(multiply(multiply(COORDINATES,q),inverse(COORDINATES))));poses.append(pose)
  name='a2o_elanvrOFB0350_Munchie_'+phase;key,raw=make_clip(name,None,poses,positions=True,actor='robot');raw=jazz.add_clip_events(raw,anim)
  # The visible object's ANIM has no drop event. It belongs to the hidden
  # NPC's paired animation, which this GameObject replaces. Preserve one
  # event per authored record (the text repeats event=102 twice).
  carrier_events=dict(ca,events=[e for e in ca['events']if e['type']==1005 and re.search(r'^event=(101|102)$',e['text'],re.M)])
  raw=jazz.add_clip_events(raw,carrier_events);resource=ClipResource();resource.read(io.BytesIO(raw));event=EventSACS();event.id=49001;event.name='OFBRobotPoseEntered';event.time_code=0;resource.event_table.events.append(event);resource.event_table.events.sort(key=lambda e:e.time_code);s=io.BytesIO();resource.write(s)
  clip=motion.save(name,s.getvalue(),dict(source=source[index],source_sha256=motion.sha(paths[(source[index]+'_anim.bin').lower()]),recipe=17,phase=phase,frames=count,duration_ms=anim['duration_ms'],original_string_index=index,loop_endpoint_excluded=loop,carrier_source=carrier_name,carrier_sha256=motion.sha(cp),pose_enter_event=49001));resources.append(clip);states[phase]={'robot':clip};print(phase,count,'frames',flush=True)
 # Explicit loop state flags are required; the shared authoring helper
 # recognises LoopCarry while the independent verifier checks its name too.
 transitions={s:[t for t in states if t not in[s,'Enter']]for s in states};transitions['Exit']=[];code=inspect.getsource(jazz.graph);oldline=next(line for line in code.splitlines()if'next_states=('in line);code=code.replace(oldline,'        next_states=list(transitions.get(state,[]))').replace("if state!='Exit':next_states+=['Exit']","if state!='Exit'and'Exit'not in next_states:next_states+=['Exit']");scope=dict(jazz.__dict__,transitions=transitions);exec(code,scope);name='ElanvrOFB0350Munchie';raw=bytearray(scope['graph'](name,['robot'],states))
 for off,size in rcol_chunks(raw):
  if raw[off:off+4]==b'S_SM':marker=raw.index(b'\xef\xbe\xad\xde',off,off+size);struct.pack_into('<I',raw,marker+4,9)
  elif raw[off:off+4]==b'Play':struct.pack_into('<ff',raw,off+104,0.,0.)
 file=OUT/(name+'.jazz');file.write_bytes(raw);graph=dict(type=0x02d5df13,group=0,instance=fnv(name),file=file.name,name=name,sha256=motion.sha(file),states={s:{a:v['name']for a,v in clips.items()}for s,clips in states.items()},transitions=transitions);resources.append(graph)
 dump(OUT/'manifest.json',dict(version='0.35.0',resources=resources,graphs=[graph],references='robot_motion',carrier_schema=1,native_game_tested=False,limitations=['Original audio and native food delivery/render contacts still pending']))
 print('MunchieBot original delivery motion:',len(resources),'resources')

if __name__=='__main__':main()
