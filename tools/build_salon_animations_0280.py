"""Original TS2 seated makeover choreography rebased to fixed native TS3 route origins."""
import sys,json,math,io,hashlib,struct,copy,inspect,re
from pathlib import Path
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B/'tools'),str(B)]
import numpy as np
from animation_retarget import COORDINATES,euler,rotate,multiply,inverse,unit,source_skeleton,target_skeleton,source_pose,retarget,mapping,solve,Skeleton
from build_clothing_animations import clothing_pose
from build_trade_objects import skeleton,D
from build_business_animations import make_clip,rcol_chunks
from build_animation_transitions_0_17_5 import play_offset
import build_trade_animations as trade
from ts2_anim import decode
from s3py.animation import ClipResource,EventSACS
from s3py.animation.rig import BoneDelta
from s3py.helpers import FNV32
from package_mod import fnv
O=Path('D:/TS3_Modding_Build/OFB/salon_0_28_0');R=O/'research';OUT=O/'animations';CENTER=np.array([.5,.5,0.]);ROWS=json.loads((R/'animations/sources.json').read_text());BY={x['name']:x for x in ROWS};ASSETS={x['name'].lower():Path(x['file'])for x in json.loads((R/'assets/assets.json').read_text())};CHAIR,_=skeleton(ASSETS['chairsalon_cres']);BIND=CHAIR.world(CHAIR.bind());ORIGINS={'x':BIND['route_chairdining_0_n'],'y':BIND['route_chairsalon_0_s']};RES=[];CLIPS=[];ANIM={};SOURCES={};TARGETS={};EVENTS=[]
def source(n):
 key=n+'_anim'
 if key not in ANIM:ANIM[key]=decode(Path(BY[key]['file']).read_bytes())
 return ANIM[key]
def original(n):return ASSETS[n.lower()]
def nativepose(p,q,origin):
 op,oq=origin;np_=rotate(COORDINATES,p-CENTER);nq=unit(multiply(COORDINATES,q));ap=rotate(COORDINATES,op-CENTER);aq=unit(multiply(multiply(COORDINATES,oq),inverse(COORDINATES)));return rotate(inverse(aq),np_-ap),unit(multiply(inverse(aq),nq))
def save(name,raw,details):
 c=ClipResource();c.read(io.BytesIO(raw));end=(c.clip.max_frame_count-1)*c.clip.frame_duration;e=EventSACS();e.id=49000;e.name='OFBSalonPhaseComplete';e.time_code=end;c.event_table.events.append(e);c.event_table.events.sort(key=lambda x:x.time_code);stream=io.BytesIO();c.write(stream);raw=stream.getvalue();file=name+'.clip';(OUT/file).write_bytes(raw);row=dict(type=0x6b20c4f3,group=0,instance=ClipResource.create_key(name).i,file=file,name=name,sha256=hashlib.sha256(raw).hexdigest());RES.append(row);CLIPS.append(dict(details,**row,frames=c.clip.max_frame_count,phase_end_seconds=end,phase_end_event=49000));return row

def retarget_physical_feet(src,tgt,sp):
 # Some TS2 seated phases leave an inactive foot controller at the standing
 # origin. Re-solving that inactive target drags the pelvis through the seat.
 # The physical foot joints already contain the original active IK result.
 out,_=retarget(src,tgt,sp,feet=False);sw=src.world(sp);tw=tgt.world(out);lower=0.
 for side in 'lr':
  arm='b__'+side.upper()+'_';a=tw[arm+'Thigh__'][0];b=tw[arm+'Calf__'][0];c=tw[arm+'Foot__'][0];goal=rotate(COORDINATES,sw[side+'_foot'][0]);length=np.linalg.norm(a-b)+np.linalg.norm(b-c);horizontal=np.linalg.norm((a-goal)[[0,2]]);vertical=math.sqrt(max(0,(length-1e-5)**2-horizontal**2));lower=max(lower,a[1]-goal[1]-vertical)
 if lower>0:
  p,q=out['b__ROOT_bind__'];p=p.copy();p[1]-=lower;out['b__ROOT_bind__']=(p,q)
 results=[]
 for side in 'lr':
  arm='b__'+side.upper()+'_';end=arm+'Foot__';wanted=tgt.world(out,(end,))[end][1];a=sw[side+'_thigh'][0];b=sw[side+'_calf'][0];c=sw[side+'_foot'][0];axis=unit(c-a);hint=b-a-axis*np.dot(b-a,axis)
  if np.linalg.norm(hint)<1e-9:hint=np.array([1.,0.,0.])
  results.append(solve(tgt,out,arm+'Thigh__',arm+'Calf__',end,rotate(COORDINATES,c),rotate(COORDINATES,b+unit(hint)*.5),wanted))
 return out,results

