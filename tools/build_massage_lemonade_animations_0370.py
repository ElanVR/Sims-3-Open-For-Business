"""Original TS2 lemonade stand and massage table choreography for TS3 (0.37.0).

Every body clip is converted from the original TS2 ANIM with the accepted
pipeline (dynamic source skeleton, pose_at IK, physical-foot retarget, arm IK)
and is baked through the TS2 frame in which it was authored, then rebased to
the native TS3 RoutingSlot the actor routes to (no runtime parent changes):

  Lemonade stand (CRES lemonadeStand, TS2 centre (0,.5,0))
    operator  origin route_crate_std_0_e (RoutingSlot_0)
              getIN and getOUT in the route_e frame (measured: getOUT starts
              at the seated pelvis expressed in route_e); makeLemonade,
              buyLemonade-seller, cleanUp-seated, smash-smashee in
              slot_crate_std_0
    customer  origin/anchor route_stand_std_0_n (RoutingSlot_1)
  Massage table (CRES tableMassage, TS2 centre (1,0,0))
    massagee  origin route_tablemassage_0_n (RoutingSlot_0); getOn in the bed
              slot position with Rz(180); massaged-* in slot_tablemassage_0
              (Rz -90); getOff and stretch in route_0_n (measured: getOff
              starts at the lying pelvis and ends standing on route_0_n)
    masseuse  origin/anchor route_tablemassage_1_n (RoutingSlot_1)

Root translation is relative to the slot without the station centre (the
0.35.4/0.28.2 alignment correction is built in, not patched afterwards).
External IK goals (type 2) are resolved against the paired original object
animation (pitcher/lemon/sugar) or the paired massagee body, in the actor's
original frame, before retargeting.  Body clips carry the 0.35.31 terminal
marker (50000+(h%997)*2+role at end-1 ms) and the 49000 phase event; Play
nodes are held ((flags|0x8000)&~0x80).  States without an original clip for an
actor hold that actor's neutral pose (hold clips sampled at a fixed time).
"""
from pathlib import Path
import sys,io,math,json,copy,struct,hashlib,inspect,concurrent.futures
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B/'tools'),str(B)]
import numpy as np
from animation_retarget import COORDINATES,IDENTITY,rotate,multiply,inverse,unit,target_skeleton,source_pose,retarget,mapping,solve,Skeleton
from build_business_scenes_0340 import dynamic,pose_at
from social_motion_source_0338 import read_anim
from build_trade_objects import skeleton
from build_business_animations import make_clip,rcol_chunks
from build_clothing_animations import high_hash
import build_trade_animations as jazz
from s3py.animation import ClipResource,EventSACS
from s3py.animation.rig import BoneDelta
from s3py.helpers import FNV32
from package_mod import fnv
O=Path('D:/TS3_Modding_Build/OFB/massage_lemonade_0_37_0');A=O/'research/animations';OUT=O/'animations'
ROWS=json.loads((O/'research/assets/assets.json').read_text(encoding='utf8'));BY={r['name'].lower():Path(r['file'])for r in ROWS}
BOND=B/'research/animations/afBottomPantsSkinnyLegLowRise_longnormal.bond'
def sha(p):return hashlib.sha256(Path(p).read_bytes()).hexdigest()
def dump(p,v):p.parent.mkdir(parents=True,exist_ok=True);p.write_text(json.dumps(v,indent=1,ensure_ascii=False,default=lambda o:o.tolist()if hasattr(o,'tolist')else str(o)),encoding='utf8')
def rz(deg):a=math.radians(deg)/2;return np.array([0.,0.,math.sin(a),math.cos(a)])
def marker(phase,role=0):
 phase=phase[:-1]if phase.endswith('2')else phase;h=17
 for c in phase:h=(h*31+ord(c))&0xffffffff
 return 50000+(h%997)*2+role
_SK={};_AN={};_TG={}
def skel(stem):
 if stem not in _SK:_SK[stem]=skeleton(BY[stem.lower()+'_cres'])[0]
 return _SK[stem]
