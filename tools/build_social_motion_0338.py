"""Replace only the nine Hire/Rally body clips over immutable 0.33.7."""
from pathlib import Path
import hashlib
import json
import math
import sys

B = Path(__file__).resolve().parents[1]
sys.path[:0] = [str(B/'tools'), str(B)]
import numpy as np
from animation_retarget import target_skeleton, retarget, rotate, COORDINATES, solve, unit, mapping
from social_motion_source_0338 import dynamic, read_anim, scene_pose, HIRE, RALLY
from build_business_animations import make_clip
from build_trade_animations import add_clip_events

O = Path('D:/TS3_Modding_Build/OFB/social_motion_0_33_8')
OLD_HIRE = HIRE.parents[1]/'scene'
OLD_RALLY = Path('D:/TS3_Modding_Build/OFB/retail_service_fixes_0_33_6/rally')


def sha(path):
    return hashlib.sha256(Path(path).read_bytes()).hexdigest()


def load(path):
    return json.loads(Path(path).read_text(encoding='utf-8-sig'))


def dump(path, value):
    path.parent.mkdir(parents=True, exist_ok=True)
    path.write_text(json.dumps(value, indent=2), encoding='utf8')


def convert(record, directory):
    path = directory/(record['source']+'_anim.bin')
    anim = read_anim(path)
    src, target = dynamic(anim), target_skeleton()
    count = math.ceil(anim['duration_ms']*.03)+1
    keep = set(mapping().values())
    for side in 'LR':
        keep.update(f'b__{side}_{finger}{i}__' for finger in ('Ring','Mid','Pinky','Index') for i in range(3))
    poses, metrics = [], []
    memory = {}
    for frame in range(count):
        time = min(anim['duration_ms'], int(frame*1000/30+1/6))
        sp, original_ik = scene_pose(src, anim, time, memory=memory)
        tp, feet = retarget(src, target, sp)
        sw = src.world(sp)
        arms = []
        for side in 'lr':
            prefix = 'b__'+side.upper()+'_'
            wanted = target.world(tp, (prefix+'Hand__',))[prefix+'Hand__'][1]
            shoulder, elbow, hand = (sw[side+'_'+n][0] for n in ('upperarm','forearm','hand'))
            axis = unit(hand-shoulder)
            hint = elbow-shoulder-axis*np.dot(elbow-shoulder,axis)
            if np.linalg.norm(hint) < 1e-7:
                hint = sw[side+'_hand_ikpole'][0]-elbow
            arms.append(solve(target,tp,prefix+'UpperArm__',prefix+'Forearm__',prefix+'Hand__',
                rotate(COORDINATES,hand),rotate(COORDINATES,elbow+unit(hint)*.5),wanted))
        poses.append({n:tp[n] for n in target.names if n in keep})
        metrics.append(dict(frame=frame,time_ms=time,source_ik=original_ik,
                            native_foot_error_m=max(f['error'] for f in feet),
                            native_hand_error_m=max(a['error'] for a in arms)))
    key, raw = make_clip(record['name'],target,poses,actor='y' if record['source'].endswith('employee') else 'x')
    raw = add_clip_events(raw,anim)
    assert key==record['instance'] and count==record['frames']
    out = O/'scene'/record['file']
    out.write_bytes(raw)
    assert sha(out)!=record['sha256']
    print(record['source']+': '+str(count)+' frames; foot error '+str(max(m['native_foot_error_m'] for m in metrics)),flush=True)
    return dict(type=record['type'],group=record['group'],instance=key,name=record['name'],
                file=out.name,sha256=sha(out),source=record['source'],source_file=str(path),
                source_sha256=sha(path),frames=count,duration_ms=anim['duration_ms'],
                original_events=anim['events'],previous_sha256=record['sha256'],metrics=metrics)


def main():
    (O/'scene').mkdir(parents=True,exist_ok=True)
    rows = []
    for old, sources in [(OLD_HIRE,HIRE),(OLD_RALLY,RALLY)]:
        manifest = load(old/'manifest.json')
        for record in manifest['clips']:
            rows.append(convert(record,sources))
    assert len(rows)==9 and len({r['instance'] for r in rows})==9
    dump(O/'scene/manifest.json',dict(version='0.33.8',resources=rows,
        corrections=['ANIM explicit-significand tangent format and per-ms Hermite',
                     'continuous outgoing tangent uses current key',
                     'baked keys at quantized 30Hz independently of curve duration',
                     'foot chains remain active without a contact channel',
                     'chain WeightIk blends local joint rotations',
                     'hinge planes, bicep/wrist twist and foot rest calibration'],
        unchanged='All graphs, object clips, meshes, event times, gameplay, UI and localization',
        native_game_executed=False))


if __name__=='__main__':
    main()
