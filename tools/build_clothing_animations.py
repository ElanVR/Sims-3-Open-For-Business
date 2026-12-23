"""Selective original TS2 clothes-rack and changing-booth motion.

Independent exporter; never regenerate validated shop/register/dining assets.
"""
import hashlib, inspect, io, json, math, struct, sys
from pathlib import Path
import numpy as np
from animation_retarget import BASE, Skeleton, source_skeleton, source_pose, rotate, multiply, inverse, unit, euler, solve, blend, COORDINATES
from ts2_reader import Package
from ts2_anim import decode
import build_trade_animations as trade
from build_trade_objects import skeleton, D
from build_business_animations import make_clip
import build_business_animations as carry
from s3py.animation.rig import BoneDelta
from s3py.helpers import FNV32
from s3py.animation import ClipResource,EventSACS
sys.path.insert(0,str(BASE))
from package_mod import fnv

SOURCE=BASE/'research/clothing/animations/sources'
OUT=BASE/'local_ts3_clothing_animations'
ASSETS=BASE/'research/clothing/assets'

def high_hash(name):
    """TS2 HighHash is non-reflected CRC32-MPEG2, validated by ANIM tags."""
    value=0xffffffff
    for byte in name.encode('ascii'):
        value^=byte<<24
        for _ in range(8):value=((value<<1)^0x04c11db7 if value&0x80000000 else value<<1)&0xffffffff
    return value

def clothing_pose(skel,anim,time,ik=True):
    """Resolve own-head/own-hand reference spaces in original reaction IK.

    These multi-target chains blend model-space and bone-local contacts on the
    same actor. They are not paired actor contacts and must not be discarded.
    """
    if not ik:return source_pose(skel,anim,time,False)
    target=dict(anim['targets'][0]);channels=target['channels'];names={c['crc']:c['name']for c in channels}
    names.update({high_hash(name):name for name in skel.names});byattr={(c['name'],c['attribute']):c for c in channels}
    bones={name:dict(bone)for name,bone in skel.bones.items()};multi=[];single=[]
    for chain in target['ik']:
        for goal in chain['targets']:
            if goal['actor']!=0:raise ValueError('Clothing target requires a different actor scene')
            if goal['type']==1:
                reference=names.get(goal['bone']);control=names.get(goal['translation'])
                if reference not in bones or control not in bones:raise ValueError('Unresolved original clothing IK reference')
                bones[control]['parent']=reference
        (multi if len(chain['targets'])>1 else single).append(chain)
    target['ik']=single;resolved=Skeleton(bones);sample=dict(anim,targets=[target]+anim['targets'][1:])
    pose,results=source_pose(resolved,sample,time,True)
    for chain in multi:
        side=names[chain['targets'][0]['translation']][0];world=resolved.world(pose);positions=[];rotations=[];weights=[]
        for goal in chain['targets']:
            name=names[goal['translation']];position=world[name][0];rotation=world[names[goal['rotation2']]][1]if goal['rotation2']else world[name][1]
            contact=byattr.get((names.get(goal['contact']),3));weight=float(np.clip(contact['components'][0].sample(time),0,1))if contact else 1/len(chain['targets'])
            positions.append(position);rotations.append(rotation);weights.append(weight)
        total=sum(weights)
        if total<1e-10:continue
        normalized=[weight/total for weight in weights];wanted=sum(position*weight for position,weight in zip(positions,normalized));rotation=rotations[0]
        used=normalized[0]
        for q,weight in zip(rotations[1:],normalized[1:]):
            if weight>0:rotation=blend(rotation,q,weight/(used+weight));used+=weight
        pole=names[chain['twist']]
        result=solve(resolved,pose,side+'_upperarm',side+'_forearm',side+'_hand',wanted,world[pole][0],rotation,min(1,total),rotation_weight=min(1,total))
        result.update(control=names[chain['targets'][0]['translation']],limb='hand',resolved_self_contact=True,targets=[names[t['translation']]for t in chain['targets']],contact_weights=weights)
        results.append(result)
    return pose,results

def phase_save(name,key,raw,details):
    clip=ClipResource();clip.read(io.BytesIO(raw));terminal=(clip.clip.max_frame_count-1)*clip.clip.frame_duration
    if any(event.id==49000 for event in clip.event_table.events):raise ValueError('Duplicate clothing terminal event')
    event=EventSACS();event.id=49000;event.time_code=terminal;event.name='OFBClothingPhaseDone';clip.event_table.events.append(event)
    stream=io.BytesIO();clip.write(stream);raw=stream.getvalue();file=name+'.clip';(OUT/file).write_bytes(raw)
    record=dict(type=0x6b20c4f3,group=0,instance=key,file=file,name=name,sha256=hashlib.sha256(raw).hexdigest())
    if not any(r['instance']==key for r in trade.RESOURCES):trade.RESOURCES.append(record);trade.CLIPS.append(dict(details,**record,phase_end_event=49000,phase_end_seconds=terminal))
    return record

