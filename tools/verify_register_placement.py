"""Check packed register placement, animated skinning and TS2 scene origins.

Native counter slots and the original CRES independently define the desired
scene origin. Both serialized LODs and packed drawer CLIPs are evaluated against
that origin. This does not substitute for an in-game routing/blending test.
"""
import argparse,io,json,subprocess
from pathlib import Path
import numpy as np
from animation_retarget import BASE,Skeleton,source_pose,rotate,inverse,unit
from build_trade_objects import skeleton,original,axes,SkeletonRig
from native_animation_slots import read_slots,slot_local
from dbpf import read_index,read_resource
from clip_verify import read_clip
from s3py.helpers import FNV32
from ts2_anim import decode

def packed_pose(target,clip,frame):
    pose=target.bind()
    for name,(p,q)in pose.items():
        h=FNV32.hash(name)
        for kind in (1,2):
            keys=clip['curves'].get((h,kind))
            if keys:
                # Exported curves contain each frame; reject any unexpected
                # sparse/interpolated representation instead of guessing it.
                assert keys[frame][0]==frame
                if kind==1:p=np.array(keys[frame][1])
                else:q=unit(np.array(keys[frame][1]))
        pose[name]=p,q
    return target.world(pose)

def verify(folder,animations=BASE/'local_ts3_trade_animations'):
    record=next(o for o in json.loads((folder/'manifest.json').read_text())['objects']if o['label']=='Register')
    native=record['registration']['native_counter_slots'];path=Path(native['package']);tgi=tuple(native['resource'])
    raw=read_resource(path,next(e for e in read_index(path)if e[:3]==tgi));slots=read_slots(raw)
    cashier=slot_local(next(s for s in slots if s['kind']=='route'and s['name']==FNV32.hash('RoutingSlotBase')))[0]
    center=slot_local(next(s for s in slots if s['kind']=='container'and s['name']==FNV32.hash('ContainmentSlotCenterBase')))[0]
    src,indices=skeleton(original('cashRegister_cres'));bind=src.world(src.bind());axis=axes('Register')
    source_cashier=rotate(axis,bind['route_cashregister_0_n'][0]);source_customer=rotate(axis,bind['route_cashregister_0_s'][0])
    desired=cashier-center-source_cashier;desired[1]=0
    assert np.allclose(record['registration']['scene_offset_from_containment'],desired,atol=1e-8)
    rig=SkeletonRig();rig.read(io.BytesIO((folder/'Register.rig').read_bytes()))
    target=Skeleton({b.name:dict(p=np.array(b.position),q=unit(np.array(b.orientation)),parent=b.parent.name if b.parent else None)for b in rig.bones})
    assert target.bones['OFB_attachment']['parent']=='transformBone'
    assert np.allclose(target.bones['transformBone']['p'],desired,atol=1e-7)
    groups=json.loads((folder/'Register.json').read_text());assert len(groups)==1
    group=groups[0];source_vertices=np.array(group['source_vertices']);expected_bind=np.array([rotate(axis,v)for v in source_vertices])+desired
    palette={FNV32.hash(name):name for name in indices.values()}
    clips=[]
    for c in json.loads((animations/'manifest.json').read_text())['clips']:
        if c['source'].startswith('o2a-cashRegister-ringUp-')and not c.get('age_namespace_alias_of'):
            clip=read_clip((animations/c['file']).read_bytes())
            if clip['actor']=='register':clips.append((c,clip))
    assert clips,'No original drawer clips'
    comparisons=0;max_bind=0.;max_skin=0.;max_drawer=0.
    for lod in ('modl','mlod'):
        meshes=json.loads(subprocess.check_output([str(BASE/'build/object_tools/RestockMeshTool.exe'),'geometry',str(folder/('Register.'+lod))],text=True))
        assert len(meshes)==1;mesh=meshes[0]
        verts=np.array([v['position']for v in mesh['vertices']]);assert verts.shape==expected_bind.shape
        # Native mesh stores signed 16-bit normalized positions. Its maximum
        # three-axis packing error is sqrt(3)/(2*32767), about 26 micrometers.
        packed_position_bound=np.sqrt(3)/(2*32767)+1e-6
        error=np.linalg.norm(verts-expected_bind,axis=1);max_bind=max(max_bind,float(error.max()));assert error.max()<packed_position_bound
        matrices={b['hash']:np.array(b['matrix'])for b in mesh['skin_bones']};joints=mesh['joints']
        def skin(world):
            result=[]
            for v in mesh['vertices']:
                out=np.zeros(3)
                for j,weight in zip(v['blend_indices'],v['blend_weights']):
                    if not weight:continue
                    h=joints[j];ib=matrices[h];local=ib[:9].reshape(3,3).T@v['position']+ib[9:]
                    p,q=world[palette[h]];out+=weight*(rotate(q,local)+p)
                result.append(out)
            return np.array(result)
        rebound=skin(target.world(target.bind()));error=np.linalg.norm(rebound-expected_bind,axis=1)
        max_skin=max(max_skin,float(error.max()));assert error.max()<packed_position_bound+1e-6
        for rec,clip in clips:
            assert(FNV32.hash('transformBone'),1)not in clip['curves'],'Drawer clip overwrites scene calibration'
            anim=decode((BASE/'research/register_port'/(rec['source']+'_anim.bin')).read_bytes())
            for frame in range(clip['frames']):
                sp,_=source_pose(src,anim,min(frame*1000/30,anim['duration_ms']),False);sw=src.world(sp)
                tw=packed_pose(target,clip,frame);actual=skin(tw);expected=[]
                for index,v in enumerate(source_vertices):
                    out=np.zeros(3)
                    for j,w in zip(group['joints'][index],group['weights'][index]):
                        name=palette[joints[j]];bp,bq=bind[name];p,q=sw[name]
                        local=rotate(inverse(bq),v-bp);out+=w*(rotate(q,local)+p)
                    expected.append(rotate(axis,out)+desired)
                expected=np.array(expected);err=np.linalg.norm(actual-expected,axis=1)
                max_drawer=max(max_drawer,float(err.max()));assert err.max()<.001
                # The source cashier/drawer vector remains identical after
                # using the native cashier route and serialized register rig.
                original_delta=source_cashier-rotate(axis,sw['drawer_surface'][0])
                actual_delta=cashier-(center+tw['drawer_surface'][0])
                assert np.linalg.norm(actual_delta-original_delta)<.001
                comparisons+=len(verts)
    return dict(lods=2,animated_vertex_comparisons=comparisons,register_clips=len(clips),max_packed_vertex_error_m=max_bind,max_bind_skin_error_m=max_skin,max_animated_skin_error_m=max_drawer,scene_offset_from_containment=list(desired),native_counter_cashier_z=float(cashier[2]),scene_root_z=float((center+desired)[2]),source_actor_spacing_m=float(np.linalg.norm((source_cashier-source_customer)[[0,2]])),original_cashier_drawer_distance_preserved=True,in_game_tested=False)

if __name__=='__main__':
    p=argparse.ArgumentParser();p.add_argument('folder',type=Path,nargs='?',default=BASE/'local_ts3_trade_objects');p.add_argument('--animations-dir',type=Path,default=BASE/'local_ts3_trade_animations');args=p.parse_args()
    report=verify(args.folder,args.animations_dir)
    if args.folder.resolve()==(BASE/'local_ts3_trade_objects').resolve():
        import hashlib
        assets=json.loads((args.folder/'manifest.json').read_text())
        report['asset_sha256']={r['file']:hashlib.sha256((args.folder/r['file']).read_bytes()).hexdigest() for r in assets['resources'] if r['file'].startswith('Register.')}
        (BASE/'build/register_placement_report.json').write_text(json.dumps(report,indent=2),encoding='utf8')
    print(json.dumps(report,indent=2))
