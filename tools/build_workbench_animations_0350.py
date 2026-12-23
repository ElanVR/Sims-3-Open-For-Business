"""Original station choreography using explicit corrected 0.33.8 curves/IK.

The flower supply clip contacts the moving refrigerator handle. Its sole
external IK target is resolved against the paired original object animation,
in the actor's original route frame, before retargeting.
"""
from pathlib import Path
import sys,io,math,json,copy,struct,hashlib,inspect,concurrent.futures
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B/'tools'),str(B)]
import numpy as np
from animation_retarget import *
from build_business_scenes_0340 import dynamic,pose_at
from social_motion_source_0338 import read_anim
from build_trade_objects import skeleton
from build_business_animations import make_clip,rcol_chunks
from build_clothing_animations import high_hash
import build_trade_animations as jazz
from s3py.animation import ClipResource,EventSACS
from package_mod import fnv
from research_workbenches_0350 import O,dump
A=O/'research/animations';OUT=O/'animations';ROWS=json.loads((O/'research/assets/assets.json').read_text(encoding='utf8'));BY={r['name'].lower():Path(r['file'])for r in ROWS}
KINDS={'Toys':('toyBench','7FF12AA5'),'Flowers':('craftFlowerArranging','7F5D4939'),'Robotics':('craftingStationRobot','7F380FCE')}
PHASES=['Low','Medium','High','Start','Supply','LoopStop','Failure','Success','ReadyStop','Stop','Resume','Leave']
PROP_RESOURCES=[]
def sha(p):return hashlib.sha256(Path(p).read_bytes()).hexdigest()
def save(name,raw,meta):
 clip=ClipResource();clip.read(io.BytesIO(raw));end=(clip.clip.max_frame_count-1)*clip.clip.frame_duration;e=EventSACS();e.id=49000;e.name='OFBWorkbenchPhaseComplete';e.time_code=end;clip.event_table.events.append(e);clip.event_table.events.sort(key=lambda e:e.time_code);stream=io.BytesIO();clip.write(stream);f=OUT/(name+'.clip');f.write_bytes(stream.getvalue());return dict(type=0x6b20c4f3,group=0,instance=ClipResource.create_key(name).i,name=name,file=f.name,sha256=sha(f),**meta)
def convert(task):
 kind,index,simname,objname=task;requested=objname
 if objname=='o2a-toyBench-build-medSkill-loop':objname='02a-toyBench-build-medSkill-loop' # Original ANIM is actually named with zero, not letter o.
 stem,group=KINDS[kind];obj,_=skeleton(BY[stem.lower()+'_cres']);route=next(n for n in obj.names if n.startswith('route_'));origin=obj.world(obj.bind())[route];op,oq=origin;axis=COORDINATES;center=np.array([.5,0.,0.]);sim=read_anim(A/(simname+'_anim.bin'));ob=read_anim(A/(objname+'_anim.bin'));duration=max(sim['duration_ms'],ob['duration_ms']);count=max(2,math.ceil(duration*.03)+1);src=dynamic(sim,'a');tgt=target_skeleton('auRig.rig');objecthashes={high_hash(n):n for n in obj.names};external=[];originalik=copy.deepcopy(sim['targets'][0]['ik'])
 for chain in sim['targets'][0]['ik']:
  for goal in chain['targets']:
   if goal['type']==2:
    bone=objecthashes[goal['bone']];alias='craft:'+bone;external.append((alias,bone));goal['type']=1;goal['bone']=high_hash(alias)
 keep=set(mapping().values())
 for side in'LR':keep.update(f'b__{side}_{finger}{i}__'for finger in('Ring','Mid','Pinky','Index')for i in range(3))
 body=[];objectposes=[];memory={};maximum=0.;maxfoot=0.;endpoints=[]
 for frame in range(count):
  time=min(duration,int(frame*1000/30+1/6));obpose,_=source_pose(obj,ob,min(time,ob['duration_ms']),False);bones=dict(src.bones)
  for alias,bone in external:
   p,q=obj.world(obpose)[bone];bones[alias]=dict(p=rotate(inverse(oq),p-op),q=unit(multiply(inverse(oq),q)),parent=None)
  active=Skeleton(bones);sp,metrics=pose_at(active,sim,min(time,sim['duration_ms']),None,memory)
  # Original body clip is authored relative to its CRES routing slot. Bake
  # the complete actor through that frame, then rebase to the same native
  # RSLT used by RouteToSlot; no extra half-turn is applied at runtime.
  for root in[n for n,b in active.bones.items()if b['parent']is None]:
   p,q=sp[root];sp[root]=(op+rotate(oq,p),unit(multiply(oq,q)))
  tp,feet=retarget(active,tgt,sp);sw=active.world(sp)
  for side in'lr':
   arm='b__'+side.upper()+'_';end=arm+'Hand__';wanted=tgt.world(tp,(end,))[end][1];shoulder,elbow,hand=(sw[side+'_'+n][0]for n in('upperarm','forearm','hand'));direction=unit(hand-shoulder);hint=elbow-shoulder-direction*np.dot(elbow-shoulder,direction)
   if np.linalg.norm(hint)<1e-7:hint=sw[side+'_hand_ikpole'][0]-elbow
   solved=solve(tgt,tp,arm+'UpperArm__',arm+'Forearm__',end,rotate(axis,hand),rotate(axis,elbow+unit(hint)*.5),wanted);maximum=max(maximum,solved['error'])
  maxfoot=max([maxfoot]+[r['error']for r in feet]);nativep=rotate(axis,op-center);nativeq=unit(multiply(multiply(axis,oq),inverse(axis)));p,q=tp['b__ROOT_bind__'];tp['b__ROOT_bind__']=(rotate(inverse(nativeq),p-nativep),unit(multiply(inverse(nativeq),q)));body.append({n:tp[n]for n in tgt.names if n in keep})
  converted={n:(rotate(axis,p),unit(multiply(multiply(axis,q),inverse(axis))))for n,(p,q)in obpose.items()};converted['OFB_attachment']=(-rotate(axis,center),IDENTITY.copy());objectposes.append(converted)
  if frame in[0,count-1]:endpoints.append({n:list(sw[n][0])for n in['pelvis','l_hand','r_hand','l_foot','r_foot']})
 name='a_elanvrOFB0350_'+kind+'_'+PHASES[index];key,raw=make_clip(name,tgt,body,actor='x');raw=jazz.add_clip_events(raw,sim);actor=save(name,raw,dict(source=simname,source_sha256=sha(A/(simname+'_anim.bin')),frames=count,duration_ms=duration,kind=kind,phase=PHASES[index],max_hand_error_m=maximum,max_foot_error_m=maxfoot,original_ik=originalik,external_object_contacts=external,endpoints=endpoints))
 name='a2o_elanvrOFB0350_'+kind+'_'+PHASES[index];key,raw=make_clip(name,None,objectposes,positions=True,actor='station');raw=jazz.add_clip_events(raw,ob);station=save(name,raw,dict(source=objname,original_string_reference=requested,source_sha256=sha(A/(objname+'_anim.bin')),frames=count,duration_ms=duration,kind=kind,phase=PHASES[index],source_center=list(center),axis=list(axis)));print(kind,PHASES[index],count,'frames',flush=True);return actor,station