def anim(name):
 if name not in _AN:_AN[name]=read_anim(A/(name+'_anim.bin'))
 return _AN[name]
def bind(stem,bone):return skel(stem).world(skel(stem).bind())[bone]
def frames(duration):return max(2,math.ceil(duration*.03)+1)
def sample_time(frame,duration):return min(duration,int(frame*1000/30+1/6))
STATION={'stand':('lemonadeStand',np.array([0.,.5,0.])),'table':('tableMassage',np.array([1.,0.,0.]))}
def anchor_of(station,spec):
 stem,_=STATION[station]
 if spec[0]=='bone':return bind(stem,spec[1])
 if spec[0]=='bone_rz':p,_=bind(stem,spec[1]);return p,rz(spec[2])
 raise ValueError(spec)

def retarget_physical_feet(src,tgt,sp):
 # Same as the accepted 0.28.0 seated converter: inactive foot controllers of
 # seated/lying phases would drag the pelvis; the physical joints already hold
 # the original IK result.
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

def actor_world(simname,age,anchor,t,memory):
 """Original TS2 body of an actor in station space at time t (ms)."""
 a=anim(simname);src=dynamic(a,age);sp,_=pose_at(src,a,min(t,a['duration_ms']),None,memory);ap,aq=anchor
 for root in[n for n,b in src.bones.items()if b['parent']is None]:p,q=sp[root];sp[root]=(ap+rotate(aq,p),unit(multiply(aq,q)))
 return src.world(sp)

def save(name,raw,meta,role=None,phase=None):
 clip=ClipResource();clip.read(io.BytesIO(raw));end=(clip.clip.max_frame_count-1)*clip.clip.frame_duration
 e=EventSACS();e.id=49000;e.name='OFBPhaseComplete';e.time_code=end;clip.event_table.events.append(e);ids=[49000]
 if role is not None:
  m=EventSACS();m.id=marker(phase,role);m.name='OFBBodyEnd';m.time_code=max(0.,end-.001);clip.event_table.events.append(m);ids.append(m.id)
 clip.event_table.events.sort(key=lambda x:x.time_code);stream=io.BytesIO();clip.write(stream);f=OUT/(name+'.clip');f.write_bytes(stream.getvalue())
 return dict(type=0x6b20c4f3,group=0,instance=ClipResource.create_key(name).i,name=name,file=f.name,sha256=sha(f),end_seconds=end,events_added=ids,**meta)