def body(name,role,age,phase,chairsource,duration):
 anim=source(name);src=SOURCES.setdefault(age,source_skeleton('cuSkel_controls.cres'if age=='c'else'auSkel_controls.cres'));tgt=TARGETS.setdefault(age,target_skeleton('cuRig.rig'if age=='c'else'auRig.rig'));count=max(2,math.ceil(duration*.03)+1);poses=[];metrics=dict(max_hand_error_m=0.,max_foot_error_m=0.,source_pelvis_endpoints=[]);names=set(mapping().values())
 for side in 'LR':names.update(f'b__{side}_{finger}{i}__'for finger in ('Ring','Mid','Pinky','Index')for i in range(3))
 bones=dict(src.bones)
 for c in anim['targets'][0]['channels']:
  n=c['name']
  if n not in bones and 'handcontrol'in n and c['attribute']in(0,1):bones[n]=dict(p=np.zeros(3),q=np.array([0.,0.,0.,1.]),parent=n[:-3]if n.endswith('rot')else anim['targets'][0]['name'])
 src=Skeleton(bones)
 for frame in range(count):
  t=min(frame*1000/30,anim['duration_ms']);sp,ik=clothing_pose(src,anim,t)
  if role=='x'and phase in ['Start2','Loop']:
   ca=source(chairsource);cp,_=source_pose(CHAIR,ca,min(t,ca['duration_ms']),False);anchor=CHAIR.world(cp)['slot_chairsalon_0']
  else:anchor=ORIGINS[role]
  # Resolve all IK in original actor-local space, then transform its complete
  # skeleton (controllers included) through the original route/seat anchor.
  roots=[n for n,b in src.bones.items()if b['parent']is None]
  assert len(roots)==1;root=roots[0];p,q=sp[root];sp[root]=(anchor[0]+rotate(anchor[1],p),unit(multiply(anchor[1],q)));sw=src.world(sp);tp,feet=retarget_physical_feet(src,tgt,sp)
  for side in 'lr':
   arm='b__'+side.upper()+'_';end=arm+'Hand__';wanted=tgt.world(tp,(end,))[end][1];elbow=sw[side+'_forearm'][0];shoulder=sw[side+'_upperarm'][0];hand=sw[side+'_hand'][0];axis=unit(hand-shoulder);hint=elbow-shoulder-axis*np.dot(elbow-shoulder,axis)
   if np.linalg.norm(hint)<1e-9:hint=np.array([1.,0.,0.])
   result=solve(tgt,tp,arm+'UpperArm__',arm+'Forearm__',end,rotate(COORDINATES,hand),rotate(COORDINATES,elbow+unit(hint)*.5),wanted);metrics['max_hand_error_m']=max(metrics['max_hand_error_m'],result['error'])
  metrics['max_foot_error_m']=max([metrics['max_foot_error_m']]+[x['error']for x in feet]);origin=ORIGINS[role];op,oq=origin;origin_p=rotate(COORDINATES,op-CENTER);origin_q=unit(multiply(multiply(COORDINATES,oq),inverse(COORDINATES)));p,q=tp['b__ROOT_bind__'];tp['b__ROOT_bind__']=(rotate(inverse(origin_q),p-origin_p),unit(multiply(inverse(origin_q),q)));poses.append({n:tp[n]for n in tgt.names if n in names})
  if frame in [0,count-1]:metrics['source_pelvis_endpoints'].append(list(sw['pelvis'][0]))
 clipname=('c'if age=='c'else'a')+'_elanvrOFB_salon_'+phase+'_'+role+('_childCustomer'if name.startswith('a2c')else'');key,raw=make_clip(clipname,tgt,poses,actor=role);raw=trade.add_clip_events(raw,anim);return save(clipname,raw,dict(source=name,source_sha256=BY[name+'_anim']['sha256'],role=role,age=age,phase=phase,duration_ms=duration,metrics=metrics,root_policy='Original route/animated-seat origin baked into root perframe; runtime actor origin stays at its native initial RSLT.',original_events=anim['events'],foot_ik_policy='Resolved physical foot joints; inactive standing controllers are never forced during seated reactions',unported='Facial morphs and TS2 audio events'))

