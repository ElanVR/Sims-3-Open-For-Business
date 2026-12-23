"""Private Servo power/activation scenes, using the accepted 0.33.8 IK path.

No accepted Hire/Rally/Browse CLIP or exporter default is regenerated.
"""
from pathlib import Path
import sys,inspect,json,struct
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B/'tools'),str(B)]
import build_business_scenes_0340 as body
import build_workbench_animations_0350 as motion
import build_trade_animations as jazz
from build_business_animations import rcol_chunks
from package_mod import fnv
from research_workbenches_0350 import O,dump
OUT=O/'servo_motion'
PHASES={'Start':'a-servo-activate-pose','PowerOn':'a-servo-powerOn','PowerOff':'a-servo-powerOff','LoopOff':'a-servo-powerOff-pose','Break':'a-servo-break','LoopBroken':'a-servo-broken-pose'}
def graph(name,states,actors):
 states={'Enter':{},**states,'Exit':{}};transitions={s:[t for t in states if t not in[s,'Enter']]for s in states};transitions['Exit']=[]
 code=inspect.getsource(jazz.graph);old=next(line for line in code.splitlines()if'next_states=('in line);code=code.replace(old,'        next_states=list(transitions.get(state,[]))').replace("if state!='Exit':next_states+=['Exit']","if state!='Exit'and'Exit'not in next_states:next_states+=['Exit']");scope=dict(jazz.__dict__,transitions=transitions);exec(code,scope);raw=bytearray(scope['graph'](name,actors,states))
 for off,size in rcol_chunks(raw):
  if raw[off:off+4]==b'S_SM':marker=raw.index(b'\xef\xbe\xad\xde',off,off+size);struct.pack_into('<I',raw,marker+4,9)
  elif raw[off:off+4]==b'S_St':flags=struct.unpack_from('<I',raw,off+12)[0];struct.pack_into('<I',raw,off+12,flags&~8)
  elif raw[off:off+4]==b'Play':
   flags=struct.unpack_from('<I',raw,off+92)[0];obj=bool(flags&0x2000);struct.pack_into('<I',raw,off+92,0x2005 if obj else 5);struct.pack_into('<ff',raw,off+104,0. if obj else .1,0.)
 p=OUT/(name+'.jazz');p.write_bytes(raw);return dict(type=0x02d5df13,group=0,instance=fnv(name),name=name,file=p.name,sha256=motion.sha(p),states={s:{a:r['name']for a,r in rows.items()}for s,rows in states.items()},transitions=transitions)
def main():
 OUT.mkdir(exist_ok=True);body.OUT=OUT;body.A=O/'research/animations';motion.OUT=OUT
 # Reuse the conversion function in an isolated namespace with a private
 # resource prefix. Its original implementation and all previous assets stay.
 scope=dict(body.__dict__);code=inspect.getsource(body.convert).replace('elanvrOFB0340_','elanvrOFB0350_Servo_').replace("count=math.ceil(anim['duration_ms']*.03)+1","count=max(2,math.ceil(anim['duration_ms']*.03)+1)");exec(code,scope);convert=scope['convert'];rows=[];states={}
 for phase,source in PHASES.items():
  task=dict(source=source,source_age='a',target_age='a',role='x',scaled_original=False);r=convert((task,None),True);rows.append(r);states[phase]={'x':r}
 rows.append(graph('ElanvrOFB0350Servo',states,['x']))
 r=convert((dict(source='a2o-remote-use-standing',source_age='a',target_age='a',role='x',scaled_original=False),None));rows.append(r)
 remote=motion.prop_clip('Servo','Remote','remote','TVAccessoryRemote','o-TVAccessoryRemote-remote-use','r_hand_grip');rows.append(remote);rows.append(graph('ElanvrOFB0350Remote',{'Start':{'x':r,'remote':remote}},['x','remote']))
 child=convert((dict(source='c2o-remote-use-standing',source_age='c',target_age='c',role='x',scaled_original=False),None));rows.append(child);prop=motion.prop_clip('Servo','RemoteChild','remote','TVAccessoryRemote','o-TVAccessoryRemote-remote-use','r_hand_grip',age='c',native_bond=O/'research/child_remote/cuBottomShortsPEnormal.bond');rows.append(prop);rows.append(graph('ElanvrOFB0350RemoteChild',{'Start':{'x':child,'remote':prop}},['x','remote']))
 dump(OUT/'manifest.json',dict(version='0.35.0',resources=rows,native_game_tested=False,exporter_sha256=motion.sha(__file__),limitations=['Skeletal clips only; original audio and facial morphs are not part of this exporter.']));print('Servo power/remote motion:',len(rows),'resources')
if __name__=='__main__':main()