def body(task):
 """task: name, simname, age, role, station, anchor spec, origin spec, phase,
 duration, objects {key:(stem,anim)}, peer (simname,age,anchor spec) or None,
 hold time (ms) or None."""
 name,simname,age,role,station,aspec,ospec,phase,duration,objects,peer,hold=task
 stem,center=STATION[station];sim=copy.deepcopy(anim(simname));count=frames(duration);src=dynamic(sim,age)
 tgt=_TG.setdefault(age,target_skeleton('cuRig.rig'if age=='c'else'auRig.rig'));anchor=anchor_of(station,aspec);op,oq=anchor_of(station,ospec)
 lookup={}
 if peer:
  for n in dynamic(anim(peer[0]),peer[1]).names:lookup[high_hash(n)]=('peer',n)
 for key,(ostem,oanim)in(objects or{}).items():
  for n in skel(ostem).names:lookup.setdefault(high_hash(n),(key,n))
 external=[];unresolved=[]
 for chain in sim['targets'][0]['ik']:
  for goal in chain['targets']:
   if goal['type']==2:
    where=lookup.get(goal['bone'])
    if where is None:unresolved.append(goal['bone']);goal['type']=0;continue
    alias='ext:'+where[0]+':'+where[1];external.append((alias,where));goal['type']=1;goal['bone']=high_hash(alias)
 keep=set(mapping().values())
 for side in'LR':keep.update(f'b__{side}_{finger}{i}__'for finger in('Ring','Mid','Pinky','Index')for i in range(3))
 poses=[];memory={};pmemory={};maxhand=0.;maxfoot=0.;endpoints=[];ap,aq=anchor
 nativep=rotate(COORDINATES,op);nativeq=unit(multiply(multiply(COORDINATES,oq),inverse(COORDINATES)))
 for frame in range(count):
  t=sample_time(frame,duration);ts=hold if hold is not None else min(t,sim['duration_ms']);bones=dict(src.bones);worlds={}
  for alias,(key,bone)in external:
   if key not in worlds:
    if key=='peer':worlds[key]=actor_world(peer[0],peer[1],anchor_of(station,peer[2]),t,pmemory)
    else:ostem,oanim=objects[key];a=anim(oanim);opose,_=source_pose(skel(ostem),a,min(t,a['duration_ms']),False);worlds[key]=skel(ostem).world(opose)
   wp,wq=worlds[key][bone];bones[alias]=dict(p=rotate(inverse(aq),wp-ap),q=unit(multiply(inverse(aq),wq)),parent=None)
  active=Skeleton(bones);sp,_=pose_at(active,sim,ts,None,memory)
  for root in[n for n,b in active.bones.items()if b['parent']is None]:p,q=sp[root];sp[root]=(ap+rotate(aq,p),unit(multiply(aq,q)))
  sw=active.world(sp);tp,feet=retarget_physical_feet(active,tgt,sp)
  for side in'lr':
   arm='b__'+side.upper()+'_';end=arm+'Hand__';wanted=tgt.world(tp,(end,))[end][1];shoulder,elbow,hand=(sw[side+'_'+n][0]for n in('upperarm','forearm','hand'));direction=unit(hand-shoulder);hint=elbow-shoulder-direction*np.dot(elbow-shoulder,direction)
   if np.linalg.norm(hint)<1e-7:hint=sw[side+'_hand_ikpole'][0]-elbow if side+'_hand_ikpole'in sw else np.array([1.,0.,0.])
   solved=solve(tgt,tp,arm+'UpperArm__',arm+'Forearm__',end,rotate(COORDINATES,hand),rotate(COORDINATES,elbow+unit(hint)*.5),wanted);maxhand=max(maxhand,solved['error'])
  maxfoot=max([maxfoot]+[r['error']for r in feet])
  # Root relative to the TS3 slot: rotate(C,w)-rotate(C,origin) == the slot
  # frame of the centred native object (station centre cancels exactly).
  p,q=tp['b__ROOT_bind__'];tp['b__ROOT_bind__']=(rotate(inverse(nativeq),p-nativep),unit(multiply(inverse(nativeq),q)));poses.append({n:tp[n]for n in tgt.names if n in keep})
  if frame in[0,count-1]:
   pel=sw['pelvis'][0];endpoints.append(dict(source_station=list(pel),slot_local=list(rotate(inverse(oq),pel-op))))
 key,raw=make_clip(name,tgt,poses,actor=role)
 if hold is None:raw=jazz.add_clip_events(raw,sim)
 return save(name,raw,dict(source=simname,source_sha256=sha(A/(simname+'_anim.bin')),age=age,role=role,phase=phase,station=station,anchor=list(aspec),origin=list(ospec),frames=count,duration_ms=duration,hold_ms=hold,max_hand_error_m=maxhand,max_foot_error_m=maxfoot,external_contacts=[list(x[1])for x in external],unresolved_external=unresolved,pelvis=endpoints,original_events=[e['text'].split('\n')[0]for e in anim(simname)['events']if e['type']==1005]),role={'x':0,'y':1}[role],phase=phase)

def objclip(task):
 name,station,ostem,oanim,role,phase,duration=task;_,center=STATION[station];a=anim(oanim);s=skel(ostem);count=frames(duration);poses=[]
 for frame in range(count):
  opose,_=source_pose(s,a,min(sample_time(frame,duration),a['duration_ms']),False)
  pose={n:(rotate(COORDINATES,p),unit(multiply(multiply(COORDINATES,q),inverse(COORDINATES))))for n,(p,q)in opose.items()};pose['OFB_attachment']=(-rotate(COORDINATES,center),IDENTITY.copy());poses.append(pose)
 key,raw=make_clip(name,None,poses,positions=True,actor=role);raw=jazz.add_clip_events(raw,a)
 return save(name,raw,dict(source=oanim,source_sha256=sha(A/(oanim+'_anim.bin')),role=role,phase=phase,station=station,frames=count,duration_ms=duration,source_center=list(center),object=True))