def extract():
    SOURCE.mkdir(parents=True,exist_ok=True)
    catalog=json.loads((BASE/'research/animations/ts2_catalog.json').read_text(encoding='utf8'))
    # Resolve the actual booth adult/child animation string tables, including
    # rejection and reaction animations; never infer unrelated romance clips.
    logic=json.loads((BASE/'research/clothing/EP9_logic.json').read_text(encoding='utf8'))
    names={name.lower()+'_anim'for row in logic['other']if row['group']=='7F48AF7A'and row['instance']in('0081','0082')for name in row['strings']if name}
    names.update(('a2o-clotheschange_anim','c2o-clotheschange_anim','a2o-piloclothe-carry_anim','c2o-piloclothe-carry_anim'))
    records=[r for r in catalog if any(s in r['name'].lower()for s in ('clothingrack','clothingbooth'))or r['name'].lower()in names]
    packages={}; unique={}
    for r in records:
        name=r['name']
        if name in unique and unique[name]['sha256']==r['sha256']:continue
        if r['package']not in packages:packages[r['package']]=Package(r['package'])
        package=packages[r['package']]
        key=tuple(int(v,16)for v in r['tgi'])
        raw=package.read(next(e for e in package.entries if e[:3]==key))
        if hashlib.sha256(raw).hexdigest()!=r['sha256']:raise ValueError('Changed original '+name)
        (SOURCE/(name+'.bin')).write_bytes(raw);unique[name]=r
    (SOURCE/'sources.json').write_text(json.dumps(list(unique.values()),indent=2),encoding='utf8')
    summary=[]
    for r in unique.values():
        a=decode((SOURCE/(r['name']+'.bin')).read_bytes())
        summary.append(dict(name=a['name'],duration_ms=a['duration_ms'],skeleton=a['skeleton'],motion=a['motion'],
                            targets=[dict(name=t['name'],channels=[dict(name=c['name'],attribute=c['attribute'],type=c['type'])for c in t['channels']],ik=t['ik'])for t in a['targets']],events=a['events']))
    (SOURCE.parent/'decoded_sources.json').write_text(json.dumps(summary,indent=2),encoding='utf8')
    return summary

def original(name):
    records=json.loads((ASSETS/'assets.json').read_text(encoding='utf8'))
    entry=next(r for r in records if r['name'].lower()==name.lower())
    return ASSETS/entry['file']

