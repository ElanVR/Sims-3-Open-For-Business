"""Adapt the user's supplied TS2 toy clips to the private TS3 object rigs."""

from pathlib import Path
import concurrent.futures
import copy
import hashlib
import io
import json
import math
import sys

import numpy as np

ROOT = Path(__file__).resolve().parents[1]
sys.path[:0] = [str(ROOT), str(ROOT / 'tools')]
from animation_retarget import (
    COORDINATES, IDENTITY, Skeleton, inverse, mapping, multiply, retarget,
    rotate, solve, source_pose, source_skeleton, target_skeleton, unit,
)
from build_business_scenes_0340 import pose_at
from build_business_animations import make_clip
from build_clothing_animations import high_hash
from build_trade_objects import skeleton
from s3py.animation.rig import BoneDelta
from s3py.helpers import FNV32
from social_motion_source_0338 import read_anim
import build_trade_animations as jazz
import build_workbench_servo_motion_0350 as graphs
import build_workbench_animations_0350 as motion
from research_workbenches_0350 import O, dump

OUT = O / 'original_use_0351'
ANIMS = O / 'research/animations'
ASSETS = json.loads((O / 'research/assets/assets.json').read_text(encoding='utf8'))
BY = {entry['name'].lower(): Path(entry['file']) for entry in ASSETS}


def sha(path):
    return hashlib.sha256(Path(path).read_bytes()).hexdigest()


def present(name):
    return (ANIMS / (name + '_anim.bin')).is_file()


def plans():
    rows = []
    for age in ('a', 'c'):
        rows.extend([
            dict(kind='Brick', age=age, stem='sirBrickALot', route='route_sirbrickalot_0_s', phases={
                'Start': (age+'2o-brick-trick-start-noBrick', None),
                'Teach': (age+'2o-brick-trick-teach', 'o2'+age+'-brick-trick-teach'),
                'Perform': (age+'2o-brick-trick-perform', 'o2'+age+'-brick-trick-perform'),
                'Stop': (age+'2o-brick-trick-end', 'o2'+age+'-brick-onGround-pose')}),
            dict(kind='Jack', age=age, stem='jackInBox', anchor=[0, .55, 0], phases={
                'Start': (age+'2o-jackInTheBox-start', 'o2'+age+'-jackInTheBox-start'),
                'Crank': (age+'2o-jackInTheBox-loopCrank', 'o2'+age+'-jackInTheBox-loopCrank'),
                'Good': (age+'2o-jackInTheBox-endGood', 'o2'+age+'-jackInTheBox-endGood'),
                'Bad': (age+'2o-jackInTheBox-endBad', 'o2'+age+'-jackInTheBox-endBad'),
                'CloseGood': (None, 'o-jackInTheBox-endGood-closeSelf'),
                'CloseBad': (None, 'o-jackInTheBox-endBad-closeSelf')}),
            dict(kind='Robot', age=age, stem='robotToy', route='route_robottoy_0_n', phases={
                'Start': (age+'2o-toyRobot-play-start','o2'+age+'-toyRobot-play-start'),
                'Play1': (age+'2o-toyRobot-play-play1','o2'+age+'-toyRobot-play-play1'),
                'Play2': (age+'2o-toyRobot-play-play2','o2'+age+'-toyRobot-play-play2'),
                'Bad': (age+'2o-toyRobot-play-malfunction','o2'+age+'-toyRobot-play-malfunction'),
                'Stop': (age+'2o-toyRobot-play-stop','o-generic-resetToZero-pose')}),
            dict(kind='Truck', age=age, stem='toyFireTruck', held=True, phases={
                'Start': (age+'2o-toyBox-playWith-transLow','o-toyCar-pose'),
                'Play1': (age+'2o-toyBox-playWith-loopLowDrive','o-toyCar-pose'),
                'Play2': (age+'2o-toyBox-playWith-loopLowCanter','o-toyCar-pose'),
                'Inspect': (age+'2o-toyBox-playWith-loopLookClose','o-toyCar-pose'),
                'Stop': (age+'2o-toyBox-playWith-transHi','o-toyCar-pose')}),
            dict(kind='Kite', age=age, stem='kiteFloor', kite=True, phases={
                'Start': (age+'2o-kite-fly-start', 'o2'+age+'-kite-fly-start'),
                'Play1': (age+'2o-kite-fly-loop01', 'o2a-kite-fly-loop01'),
                'Play2': (age+'2o-kite-fly-loop02', 'o2a-kite-fly-loop02'),
                'Play3': (age+'2o-kite-fly-loop03', 'o2a-kite-fly-loop03'),
                'Stop': (age+'2o-kite-fly-stop', 'o2'+age+'-kite-fly-stop')}),
            dict(kind='Sprinkler', age=age, stem='waterWigglerGood', route='route_waterwiggler_0_s', phases={
                'Start': ('a2o-waterWiggle-splash-start' if age=='a' else 'c2o-waterWiggle-splash-loop1', 'o2c-waterWiggle-start'),
                'Play1': (age+'2o-waterWiggle-splash-loop'+('01' if age=='a' else '1'), 'o2c-waterWiggle-loop'),
                'Play2': (age+'2o-waterWiggle-splash-loop'+('02' if age=='a' else '2'), 'o2c-waterWiggle-loop'),
                'Jump': (age+'2o-waterWiggle-splash-jumpOver', 'o2c-waterWiggle-loop'),
                'Stop': (age+'2o-waterWiggle-splash-stop', 'o2c-waterWiggle-stop')}),
        ])
    robot = next(row for row in rows if row['kind']=='Robot' and row['age']=='a')
    robot['phases'].update({
        'RepairStart': ('a2o-toyRobot-repair-start', None),
        'Repair': ('a2o-toyRobot-repair-loop','o2a-toyRobot-repair-loop'),
        'RepairStop': ('a2o-toyRobot-repair-stop',None),
    })
    return rows


