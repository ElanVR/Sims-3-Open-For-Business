"""Original checkout/restock motion -> private TS3 clips and Jazz sequences.

Events are translated explicitly, never interpreted as TS2 code in TS3.
Motion interpolation remains a reconstruction; runtime comparison is required.
"""
import io,json,math,re,struct,hashlib,sys
import numpy as np
from pathlib import Path
from animation_retarget import BASE,source_skeleton,target_skeleton,source_pose,retarget,mapping,rotate,multiply,inverse,unit,euler,Skeleton,solve,COORDINATES
from build_business_animations import make_clip,rcol_chunks,slot_deltas
from build_trade_objects import original,skeleton,D,axes
from ts2_anim import decode
from s3py.animation import ClipResource,EventSACS
from s3py.helpers import FNV32
sys.path.insert(0,str(BASE))
from package_mod import fnv

A=BASE/'research/register_port';OUT=BASE/'local_ts3_trade_animations'
EXPORTER_FILES=('build_trade_animations.py','animation_retarget.py','ts2_anim.py','build_business_animations.py')
EXPORTER_BYTES={n:(BASE/'tools'/n).read_bytes()for n in EXPORTER_FILES}
CONVERSION_FINGERPRINT=hashlib.sha256(b''.join(EXPORTER_BYTES.values())).hexdigest()
NATIVE=(BASE/'research/customer_audit/carry_graphs/A935EDD8147081B8.jazz').read_bytes()
CHUNKS=rcol_chunks(NATIVE)
TYPES={b'S_SM':0x02d5df13,b'S_AD':0x02eedb2f,b'S_St':0x02eedafe,b'S_DG':0x02eedb18,b'Play':0x02eedb5f,b'Stop':0x0344d438}

def u(*a):return struct.pack('<'+'I'*len(a),*a)
def refs(a):return u(len(a),*[0x10000000+i for i in a])
def template(i):p,n=CHUNKS[i];return bytearray(NATIVE[p:p+n])

def graph(name,actors,states):
    chunks=[None];actor_ids={}
    for actor in actors:
        actor_ids[actor]=len(chunks);x=template(5);struct.pack_into('<I',x,8,FNV32.hash(actor));chunks.append(bytes(x))
    state_ids={state:len(chunks)+i for i,state in enumerate(states)};chunks.extend([None]*len(states))
    for state,clips in states.items():
        nodes=[]
        for actor,clip in clips.items():
            play=template(39);struct.pack_into('<Q',play,8,clip['instance']);play[24:40]=bytes(16)
            # Native LitterBox marks its object-only Play with 0x2000. Without
            # it SACS interprets a prop's skeletal tracks as a Sim animation.
            # Finite Start/Money/End nodes must finish their script events;
            # unlike the carry pose they are not interruptible loops.
            # Checkout item phases are finite clips. A LoopAsNeeded node can
            # leave one participant cycling after the other advances to Money.
            flags=(0x87 if state.startswith('Loop') and 'y' not in actors else 0x05)|(0x2000 if actor not in ('x','y') else 0)
            struct.pack_into('<II',play,92,flags,10000)
            struct.pack_into('<ff',play,104,.15,.15);struct.pack_into('<I',play,120,0x10000000+actor_ids[actor])
            nodes.append(len(chunks));chunks.append(bytes(play))
        if state=='Exit':
            for actor in actors:
                stop=template(30);struct.pack_into('<I',stop,12,10000);struct.pack_into('<I',stop,36,0x10000000+actor_ids[actor]);nodes.append(len(chunks));chunks.append(bytes(stop))
        dg=len(chunks);chunks.append(b'S_DG'+u(0x101,0)+refs(nodes)+refs(nodes)+u(0xdeadbeef))
        flags=0x103 if state=='Enter'else 0x105 if state=='Exit'else 0x101|(8 if state.startswith('Loop') and 'y' not in actors else 0)
        # Native TattooChair uses one controlling actor with nonsocial body
        # clips and parallel Sim/object roots. Its states are unilateral;
        # Synchronized is for a separate bilateral actor request contract.
        # Do not expose every possible phase as an automatic
        # transition: Start must not jump to Money or return to Enter.
        loops=[s for s in states if s.startswith('Loop')]
        next_states=(['Start']if 'Start'in states else loops)if state=='Enter'else loops if state=='Start'else loops+[s for s in ('Money','End')if s in states]if state.startswith('Loop')else []
        if state!='Exit':next_states+=['Exit']
        chunks[state_ids[state]]=b'S_St'+u(0x101,FNV32.hash(state),flags,0x10000000+dg)+refs([state_ids[s]for s in next_states])+u(6)
    # Native multi-actor object graphs (TattooChair) use UnilateralActor.
    # One phase request schedules all Play roots, including the other Sim.
    chunks[0]=b'S_SM'+u(0x202,FNV32.hash(name))+refs(list(actor_ids.values()))+refs([])+refs(list(state_ids.values()))+u(0,0xdeadbeef,1,10000,0,0,0,0,0)
    n=len(chunks);offset=20+24*n;blob=bytearray(u(3,1,0,0,n))
    for i,c in enumerate(chunks):blob+=struct.pack('<QII',fnv(name)if i==0 else 0,TYPES[c[:4]],0)
    for c in chunks:blob+=struct.pack('<II',offset,len(c));offset+=len(c)
    for c in chunks:blob+=c
    return bytes(blob)