def propclip(task):
 name,ostem,oanim,role,phase,grip,age,duration=task;s=skel(ostem);a=anim(oanim)
 bond=BoneDelta();bond.read(io.BytesIO(BOND.read_bytes()));side='R'if grip=='r_hand_grip'else'L';delta=bond.deltas[FNV32.hash('b__'+side+'_Hand_slot')]
 from animation_retarget import source_skeleton
 g=source_skeleton('cuSkel_controls.cres'if age=='c'else'auSkel_controls.cres').bones[grip]
 attachment=(rotate(inverse(np.array(delta.orientation)),g['p']-np.array(delta.position)),unit(multiply(multiply(inverse(np.array(delta.orientation)),g['q']),inverse(COORDINATES))))
 count=frames(duration);poses=[]
 for frame in range(count):
  sp,_=source_pose(s,a,min(a['duration_ms'],sample_time(frame,duration)),False);pose={n:(rotate(COORDINATES,p),unit(multiply(multiply(COORDINATES,q),inverse(COORDINATES))))for n,(p,q)in sp.items()};pose['OFB_attachment']=attachment;poses.append(pose)
 key,raw=make_clip(name,None,poses,positions=True,actor=role)
 return save(name,raw,dict(source=oanim,source_sha256=sha(A/(oanim+'_anim.bin')),role=role,phase=phase,grip=grip,grip_age=age,frames=count,duration_ms=duration,attachment=[list(attachment[0]),list(attachment[1])],prop=True))