def object_clip(source_name,cres_name,role,phase,age='a',duration=None,grip=None,aliases=True):
    """Use original bone animation, with the same axes as the exported rig.

    An attached garment uses original hand-grip and normal TS3 CAS BOND slots;
    it is not statically positioned relative to the world or customer origin.
    """
    anim=decode((SOURCE/(source_name+'_anim.bin')).read_bytes())
    skel,_=skeleton(original(cres_name))
    count=max(2,math.ceil((duration or anim['duration_ms'])*.03)+1)
    if grip:
        src=source_skeleton('cuSkel_controls.cres'if age=='c'else'auSkel_controls.cres')
        bond=BoneDelta();bond.read(io.BytesIO((BASE/'research/animations'/('cfShoesLowHeel_strapsBownormal.bond'if age=='c'else'afBottomPantsSkinnyLegLowRise_longnormal.bond')).read_bytes()))
        side='R'if grip.startswith('r')else'L';delta=bond.deltas[FNV32.hash('b__'+side+'_Hand_slot')];g=src.bones[grip]
        attachment=(rotate(inverse(np.array(delta.orientation)),g['p']-np.array(delta.position)),unit(multiply(multiply(inverse(np.array(delta.orientation)),g['q']),inverse(D))))
    else:attachment=(np.zeros(3),np.array([0.,0.,0.,1.]))
    morph_file=BASE/'local_ts3_clothing_objects/morph_bones.json';morphs={}
    if morph_file.exists():morphs=json.loads(morph_file.read_text(encoding='utf8'))
    morph_label={'clothingBoothColonial_cres':'FittingBooth','clothingBoothDesigner_cres':'FittingBoothModern','ClothingRackValue_cres':'ClothingRack',
                 'clothingRackExpensive_cres':'ClothingRackPremium','clothingRackValueDresses_cres':'ClothingDressRack','clothingRackExpensiveDresses_cres':'ClothingDressRackPremium'}.get(cres_name)
    controls=morphs.get(morph_label,{}).get('controls',[])
    axis=COORDINATES if role in ('booth','rack')else D
    morph_axis=np.array(morphs.get(morph_label,{}).get('axis',list(D)))
    morph_basis=unit(multiply(axis,inverse(morph_axis)))
    converted={(delta['target'],delta['channel'])for control in controls for delta in control['deltas']}
    morph_channels={(target['name'],channel['name']):channel for target in anim['targets'][1:]for channel in target['channels']if channel['attribute']==2}
    poses=[]
    missing=[]
    for channel in anim['targets'][0]['channels']:
        if channel['attribute']in(0,1)and channel['name']not in skel.bones:missing.append(channel['name'])
    # Template booth has a camera controller absent from both actual meshes.
    # It controls original camera placement, not clothing booth geometry.
    if any(name!='camera_rot'for name in missing):raise ValueError('Original '+cres_name+' misses animated bones: '+str(missing))
    for frame in range(count):
        sp,_=source_pose(skel,anim,min(frame*1000/30,anim['duration_ms']),False)
        pose={n:(rotate(axis,p),unit(multiply(multiply(axis,q),inverse(axis))))for n,(p,q)in sp.items()}
        for control in controls:
            value=np.zeros(3)
            for delta in control['deltas']:
                channel=morph_channels.get((delta['target'],delta['channel']))
                if channel:value+=np.array(delta['translation'])*channel['components'][0].sample(min(frame*1000/30,anim['duration_ms']))
            pose[control['bone_name']]=(rotate(morph_basis,value),np.array([0.,0.,0.,1.]))
        pose['OFB_attachment']=attachment;poses.append(pose)
    name=age+'2o_elanvrOFB_clothing_'+role+'_'+phase
    key,raw=make_clip(name,None,poses,positions=True,actor=role);raw=trade.add_clip_events(raw,anim)
    details=dict(source=source_name,frames=count,duration_ms=anim['duration_ms'],original_events=anim['events'],source_cres=cres_name,grip=grip,
                 attachment_position=list(attachment[0]),attachment_orientation=list(attachment[1]),unconverted_camera_bones=missing,
                 object_axis=list(axis),morph_bone_label=morph_label,morph_bone_count=len(controls),converted_morph_channels=[list(key)for key in sorted(set(morph_channels)&converted)],unconverted_morph_channels=[list(key)for key in sorted(set(morph_channels)-converted)],
                 unconverted_morph_targets=[target['name']for target in anim['targets'][1:]if any((target['name'],channel['name'])not in converted for channel in target['channels']if channel['attribute']==2)])
    record=trade.save(name,key,raw,details)
    # Object CLIP lookup inherits controlling Sim age; both aliases contain
    # the pose calibrated for this particular customer age, not another rig.
    if aliases:
        alias=('a'if age=='c'else'c')+name[1:]
        key,raw=make_clip(alias,None,poses,positions=True,actor=role);raw=trade.add_clip_events(raw,anim)
        trade.save(alias,key,raw,dict(details,age_namespace_alias_of=name))
    return record

def state_graph(name,actors,states,transitions):
    # Build an independent graph using the already checked native node layout.
    # Explicit per-phase transitions avoid automatic restarts or premature End.
    code=inspect.getsource(trade.graph)
    old=next(line for line in code.splitlines()if'next_states=('in line)
    code=code.replace(old,'        next_states=list(transitions.get(state,[]))')
    code=code.replace("if state!='Exit':next_states+=['Exit']","if state!='Exit' and 'Exit'not in next_states:next_states+=['Exit']")
    # These short motions run once. Runtime chooses repetitions explicitly.
    code=code.replace("(0x87 if state.startswith('Loop') and 'y' not in actors else 0x05)",'0x05')
    code=code.replace("0x101|(8 if state.startswith('Loop') and 'y' not in actors else 0)",'0x101')
    namespace=dict(trade.__dict__,transitions=transitions);exec(code,namespace)
    raw=namespace['graph'](name,actors,states);file=name+'.jazz';(OUT/file).write_bytes(raw)
    trade.RESOURCES.append(dict(type=0x02d5df13,group=0,instance=fnv(name),file=file,name=name,sha256=hashlib.sha256(raw).hexdigest()))
    return dict(name=name,instance=fnv(name),actors=actors,controlling_actor='x',state_machine_policy='Native unilateral actor: one phase request schedules all Sim/object roots',play_flags=dict(sim=0x05,object=0x2005),state_flags=dict(Enter=0x103,Exit=0x105,phase=0x101),automatic_loop_states=[],
                transitions=transitions,states={state:{actor:clip['name']for actor,clip in clips.items()}for state,clips in states.items()})

