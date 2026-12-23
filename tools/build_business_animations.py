"""Original TS2 bag poses -> private adult/child TS3 carry resources.

The time-varying decoder is experimental. Only the constant original carry
pose is activated; native TS3 carry IK preserves it across other animations.
s3py (GPL-3.0) is used for CLIP serialization, never bundled in the game DLL.
"""
import io,json,hashlib,struct,sys,copy
from pathlib import Path
import numpy as np
from animation_retarget import (BASE,RESEARCH,source_skeleton,target_skeleton,
    source_pose,retarget,unit,multiply,rotate,inverse,euler,COORDINATES)
sys.path.insert(0,str(BASE))
from package_mod import fnv
from ts2_anim import decode
from s3py.animation import ClipResource,Track,Curve,Frame
from s3py.helpers import FNV32
from s3py.animation.rig import BoneDelta

GRAPH='ElanvrOFBCarryShoppingBag'
CLIP='a2o_elanvrOFB_shoppingBag_carry_x'
PROP_CLIP='a2o_elanvrOFB_shoppingBag_carry_bag'
MASK='Elanvr.OpenForBusiness.ShoppingBag.RightArmMask'
CONTROLLERS=['R_slotOffset','R_slotInfo']+['R_Info'+str(i)for i in range(1,11)]
# CAS normal BOND data changes native slot positions at runtime. The target
# remains native and follows body morphs; only the canonical offset is baked.
BONDS={'a':'afBottomPantsSkinnyLegLowRise_longnormal.bond','c':'cfShoesLowHeel_strapsBownormal.bond'}

def slot_deltas(age):
    bond=BoneDelta();bond.read(io.BytesIO((RESEARCH/BONDS[age]).read_bytes()))
    return {n:(np.array(bond.deltas[FNV32.hash(n)].position),unit(np.array(bond.deltas[FNV32.hash(n)].orientation)))
            for n in ['b__R_Hand_slot','b__R_ThighTarget_slot']}

def rcol_chunks(data):
    _,public,_,external,count=struct.unpack_from('<5I',data)
    offset=20+16*(external+count)
    return [struct.unpack_from('<II',data,offset+i*8) for i in range(count)]

def make_clip(name,target,poses,ik_info=None,positions=False,actor='x'):
    resource=ClipResource(ClipResource.create_key(name));resource.actor_name=actor;resource.ik_info=copy.deepcopy(ik_info)
    resource.clip.name=name;resource.clip.source_file_name='local TS2 PC ANIM retarget'
    resource.clip.max_frame_count=len(poses);resource.clip.frame_duration=1/30
    for bone in poses[0]:
        track=Track(FNV32.hash(bone));curve=Curve.create_orientation();last=None
        for i,pose in enumerate(poses):
            q=unit(pose[bone][1])
            if last is not None and np.dot(last,q)<0:q=-q
            f=Frame();f.frame_index=i;f.data=list(q);curve.frames.append(f);last=q
        track.orientations=curve
        if positions or bone=='b__ROOT_bind__':
            curve=Curve.create_position()
            for i,pose in enumerate(poses):
                f=Frame();f.frame_index=i;f.data=list(pose[bone][0]);curve.frames.append(f)
            track.positions=curve
        resource.clip.tracks.append(track)
    stream=io.BytesIO();resource.write(stream)
    return resource.key.i,stream.getvalue()