# ---------------------------------------------------------------- scenes
E=('bone','route_crate_std_0_e');N=('bone','route_stand_std_0_n');SEAT=('bone','slot_crate_std_0')
R0=('bone','route_tablemassage_0_n');R1=('bone','route_tablemassage_1_n');BED=('bone','slot_tablemassage_0');BEDTURN=('bone_rz','slot_tablemassage_0',180)
def dur(*names):return max(anim(n)['duration_ms']for n in names if n)
def lemonade_scenes():
 """Returns {graph: {state: {actor: task}}} for the three lemonade graphs per age."""
 scenes={}
 for age in'ac':
  A_=age;tag='Child'if age=='c'else'Adult';low=lambda s:s.replace('getIN','getIn').replace('getOUT','getOut')if age=='c'else s
  op={};g='ElanvrOFBLemonadeStand'+tag
  def st(phase,x,xanchor,obj=None,ytask=None,props=None,objects=None,hold=None):
   names=[x]+([obj]if obj else[])+([ytask[0]]if ytask else[]);d=dur(*names);roots={}
   roots['x']=('body',(f'{A_}_elanvrOFB0370_{g[8:]}_{phase}_x',x,age,'x','stand',xanchor,E,phase,d,objects,None,hold))
   if ytask:yname,yage,yanchor,yorigin=ytask;roots['y']=('body',(f'{yage}_elanvrOFB0370_{g[8:]}_{phase}_y',yname,yage,'y','stand',yanchor,yorigin,phase,d,None,None,None))
   if obj:roots['stand']=('obj',(f'{A_}2o_elanvrOFB0370_{g[8:]}_{phase}_stand','stand','lemonadeStand',obj,'stand',phase,d))
   for role,(ostem,oanim,grip)in(props or{}).items():roots[role]=('prop',(f'{A_}2o_elanvrOFB0370_{g[8:]}_{phase}_{role}',ostem,oanim,role,phase,grip,age,d))
   op[phase]=roots
  st('GetIn',low(f'{age}2o-lemonadeStand-getIN'),E)
  st('Make',f'{age}2o-lemonadeStand-makeLemonade',SEAT,obj=f'o2{age}-lemonadeStand-makeLemonade',props={'spoon':('utensilWoodenSpoon',f'o2{age}-lemonadeStand-makeLemonade-rhPose','r_hand_grip')},objects={'stand':('lemonadeStand',f'o2{age}-lemonadeStand-makeLemonade')})
  # Seller/buyer pairs: '<seller age>2<buyer age>-seller' with '<buyer>2<seller>-sellee'.
  for buyer,btag in[('a','Adult'),('c','Child')]:
   st('Sell'+btag,f'{age}2{buyer}-lemonadeStand-buyLemonade-seller',SEAT,ytask=(f'{buyer}2{age}-lemonadeStand-buyLemonade-sellee',buyer,N,N))
  st('Clean',f'{age}2o-lemonadeStand-cleanUp-seated',SEAT)
  st('GetOut',low(f'{age}2o-lemonadeStand-getOUT'),E)
  # The seated operator's reaction to a smash plays from the operator's own
  # graph (same seat frame), while the smasher drives the customer graph.
  st('Smashed',f'{age}2o-lemonadeStand-smash-smashee',SEAT)
  scenes[g]=op
  # Standing customer actions at route_stand_std_0_n; the seated operator (y) reacts.
  cu={};g='ElanvrOFBLemonadeCustomer'+tag
  def cs(phase,x,objs=None,smashee=None):
   d=dur(x,*(o[2]for o in(objs or[])),smashee[0]if smashee else None);roots={'x':('body',(f'{A_}_elanvrOFB0370_{g[8:]}_{phase}_x',x,age,'x','stand',N,N,phase,d,None,None,None))}
   if smashee:roots['y']=('body',(f'{smashee[1]}_elanvrOFB0370_{g[8:]}_{phase}_y',smashee[0],smashee[1],'y','stand',SEAT,E,phase,d,None,None,None))
   for role,ostem,oanim in objs or[]:roots[role]=('obj',(f'{A_}2o_elanvrOFB0370_{g[8:]}_{phase}_{role}','stand',ostem,oanim,role,phase,d))
   cu[phase]=roots
  cs('Clean',f'{age}2o-lemonadeStand-cleanUp-standing')
  smash=[('stand','lemonadeStand',f'o2{age}-lemonadeStand-smash-smasher'),('crashed','lemonadeStandCrashed',f'o2{age}-lemonadeStandCrashed-smash-smasher')]
  cs('Smash',f'{age}2o-lemonadeStand-smash-smasher',smash)
  scenes[g]=cu
  # Drinking the cup in place (free-standing clips, actor-local frame).
  dr={};g='ElanvrOFBLemonadeDrink'+tag
  for phase,x in[('Sip','a2o-drink-sip'if age=='a'else'c2o-drinkWater-sip'),('Icky',f'{age}-lemonade-ickyLemonade')]:
   d=dur(x);dr[phase]={'x':('body',(f'{A_}_elanvrOFB0370_{g[8:]}_{phase}_x',x,age,'x','stand',('free',),('free',),phase,d,None,None,None))}
  scenes[g]=dr
 return scenes
