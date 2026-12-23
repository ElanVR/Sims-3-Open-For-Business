"""Add original Stun Ray skeletal phases; preserve every released resource."""
from pathlib import Path
import sys,json,math,inspect,io,struct,hashlib
ROOT=Path(__file__).resolve().parents[1];sys.path[:0]=[str(ROOT/'tools'),str(ROOT)]
import numpy as np
import build_business_scenes_0340 as human
import build_workbench_animations_0350 as motion
import build_trade_animations as jazz
from animation_retarget import *
from social_motion_source_0338 import read_anim
from build_trade_objects import skeleton
from build_business_animations import make_clip,rcol_chunks
from build_sentry_lift_03521 import shifted_payload
from verify_trade_synchronization import inspect as graph_states
from clip_verify import read_clip
from ts2_reader import Package
from dbpf import read_index,read_resource
from package_mod import fnv
from s3py.animation import ClipResource
S=Path('D:/TS3_Modding_Build/OFB/sentry_shock_0_35_23');A=S/'source';OUT=S/'assets'
BASE=Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.35.22/Elanvr_OpenForBusiness_TS3.package')
BASE_HASH='423950f15a0967f7c250c12166e4d2ccafb5d9256fc9dde887b9cc483a29abe7'
GRAPH='ElanvrOFB03523Sentry';LIFT=1.3102405071258545
SPECS=[('StunStart','start','a2a-hoverBot-sentryBot-fireStunRay-stunnee-start'),('StunLoop','loopElectrocute','a-react-electrocuted-loopStanding'),('StunStop','stop','a-react-electrocuted-stop-standing')]
def sha(p):return hashlib.sha256(Path(p).read_bytes()).hexdigest()
def main():
 S.mkdir(exist_ok=True);A.mkdir(exist_ok=True);OUT.mkdir(exist_ok=True);assert sha(BASE)==BASE_HASH
 names={n.lower()+'_anim'for _,suffix,victim in SPECS for n in [victim,'a2a-hoverBot-sentryBot-fireStunRay-stunner-'+suffix,'o2a-hoverBot-sentryBot-fireStunRay-stunner-'+suffix]}
 catalog=json.loads((ROOT/'research/animations/ts2_catalog.json').read_text(encoding='utf8'));selected=[r for r in catalog if r['name'].lower()in names];assert len(selected)==len(names);packages={}
 for r in selected:
  p=Path(r['package']);pkg=packages.get(str(p))
  if pkg is None:packages.clear();pkg=Package(p);packages[str(p)]=pkg
  key=tuple(int(v,16)for v in r['tgi']);raw=pkg.read(next(e for e in pkg.entries if e[:3]==key));assert hashlib.sha256(raw).hexdigest()==r['sha256'];(A/(r['name']+'.bin')).write_bytes(raw)
 (S/'source_manifest.json').write_text(json.dumps(selected,indent=2)+'\n',encoding='utf8')
 index={e[:3]:e for e in read_index(BASE)};oldraw=read_resource(BASE,index[(0x02d5df13,0,fnv('ElanvrOFB03521SentryLift'))]);old=graph_states(oldraw)
 phases=['Start','Off','On','LoopWalk','LoopWalkBad','PowerOn','PowerOff','Undock','Dock','LoopIdle'];states={'Enter':{}}
 for phase in phases:
  plays=old[FNV32.hash(phase)]['plays'];assert len(plays)==1;states[phase]={'robot':dict(instance=plays[0]['instance'])}
 obj,_=skeleton(motion.BY['robothoversentry_cres']);carrier=source_skeleton();resources=[];details=[]
 for phase,suffix,victim in SPECS:
  object_name='o2a-hoverBot-sentryBot-fireStunRay-stunner-'+suffix;carrier_name='a2a-hoverBot-sentryBot-fireStunRay-stunner-'+suffix
  oa=read_anim(A/(object_name+'_anim.bin'));ca=read_anim(A/(carrier_name+'_anim.bin'));va=read_anim(A/(victim+'_anim.bin'));duration=max(oa['duration_ms'],ca['duration_ms'],va['duration_ms']);count=max(2,math.ceil(duration*.03)+1)
  scope=dict(human.__dict__);scope['A']=A;scope['OUT']=OUT
  code=inspect.getsource(human.convert).replace('elanvrOFB0340_','elanvrOFB03523_').replace("count=math.ceil(anim['duration_ms']*.03)+1",'count='+str(count))
  code=code.replace('tp,feet=retarget(ss,tgt,sp);',"tp,feet=retarget(ss,tgt,sp,feet=any(c['begin'] in [high_hash(s+'_thigh') for s in 'lr'] for c in anim['targets'][0]['ik']));")
  code=code.replace("for s in'lr':\n   p=","for s in'lr':\n   if not any(c['begin']==high_hash(s+'_upperarm') for c in anim['targets'][0]['ik']):continue\n   p=")
  exec(code,scope);v=scope['convert']((dict(source=victim,source_age='a',target_age='a',role='x',scaled_original=False),None),True);v['file']=str(OUT/v['file']);v.update(phase=phase,actor='x');resources.append(v)
  poses=[]
  for frame in range(count):
   time=int(frame*1000/30+1/6);op,_=source_pose(obj,oa,min(time,oa['duration_ms']),False);p={n:(rotate(COORDINATES,t),unit(multiply(multiply(COORDINATES,q),inverse(COORDINATES))))for n,(t,q)in op.items()};cp,_=source_pose(carrier,ca,min(time,ca['duration_ms']),False);t,q=carrier.world(cp,('root_grip',))['root_grip'];p['OFB_attachment']=(rotate(COORDINATES,t),unit(multiply(multiply(COORDINATES,q),inverse(COORDINATES))));poses.append(p)
  name='a2o_elanvrOFB03523_Sentry_'+phase;key,raw=make_clip(name,None,poses,positions=True,actor='robot');raw=jazz.add_clip_events(raw,oa);raw=jazz.add_clip_events(raw,ca)
  payload=shifted_payload(raw,LIFT,name);clip=ClipResource();clip.read(io.BytesIO(raw));clip.clip.write=lambda stream:stream.write(payload);stream=io.BytesIO();clip.write(stream);p=OUT/(phase+'_robot.clip');p.write_bytes(stream.getvalue());r=dict(type=0x6b20c4f3,group=0,instance=key,file=str(p),sha256=sha(p),name=name,phase=phase,actor='robot');resources.append(r);states[phase]={'robot':r,'x':v}
  details.append(dict(phase=phase,object_source=object_name,carrier_source=carrier_name,victim_source=victim,frames=count,duration_ms=duration,uncompensated_pose_sha256=hashlib.sha256(raw).hexdigest()))
 states['Exit']={};transitions={s:[t for t in states if t not in [s,'Enter']]for s in states};transitions['Exit']=[]
 code=inspect.getsource(jazz.graph);line=next(l for l in code.splitlines()if 'next_states=('in l);code=code.replace(line,'        next_states=list(transitions.get(state,[]))').replace("if state!='Exit':next_states+=['Exit']","if state!='Exit'and'Exit'not in next_states:next_states+=['Exit']");scope=dict(jazz.__dict__,transitions=transitions);exec(code,scope);raw=bytearray(scope['graph'](GRAPH,['robot','x'],states));parts=rcol_chunks(raw)
 # Restore every previous state's flags and complete Play payload verbatim,
 # changing only the actor chunk reference to its new table index.
 original_parts=rcol_chunks(oldraw);chunks={i:oldraw[o:o+n]for i,(o,n)in enumerate(original_parts)}
 generated=graph_states(raw)
 for off,size in parts:
  tag=raw[off:off+4]
  if tag==b'S_SM':marker=raw.index(b'\xef\xbe\xad\xde',off,off+size);struct.pack_into('<I',raw,marker+4,9)
  elif tag==b'S_St':
   state=struct.unpack_from('<I',raw,off+8)[0]
   if state in old:struct.pack_into('<I',raw,off+12,old[state]['flags'])
 for state,data in generated.items():
  for play in data['plays']:
   off,size=parts[play['node']]
   if state in old and old[state]['plays']:
    prior=chunks[old[state]['plays'][0]['node']];actor_ref=bytes(raw[off+120:off+124]);assert len(prior)==size;raw[off:off+size]=prior;raw[off+120:off+124]=actor_ref
   else:
    flags=0x8005|(0x2000 if play['actor']==FNV32.hash('robot')else 0);struct.pack_into('<I',raw,off+92,flags);struct.pack_into('<ff',raw,off+104,0. if play['actor']==FNV32.hash('robot')else .15,0.)
 p=OUT/(GRAPH+'.jazz');p.write_bytes(raw);resources.append(dict(type=0x02d5df13,group=0,instance=fnv(GRAPH),name=GRAPH,file=str(p),sha256=sha(p)))
 for r in resources:assert (r['type'],r['group'],r['instance'])not in index
 report=dict(status='PASS',base=str(BASE),base_sha256=BASE_HASH,graph=GRAPH,lift=LIFT,resources=resources,phases=details,sources={str(Path(__file__).relative_to(ROOT)):sha(__file__)},native_game_executed=False)
 (S/'assets_manifest.json').write_text(json.dumps(report,indent=2)+'\n',encoding='utf8');print('Added original Sentry stun phases:',len(resources),'resources',flush=True)
if __name__=='__main__':main()