def carry_graph():
    """Original TS2 garment pose, using the proven native TS3 carry mask.

    This graph follows the right thigh IK target while other animations play;
    no task-specific pose is left on the Sim after native Exit/ExitNoPut.
    """
    name='ElanvrOFBClothingParcelCarry';mask_name='Elanvr.OpenForBusiness.ClothingParcel.RightArmMask'
    code=inspect.getsource(carry.carry_pose)
    code=code.replace("filename='a2o-shppingBag-carry_anim.bin'if age=='a'else'c2o-shoppingBag-carry_anim.bin'", "filename='a2o-PiloClothe-carry_anim.bin'if age=='a'else'c2o-PiloClothe-carry_anim.bin'")
    code=code.replace('raw=(RESEARCH/filename).read_bytes()','raw=(SOURCE/filename).read_bytes()')
    scope=dict(carry.__dict__,SOURCE=SOURCE);exec(code,scope)
    body=[];props=[];ages={}
    for age in ('a','c'):
        src,tgt,sp,tp,masked,native,info=scope['carry_pose'](age)
        clip_name=age+'2o_elanvrOFB_clothingParcel_carry_x'
        key,raw=make_clip(clip_name,tgt,[{n:tp[n]for n in masked}]*6,native.ik_info,positions=True)
        body.append(trade.save(clip_name,key,raw,dict(source=info['source'].removesuffix('_anim'),frames=6,duration_ms=0,original_events=[],native_ik_carry_mask=True,metrics=info['metrics'],masked_bones=masked)))
        source='o2c-clothingRack-clothesGet-carry-pose'if age=='c'else'o2a-clothingRack-carry-pose'
        props.append(object_clip(source,'pileClothe_cres','trashbag','Carry',age,166,'r_hand_grip',aliases=False))
        ages[age]=info
        if age=='a':target=tgt;bones=masked
        elif tgt.names!=target.names or masked!=bones:raise ValueError('Adult/child garment carry mask ordering differs')
    raw=bytearray((BASE/'research/animations/native_carry_right.tkmk').read_bytes())
    struct.pack_into('<Q',raw,20,fnv(mask_name));offset,length=carry.rcol_chunks(raw)[0]
    if raw[offset:offset+4]!=b'TkMk'or struct.unpack_from('<I',raw,offset+56)[0]!=len(target.names):raise ValueError('Unexpected original native carry mask')
    for i,bone in enumerate(target.names):struct.pack_into('<f',raw,offset+60+i*4,1. if bone in bones else 0.)
    mask_file='ClothingParcelCarry.tkmk';(OUT/mask_file).write_bytes(raw)
    trade.RESOURCES.append(dict(type=0x033260e3,group=0,instance=fnv(mask_name),name=mask_name,file=mask_file,sha256=hashlib.sha256(raw).hexdigest()))
    raw=bytearray((BASE/'research/customer_audit/carry_graphs/A935EDD8147081B8.jazz').read_bytes());chunks=carry.rcol_chunks(raw)
    offset,length=chunks[0];struct.pack_into('<Q',raw,20,fnv(name));struct.pack_into('<I',raw,offset+8,FNV32.hash(name))
    # The native graph's object actor is trashpile, not the CLIP's trashbag
    # label. Rename that actor definition to the private runtime contract.
    changed=0
    for offset,length in chunks:
        if raw[offset:offset+4]==b'S_AD'and struct.unpack_from('<I',raw,offset+8)[0]==FNV32.hash('trashpile'):
            struct.pack_into('<I',raw,offset+8,FNV32.hash('trashbag'));changed+=1
    if changed!=1:raise ValueError('Native carry object actor was not found exactly once')
    offset,length=chunks[39]
    if raw[offset:offset+4]!=b'Play'or struct.unpack_from('<Q',raw,offset+8)[0]!=0x3fd3c75f95e535b9:raise ValueError('Native carry Sim node differs')
    struct.pack_into('<Q',raw,offset+8,body[0]['instance']);struct.pack_into('<Q',raw,offset+24,fnv(mask_name))
    for i in (37,40):
        offset,length=chunks[i]
        if raw[offset:offset+4]!=b'Play'or struct.unpack_from('<Q',raw,offset+8)[0]!=0x2fcea67ae976028f:raise ValueError('Native carry object node differs')
        struct.pack_into('<Q',raw,offset+8,props[0]['instance'])
    file='ClothingParcelCarry.jazz';(OUT/file).write_bytes(raw)
    trade.RESOURCES.append(dict(type=0x02d5df13,group=0,instance=fnv(name),name=name,file=file,sha256=hashlib.sha256(raw).hexdigest()))
    return dict(name=name,instance=fnv(name),actors=['x','trashbag'],states=['Enter','Carry','PickUp','PutDown','Exit','ExitNoPut'],ages=ages,mask=mask_name,
                slot='b__R_Hand_slot',source='Original TS2 PiloClothe carry pose for each age, native TS3 CarryTrash graph with right arm IK; own namespace')