def dynamic(anim, age):
    source = source_skeleton('cuSkel_controls.cres' if age=='c' else 'auSkel_controls.cres')
    bones = dict(source.bones)
    for channel in anim['targets'][0]['channels']:
        name = channel['name']
        if name not in bones and channel['attribute'] in (0, 1):
            bones[name] = dict(p=np.zeros(3), q=IDENTITY.copy(), parent=name[:-3] if name.endswith('rot') else None)
    return Skeleton(bones)


def native_grip(age, source, hand):
    path = O/'research/child_remote/cuBottomShortsPEnormal.bond' if age=='c' else ROOT/'research/animations/afBottomPantsSkinnyLegLowRise_longnormal.bond'
    bond = BoneDelta()
    bond.read(io.BytesIO(path.read_bytes()))
    side = 'R' if hand=='r' else 'L'
    delta = bond.deltas[FNV32.hash('b__'+side+'_Hand_slot')]
    grip = source.bones[hand+'_hand_grip']
    orientation = np.array(delta.orientation)
    return (rotate(inverse(orientation),grip['p']-np.array(delta.position)),
            unit(multiply(multiply(inverse(orientation),grip['q']),inverse(COORDINATES))))


def convert(task):
    plan, phase, sim_name, obj_name = task
    age, kind, stem = (plan[key] for key in ('age','kind','stem'))
    base_name = age+'_elanvrOFB0351_'+kind+'_'+phase
    meta = OUT/(base_name+'.json')
    sources = [ANIMS/(name+'_anim.bin') for name in (sim_name,obj_name) if name]
    fingerprint = sha(__file__) + ''.join(sha(path) for path in sources)
    if meta.exists():
        saved = json.loads(meta.read_text(encoding='utf8'))
        unchanged_ground_contract = saved['kind'] != 'Kite' and all(
            row.get('source_sha256') == sha(ANIMS/(row['source']+'_anim.bin'))
            for row in saved['resources'])
        if plan['kind']=='Robot' and phase.startswith('Repair'):
            unchanged_ground_contract = False
        if (saved['fingerprint']==fingerprint or unchanged_ground_contract) and all(sha(OUT/row['file'])==row['sha256'] for row in saved['resources']):
            return saved
    rig, _ = skeleton(BY[stem.lower()+'_cres'])
    sim = read_anim(ANIMS/(sim_name+'_anim.bin')) if sim_name else None
    obj = read_anim(ANIMS/(obj_name+'_anim.bin')) if obj_name else None
    source = dynamic(sim, age) if sim else source_skeleton('cuSkel_controls.cres' if age=='c' else 'auSkel_controls.cres')
    target = target_skeleton('cuRig.rig' if age=='c' else 'auRig.rig')
    op, oq = (np.array(plan.get('anchor',[0,0,0]),dtype=float), IDENTITY.copy())
    if plan.get('route'):
        op, oq = rig.world(rig.bind())[plan['route']]
    duration = max(sim['duration_ms'] if sim else 0, obj['duration_ms'] if obj else 0)
    count = max(2, math.ceil(duration*.03)+1)
    external = []
    self_sim = copy.deepcopy(sim)
    spool_rig = spool_anim = None
    if plan.get('kite'):
        spool_rig, _ = skeleton(BY['accessorykitespool_cres'])
        spool_source = 'o2'+age+'-kite-fly-'+dict(Start='start',Play1='loop01',Play2='loop02',Play3='loop03',Stop='stop')[phase]+'-spool'
        spool_anim = read_anim(ANIMS/(spool_source+'_anim.bin'))
        independent_chains = []
        for chain in self_sim['targets'][0]['ik']:
            chain['targets'] = [goal for goal in chain['targets'] if goal['type'] != 2]
            if chain['targets']:
                independent_chains.append(chain)
        self_sim['targets'][0]['ik'] = independent_chains
    if sim:
        contact_rig = spool_rig if plan.get('kite') else rig
        hashes = {high_hash(name):name for name in contact_rig.names}
        for chain in sim['targets'][0]['ik']:
            for goal in chain['targets']:
                if goal['type']==2:
                    bone = hashes[goal['bone']]
                    alias = 'toy:'+bone
                    external.append((alias,bone))
                    goal['type'],goal['bone'] = 1,high_hash(alias)
    keep = set(mapping().values())
    for side in 'LR':
        keep.update('b__'+side+'_'+finger+str(index)+'__' for finger in ('Ring','Mid','Pinky','Index') for index in range(3))
    bones = []
    objects = []
    held = []
    memory = {}
    hand_error = 0.
    foot_error = 0.
    active_limbs = set()
    if sim:
        names = {high_hash(name):name for name in source.names}
        active_limbs = {names[chain['begin']] for chain in sim['targets'][0]['ik']}
    object_rig = rig
    if plan.get('kite'):
        object_rig, _ = skeleton(BY['kiteflyer_cres'])
    grip = native_grip(age,source,'r') if plan.get('held') else None
    for index in range(count):
        time = min(duration,int(index*1000/30+1/6))
        object_pose = None
        if obj:
            object_pose, _ = source_pose(object_rig,obj,min(time,obj['duration_ms']),False)
        if sim:
            skeleton_bones = dict(source.bones)
            object_world = None
            if external:
                if spool_rig:
                    spool_pose, _ = source_pose(spool_rig,spool_anim,min(time,spool_anim['duration_ms']),False)
                    object_world = spool_rig.world(spool_pose)
                    independent_pose, _ = pose_at(source,self_sim,min(time,sim['duration_ms']),None,memory.setdefault('spool_owner',{}))
                    grip_position, grip_rotation = source.world(independent_pose)['l_hand_grip']
                    object_world = {name:(grip_position+rotate(grip_rotation,p),unit(multiply(grip_rotation,q)))
                                    for name,(p,q) in object_world.items()}
                else:
                    object_world = contact_rig.world(object_pose if object_pose is not None else contact_rig.bind())
            for alias,bone in external:
                p,q = object_world[bone]
                skeleton_bones[alias] = dict(p=rotate(inverse(oq),p-op),q=unit(multiply(inverse(oq),q)),parent=None)
            active = Skeleton(skeleton_bones)
            pose,_ = pose_at(active,sim,min(time,sim['duration_ms']),None,memory)
            converted,feet = retarget(active,target,pose,feet=any(name.endswith('_thigh') for name in active_limbs))
            world = active.world(pose)
            for side in 'lr':
                if side+'_upperarm' not in active_limbs:
                    continue
                prefix = 'b__'+side.upper()+'_'
                end = prefix+'Hand__'
                wanted = target.world(converted,(end,))[end][1]
                shoulder,elbow,hand = (world[side+'_'+part][0] for part in ('upperarm','forearm','hand'))
                axis = unit(hand-shoulder)
                hint = elbow-shoulder-axis*np.dot(elbow-shoulder,axis)
                if np.linalg.norm(hint)<1e-7:
                    hint=world[side+'_hand_ikpole'][0]-elbow
                result = solve(target,converted,prefix+'UpperArm__',prefix+'Forearm__',end,
                               rotate(COORDINATES,hand),rotate(COORDINATES,elbow+unit(hint)*.5),wanted)
                hand_error=max(hand_error,result['error'])
            foot_error=max([foot_error]+[foot['error'] for foot in feet])
            bones.append({name:converted[name] for name in target.names if name in keep})
        if obj:
            converted={name:(rotate(COORDINATES,p),unit(multiply(multiply(COORDINATES,q),inverse(COORDINATES)))) for name,(p,q) in object_pose.items()}
            converted['OFB_attachment']=grip if grip else (np.zeros(3),IDENTITY.copy())
            objects.append(converted)
    motion.OUT=OUT
    resources=[]
    shared=dict(frames=count,phase=phase,age=age,kind=kind,duration_ms=duration)
    if sim:
        name=base_name+'_x'
        _,raw=make_clip(name,target,bones,actor='x')
        raw=jazz.add_clip_events(raw,sim)
        resources.append(motion.save(name,raw,dict(**shared,source=sim_name,source_sha256=sha(ANIMS/(sim_name+'_anim.bin')),
            max_hand_error_m=hand_error,max_foot_error_m=foot_error,active_ik_limbs=sorted(active_limbs),role='x')))
    if obj:
        role='flyer' if plan.get('kite') else 'product'
        name=base_name+'_'+role
        _,raw=make_clip(name,None,objects,positions=True,actor=role)
        resources.append(motion.save(name,raw,dict(**shared,source=obj_name,source_sha256=sha(ANIMS/(obj_name+'_anim.bin')),role=role)))
    if plan.get('kite'):
        source_name='o2'+age+'-kite-fly-'+dict(Start='start',Play1='loop01',Play2='loop02',Play3='loop03',Stop='stop')[phase]+'-spool'
        motion.PROP_RESOURCES=[]
        resources.append(motion.prop_clip('0351Kite'+age,phase,'spool','accessoryKiteSpool',source_name,'l_hand_grip',age=age,
            native_bond=O/'research/child_remote/cuBottomShortsPEnormal.bond' if age=='c' else None))
    if plan.get('kite'):
        resources.append(motion.prop_clip('0351KiteHeld'+age,phase,'held','kiteFloor','o2a-kite-carry','r_hand_grip',age=age,
            native_bond=O/'research/child_remote/cuBottomShortsPEnormal.bond' if age=='c' else None))
    if kind=='Robot' and phase.startswith('Repair'):
        resources.append(motion.prop_clip('0351RobotTool'+age,phase,'tool','accessoryToolsScrewDriver',
            'o-toyRobot-play-screwdriver-inHand-pose','l_hand_grip',age=age))
        resources.append(motion.prop_clip('0351RobotHeld'+age,phase,'hand','robotToy',
            'o-toyRobot-play-robot-inHand-pose','r_hand_grip',age=age))
    if kind=='Robot' and phase in ('Play2','Bad'):
        source_name='o2'+age+'-toyRobot-play-robotHand-'+('play2' if phase=='Play2' else 'malfunction')
        motion.PROP_RESOURCES=[]
        resources.append(motion.prop_clip('0351Robot'+age,phase,'hand','robotToy',source_name,'r_hand_grip',age=age,
            native_bond=O/'research/child_remote/cuBottomShortsPEnormal.bond' if age=='c' else None))
    saved=dict(fingerprint=fingerprint,kind=kind,age=age,phase=phase,resources=resources,
        route=plan.get('route'),anchor=[list(rotate(COORDINATES,op)),list(unit(multiply(multiply(COORDINATES,oq),inverse(COORDINATES))))])
    dump(meta,saved)
    print(kind,age,phase,count,'frames',flush=True)
    return saved


def main():
    OUT.mkdir(exist_ok=True)
    tasks=[(plan,phase,*sources) for plan in plans() for phase,sources in plan['phases'].items()]
    assert all(present(name) for _,_,*names in tasks for name in names if name)
    with concurrent.futures.ProcessPoolExecutor(max_workers=2) as pool:
        results=list(pool.map(convert,tasks))
    resources=[]
    graphs.OUT=OUT
    for plan in plans():
        rows=[row for row in results if (row['kind'],row['age'])==(plan['kind'],plan['age'])]
        states={}
        for row in rows:
            resources.extend(row['resources'])
            state={resource['role']:resource for resource in row['resources']}
            states[row['phase']]=state
            states[row['phase']+'2']=dict(state)
        actors=sorted({actor for state in states.values() for actor in state})
        resources.append(graphs.graph('ElanvrOFB0351Toy'+plan['kind']+plan['age'],states,actors))
    assert len(resources)==len({(r['type'],r['group'],r['instance']) for r in resources})
    dump(OUT/'manifest.json',dict(version='0.35.1',resources=resources,plans=plans(),native_game_executed=False))
    print(len(resources),'adapted original toy animation resources')


if __name__=='__main__':
    main()