def carry_pose(age):
    prefix='au'if age=='a'else'cu'
    source,target=source_skeleton(prefix+'Skel_controls.cres'),target_skeleton(prefix+'Rig.rig')
    filename='a2o-shppingBag-carry_anim.bin'if age=='a'else'c2o-shoppingBag-carry_anim.bin'
    raw=(RESEARCH/filename).read_bytes();anim=decode(raw)
    if anim['duration_ms']!=0 or anim['events'] or anim['targets'][0]['ik']:
        raise ValueError('Production carry must be a static pose without TS2 events/IK')
    sp,_=source_pose(source,anim,0,ik=False);tp,_=retarget(source,target,sp,arms_only=True,feet=False)
    bones=[]
    for bone in target.names:
        n=bone
        while n:
            if n=='b__R_Clavicle__':bones.append(bone);break
            n=target.bones[n]['parent']
    native=ClipResource();native.read(io.BytesIO((RESEARCH/(age+'2o_trashPile_carry_x.clip')).read_bytes()))
    if len(native.ik_info.chains)!=5 or native.ik_info.chains[1][0].slot_target_bone!='b__R_ThighTarget_slot':
        raise ValueError('Native right carry target changed')
    world=target.world(tp);delta=slot_deltas(age)['b__R_ThighTarget_slot'];anchor=world['b__R_ThighTarget_slot']
    anchor=(anchor[0]+rotate(anchor[1],delta[0]),multiply(anchor[1],delta[1]))
    hand=world['b__R_Hand__']
    tp['R_slotOffset']=(rotate(inverse(anchor[1]),hand[0]-anchor[0]),unit(multiply(inverse(anchor[1]),hand[1])))
    # All ten export weights participate in native blending. Reset competing
    # right-arm targets explicitly; keep only native target index zero active.
    for n in CONTROLLERS[1:]:tp[n]=(np.zeros(3),np.array([0.,0.,0.,1.]))
    tp['R_Info1']=(np.array([0.,0.,1.]),np.array([0.,0.,0.,1.]))
    # Preserve the original elbow bend instead of the native trash-carry pole.
    shoulder=world['b__R_UpperArm__'][0];elbow=world['b__R_Forearm__'][0]
    axis=unit(hand[0]-shoulder);hint=elbow-shoulder-axis*np.dot(elbow-shoulder,axis)
    pole=elbow+unit(hint)*.5
    parent=world[target.bones['R_armExportPole']['parent']]
    tp['R_armExportPole']=(rotate(inverse(parent[1]),pole-parent[0]),tp['R_armExportPole'][1])
    sw=source.world(sp)
    metrics={n:float(np.linalg.norm(rotate(COORDINATES,sw[s][0])-world[t][0]))for n,s,t in
        [('hand_position_error_m','r_hand','b__R_Hand__'),('elbow_position_error_m','r_forearm','b__R_Forearm__')]}
    return source,target,sp,tp,bones+CONTROLLERS,native,dict(source=anim['name'],source_sha256=hashlib.sha256(raw).hexdigest(),
        rig=prefix+'Rig.rig',bond=BONDS[age],bond_sha256=hashlib.sha256((RESEARCH/BONDS[age]).read_bytes()).hexdigest(),metrics=metrics)

