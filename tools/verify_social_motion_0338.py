"""Independent packed-CLIP readback and causal regression checks for 0.33.8."""
from pathlib import Path
import sys
import math
import struct
import json

B = Path(__file__).resolve().parents[1]
sys.path[:0] = [str(B/'tools'), str(B)]
import numpy as np
from social_motion_source_0338 import AnimCurve, tangent, read_anim, dynamic, scene_pose, solve_source_chain
from ts2_anim import Reader, decode
from animation_retarget import target_skeleton, source_pose, rotate, COORDINATES, unit
from clip_verify import read_clip
from s3py.helpers import FNV32
from s3py.animation import ClipResource
from build_social_motion_0338 import O, sha, load, dump, OLD_HIRE, OLD_RALLY
import io


def format_checks():
    # Independent binary32 reconstruction of ANIM's explicit significand.
    for raw in range(65536):
        exponent, mantissa = (raw >> 10) & 31, raw & 1023
        power = struct.unpack('<f',struct.pack('<I',(exponent+96)<<23))[0]
        expected = mantissa*power*(-1 if raw & 32768 else 1)
        assert tangent(raw)==expected
    assert tangent(0x5a00)==1 and tangent(0xda00)==-1
    assert tangent(0x7c00)==0 and tangent(1)==2**-31
    assert tangent(0x7fff)==1023
    # Float-valued test components avoid sharing the fixed-value decoder.
    curve = AnimCurve(0x11,2)
    curve.read_keys(Reader(struct.pack('<HfHHfH',0,0,0x360c,1000,1,0)),1000)
    a,b = curve.keys
    expected = .5 + 125*a[2]
    assert math.isclose(curve.sample(500),expected,abs_tol=1e-12)
    assert not math.isclose(curve.sample(500),.5,abs_tol=1e-6) # wrong next-key outgoing tangent
    assert curve.sample(-1)==0 and curve.sample(1001)==1
    baked = AnimCurve(0x10,2)
    baked.read_keys(Reader(struct.pack('<2f',10,30)),1000)
    assert baked.keys[1][0]==33 and baked.sample(16.5)==20 and baked.sample(1000)==30
    # The legacy default remains byte-for-byte identical in its implementation;
    # the only common-decoder edit is the explicit component constructor hook.
    original = (B/'tools/ts2_anim.py').read_text(encoding='utf8')
    restored = original.replace('def decode(data, component_type=Component):','def decode(data):').replace('component_type(packed,count)','Component(packed,count)')
    assert __import__('hashlib').sha256(restored.encode()).hexdigest()==load(O/'research/legacy_decoder.json')['normalized_sha256']
    dump(O/'tests/format.json',dict(status='PASS',all_tangent_bit_patterns=65536,
        continuous_current_key=True,baked_clock_independent_of_duration=True,legacy_default_unchanged=True))


def world_frames(raw, target):
    clip = read_clip(raw)
    names = {FNV32.hash(n):n for n in target.names}
    poses = [target.bind() for _ in range(clip['frames'])]
    for (key,kind),keys in clip['curves'].items():
        assert key in names
        assert len(keys)==clip['frames']
        name = names[key]
        for i,value in keys:
            p,q = poses[i][name]
            poses[i][name] = (np.array(value) if kind==1 else p,
                             unit(np.array(value)) if kind==2 else q)
    return clip,[target.world(p) for p in poses]