def add_clip_events(raw,anim):
    clip=ClipResource();clip.read(io.BytesIO(raw))
    for original_event in anim['events']:
        if original_event['type']!=1005:continue
        found=re.search(r'^event=(\d+)',original_event['text'],re.M)
        if not found:raise ValueError('Unknown original behavioral animation event')
        event=EventSACS();event.id=int(found[1]);event.time_code=original_event['time_ms']/1000.;event.name='OFB'+str(event.id)
        clip.event_table.events.append(event)
    stream=io.BytesIO();clip.write(stream);return stream.getvalue()

def source(name):return decode((A/(name+'_anim.bin')).read_bytes())

def body_clip(name,role,age='a',duration=None):
    clip_name=age+'_elanvrOFB_'+name.split('-',1)[1].replace('-','_')+'_'+role
    if name.startswith('a2c-'):clip_name+='_childCustomer'
    cached=CACHE.get(clip_name)
    fingerprint=CONVERSION_FINGERPRINT
    expected=max(2,math.ceil((duration or source(name)['duration_ms'])*.03)+1)
    if cached and cached.get('conversion_fingerprint')==fingerprint and cached.get('hand_goals_retargeted')and cached['source']==name and cached['frames']==expected and hashlib.sha256((OUT/cached['file']).read_bytes()).hexdigest()==cached['sha256']:
        r={k:cached[k]for k in ('type','group','instance','file','name','sha256')}
        if not any(v['instance']==r['instance']for v in RESOURCES):CLIPS.append(cached);RESOURCES.append(r)
        return r
    anim=source(name);src=source_skeleton('cuSkel_controls.cres'if age=='c'else'auSkel_controls.cres');tgt=target_skeleton('cuRig.rig'if age=='c'else'auRig.rig')
    # ANIM can define generated hand controllers absent from the static CRES.
    # Their translation is in skeleton space, matching the original IK roots.
    bones=dict(src.bones)
    for c in anim['targets'][0]['channels']:
        n=c['name']
        if n not in bones and 'handcontrol'in n and c['attribute']in(0,1):
            parent=n[:-3]if n.endswith('rot')else anim['targets'][0]['name']
            bones[n]=dict(p=np.zeros(3),q=np.array([0.,0.,0.,1.]),parent=parent)
    src=Skeleton(bones)
    count=max(2,math.ceil((duration or anim['duration_ms'])*.03)+1);poses=[];deferred=set();maxfoot=0.;maxhand=0.
    names=set(mapping().values())
    for side in 'LR':names.update(f'b__{side}_{finger}{i}__'for finger in ('Ring','Mid','Pinky','Index')for i in range(3))
    for frame in range(count):
        sp,ik=source_pose(src,anim,min(frame*1000/30,anim['duration_ms']));tp,feet=retarget(src,tgt,sp)
        sw=src.world(sp)
        # Solve contact goals again with native TS3 arm lengths. Copying only
        # bone rotations leaves the hand short of the original cash/drawer.
        for side in 'lr':
            arm='b__'+side.upper()+'_';end=arm+'Hand__';wanted=tgt.world(tp,(end,))[end][1]
            elbow=sw[side+'_forearm'][0];shoulder=sw[side+'_upperarm'][0];hand=sw[side+'_hand'][0]
            axis=unit(hand-shoulder);hint=elbow-shoulder-axis*np.dot(elbow-shoulder,axis)
            result=solve(tgt,tp,arm+'UpperArm__',arm+'Forearm__',end,rotate(COORDINATES,hand),rotate(COORDINATES,elbow+unit(hint)*.5),wanted)
            maxhand=max(maxhand,result['error'])
        deferred.update(v['deferred']for v in ik if 'deferred'in v);maxfoot=max([maxfoot]+[v['error']for v in feet])
        poses.append({n:tp[n]for n in tgt.names if n in names})
    key,raw=make_clip(clip_name,tgt,poses,actor=role);raw=add_clip_events(raw,anim)
    return save(clip_name,key,raw,dict(source=name,duration_ms=anim['duration_ms'],frames=count,deferred_ik=sorted(deferred),max_foot_error_m=maxfoot,max_hand_error_m=maxhand,hand_goals_retargeted=True,conversion_fingerprint=fingerprint,original_events=anim['events']))