def main():
    out=BASE/'local_ts3_animations';out.mkdir(exist_ok=True)
    resources=[];ages={}
    for age,file in [('a','ShoppingBagCarry.clip'),('c','ShoppingBagCarryChild.clip')]:
        src,tgt,sp0,tp0,masked,native,info=carry_pose(age)
        name=CLIP if age=='a'else CLIP.replace('a2o_','c2o_',1)
        key,raw=make_clip(name,tgt,[{n:tp0[n]for n in masked}]*6,native.ik_info,positions=True)
        (out/file).write_bytes(raw);resources.append(dict(type=0x6B20C4F3,group=0,instance=key,file=file,name=name,sha256=hashlib.sha256(raw).hexdigest()))
        ages[age]=info
        if age=='a':source,target,sp,tp,bones,instance=src,tgt,sp0,tp0,masked,key
        elif tgt.names!=target.names or masked!=bones:raise ValueError('Child/adult mask bone order must match')
    # The mesh already contains the TS2 grip/object transform. CarryTrash's
    # object CLIP rotates transformBone by ~105 degrees AFTER parenting; its
    # static pose is therefore not interchangeable with an identity prop.
    # Animate the actual donor render rig explicitly, independently of age.
    from s3py.animation.rig import SkeletonRig
    rig=SkeletonRig();rig.read(io.BytesIO((BASE/'research/retail_0_6/native/NativeSign.rig').read_bytes()))
    prop_pose={b.name:(np.array(b.position),unit(np.array(b.orientation)))for b in rig.bones}
    prop_instances=[]
    for age,file in [('a','ShoppingBagCarryObject.clip'),('c','ShoppingBagCarryObjectChild.clip')]:
        name=PROP_CLIP if age=='a'else PROP_CLIP.replace('a2o_','c2o_',1)
        key,raw=make_clip(name,None,[prop_pose]*6,positions=True,actor='trashbag')
        (out/file).write_bytes(raw);prop_instances.append(key)
        resources.append(dict(type=0x6B20C4F3,group=0,instance=key,file=file,name=name,sha256=hashlib.sha256(raw).hexdigest()))
    native_mask=(RESEARCH/'native_carry_right.tkmk').read_bytes();mask=bytearray(native_mask)
    struct.pack_into('<Q',mask,20,fnv(MASK))
    offset,length=rcol_chunks(mask)[0]
    if mask[offset:offset+4]!=b'TkMk' or struct.unpack_from('<I',mask,offset+56)[0]!=len(target.names):raise ValueError('Wrong native rig mask')
    for i,bone in enumerate(target.names):struct.pack_into('<f',mask,offset+60+i*4,1. if bone in bones else 0.)
    (out/'ShoppingBagCarry.tkmk').write_bytes(mask)
    native_graph=(BASE/'research/customer_audit/carry_graphs/A935EDD8147081B8.jazz').read_bytes()
    graph=bytearray(native_graph);chunks=rcol_chunks(graph);offset,length=chunks[0]
    if graph[offset:offset+4]!=b'S_SM':raise ValueError('Native graph root missing')
    graph_type=struct.unpack_from('<I',graph,28)[0]
    struct.pack_into('<Q',graph,20,fnv(GRAPH));struct.pack_into('<I',graph,offset+8,FNV32.hash(GRAPH))
    offset,length=chunks[39]
    if graph[offset:offset+4]!=b'Play' or struct.unpack_from('<Q',graph,offset+8)[0]!=0x3FD3C75F95E535B9:raise ValueError('Carry Play node changed')
    struct.pack_into('<Q',graph,offset+8,instance);struct.pack_into('<Q',graph,offset+24,fnv(MASK))
    for chunk in [37,40]:
        offset,length=chunks[chunk]
        if graph[offset:offset+4]!=b'Play' or struct.unpack_from('<Q',graph,offset+8)[0]!=0x2FCEA67AE976028F:
            raise ValueError('Native prop carry node changed')
        struct.pack_into('<Q',graph,offset+8,prop_instances[0])
    (out/'ShoppingBagCarry.jazz').write_bytes(graph)
    # TS2 accessory: grip relative to hand, then original object carry pose.
    # Existing mesh converter D=(x,z,-y); bake only the Carry mesh in hand space.
    grip=source.bones['r_hand_grip'];prop=decode((RESEARCH/'o2a-shoppingBag-carry_anim.bin').read_bytes())
    values={c['name']:np.array([x.sample(0) for x in c['components']]) for c in prop['targets'][0]['channels']}
    d=euler([-90,0,0]);q=multiply(multiply(grip['q'],euler(values['root_rot'])),inverse(d))
    hand_delta=slot_deltas('a')['b__R_Hand_slot']
    p=grip['p']+rotate(grip['q'],values['root_trans'])
    q=unit(multiply(inverse(hand_delta[1]),q));p=rotate(inverse(hand_delta[1]),p-hand_delta[0])
    transform=dict(rotation=list(q),position=list(p),mesh_axes_rotation=list(d),
                   slot_delta_position=list(hand_delta[0]),slot_delta_rotation=list(hand_delta[1]),
                   note='Carry GMDC is relative to actual CAS right-hand slot, including normal BOND offset. Pile unchanged.')
    (out/'bag_hand_transform.json').write_text(json.dumps(transform,indent=2))
    for typ,key,file in [(0x033260E3,fnv(MASK),'ShoppingBagCarry.tkmk'),(graph_type,fnv(GRAPH),'ShoppingBagCarry.jazz')]:
        resources.append(dict(type=typ,group=0,instance=key,file=file,sha256=hashlib.sha256((out/file).read_bytes()).hexdigest()))
    metrics=ages['a']['metrics']
    manifest=dict(graph=GRAPH,clip=CLIP,prop_clip=PROP_CLIP,resources=resources,masked_bones=bones,metrics=metrics,ages=ages,
        source=ages['a']['source'],source_sha256=ages['a']['source_sha256'],
        activated=['Adult and child static original TS2 carry poses','Native right-arm IK target metadata and complete controller mask','Normal CAS hand/thigh slot calibration','Private adult/child prop CLIPs preserve donor rig bind transform; no native trash-bag rotation'],
        native_transitions=['PickUp','PutDown','Exit','ExitNoPut'],
        not_activated=['Time-varying curves (tangent interpretation provisional)','Paired hands/object IK','Facial morphs','TS2 sound and behavior events'],
        in_game_tested=False,provenance='Locally installed TS2 PC animation; private native TS3 carry graph clone, no EA IDs overridden.')
    (out/'manifest.json').write_text(json.dumps(manifest,indent=2))
    print(json.dumps(dict(resources=len(resources),graph=GRAPH,metrics=metrics,bones=len(bones)),indent=2))

if __name__=='__main__':main()