TYPES=[('Swedish','swedish',''),('Acupressure','acupressure',''),('DeepTissue','deepTissue',''),('HotStoneMale','hotStone','-male'),('HotStoneFemale','hotStone','-female')]
def massage_scenes():
 g='ElanvrOFBMassage';st={};have=lambda n:(A/(n+'_anim.bin')).exists()
 def add(phase,x=None,y=None,table=None,props=None,xhold=None,xanchor=BED):
  names=[n for n in[x,y,table]+[p[1]for p in(props or{}).values()]if n and not(n==x and xhold is not None)]
  d=dur(*names);roots={}
  roots['x']=('body',(f'a_elanvrOFB0370_Massage_{phase}_x',x,'a','x','table',xanchor,R0,phase,d,None,None,xhold))
  if y:roots['y']=('body',(f'a_elanvrOFB0370_Massage_{phase}_y',y,'a','y','table',R1,R1,phase,d,None,(x,'a',BED)if xhold is None and x and'massaged'in x else None,None))
  if table:roots['table']=('obj',(f'a2o_elanvrOFB0370_Massage_{phase}_table','table','tableMassage',table,'table',phase,d))
  for role,(ostem,oanim,grip)in(props or{}).items():roots[role]=('prop',(f'a2o_elanvrOFB0370_Massage_{phase}_{role}',ostem,oanim,role,phase,grip,'a',d))
  st[phase]=roots
 add('GetOn','a2o-massage-getOn',xanchor=BEDTURN)
 for T,t,sx in TYPES:
  for teach in['','Teach']:
   pre=T+teach;tm='-teach'if teach else''
   def clip(who,part):
    n=f'a2a-massage-{t}-{who}{tm}-{part}{sx}'
    if not have(n)and teach:n=f'a2a-massage-{t}-{who}-{part}{sx}' # swedish masseuse teach-start is not shipped by TS2
    return n
   stone=('accessoryTableMassageStone','o2a-massage-hotStone-masseuse-pose-leftHand','l_hand_grip')
   stoner=('accessoryTableMassageStone','o2a-massage-hotStone-masseuse-pose-rightHand-male','r_hand_grip')
   if t=='hotStone':
    add(pre+'Start',clip('massaged','start'),clip('masseuse','start'),table=f'o2a-massage-hotStone-masseuse-start{sx}',props={'stoneR':stoner,'stoneL':stone})
    for i in(1,2,3):add(pre+f'Loop{i}',clip('massaged',f'loop{i}'),clip('masseuse',f'loop{i}'),table=f'o2a-massage-hotStone-masseuse-loop{i}{sx}',props={'stoneR':('accessoryTableMassageStone','o2a-massage-hotStone-masseuse-pose-rightHand-male-loops','r_hand_grip'),'stoneL':stone})
    add(pre+'Stop',clip('massaged','loop1'),clip('masseuse','stop'),table=f'o2a-massage-hotStone-masseuse-stop{sx}',xhold=0)
   else:
    table='o2a-massage-swedish-masseuse-start-Ndrawer'if t in('swedish','deepTissue')else None
    props={'bottle':('accessoryTableMassageBottle','o2a-massage-swedish-masseuse-start','r_hand_grip')}if t in('swedish','deepTissue')else None
    add(pre+'Start',clip('massaged','start'),clip('masseuse','start'),table=table,props=props)
    for i in(1,2,3):add(pre+f'Loop{i}',clip('massaged',f'loop{i}'),clip('masseuse',f'loop{i}'))
    add(pre+'Stop',clip('massaged','loop1'),clip('masseuse','stop'),xhold=0)
 add('GetOff','a2o-massage-getOff',xanchor=R0)
 add('Stretch','a2o-massage-stretch',xanchor=R0)
 return{g:st}

def anchor_free(task):
 # Free-standing drink clips: anchor = origin = station centre with identity.
 if task[5]==('free',):
  name,simname,age,role,station,a,o,phase,d,objs,peer,hold=task;return(name,simname,age,role,'free',('free',),('free',),phase,d,objs,peer,hold)
 return task
STATION['free']=('lemonadeStand',np.zeros(3))
_anchor_of=anchor_of
def anchor_of(station,spec):
 if spec==('free',)or spec==['free']:return np.zeros(3),IDENTITY.copy()
 return _anchor_of(station,spec)

def run(job):
 kind,task=job
 return {'body':body,'obj':objclip,'prop':propclip}[kind](anchor_free(task)if kind=='body'else task)

