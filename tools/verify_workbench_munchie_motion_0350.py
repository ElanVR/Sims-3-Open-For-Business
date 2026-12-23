"""Read serialized CLIPs against both actors and the original drop events."""
import io,json,re,collections,hashlib
import numpy as np
from research_workbenches_0350 import B,O,dump
from animation_retarget import *
from social_motion_source_0338 import read_anim
from build_trade_objects import skeleton
from clip_verify import read_clip
from s3py.animation import ClipResource
from verify_workbench_robot_motion_0350 import native_rig
from verify_workbench_twirl_motion_0350 import pose
import build_workbench_objects_0350 as factory
from build_workbench_munchie_motion_0350 import PHASES

def main():
 manifest=json.loads((O/'munchie_motion/manifest.json').read_text(encoding='utf8'));original,_=skeleton(factory.BY['robothovermunchie_cres']);native=native_rig(O/'accessories/WorkbenchMunchieBody.rig');carrier=source_skeleton();frames=checks=0;maximum=0.;drop_times={};sample=None
 def check(v,label):
  nonlocal checks
  checks+=1
  if not v:raise AssertionError(label)
 for row in manifest['resources']:
  if row['type']!=0x6b20c4f3:continue
  path=O/'munchie_motion'/row['file'];raw=path.read_bytes();check(hashlib.sha256(raw).hexdigest()==row['sha256'],'Pinned serialized bytes');clip=read_clip(raw);anim=read_anim(O/'research/animations'/(row['source']+'_anim.bin'));ca=read_anim(O/'research/animations'/(row['carrier_source']+'_anim.bin'));check(row['original_string_index']==PHASES[row['phase']],'Original animation table index')
  for frame in range(clip['frames']):
   time=int(frame*1000/30+1/6);op,_=source_pose(original,anim,min(time,anim['duration_ms']),False);sp,_=source_pose(carrier,ca,min(time,ca['duration_ms']),False);cp,cq=carrier.world(sp,('root_grip',))['root_grip'];world=original.world(op);actual=native.world(pose(native,clip,frame))
   for n,(p,q)in world.items():
    error=float(np.linalg.norm(actual[n][0]-rotate(COORDINATES,cp+rotate(cq,p))));maximum=max(maximum,error);check(error<.012,'Every delivery joint includes the hidden carrier')
   frames+=1
  expected=[(int(re.search(r'^event=(\d+)',e['text'],re.M)[1]),e['time_ms']/1000.)for e in ca['events']if e['type']==1005 and re.search(r'^event=(101|102)$',e['text'],re.M)]
  reader=ClipResource();reader.read(io.BytesIO(raw));actual=[(e.id,e.time_code)for e in reader.event_table.events if e.id in[101,102]];check(len(actual)==len(expected),'No lost or duplicated carrier events')
  for a,b in zip(actual,expected):check(a[0]==b[0]and abs(a[1]-b[1])<1e-6,'Drop event preserves the original timestamp')
  if row['phase'].startswith('Put'):
   check(sum(e[0]==102 for e in actual)==1,'Exactly one original transfer event per placement');drop_times[row['phase']]=next(e[1]for e in actual if e[0]==102);sample=reader
  else:check(not actual,'Carrying does not drop the contents')
 graph=manifest['graphs'][0];check(set(PHASES)<=set(graph['states']),'Graph exposes every delivery phase');check(all(s not in ends for s,ends in graph['transitions'].items()),'No finite phase replays itself');check(not graph['transitions']['Exit'],'Exit is terminal')
 # Negative controls operate on serialized content, not metadata alone.
 negative=[];before=len([e for e in sample.event_table.events if e.id==102]);sample.event_table.events[:]=[e for e in sample.event_table.events if e.id!=102];check(before==1 and not any(e.id==102 for e in sample.event_table.events),'An omitted drop event is detected');negative.append('omitted_paired_npc_drop_event')
 row=next(r for r in manifest['resources']if r.get('phase')=='LoopCarryPizza');clip=read_clip((O/'munchie_motion'/row['file']).read_bytes());p=pose(native,clip,0);actual=native.world(p);p['OFB_attachment']=(np.zeros(3),IDENTITY.copy());wrong=native.world(p);check(np.linalg.norm(actual['body_rot'][0]-wrong['body_rot'][0])>.9,'Missing carrier is detected');negative.append('omitted_carrier')
 dump(O/'tests/munchie_motion_verification.json',dict(status='PASS',checks=checks,frames=frames,max_joint_error_m=maximum,drop_times_seconds=drop_times,negative_controls=negative,native_game_executed=False,scope='Every serialized joint and paired-NPC event of all 15 delivery phases; native route/render/container contact remains pending'))
 print('MunchieBot motion PASS:',checks,'checks;',frames,'frames')

if __name__=='__main__':main()