def object_clip(source_name,label,role,grip=None,age='a',duration=None,variant=''):
    anim=source(source_name);skel,_=skeleton(original({'Register':'cashRegister_cres','Clipboard':'accessoryClipBoard_cres','Pen':'accessoryPen_cres','Cash':'cashRegisterBills_cres'}[label]))
    src=source_skeleton('cuSkel_controls.cres'if age=='c'else'auSkel_controls.cres')
    count=max(2,math.ceil((duration or anim['duration_ms']) *.03)+1);poses=[]
    attachment=(np.zeros(3),np.array([0.,0.,0.,1.]))
    if grip:
        side='R'if grip=='r_hand_grip'else'L'
        from s3py.animation.rig import BoneDelta
        bond=BoneDelta();bond.read(io.BytesIO((BASE/'research/animations'/('cfShoesLowHeel_strapsBownormal.bond'if age=='c'else'afBottomPantsSkinnyLegLowRise_longnormal.bond')).read_bytes()))
        delta=bond.deltas[FNV32.hash('b__'+side+'_Hand_slot')];g=src.bones[grip]
        attachment=(rotate(inverse(np.array(delta.orientation)),g['p']-np.array(delta.position)),unit(multiply(multiply(inverse(np.array(delta.orientation)),g['q']),inverse(D))))
    for frame in range(count):
        sp,_=source_pose(skel,anim,min(frame*1000/30,anim['duration_ms']),False)
        axis=axes(label)
        pose={n:(rotate(axis,p),unit(multiply(multiply(axis,q),inverse(axis))))for n,(p,q)in sp.items()}
        pose['OFB_attachment']=attachment
        poses.append(pose)
    name='a2o_elanvrOFB_'+source_name.split('-',1)[1].replace('-','_')+'_'+role+variant
    if age=='c':name=name.replace('a2o_','c2o_',1)
    key,raw=make_clip(name,None,poses,positions=True,actor=role)
    details=dict(source=source_name,frames=count,duration_ms=anim['duration_ms'],original_events=anim['events'])
    record=save(name,key,raw,details)
    # Object actors can inherit their controlling Sim's native age namespace
    # before they are attached at a script event. Both keys use the same pose
    # calibrated for THIS role (adult cashier / adult or child customer).
    alias=name.replace('a2o_','c2o_',1)if name.startswith('a2o_')else name.replace('c2o_','a2o_',1)
    alias_key,alias_raw=make_clip(alias,None,poses,positions=True,actor=role)
    save(alias,alias_key,alias_raw,dict(details,age_namespace_alias_of=name))
    return record

RESOURCES=[];CLIPS=[]
CACHE={c['name']:c for c in json.loads((OUT/'manifest.json').read_text())['clips']}if(OUT/'manifest.json').exists()else{}
def save(name,key,raw,details):
    file=name+'.clip';(OUT/file).write_bytes(raw);record=dict(type=0x6b20c4f3,group=0,instance=key,file=file,name=name,sha256=hashlib.sha256(raw).hexdigest())
    if not any(r['instance']==key for r in RESOURCES):RESOURCES.append(record);CLIPS.append(dict(details,**record))
    return record