def graph(name,states):
 # Self-transitions are not used (0.35.0 alternates X/X2); every state has a
 # twin '<state>_b' with the same roots, so a phase can repeat back-to-back.
 # Runtime computes the end marker from the base state name.
 states=dict(states);states.update({s+'_b':dict(v)for s,v in list(states.items())})
 order=[s for s in states];transitions={'Enter':list(order)}
 for s in order:transitions[s]=[t for t in order if t!=s]
 full={'Enter':{},**states,'Exit':{}};transitions['Exit']=[]
 code=inspect.getsource(jazz.graph);old=next(line for line in code.splitlines()if'next_states=('in line);code=code.replace(old,'        next_states=list(transitions.get(state,[]))');code=code.replace("if state!='Exit':next_states+=['Exit']","if state!='Exit'and'Exit'not in next_states:next_states+=['Exit']");code=code.replace("(0x87 if state.startswith('Loop') and 'y' not in actors else 0x05)",'0x05');code=code.replace("0x101|(8 if state.startswith('Loop') and 'y' not in actors else 0)",'0x101')
 scope=dict(jazz.__dict__,transitions=transitions);exec(code,scope)
 actors=['x']+(['y']if any('y'in v for v in states.values())else[])+sorted({a for v in states.values()for a in v if a not in('x','y')})
 raw=bytearray(scope['graph'](name,actors,full));held=0
 for off,size in rcol_chunks(raw):
  if raw[off:off+4]==b'S_SM':m=raw.index(b'\xef\xbe\xad\xde',off,off+size);struct.pack_into('<I',raw,m+4,9)
  if raw[off:off+4]==b'S_St':flags=struct.unpack_from('<I',raw,off+12)[0];struct.pack_into('<I',raw,off+12,flags&~8)
  if raw[off:off+4]==b'Play':
   flags=struct.unpack_from('<I',raw,off+92)[0];struct.pack_into('<ff',raw,off+104,0. if flags&0x2000 else .1,0.);struct.pack_into('<I',raw,off+92,(flags|0x8000)&~0x80);held+=1
 file=OUT/(name+'.jazz');file.write_bytes(raw)
 return dict(type=0x02d5df13,group=0,instance=fnv(name),name=name,file=file.name,sha256=sha(file),actors=actors,states={s:{a:c['name']for a,c in v.items()}for s,v in states.items()},held_play_nodes=held,
  markers={s:{a:marker(s[:-2]if s.endswith('_b')else s,{'x':0,'y':1}[a])for a in v if a in('x','y')}for s,v in states.items()})

def main():
 OUT.mkdir(parents=True,exist_ok=True);scenes={};only=set(a for a in sys.argv[1:]if not a.startswith('-'))
 if not only or'lemonade'in only:scenes.update(lemonade_scenes())
 if not only or'massage'in only:scenes.update(massage_scenes())
 jobs={};
 for g,states in scenes.items():
  for s,roots in states.items():
   for a,job in roots.items():jobs[job[1][0]]=job
 previous={}
 if(OUT/'manifest.json').exists():previous={r['name']:r for r in json.loads((OUT/'manifest.json').read_text(encoding='utf8'))['resources']if r['type']==0x6b20c4f3}
 todo=[j for n,j in jobs.items()if'--force'in sys.argv or n not in previous or not(OUT/previous[n]['file']).exists()or sha(OUT/previous[n]['file'])!=previous[n]['sha256']]
 print('clips',len(jobs),'to convert',len(todo),flush=True);done=dict((n,previous[n])for n in jobs if n in previous)
 with concurrent.futures.ProcessPoolExecutor(max_workers=6)as pool:
  for r in pool.map(run,todo):done[r['name']]=r;print(r['name'],r['frames'],'frames',('hand %.3f foot %.3f'%(r['max_hand_error_m'],r['max_foot_error_m']))if'max_hand_error_m'in r else'',flush=True)
 graphs=[]
 for g,states in scenes.items():
  rec={s:{a:done[job[1][0]]for a,job in roots.items()}for s,roots in states.items()};graphs.append(graph(g,rec))
 resources=list(done.values())+graphs;assert len({(r['type'],r['group'],r['instance'])for r in resources})==len(resources)
 dump(OUT/'manifest.json',dict(version='0.37.0',resources=resources,graphs=graphs,native_game_tested=False,limitations=['TS2 audio, facial morphs and EP3/EP6 effects (lemon squeeze, dust) are not converted.','Massagee during masseuse-stop holds the neutral lying pose (frame 0 of loop1).','swedish masseuse teach-start is not shipped by TS2; the normal start is used.']))
 print('Massage/lemonade clips complete',len(done),'graphs',len(graphs))
if __name__=='__main__':main()