def booth_extra_graphs(booth_route):
    """Port all animations named by the actual booth interaction tables.

    Original public WooHoo hides both Sims and animates only the curtains;
    there is no invented visible body animation for the hidden interval.
    """
    graphs=[];reaction={
        'RejectDisagree':'rejectObject-disagree','RejectMental':'rejectObject-mental','RejectTired':'rejectObject-tired',
        'CheerStart':'react-cheer-start-standing','CheerStop':'react-cheer-stop-standing','CheerBreathe':'react-cheer-loopBreathe-standing',
        'CheerClap':'react-cheer-loopClap-standing','CheerWoohoo':'react-cheer-loopWooHoo-standing'}
    for age in ('a','c'):
        states={'Enter':{}};durations={}
        for phase,suffix in reaction.items():
            source=age+'-'+suffix;duration=trade.source(source)['duration_ms']
            states[phase]={'x':trade.body_clip(source,'x',age,duration)};durations[phase]=duration/1000.
        if age=='a':
            for phase,source in [('ThumbsUp','a-idle-outgoing-ThumbsUp'),('ClapHey','a-outgoing-workTheRoom-ClapHeyThere'),('Sigh','a-idle-nice-deepSigh')]:
                duration=trade.source(source)['duration_ms'];states[phase]={'x':trade.body_clip(source,'x',age,duration)};durations[phase]=duration/1000.
            for phase,body,obj in [('SneakIn','a2o-clothingBooth-getIn-surreptitious','o2a-clothingBooth-surreptitous'),('KickedOut','a2o-clothingBooth-kickedOut','o2a-clothingBooth-kicledOut')]:
                duration=trade.source(body)['duration_ms'];states[phase]={'x':trade.body_clip(body,'x',age,duration),'booth':object_clip(obj,'clothingBoothColonial_cres','booth',phase,age,duration)};durations[phase]=duration/1000.
        states['Exit']={};choices=[s for s in states if s not in('Enter','Exit')]
        name='ElanvrOFBFittingBoothExtras'+('Child'if age=='c'else'');record=state_graph(name,['x','booth'],states,{s:choices for s in states if s!='Exit'})
        record.update(age=age,duration_seconds=durations,route_position=list(booth_route),sneak_entry_root_offset=list(-booth_route),kicked_out_actor_yaw_degrees=180,
                      reaction_reference='Original STR 7F48AF7A:0081/0082, shared rejection and public WooHoo spectator reactions')
        graphs.append(record)
    states={'Enter':{}};durations={}
    for phase,role,body,obj in [('FirstIn','x','a2o-clothingBooth-getIn','o2a-clothingBooth-getIn'),('SecondIn','y','a2o-clothingBooth-getIn-surreptitious','o2a-clothingBooth-surreptitous'),('FirstOut','x','a2o-clothingBooth-getOut','o2a-clothingBooth-getOut'),('SecondOut','y','a2o-clothingBooth-getOut','o2a-clothingBooth-getOut'),('RejectedOut','y','a2o-clothingBooth-kickedOut','o2a-clothingBooth-kicledOut')]:
        duration=trade.source(body)['duration_ms'];states[phase]={role:trade.body_clip(body,role,'a',duration),'booth':object_clip(obj,'clothingBoothColonial_cres','booth','Pair'+phase,'a',duration)};durations[phase]=duration/1000.
    for i in (1,2,3):
        source='o-clothingBooth-playIn-curtain-loopBillow'+str(i);duration=trade.source(source)['duration_ms'];phase='Billow'+str(i)
        states[phase]={'booth':object_clip(source,'clothingBoothColonial_cres','booth',phase,'a',duration)};durations[phase]=duration/1000.
    states['Exit']={};transitions=dict(Enter=['FirstIn','SecondIn','FirstOut','SecondOut'],FirstIn=['SecondIn'],SecondIn=['Billow1','Billow2','Billow3','RejectedOut'],FirstOut=['SecondOut'],SecondOut=['Exit'],RejectedOut=['FirstOut','Exit'],Exit=[])
    for phase in ('Billow1','Billow2','Billow3'):transitions[phase]=['Billow1','Billow2','Billow3','FirstOut']
    record=state_graph('ElanvrOFBFittingBoothPair',['x','y','booth'],states,transitions)
    record.update(age='adult_pair',duration_seconds=durations,route_position=list(booth_route),normal_entry_root_offset=list(-booth_route),sneak_entry_root_offset=list(-booth_route),rejected_out_actor_yaw_degrees=180,
                  phase_visibility=dict(FirstIn='x visible; hide x after entry',SecondIn='y visible; hide y after entry',Billow='both Sims hidden; original curtain actor only',FirstOut='show x; y remains hidden',SecondOut='show y'),
                  source_context='BHAV 7F48AF7A:2004; STR0081 body names and STR0086 object curtain clips. Original hidden-body public WooHoo; no inside-body clip exists in these tables.')
    graphs.append(record)
    return graphs