def prop_clip(kind,phase,role,stem,source,grip=None,age='a',native_bond=None):
 rig,_=skeleton(BY[stem.lower()+'_cres']);anim=read_anim(A/(source+'_anim.bin'));attachment=(np.zeros(3),IDENTITY.copy())
 if grip:
  from s3py.animation.rig import BoneDelta
  from s3py.helpers import FNV32
  bond=BoneDelta();bond.read(io.BytesIO(Path(native_bond or B/'research/animations/afBottomPantsSkinnyLegLowRise_longnormal.bond').read_bytes()));side='R'if grip=='r_hand_grip'else'L';delta=bond.deltas[FNV32.hash('b__'+side+'_Hand_slot')];g=source_skeleton('cuSkel_controls.cres'if age=='c'else'auSkel_controls.cres').bones[grip];attachment=(rotate(inverse(np.array(delta.orientation)),g['p']-np.array(delta.position)),unit(multiply(multiply(inverse(np.array(delta.orientation)),g['q']),inverse(COORDINATES))))
 count=max(2,math.ceil(anim['duration_ms']*.03)+1);poses=[]
 for frame in range(count):
  sp,_=source_pose(rig,anim,min(anim['duration_ms'],int(frame*1000/30+1/6)),False);pose={n:(rotate(COORDINATES,p),unit(multiply(multiply(COORDINATES,q),inverse(COORDINATES))))for n,(p,q)in sp.items()};pose['OFB_attachment']=attachment;poses.append(pose)
 name='a2o_elanvrOFB0350_'+kind+'_'+phase+'_'+role;key,raw=make_clip(name,None,poses,positions=True,actor=role);record=save(name,raw,dict(source=source,source_sha256=sha(A/(source+'_anim.bin')),frames=count,kind=kind,phase=phase,role=role,grip=grip,grip_age=age,native_bond=str(native_bond)if native_bond else None,attachment=[list(attachment[0]),list(attachment[1])],prop=True));PROP_RESOURCES.append(record);return record