def objectclip(name,label,role,phase,duration,age,grip=None,offset=0):
 anim=source(name);skel,_=skeleton(original({'chair':'chairSalon_cres','scissors':'accessoryScissors_cres','powder':'accessoryPowderPuff_cres','mirror':'accessoryHandMirrorLarge_cres'}[role]));axis=COORDINATES if role=='chair'else D;attachment=(-rotate(axis,CENTER),np.array([0.,0.,0.,1.]))if role=='chair'else(np.zeros(3),np.array([0.,0.,0.,1.]));count=max(2,math.ceil(duration*.03)+1);poses=[]
 if grip:
  # Stylist is always adult, including when the controlling customer is a child.
  src=SOURCES.setdefault('a',source_skeleton('auSkel_controls.cres'));bond=BoneDelta();bond.read(io.BytesIO((B/'research/animations/afBottomPantsSkinnyLegLowRise_longnormal.bond').read_bytes()));side='R'if grip.startswith('r')else'L';delta=bond.deltas[FNV32.hash('b__'+side+'_Hand_slot')];g=src.bones[grip];attachment=(rotate(inverse(np.array(delta.orientation)),g['p']-np.array(delta.position)),unit(multiply(multiply(inverse(np.array(delta.orientation)),g['q']),inverse(D))))
 for frame in range(count):
  t=min(max(0,frame*1000/30-offset),anim['duration_ms']);sp,_=source_pose(skel,anim,t,False);pose={n:(rotate(axis,p),unit(multiply(multiply(axis,q),inverse(axis))))for n,(p,q)in sp.items()};pose['OFB_attachment']=attachment;poses.append(pose)
 clipname=age+'2o_elanvrOFB_salon_'+phase+'_'+role+('_childCustomer'if age=='c'else'');key,raw=make_clip(clipname,None,poses,positions=True,actor=role);record=save(clipname,raw,dict(source=name,source_sha256=BY[name+'_anim']['sha256'],role=role,phase=phase,duration_ms=duration,source_offset_ms=offset,object_axis=list(axis),attachment_position=list(attachment[0]),attachment_orientation=list(attachment[1]),stylist_grip=grip))
 # Lookup namespaces follow the corresponding actor, so publish both aliases.
 alias=('c'if age=='a'else'a')+clipname[1:];key,raw=make_clip(alias,None,poses,positions=True,actor=role);save(alias,raw,dict(source=name,source_sha256=BY[name+'_anim']['sha256'],role=role,phase=phase,duration_ms=duration,age_namespace_alias_of=clipname));return record

def graph(name,states):
 transitions=dict(Enter=['Start1','Exit'],Start1=['Start2','Exit'],Start2=['Loop','Exit'],Loop=['Loop','Good','Bad','Exit'],Good=['Exit'],Bad=['Exit'],Exit=[]);code=inspect.getsource(trade.graph);old=next(line for line in code.splitlines()if'next_states=('in line);code=code.replace(old,'        next_states=list(transitions.get(state,[]))');code=code.replace("if state!='Exit':next_states+=['Exit']","if state!='Exit' and 'Exit'not in next_states:next_states+=['Exit']");code=code.replace("(0x87 if state.startswith('Loop') and 'y' not in actors else 0x05)",'0x05');code=code.replace("0x101|(8 if state.startswith('Loop') and 'y' not in actors else 0)",'0x101');scope=dict(trade.__dict__,transitions=transitions);exec(code,scope);raw=bytearray(scope['graph'](name,['x','y','chair','scissors','powder','mirror'],states));chunks=rcol_chunks(raw);p,n=chunks[0];root=raw[p:p+n];d=root.index(struct.pack('<I',0xdeadbeef));struct.pack_into('<I',raw,p+d+4,9)
 for off,n in chunks:
  node=raw[off:off+n]
  if node[:4]!=b'Play':continue
  x=play_offset(node);flags=struct.unpack_from('<I',node,x)[0];assert not flags&0x82;struct.pack_into('<ff',raw,off+x+12,0,0)
 file=name+'.jazz';(OUT/file).write_bytes(raw);row=dict(type=0x02d5df13,group=0,instance=fnv(name),name=name,file=file,sha256=hashlib.sha256(raw).hexdigest());RES.append(row);return dict(row,actors=['x','y','chair','scissors','powder','mirror'],controlling_actor='x',transitions=transitions,states={s:{role:c['name']for role,c in roots.items()}for s,roots in states.items()},flags=9,phase_completion_roots=6)