def write_runtime_info(manifest):
    """Runtime terminal markers derive from actual serialized graph roots."""
    clips={clip['name']:clip for clip in manifest['clips']};rows=[]
    for graph in manifest['graphs']:
        if not isinstance(graph['states'],dict):continue
        for phase,actors in graph['states'].items():
            duration=max((clips[name]['phase_end_seconds']for name in actors.values()),default=0.)
            rows.append((graph['name'],phase,len(actors),duration))
    code=['// Generated by tools/build_clothing_animations.py from packed CLIP terminal events.','namespace Elanvr.OpenForBusiness','{',' public static class ClothingAnimationInfo',' {','  public const uint EndEvent = 49000;','  public static int EndMarkers(string graph,string phase)','  {']
    for graph,phase,count,duration in rows:code.append('   if(graph=="'+graph+'"&&phase=="'+phase+'")return '+str(count)+';')
    code+=['   return -1;','  }','  public static float Duration(string graph,string phase)','  {']
    for graph,phase,count,duration in rows:code.append('   if(graph=="'+graph+'"&&phase=="'+phase+'")return '+format(duration,'.8f')+'f;')
    code+=['   return 0f;','  }',' }','}']
    (BASE/'src/ClothingAnimationInfo.cs').write_text('\n'.join(code)+'\n',encoding='utf8')

def step_stool_graph():
    states={'Enter':{}};durations={}
    for phase,suffix in [('StepOn','getOn'),('StepOff','getOff')]:
        source='c2o-clothingRack-stepStool-'+suffix;duration=trade.source(source)['duration_ms']
        states[phase]={'x':trade.body_clip(source,'x','c',duration),'stool':object_clip('o2c-clothingRack-stepStool-getOn-pose','stepStool_cres','stool',phase,'c',duration)}
        durations[phase]=duration/1000.
    states['Exit']={};record=state_graph('ElanvrOFBClothingStepStoolChild',['x','stool'],states,dict(Enter=['StepOn','StepOff'],StepOn=['StepOff'],StepOff=['Exit'],Exit=[]))
    source_skel,_=skeleton(original('stepStool_cres'));world=source_skel.world(source_skel.bind())
    record.update(age='c',duration_seconds=durations,source_surface_position=list(rotate(D,world['slot_stepstool_0'][0])),
                  scene_reference='Original step stool object pose, child on/off body motion. Native child standing height must follow original stool slot between StepOn and rack browse, then reset after StepOff.')
    return record

def variant_graphs(graphs,booth_route):
    """Share Sim clips, but animate each model's own morph bone palette."""
    originals={clip['name']:clip for clip in trade.CLIPS};resources={r['name']:r for r in trade.RESOURCES};result=[]
    styles=[('rack','Premium','clothingRackExpensive_cres'),('rack','Dress','clothingRackValueDresses_cres'),('rack','DressPremium','clothingRackExpensiveDresses_cres'),('booth','Modern','clothingBoothDesigner_cres')]
    for actor,suffix,cres in styles:
        if actor=='booth':
            scene,_=skeleton(original(cres));route=rotate(D,scene.world(scene.bind())['route_clothingbooth_0_n'][0])
            if np.linalg.norm(route-booth_route)>.003:raise ValueError('Modern booth needs a separate Sim route origin')
        for graph in graphs:
            if not isinstance(graph['states'],dict)or actor not in graph['actors']:continue
            states={}
            for phase,clips in graph['states'].items():
                states[phase]={}
                for role,name in clips.items():
                    old=originals[name]
                    if role==actor:
                        old_phase=name.split('_clothing_'+actor+'_',1)[1]
                        new=object_clip(old['source'],cres,actor,old_phase+suffix,name[0],old['duration_ms'])
                    else:new=resources[name]
                    states[phase][role]=new
            record=state_graph(graph['name']+suffix,graph['actors'],states,graph['transitions'])
            record.update({k:v for k,v in graph.items()if k not in record})
            record.update(variant=suffix,source_object_cres=cres)
            result.append(record)
    return result