def main():
    OUT.mkdir(exist_ok=True);graphs=[]
    for tier in ('Low','High'):
        for age in ('a','c'):
            states={'Enter':{}};phases={}
            for phase,suffix in [('Start','start'),('Loop1','loopEnterItems1'),('Loop2','loopEnterItems2'),('Money','openDrawer')]:
                cashier=('a2c-'if age=='c'and phase=='Money'else'a2a-')+'cashRegister-ringUp-ringer'+tier+'-'+suffix
                customer=('c2a-'if age=='c'else'a2a-')+'cashRegister-ringUp-ringee'+tier+'-'+('transToGiveMoney'if phase=='Money'else suffix)
                duration=max(source(cashier)['duration_ms'],source(customer)['duration_ms'])
                clips={'x':body_clip(customer,'x',age=age,duration=duration),'y':body_clip(cashier,'y',duration=duration)}
                if phase=='Money':
                    clips['register']=object_clip('o2a-cashRegister-ringUp-'+('ringeeLow'if tier=='Low'else'ringerHigh')+'-openDrawer','Register','register',duration=duration,variant=tier+age)
                    clips['customerCash']=object_clip('o2'+age+'-cashRegister-ringee-cashInLeftHand-pose','Cash','customerCash','l_hand_grip',age=age,duration=duration,variant=tier+age)
                    clips['cashierCash']=object_clip('o2a-cashRegister-ringer-cashInRigtHand-pose','Cash','cashierCash','r_hand_grip',duration=duration,variant=tier+age)
                states[phase]=clips;phases[phase]=duration/1000.
            states['Exit']={};name='ElanvrOFBCheckout'+tier+('Child'if age=='c'else'');raw=graph(name,['x','y','register','customerCash','cashierCash'],states);file=name+'.jazz';(OUT/file).write_bytes(raw)
            RESOURCES.append(dict(type=0x02d5df13,group=0,instance=fnv(name),file=file,name=name,sha256=hashlib.sha256(raw).hexdigest()));graphs.append(dict(name=name,states=phases))
    states={'Enter':{}}
    for phase,suffix in [('Start','start'),('Loop1','loop1'),('Loop2','loop2'),('Loop3','loop3'),('End','stop')]:
        body='a2o-clipboard-setPrice-'+suffix;duration=source(body)['duration_ms']
        states[phase]={'x':body_clip(body,'x',duration=duration),'clipboard':object_clip('o2a-clipboard-setPrice-clipboard-'+suffix,'Clipboard','clipboard','l_hand_grip',duration=duration),'pen':object_clip('o2a-clipboard-setPrice-pen-'+suffix,'Pen','pen','r_hand_grip',duration=duration)}
    states['Exit']={};name='ElanvrOFBRestock';raw=graph(name,['x','clipboard','pen'],states);file=name+'.jazz';(OUT/file).write_bytes(raw);RESOURCES.append(dict(type=0x02d5df13,group=0,instance=fnv(name),file=file,name=name,sha256=hashlib.sha256(raw).hexdigest()));graphs.append(dict(name=name))
    name='ElanvrOFBCashierIdle';states={'Enter':{},'Loop':{'x':body_clip('a-idle-wait-breathe-loop','x')},'Exit':{}};raw=graph(name,['x'],states);file=name+'.jazz';(OUT/file).write_bytes(raw);RESOURCES.append(dict(type=0x02d5df13,group=0,instance=fnv(name),file=file,name=name,sha256=hashlib.sha256(raw).hexdigest()));graphs.append(dict(name=name))
    sources={c['source']:hashlib.sha256((A/(c['source']+'_anim.bin')).read_bytes()).hexdigest()for c in CLIPS}
    if any((BASE/'tools'/n).read_bytes()!=EXPORTER_BYTES[n]for n in EXPORTER_FILES):raise RuntimeError('Exporter changed during animation conversion; rebuild from a stable source snapshot')
    exporters={n:hashlib.sha256(EXPORTER_BYTES[n]).hexdigest()for n in EXPORTER_FILES}
    (OUT/'manifest.json').write_text(json.dumps(dict(resources=RESOURCES,clips=CLIPS,graphs=graphs,source_sha256=sources,exporter_sha256=exporters,in_game_tested=False,tangent_interpretation='Provisional binary16 Hermite reconstruction; original source interpolation has not been certified in the game',not_ported=['Facial morph channels','Original TS2 sound events','Cross-engine runtime timing and contact certification']),indent=2));print('Trade animations:',len(RESOURCES))

if __name__=='__main__':main()