def main():
 OUT.mkdir(parents=True,exist_ok=True);graphs=[]
 for age in ['a','c']:
  states={'Enter':{}};durations={}
  for phase,suffix in [('Start1','start-1'),('Start2','start-2'),('Loop','loop1'),('Good','stop-good'),('Bad','stop-bad')]:
   customer=('c2a'if age=='c'else'a2a')+'-makeOverChair-get-makee-'+suffix;stylist=('a2c'if age=='c'else'a2a')+'-makeOverChair-get-maker-'+suffix;chair='o2'+age+'-makeOverChair-get-make-'+suffix;duration=max(source(n)['duration_ms']for n in [customer,stylist,chair]);durations[phase]=math.ceil(duration*.03)/30;roots=dict(x=body(customer,'x',age,phase,chair,duration),y=body(stylist,'y','a',phase,chair,duration));roots['chair']=objectclip(chair,'SalonChair','chair',phase,duration,age)
   scissors='o2a-makeOverChair-scissors-'+('start-2'if phase=='Start2'else'loop1')if phase in ['Start2','Loop']else'o-makeOverChair-scissors-inHand_pose';roots['scissors']=objectclip(scissors,'SalonScissors','scissors',phase,duration,age,'r_hand_grip',3867 if phase=='Start2'else 0);roots['powder']=objectclip('o-makeOverChair-PowderPuff-puffInHand-pose','SalonPowderPuff','powder',phase,duration,age,'l_hand_grip');roots['mirror']=objectclip('o-makeOverChair-handMirrorLarge-poseInHand-pose','SalonHandMirror','mirror',phase,duration,age,'r_hand_grip');states[phase]=roots;print('Salon',age,phase,duration,'ms',flush=True)
  states['Exit']={};g=graph('ElanvrOFBSalonMakeover'+('Child'if age=='c'else''),states);g.update(age=age,durations=durations);graphs.append(g)
 # Duplicate keys can occur only for intentional age lookup aliases; require exact bytes.
 resources={}
 for r in RES:
  key=(r['type'],r['group'],r['instance'])
  if key in resources:assert resources[key]['sha256']==r['sha256'],r
  resources[key]=r
 byname={c['name']:c for c in CLIPS};continuity=[]
 for g in graphs:
  for first,second in [('Start1','Start2'),('Start2','Loop'),('Loop','Good'),('Loop','Bad')]:
   for role in ['x','y']:
    a=byname[g['states'][first][role]]['metrics']['source_pelvis_endpoints'][-1];b=byname[g['states'][second][role]]['metrics']['source_pelvis_endpoints'][0];continuity.append(dict(graph=g['name'],before=first,after=second,role=role,source_pelvis_jump_m=float(np.linalg.norm(np.array(a)-b))))
 m=dict(version='0.28.0',resources=list(resources.values()),clips=CLIPS,graphs=graphs,root_contract=dict(customer=dict(slot='RoutingSlot_0',position=[0,0,.875],heading_degrees=180),stylist=dict(slot='RoutingSlot_1',position=[0,0,-.75],heading_degrees=0),runtime_parent_changes=False,chair_center_source=list(CENTER),seat_motion='Original animated chair_trans/chair_rot/slot_chairsalon_0 baked into Start2/Loop customer root everyframe; compositeGood/Bad use original route0 frame.'),prop_contract=dict(initially_hidden=True,parent_before_binding=True,stylist_always_adult=True,scissors=dict(actor='scissors',product='OFB_SalonScissors',slot='b__R_Hand_slot',show=[201,202,203],hide=[200]),powder=dict(actor='powder',product='OFB_SalonPowderPuff',slot='b__L_Hand_slot',show=[401],hide=[400]),mirror=dict(actor='mirror',product='OFB_SalonHandMirror',slot='b__R_Hand_slot',show=[501],hide=[500])),continuity=continuity,in_game_tested=False,limitations=['Source fractional tangent reconstruction remains same established exporter.','TS2 facial morphs and sound files not imported.','Managed/native serialized-resource checks cannot certify in-game render/contact.']);(OUT/'manifest.json').write_text(json.dumps(m,indent=2));(OUT/'flow_contract.json').write_text(json.dumps({k:m[k]for k in ['graphs','root_contract','prop_contract','continuity']},indent=2));print('SALON ANIMATIONS COMPLETE',len(resources),flush=True)
if __name__=='__main__':main()