def clip_checks():
    manifest = load(O/'scene/manifest.json')
    assert len(manifest['resources'])==9
    target = target_skeleton()
    bind = target.world(target.bind())
    reports = []
    for row in manifest['resources']:
        path = O/'scene'/row['file']
        assert sha(path)==row['sha256'] and sha(row['source_file'])==row['source_sha256']
        anim = read_anim(row['source_file'])
        legacy = decode(Path(row['source_file']).read_bytes())
        # Exact stored values/times, events and channel identities are preserved;
        # only interpolation tangents and the documented baked clock differ.
        assert anim['events']==legacy['events'] and anim['duration_ms']==legacy['duration_ms']
        for c,old in zip(anim['channels'],legacy['channels']):
            assert (c['crc'],c['name'],c['attribute'])==(old['crc'],old['name'],old['attribute'])
            for curve,before in zip(c['components'],old['components']):
                assert [k[1] for k in curve.keys]==[k[1] for k in before.keys]
        clip,worlds = world_frames(path.read_bytes(),target)
        olddir = OLD_HIRE if 'offerJob' in row['source'] else OLD_RALLY
        oldclip,oldworlds = world_frames((olddir/row['file']).read_bytes(),target)
        assert clip['frames']==oldclip['frames']==row['frames']
        assert clip['actor']==oldclip['actor'] and clip['name']==oldclip['name'] and clip['ik']==oldclip['ik']
        assert abs(clip['dt']-1/30)<1e-8
        a,b = ClipResource(),ClipResource()
        a.read(io.BytesIO(path.read_bytes()));b.read(io.BytesIO((olddir/row['file']).read_bytes()))
        assert [(e.id,e.time_code,e.name) for e in a.event_table.events]==[(e.id,e.time_code,e.name) for e in b.event_table.events]
        source = dynamic(anim)
        maximum,old_max,length_error,max_root_step = 0.,0.,0.,0.
        max_wrist_step = 0.
        for side in 'LR':
            keys=clip['curves'][FNV32.hash('b__'+side+'_Wrist__'),2]
            values=[unit(np.array(v)) for _,v in keys]
            for x,y in zip(values,values[1:]):
                angle=math.degrees(2*math.acos(float(np.clip(abs(np.dot(x,y)),0,1))))
                max_wrist_step=max(max_wrist_step,angle)
        assert max_wrist_step<30,(row['source'],max_wrist_step)
        per_frame = []
        for i,world in enumerate(worlds):
            time = min(anim['duration_ms'],int(i*1000/30+1/6))
            fk,_ = source_pose(source,anim,time,False)
            goals = source.world(fk)
            errors = []
            for side in 'LR':
                goal = rotate(COORDINATES,goals[side.lower()+'_foot_ikctr'][0])
                bone = 'b__'+side+'_Foot__'
                err = float(np.linalg.norm(world[bone][0]-goal))
                maximum = max(maximum,err)
                old_max = max(old_max,float(np.linalg.norm(oldworlds[i][bone][0]-goal)))
                errors.append(err)
                for first,last in [('UpperArm','Forearm'),('Forearm','Hand'),('Thigh','Calf'),('Calf','Foot')]:
                    x,y = ('b__'+side+'_'+n+'__' for n in (first,last))
                    actual = np.linalg.norm(world[y][0]-world[x][0])
                    expected = np.linalg.norm(bind[y][0]-bind[x][0])
                    length_error = max(length_error,abs(float(actual-expected)))
            if i:
                max_root_step = max(max_root_step,float(np.linalg.norm(world['b__ROOT_bind__'][0]-worlds[i-1]['b__ROOT_bind__'][0])))
            per_frame.append(dict(frame=i,foot_error_m=max(errors)))
        assert max(m['native_foot_error_m'] for m in row['metrics'])<1e-6
        # Existing TS3 quaternion/position quantization accumulates a few mm.
        assert maximum<.005,(row['source'],maximum)
        assert length_error<1e-8
        assert old_max>.015,(row['source'],'negative control no longer detects broken feet')
        reports.append(dict(source=row['source'],frames=len(worlds),max_packed_foot_error_m=maximum,
            previous_max_foot_error_m=old_max,max_limb_length_error_m=length_error,
            max_root_step_m=max_root_step,max_wrist_step_degrees=max_wrist_step,per_frame=per_frame))
        print(row['source']+': packed feet '+format(maximum,'.6f')+'m; rejected baseline '+format(old_max,'.3f')+'m',flush=True)
    # Causal fixture: the old half/per-frame interpolation drives a foot below
    # ground during the landing. The corrected, unclamped source curve does not.
    rally = next(r for r in manifest['resources'] if r['source'].endswith('rally-loop2'))
    exact,old = read_anim(rally['source_file']),decode(Path(rally['source_file']).read_bytes())
    x = next(c for c in exact['channels'] if c['name']=='r_foot_ikctr' and c['attribute']==1)['components'][2]
    y = next(c for c in old['channels'] if c['name']=='r_foot_ikctr' and c['attribute']==1)['components'][2]
    assert y.sample(4100)<-.3 and x.sample(4100)>.2
    assert not any(c['name'].endswith(('_thigh','_calf')) and c['attribute']==0 for c in exact['channels'])
    dump(O/'tests/clips.json',dict(status='PASS',clips=9,frames=sum(r['frames'] for r in reports),
        reports=reports,negative_control='all nine installed0.33.7 clips rejected for foot-contact deviation',
        native_game_executed=False,limits=['Offline readback does not execute TS3 native skinning, morphs or blending.']))