def main():
    extract();OUT.mkdir(exist_ok=True)
    trade.A=SOURCE;trade.OUT=OUT;trade.CACHE={c['name']:c for c in json.loads((OUT/'manifest.json').read_text(encoding='utf8'))['clips']}if(OUT/'manifest.json').exists()else{};trade.RESOURCES=[];trade.CLIPS=[];trade.save=phase_save;trade.source_pose=clothing_pose
    # TS2 entry is authored at the booth origin; exit is authored at its
    # outside route. Convert entry into the same route-relative reference
    # used by exit, without moving the world Sim to the booth centre.
    booth_skel,_=skeleton(original('clothingBoothColonial_cres'))
    booth_route=rotate(D,booth_skel.world(booth_skel.bind())['route_clothingbooth_0_n'][0])
    trade.ROOT_OFFSETS={age+'2o-clothingBooth-getIn':-booth_route for age in ('a','c')}
    trade.ROOT_OFFSETS['a2o-clothingBooth-getIn-surreptitious']=-booth_route
    code=inspect.getsource(trade.body_clip)
    # Interactive clips preserve absolute original curtain/garment contacts.
    # Free gestures retain original joint rotations with native TS3 limb
    # proportions, instead of stretching a child's arms to adult coordinates.
    code=code.replace("        for side in 'lr':", "        for side in ('lr'if name.startswith(('a2o-clothing','c2o-clothing'))else ''):")
    code=code.replace("        poses.append({n:tp[n]for n in tgt.names if n in names})", "        if name in ROOT_OFFSETS:\n            p,q=tp['b__ROOT_bind__'];tp['b__ROOT_bind__']=(p+ROOT_OFFSETS[name],q)\n        poses.append({n:tp[n]for n in tgt.names if n in names})")
    exec(code,trade.__dict__)
    trade.CONVERSION_FINGERPRINT=hashlib.sha256((trade.CONVERSION_FINGERPRINT+hashlib.sha256(Path(__file__).read_bytes()).hexdigest()).encode()).hexdigest()
    graphs=[]
    racks=['Look','Breathe','MoveLeft','MoveRight','Approve','Reject']
    phase_suffix=dict(Start='start',Look='look',Breathe='breathe',MoveLeft='moveClothesLeft',MoveRight='moveClothesRight',Compare='compareSelf',Approve='approval',Reject='disapproval',End='end')
    for age in ('a','c'):
        phases=['Start']+racks+(['Compare']if age=='a'else[])+['End'];states={'Enter':{}};duration_by_state={}
        for phase in phases:
            suffix=phase_suffix[phase];body=age+'2o-clothingRack-browse-'+suffix;duration=trade.source(body)['duration_ms']
            states[phase]={'x':trade.body_clip(body,'x',age=age,duration=duration),'rack':object_clip('o2'+age+'-clothingRack-browse-'+suffix,'ClothingRackValue_cres','rack',phase+age,age,duration)}
            duration_by_state[phase]=duration/1000.
        body=age+'2o-clothingRack-clothesGet';duration=trade.source(body)['duration_ms']
        states['GetClothes']={'x':trade.body_clip(body,'x',age=age,duration=duration),'parcel':object_clip('o2'+age+'-clothingRack-clothesGet-pose','pileClothe_cres','parcel','Get'+age,age,duration,'r_hand_grip')}
        duration_by_state['GetClothes']=duration/1000.;states['Exit']={}
        transitions={state:[s for s in phases if s!='Start']+['GetClothes']for state in phases if state!='End'}
        transitions.update(Enter=['Start','GetClothes'],End=['Exit'],GetClothes=['Exit'],Exit=[])
        name='ElanvrOFBClothingRack'+('Child'if age=='c'else'');record=state_graph(name,['x','rack','parcel'],states,transitions)
        record.update(age=age,duration_seconds=duration_by_state,garment_events=dict(hidden=100,show_attach=101,show_seconds=.9 if age=='c'else .758),garment_slot='b__R_Hand_slot')
        graphs.append(record)
        states={'Enter':{}};duration_by_state={}
        for phase,suffix in [('GetIn','getIn'),('GetOut','getOut')]:
            body=age+'2o-clothingBooth-'+suffix;duration=trade.source(body)['duration_ms']
            states[phase]={'x':trade.body_clip(body,'x',age=age,duration=duration),'booth':object_clip('o2'+age+'-clothingBooth-'+suffix,'clothingBoothColonial_cres','booth',phase+age,age,duration)}
            duration_by_state[phase]=duration/1000.
        source=age+'2o-clotheschange';duration=trade.source(source)['duration_ms'];states['Change']={'x':trade.body_clip(source,'x',age,duration)};duration_by_state['Change']=duration/1000.;states['Exit']={}
        name='ElanvrOFBClothingBooth'+('Child'if age=='c'else'');record=state_graph(name,['x','booth'],states,dict(Enter=['GetIn','Change'],GetIn=['Change','GetOut'],Change=['GetOut','Exit'],GetOut=['Change','Exit'],Exit=[]))
        record.update(age=age,duration_seconds=duration_by_state,outfit_change='Native TS3 while hidden between GetIn and GetOut, no wardrobe spin',getin_event=101,getout_event=102,
                      route_position=list(booth_route),body_entry_root_offset=list(-booth_route),body_exit_root_offset=[0.,0.,0.],scene_reference='Sim world origin remains at outside route for both entry and exit; object actor remains at booth origin')
        graphs.append(record)
    carry_scene=carry_graph();graphs.append(carry_scene);graphs+=booth_extra_graphs(booth_route);graphs.append(step_stool_graph());graphs+=variant_graphs(graphs,booth_route)
    if len({(r['type'],r['group'],r['instance'])for r in trade.RESOURCES})!=len(trade.RESOURCES):raise ValueError('Clothing resources collide')
    manifest=dict(resources=trade.RESOURCES,clips=trade.CLIPS,graphs=graphs,
                  sources=json.loads((SOURCE/'sources.json').read_text(encoding='utf8')),in_game_tested=False,
                  exporter_sha256={name:hashlib.sha256((BASE/'tools'/name).read_bytes()).hexdigest()for name in ['build_clothing_animations.py','animation_retarget.py','build_trade_animations.py','ts2_anim.py','build_business_animations.py']},
                  limitations=['Original facial and sound channels not converted','Child rack clothing-mesh and curtain morph targets are retained in provenance; supplemental morph bone conversion is recorded separately','Runtime pair social outcome/visibility, step stool standing-slot transitions and body morphs/contacts require user verification in TS3'])
    (OUT/'manifest.json').write_text(json.dumps(manifest,indent=2),encoding='utf8')
    write_runtime_info(manifest)
    print('Clothing animation resources:',len(trade.RESOURCES))

