"""Offline animation gates: original resources, independent CLIP readback,
rig proportions, private graph diff and accessory alignment. No simulator.
"""
import io,json,struct,hashlib,math,subprocess
import numpy as np
from animation_retarget import *
from build_business_animations import rcol_chunks,GRAPH,CLIP,PROP_CLIP,MASK,CONTROLLERS,carry_pose,slot_deltas
from clip_verify import read_clip
from s3py.animation import ClipResource
from ts2_anim import Component,Reader,fixed

def main():
    checks=0
    def check(ok,label):
        nonlocal checks
        if not ok:raise AssertionError(label)
        checks+=1
    check(fixed(0xffff,10,16)==-1/1024,'signed16 boundary')
    check(fixed(0x1ffff,11,17)==-1/2048,'signed17 stolen-bit boundary')
    check(fixed(0x10000,7,17)==-512,'signed17 minimum')
    c=Component(0,3);c.read_keys(Reader(struct.pack('<3H',0,128,256)),1000)
    check(c.sample(0)==0 and c.sample(500)==1 and c.sample(1000)==2,'baked inclusive frame times')
    c=Component(5,1);c.read_keys(Reader(struct.pack('<3H',0x8000,0xffff,0)),0)
    check(c.sample(0)==-1/2048,'timed stolen sign bit')
    source,target=source_skeleton(),target_skeleton();asset=BASE/'local_ts3_animations'
    manifest=json.loads((asset/'manifest.json').read_text())
    for entry in manifest['resources']:
        check(hashlib.sha256((asset/entry['file']).read_bytes()).hexdigest()==entry['sha256'],'asset digest')
    check(manifest['metrics']['hand_position_error_m']<.001,'carry hand within1mm')
    check(manifest['metrics']['elbow_position_error_m']<.005,'carry elbow within5mm')
    anim=decode((RESEARCH/'a2o-shppingBag-carry_anim.bin').read_bytes())
    check(anim['duration_ms']==0 and len(anim['channels'])==14,'original source carry')
    sp,_=source_pose(source,anim,0,False);tp,_=retarget(source,target,sp,True,False)
    raw=(asset/'ShoppingBagCarry.clip').read_bytes();clip=read_clip(raw)
    check(clip['name']==CLIP and clip['frames']==6,'independent CLIP metadata')
    check(len(clip['curves'])==2*len(manifest['masked_bones']),'complete right-arm FK and IK curves')
    readpose=target.bind();angle=0
    for bone in manifest['masked_bones']:
        if bone in CONTROLLERS:continue
        keys=clip['curves'][FNV32.hash(bone),2]
        for frame,q in keys:
            check(abs(np.linalg.norm(q)-1)<.001,'compressed quaternion unit length')
            a=math.degrees(2*math.acos(min(1.,abs(np.dot(unit(q),tp[bone][1])))))
            angle=max(angle,a);check(a<.08,'quaternion angular precision')
        check(keys[0][0]==0 and keys[-1][0]==5,'full constant clip duration')
        readpose[bone]=(readpose[bone][0],unit(keys[0][1]))
    hand=np.linalg.norm(target.world(readpose)['b__R_Hand__'][0]-target.world(tp)['b__R_Hand__'][0])
    check(hand<.001,'accumulated serialized hand precision')
    # Compare independent parser against real EA clips, not just our writer.
    for filename in ['a2o_trashPile_carry_x.clip','a2o_trashPile_carry_trashbag.clip','c2o_trashPile_carry_x.clip']:
        data=(RESEARCH/filename).read_bytes();native=read_clip(data);reader=ClipResource();reader.read(io.BytesIO(data))
        check(native['frames']==reader.clip.max_frame_count,'native CLIP frame count')
        for track in reader.clip.tracks:
            for curve in track:
                expected=native['curves'][track.track_key,curve.type]
                check(len(expected)==len(curve.frames),'native curve length')
                for (index,value),frame in zip(expected,curve.frames):
                    check(index==frame.frame_index and np.allclose(value,frame.data,atol=1e-7),'native codec agreement')
        expected=[]if reader.ik_info is None else [[(t.index,t.slot_target_namespace,t.slot_target_bone)for t in chain]for chain in reader.ik_info.chains]
        check(native['ik']==expected,'independent native IK table parser')
    maxgoal=0.;maxrotation=0.;maxclamp=0.;child_key=ClipResource.create_key(CLIP.replace('a2o_','c2o_',1)).i
    check(child_key^ClipResource.create_key(CLIP).i==0x8300000000000000,'child age resolution retains native CLIP age bits')
    for age,filename in [('a','ShoppingBagCarry.clip'),('c','ShoppingBagCarryChild.clip')]:
        src,tgt,sp0,tp0,masked,native,info=carry_pose(age);decoded=read_clip((asset/filename).read_bytes())
        native_clip=read_clip((RESEARCH/(age+'2o_trashPile_carry_x.clip')).read_bytes())
        check(decoded['ik']==native_clip['ik'],'native target table retained for '+age)
        check(info==manifest['ages'][age],'traceable original age source and CAS offsets')
        check(decoded['curves'][FNV32.hash('R_Info1'),1][0][1]==[0.,0.,1.],'native carry target fully active')
        for n in CONTROLLERS:
            check((FNV32.hash(n),1)in decoded['curves']and(FNV32.hash(n),2)in decoded['curves'],'controller position and orientation exported')
        for n in CONTROLLERS[2:]:
            if n!='R_Info1':check(decoded['curves'][FNV32.hash(n),1][0][1]==[0.,0.,0.],'other right IK targets inactive')
        readpose=tgt.bind()
        for bone in masked:
            p=decoded['curves'][FNV32.hash(bone),1][0][1];q=decoded['curves'][FNV32.hash(bone),2][0][1]
            readpose[bone]=(np.array(p),unit(q))
            if bone not in CONTROLLERS and bone!='R_armExportPole':check(np.linalg.norm(readpose[bone][0]-tp0[bone][0])<.0001,'no arm stretch in packed CLIP')
        wanted=tgt.world(tp0)['b__R_Hand__'];offset=readpose['R_slotOffset'];delta=slot_deltas(age)['b__R_ThighTarget_slot']
        for turn in [0,35,-70]:
            # Simulate another action animating the arm/torso, then apply the
            # serialized carry mask and native IK target. This is an offline
            # constraint test, not an emulation of the closed-source engine.
            competing=tgt.bind();competing['b__R_UpperArm__']=(competing['b__R_UpperArm__'][0],euler([60,40,15]))
            competing['b__Spine1__']=(competing['b__Spine1__'][0],euler([0,0,turn/8]))
            competing['b__ROOT__']=(np.array([.2,0,.3]),euler([0,turn,0]))
            for n in masked:competing[n]=readpose[n]
            world=tgt.world(competing);anchor=world['b__R_ThighTarget_slot']
            ap=anchor[0]+rotate(anchor[1],delta[0]);aq=multiply(anchor[1],delta[1])
            goal=ap+rotate(aq,offset[0]);goalq=unit(multiply(aq,offset[1]));pole=world['R_armExportPole'][0]
            root=world['b__ROOT__'];expected=root[0]+rotate(root[1],wanted[0]);expectedq=multiply(root[1],wanted[1])
            gap=float(np.linalg.norm(goal-expected));maxgoal=max(maxgoal,gap);check(gap<.001,'CAS-adjusted hand goal preserves source pose under body action')
            r=solve(tgt,competing,'b__R_UpperArm__','b__R_Forearm__','b__R_Hand__',goal,pole,goalq)
            if r['unreachable']:
                maxclamp=max(maxclamp,r['error']);check(r['error']<.02,'leaning torso clamps unreachable hand target without stretching arm')
            else:check(r['error']<.001,'right arm reaches preserved hanging-bag target')
            actual=tgt.world(competing)['b__R_Hand__'][1]
            degrees=math.degrees(2*math.acos(min(1.,abs(np.dot(actual,unit(expectedq))))));maxrotation=max(maxrotation,degrees)
            check(degrees<.08,'IK preserves original hand rotation through other actions')
    native=(BASE/'research/customer_audit/carry_graphs/A935EDD8147081B8.jazz').read_bytes();graph=(asset/'ShoppingBagCarry.jazz').read_bytes()
    chunks=rcol_chunks(graph);allowed=set(range(20,28))
    offset,_=chunks[0];allowed.update(range(offset+8,offset+12))
    offset,_=chunks[39];allowed.update(range(offset+8,offset+16));allowed.update(range(offset+24,offset+32))
    for chunk in [37,40]:
        offset,_=chunks[chunk];allowed.update(range(offset+8,offset+16))
        check(struct.unpack_from('<Q',graph,offset+8)[0]==ClipResource.create_key(PROP_CLIP).i,'both native object carry paths select private prop clip')
    check(len(native)==len(graph),'native graph structure retained')
    check(all(a==b or i in allowed for i,(a,b) in enumerate(zip(native,graph))),'only private name, carry body/object clips and mask changed')
    from probe_carry_contract import play_fields
    fields=play_fields(graph,chunks[39][0]);check(fields['priority']==30000 and fields['flags']==135,'native CarryRight priority and loop behavior retained')
    check(struct.unpack_from('<I',graph,28)[0]==0x02D5DF13,'native Jazz type')
    mask=(asset/'ShoppingBagCarry.tkmk').read_bytes();offset,_=rcol_chunks(mask)[0]
    weights=struct.unpack_from('<257f',mask,offset+60)
    for bone,w in zip(target.names,weights):check(w==(1. if bone in manifest['masked_bones'] else 0.),'no body/legs/left-arm override')
    # Reproduce the reported delayed rotation by applying the actual prop
    # animation, not only checking the Sim's pose and static mesh coordinates.
    from s3py.animation.rig import SkeletonRig
    rig=SkeletonRig();rig.read(io.BytesIO((BASE/'research/retail_0_6/native/NativeSign.rig').read_bytes()))
    donor={b.name:(np.array(b.position),unit(np.array(b.orientation)))for b in rig.bones}
    old=read_clip((RESEARCH/'a2o_trashPile_carry_trashbag.clip').read_bytes())
    q=unit(old['curves'][FNV32.hash('transformBone'),2][0][1]);old_angle=math.degrees(2*math.acos(abs(q[3])))
    check(100<old_angle<110,'native trash carry reproduces unexpected delayed object rotation')
    for filename in ['ShoppingBagCarryObject.clip','ShoppingBagCarryObjectChild.clip']:
        prop=read_clip((asset/filename).read_bytes())
        check(prop['actor']=='trashbag'and prop['frames']==6 and prop['ik']==[],'private prop preserves native actor contract without Sim IK')
        check(len(prop['curves'])==2*len(donor),'all actual donor rig bones animated explicitly')
        for bone,(p,q)in donor.items():
            for kind,expected in [(1,p),(2,q)]:
                keys=prop['curves'][FNV32.hash(bone),kind]
                check([k for k,_ in keys]==list(range(6)),'object carry stable for entire loop')
                for _,value in keys:check(np.allclose(value,expected,atol=1e-7),'private object clip cannot rotate/offset calibrated mesh')
    # Native segment lengths must remain unchanged, including the IK tests.
    maxfoot=0.;deferred=set()
    for name in ['a2a-soc-sell-basic-accept-seller_anim','a-buyObject-low_anim','a2a-cashRegister-ringUp-ringeeHigh-start_anim']:
        anim=decode((RESEARCH/(name+'.bin')).read_bytes())
        for t in np.linspace(0,anim['duration_ms'],9):
            pose,ik=source_pose(source,anim,float(t));out,feet=retarget(source,target,pose)
            for r in ik:
                if 'deferred' in r:deferred.add(r['deferred'])
            for r in feet:
                if not r['unreachable']:maxfoot=max(maxfoot,r['error'])
            for n in target.names:
                if n!='b__ROOT_bind__':check(np.allclose(out[n][0],target.bones[n]['p']),'retarget never stretches bones')
                check(abs(np.linalg.norm(out[n][1])-1)<1e-6,'finite unit retarget rotation')
    check(maxfoot<.001,'reachable ground contact under1mm (constraint test)')
    # Both games' grip/object transforms must agree for every mesh vertex.
    transform=json.loads((asset/'bag_hand_transform.json').read_text());q=np.array(transform['rotation']);p=np.array(transform['position']);d=np.array(transform['mesh_axes_rotation'])
    sw=source.world(sp);tw=target.world(tp);groups=json.loads((BASE/'local_ts3_customer_bags/Carry.json').read_text())
    maxgap=0
    for group in groups:
        for rawv in group['vertices']:
            local=rotate(d,rawv);delta=slot_deltas('a')['b__R_Hand_slot']
            world=tw['b__R_Hand__'][0]+rotate(tw['b__R_Hand__'][1],delta[0]+rotate(delta[1],local))
            # Undo preprocessing, reconstruct the independent TS2 world transform.
            original=rotate(inverse(d),rotate(inverse(q),local-p))
            original_world=sw['r_hand_grip'][0]+rotate(sw['r_hand_grip'][1],np.array([0,.01953125,0])+rotate(euler([90,-90,0]),original))
            gap=float(np.linalg.norm(world-rotate(COORDINATES,original_world)));maxgap=max(maxgap,gap)
    check(maxgap<.001,'original complete bag geometry alignment within1mm')
    geometry_error=0.
    for grade in ['Cheap','Medium','Expensive']:
        for ext in ['modl','mlod']:
            path=BASE/'local_ts3_customer_bags'/('Carry'+grade+'.'+ext)
            converted=json.loads(subprocess.check_output([str(BASE/'build/object_tools/RestockMeshTool.exe'),'geometry',str(path)],text=True))
            for authored,actual in zip(groups,converted):
                expected=np.array([rotate(d,v)for v in authored['vertices']]);positions=np.array([v['position']for v in actual['vertices']])
                check(positions.shape==expected.shape,'actual native vertex count')
                error=float(np.linalg.norm(expected-positions,axis=1).max());geometry_error=max(geometry_error,error)
                check(error<.0001,'actual converted model retains hand-space alignment')
    report=dict(assertions=checks,quaternion_max_error_degrees=angle,serialized_hand_error_m=float(hand),
        carry_mesh_world_error_m=maxgap,serialized_geometry_error_m=geometry_error,reachable_foot_constraint_error_m=maxfoot,deferred=sorted(deferred),
        carry_ik_goal_error_m=maxgoal,carry_ik_hand_angle_error_degrees=maxrotation,carry_ik_unreachable_clamp_m=maxclamp,native_prop_rotation_degrees=old_angle,
        asset_sha256={entry['file']:entry['sha256']for entry in manifest['resources']},
        carry_mesh_sha256=hashlib.sha256((BASE/'local_ts3_customer_bags/Carry.json').read_bytes()).hexdigest(),
        source_sha256=manifest['source_sha256'],
        time_varying_interpolation='provisional; bounds/IK checks do not certify TS2 motion equivalence',in_game_tested=False)
    (BASE/'build/animation_test_report.json').write_text(json.dumps(report,indent=2));print(json.dumps(report,indent=2))

if __name__=='__main__':main()