def source_checks():
    m = load(O/'scene/manifest.json')
    row = next(r for r in m['resources'] if r['source'].endswith('rally-loop2'))
    anim = read_anim(row['source_file']);src = dynamic(anim)
    fk,_ = source_pose(src,anim,4000,False);posed,_ = scene_pose(src,anim,4000)
    checks = 0
    for side in 'lr':
        weight = next(c for c in anim['channels'] if c['name']==side+'_handcontrol0' and c['attribute']==4)
        assert weight['components'][0].sample(4000)==0
        for joint in ('upperarm','bicep','forearm','wrist','hand'):
            name = side+'_'+joint
            assert abs(float(np.dot(fk[name][1],posed[name][1])))>1-1e-12
            checks += 1
    posed,results = scene_pose(src,anim,1000)
    assert len([r for r in results if r['limb']=='foot'])==2
    for side in 'lr':
        for joint in ('calf','forearm'):
            q = posed[side+'_'+joint][1]
            assert abs(q[1])+abs(q[2])<1e-10 and q[0]>=0
            checks += 1
    # Changing only quaternion sign cannot change the limb's skinning twist.
    from animation_retarget import euler
    rig = dynamic(anim);rest=rig.world(rig.bind());shoulder=rest['r_upperarm'][0]
    goal=shoulder+np.array([.1,-.2,-.2]);pole=rest['r_hand_ikpole'][0];q=euler([10,150,30])
    def sign_invariant(solver):
        x,y=rig.bind(),rig.bind()
        solver(rig,x,'r',False,goal,pole,q,1,{})
        solver(rig,y,'r',False,goal,pole,-q,1,{})
        return all(abs(float(np.dot(x['r_'+n][1],y['r_'+n][1])))>1-1e-10
                   for n in ('upperarm','bicep','forearm','wrist','hand'))
    assert sign_invariant(solve_source_chain)
    import inspect,social_motion_source_0338 as module
    bad=inspect.getsource(solve_source_chain).replace('twist += round((reference-twist)/(2*math.pi))*(2*math.pi)','twist += 0')
    namespace=dict(module.__dict__);exec(bad,namespace)
    assert not sign_invariant(namespace['solve_source_chain'])
    dump(O/'tests/source_ik.json',dict(status='PASS',checks=checks,zero_weight_preserves_fk=True,
        foot_chains_independent_of_root_contact=True,hinges_and_twist_verified=True,quaternion_sign_invariance=True,
        missing_twist_unwrap_negative_control_rejected=True))


def animation_inputs():
    paths = [B/'tools'/n for n in ('ts2_anim.py','animation_retarget.py','build_business_animations.py',
        'build_trade_animations.py','social_motion_source_0338.py','build_social_motion_0338.py',
        'verify_social_motion_0338.py','clip_verify.py')]
    paths += [O/'scene/manifest.json',O/'research/legacy_decoder.json']
    paths += [B/'research/animations'/n for n in ('auSkel_controls.cres','auRig.rig')]
    paths += [Path('D:/TS3_Modding_Build/OFB/perk_interactions_0_33_4/research/scene')/n for n in ('accessoryMegaphone_cres.bin','o2a-megaphone-rally-rHand-pose_anim.bin')]
    for r in load(O/'scene/manifest.json')['resources']:
        paths += [O/'scene'/r['file'],Path(r['source_file'])]
    return {str(p.resolve()):sha(p) for p in paths}


def main():
    (O/'tests').mkdir(exist_ok=True)
    before = animation_inputs()
    format_checks()
    source_checks()
    clip_checks()
    assert animation_inputs()==before
    dump(O/'tests/focused_verification.json',dict(status='PASS',inputs=before,
        reports={str(O/'tests'/n):sha(O/'tests'/n) for n in ('format.json','source_ik.json','clips.json')},native_game_tested=False))


if __name__=='__main__':
    main()