def finalize_change():
    """Add original global change-outfit phases to an already checked export.

    Only two new Sim clips and four basic booth graph resources change. The
    large vertex-morph export remains byte-for-byte intact for this update.
    """
    manifest=json.loads((OUT/'manifest.json').read_text(encoding='utf8'))
    trade.A=SOURCE;trade.OUT=OUT;trade.CACHE={};trade.RESOURCES=list(manifest['resources']);trade.CLIPS=list(manifest['clips']);trade.save=phase_save;trade.source_pose=clothing_pose
    trade.ROOT_OFFSETS={}
    code=inspect.getsource(trade.body_clip).replace("        for side in 'lr':", "        for side in ('lr'if name.startswith(('a2o-clothing','c2o-clothing'))else ''):")
    exec(code,trade.__dict__)
    converted={}
    for age in('a','c'):
        source=age+'2o-clotheschange';duration=trade.source(source)['duration_ms'];converted[age]=trade.body_clip(source,'x',age,duration)
    resources={r['name']:r for r in trade.RESOURCES}
    updated=[]
    for graph in manifest['graphs']:
        if not graph['name'].startswith('ElanvrOFBClothingBooth'):
            updated.append(graph);continue
        states={phase:{actor:resources[name]for actor,name in clips.items()}for phase,clips in graph['states'].items()}
        states['Change']={'x':converted[graph['age']]};transitions=dict(graph['transitions'],Enter=['GetIn','Change'],Change=['GetOut','Exit'],GetOut=['Change','Exit'])
        trade.RESOURCES[:]=[r for r in trade.RESOURCES if not(r['type']==0x02d5df13 and r['instance']==graph['instance'])]
        record=state_graph(graph['name'],graph['actors'],states,transitions);record.update({key:value for key,value in graph.items()if key not in record})
        record['duration_seconds']['Change']=.983 if graph['age']=='a'else 1.683
        record['change_event']=dict(id=101,time_seconds=.466 if graph['age']=='a'else .783,global_animation_index=117,semantics='Switch temporary outfit while hidden; restore original outfit after GetOut using the same source animation.')
        updated.append(record)
    manifest.update(resources=trade.RESOURCES,clips=trade.CLIPS,graphs=updated)
    manifest['exporter_sha256']['build_clothing_animations.py']=hashlib.sha256(Path(__file__).read_bytes()).hexdigest()
    manifest['morph_bone_map_sha256']=hashlib.sha256((BASE/'local_ts3_clothing_objects/morph_bones.json').read_bytes()).hexdigest()
    (OUT/'manifest.json').write_text(json.dumps(manifest,indent=2),encoding='utf8');write_runtime_info(manifest)
    print('Clothing animation resources:',len(trade.RESOURCES),'with original change-outfit event101')

if __name__=='__main__':
    if '--finalize-change'in sys.argv:finalize_change()
    else:main()