def phase_props(kind,phase):
 if kind=='Toys':specs={'toolRight':('accessoryToolsHammer','o-toyBench-hammer-startingpose','r_hand_grip'),'materialRaw':('accessoryToyMaterial','o-toyBench-toyMaterial-pose',None),'materialWork':('accessoryToyMaterialWorkState','o-toyBench-toyMaterial-pose',None)}
 elif kind=='Robotics':specs={'toolRight':('accessoryToolsScrewDriver','o-accessoryToolsScrewDriver-robotStation-rhand-pose','r_hand_grip'),'toolLeft':('accessoryToolsWrench','o-accessoryToolsWrench-robotStation-lhand-pose','l_hand_grip'),'materialRaw':('accessoryCraftingStationRobotRawState','o-accessoryCraftingStationRobotRawState-stationArm',None),'materialWork':('accessoryCraftingStationRobotRawState','o-accessoryCraftingStationRobotRawState-counter',None)}
 else:
  specs={'toolRight':('accessoryFlowersBundle','o-accessoryFlowersBundle-poseInHand-pose','r_hand_grip')}
  suffix={'Low':'lowSkill-loop','Medium':'medSkill-loop','High':'highSkill-loop','Supply':'supply'}.get(phase)
  if suffix:specs['materialWork']=('accessoryFlowersPartialCompletion','o2a-flowerArranging-flowersPartialCompletion-build-'+suffix,None)
 return {role:prop_clip(kind,phase,role,*spec)for role,spec in specs.items()}
def graph(kind,pairs):
 states={'Enter':{}}
 for i,(actor,station)in enumerate(pairs):
  states[PHASES[i]]=dict(x=actor,station=station,**phase_props(kind,PHASES[i]))
  if i<3:states[PHASES[i]+'2']=dict(states[PHASES[i]])
 states['Exit']={};transitions={name:[s for s in states if s not in[name,'Enter']]for name in states};transitions['Exit']=[]
 code=inspect.getsource(jazz.graph);old=next(line for line in code.splitlines()if'next_states=('in line);code=code.replace(old,'        next_states=list(transitions.get(state,[]))');code=code.replace("if state!='Exit':next_states+=['Exit']","if state!='Exit'and'Exit'not in next_states:next_states+=['Exit']");code=code.replace("(0x87 if state.startswith('Loop') and 'y' not in actors else 0x05)",'0x05');scope=dict(jazz.__dict__,transitions=transitions);exec(code,scope);name='ElanvrOFBWorkbench'+kind;actors=['x','station']+sorted({actor for state in states.values()for actor in state if actor not in ['x','station']});raw=bytearray(scope['graph'](name,actors,states))
 for off,size in rcol_chunks(raw):
  if raw[off:off+4]==b'S_SM':marker=raw.index(b'\xef\xbe\xad\xde',off,off+size);struct.pack_into('<I',raw,marker+4,9)
  if raw[off:off+4]==b'S_St':flags=struct.unpack_from('<I',raw,off+12)[0];struct.pack_into('<I',raw,off+12,flags&~8)
  if raw[off:off+4]==b'Play':flags=struct.unpack_from('<I',raw,off+92)[0];struct.pack_into('<ff',raw,off+104,0. if flags&0x2000 else .1,0.)
 file=OUT/(name+'.jazz');file.write_bytes(raw);return dict(type=0x02d5df13,group=0,instance=fnv(name),name=name,file=file.name,sha256=sha(file),states={s:{a:c['name']for a,c in v.items()}for s,v in states.items()},transitions=transitions)
def main():
 OUT.mkdir(exist_ok=True);logic=json.loads((O/'research/original/EP3_logic.json').read_text(encoding='utf8'));tasks=[]
 for kind,(stem,group)in KINDS.items():
  sim=next(r['strings']for r in logic['other']if r['group']==group and r['instance']=='0081');obj=next(r['strings']for r in logic['other']if r['group']==group and r['instance']=='0086');tasks.extend((kind,i,sim[i],obj[i])for i in range(12))
 if '--props-only'in sys.argv:
  prior=json.loads((OUT/'manifest.json').read_text(encoding='utf8'))['resources'];results=[]
  for kind,i,_,_ in tasks:
   results.append(tuple(next(r for r in prior if r.get('kind')==kind and r.get('phase')==PHASES[i]and r['name'].startswith(prefix)and not r.get('prop'))for prefix in ['a_elanvr','a2o_elanvr']))
 else:
  with concurrent.futures.ProcessPoolExecutor(max_workers=2)as pool:results=list(pool.map(convert,tasks))
 resources=[r for pair in results for r in pair];graphs=[]
 for n,kind in enumerate(KINDS):g=graph(kind,results[n*12:(n+1)*12]);graphs.append(g);resources.append(g)
 resources.extend(PROP_RESOURCES);assert len({(r['type'],r['group'],r['instance'])for r in resources})==len(resources)
 dump(OUT/'manifest.json',dict(version='0.35.0',resources=resources,graphs=graphs,native_game_tested=False,limitations=['TS2 audio/facial morphs are not converted by the skeletal motion exporter.','Props and product behavior must pass their independent release gates before installation.']));print('Workbench skeleton clips complete',len(resources))
if __name__=='__main__':main()
