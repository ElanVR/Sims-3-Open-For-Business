"""Actual TS2 checkout/restock hand goal and approved bag-pose regressions.

Run standalone: python work/ofb_port/tests/verify_hand_goal_space.py
The external oracle is the original ANIM's model-space translation plus
Rotation2 child, as described in OpenTS2's original IK setup; no fake clips.
"""
import hashlib
import json
import struct
import sys
from pathlib import Path
import numpy as np
BASE = Path(__file__).resolve().parents[1]
sys.path.insert(0, str(BASE/'tools'))
from animation_retarget import (Skeleton, source_skeleton, target_skeleton,
    source_pose, retarget, rotate, COORDINATES, solve, euler, IDENTITY)
from ts2_anim import decode

checks = 0
records = []
def check(value, message):
    global checks
    checks += 1
    if not value: raise AssertionError(message)

def skeleton_for(anim, age):
    src = source_skeleton('cuSkel_controls.cres' if age == 'c' else 'auSkel_controls.cres')
    bones = dict(src.bones)
    for c in anim['targets'][0]['channels']:
        n = c['name']
        if n not in bones and 'handcontrol' in n and c['attribute'] in (0,1):
            parent = n[:-3] if n.endswith('rot') else anim['targets'][0]['name']
            bones[n] = dict(p=np.zeros(3), q=IDENTITY.copy(), parent=parent)
    return Skeleton(bones)

# Verify every original animated hand controller, not just one cashier pose.
for file in sorted((BASE/'research/register_port').glob('*_anim.bin')):
    if not file.name.startswith(('a2a-', 'a2o-', 'a2c-', 'c2a-')): continue
    anim = decode(file.read_bytes())
    if anim['skeleton'] not in ('auskel','cuskel'): continue
    age = 'c' if file.name.startswith('c2a-') else 'a'
    src = skeleton_for(anim, age)
    channels = anim['targets'][0]['channels']
    hashes = {c['crc']: c['name'] for c in channels}
    positions = {c['name']:c for c in channels if c['attribute']==1}
    for fraction in (0., .25, .5, .75, 1.):
        time = anim['duration_ms']*fraction
        fk, _ = source_pose(src,anim,time,ik=False)
        pose, results = source_pose(src,anim,time)
        world = src.world(pose)
        requested=['root_rot','r_hand','l_hand','r_foot','l_foot']
        subset=src.world(pose,requested)
        check(all(np.array_equal(subset[n][j],world[n][j]) for n in subset for j in (0,1)),
              file.name+' subset FK differs from full FK')
        for chain in anim['targets'][0]['ik']:
            if len(chain['targets']) != 1: continue
            target = chain['targets'][0]
            control = hashes.get(target['translation'])
            if control not in positions or 'handcontrol' not in control: continue
            xyz = np.array([c.sample(time) for c in positions[control]['components']])
            check(np.linalg.norm(world[control][0]-xyz)<1e-10, file.name+' model-space hand goal')
            side=control[0]; hand=side+'_hand'; root=side+'_upperarm'; mid=side+'_forearm'
            weight_channel=next((c for c in channels if c['crc']==chain['weight'] and c['attribute']==4),None)
            weight=float(np.clip(weight_channel['components'][0].sample(time),0,1)) if weight_channel else 1.
            fw=src.world(fk)
            contact_channel=next((c for c in channels if c['crc']==target['contact'] and c['attribute']==3),None)
            contact=float(np.clip(contact_channel['components'][0].sample(time),0,1)) if contact_channel else 1.
            effective=fw[hand][0]+(xyz-fw[hand][0])*weight*contact
            lengths=np.linalg.norm(fw[mid][0]-fw[root][0])+np.linalg.norm(fw[hand][0]-fw[mid][0])
            if np.linalg.norm(effective-fw[root][0])<lengths-1e-5:
                check(np.linalg.norm(world[hand][0]-effective)<1e-5,file.name+' weighted goal reached')
            rotation2=hashes.get(target['rotation2'])
            if rotation2 in world and weight>1-1e-10:
                check(abs(np.dot(world[hand][1],world[rotation2][1]))>1-1e-10,file.name+' wrist Rotation2 respected')
            records.append(dict(source=file.name, milliseconds=time, controller=control,
                model_goal_m=xyz.tolist(), ts3_goal_m=rotate(COORDINATES,xyz).tolist(), position_weight=weight,
                effective_goal_error_m=float(np.linalg.norm(world[hand][0]-effective))))

# ContactIk controls positional influence independently from wrist rotation.
anim=decode((BASE/'research/register_port/a2a-cashRegister-ringUp-ringerLow-loopEnterItems1_anim.bin').read_bytes())
contact=next(c for c in anim['targets'][0]['channels'] if c['name']=='r_handcontrol0_a' and c['attribute']==3)
for component in contact['components']:
    component.keys=[(key[0],0.,0.,0.) for key in component.keys]
src=skeleton_for(anim,'a');fk,_=source_pose(src,anim,0,ik=False);pose,_=source_pose(src,anim,0)
check(np.linalg.norm(src.world(pose)['r_hand'][0]-src.world(fk)['r_hand'][0])<2e-6,
      'ContactIk=0 leaves the hand at its FK position')

# Golden SHA is the exact adult/child full retargeted carry pose from 0.10.1.
# The approved bag hand/arm orientation must remain byte-for-byte identical.
carry = {'a':('a2o-shppingBag-carry','5e6866123e51f99369e02cf1aa2023200e66797caf8c84bccd781b853b5928dd'),
         'c':('c2o-shoppingBag-carry','aa8dc09ebcdf9861eafcb0c25c47d5ad7d139a23b14a85ec1c6f7c8eba8fb141')}
for age,(name,expected) in carry.items():
    anim=decode((BASE/'research/animations'/(name+'_anim.bin')).read_bytes())
    src=skeleton_for(anim,age);tgt=target_skeleton('cuRig.rig' if age=='c' else 'auRig.rig')
    pose,_=source_pose(src,anim,0);out,_=retarget(src,tgt,pose,arms_only=True,feet=False)
    raw=b''.join(n.encode()+b'\0'+struct.pack('<7d',*out[n][0],*out[n][1]) for n in sorted(out))
    check(hashlib.sha256(raw).hexdigest()==expected,age+' approved carry pose changed')

report=dict(assertions=checks, original_hand_samples=len(records), samples=records,
    source='OpenTS2 SimCharacterComponent.SetupAnimationRig, CreateIKConstraintsFromTarget; ScenegraphAnimationAsset.CreateBlendCurveForIkWeight (ContactIk only; WeightIk not certified)',
    limitations=['TS2 spline tangent units and WeightIk vs ContactIk semantics still provisional; this verifies model-space goals, weighted IK math and Rotation2 frame.',
        'Offline skeletal comparison is not an in-game visual or contact certification.'])
path=BASE/'build/hand_goal_space_report.json'
path.write_text(json.dumps(report,indent=2))
print('Hand goal space:',checks,'assertions;',len(records),'original hand samples; approved carry poses unchanged')
