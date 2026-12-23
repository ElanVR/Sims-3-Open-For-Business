"""Exact ANIM curves and source-scene IK, scoped to Hire/Rally replacements.

The legacy decoder remains the default for historical reproducibility. The
explicit component_type hook selects the corrected reader for these nine clips.
Format/math cross-check: opensims2-public src/formats/anim.cpp, including its
game-disassembly references. No TS2 executable code is embedded in the mod.
"""
import bisect
import math
from pathlib import Path

import numpy as np
from ts2_anim import Component, decode
from animation_retarget import (Skeleton, source_pose, source_skeleton, euler,
    rotate, multiply, inverse, unit, COORDINATES, IDENTITY)
from build_clothing_animations import high_hash
from build_trade_objects import skeleton

HIRE = Path('D:/TS3_Modding_Build/OFB/direct_business_0_33_7/research/scene')
RALLY = Path('D:/TS3_Modding_Build/OFB/perk_interactions_0_33_4/research/scene')


def tangent(raw):
    # ANIM's signed, explicit ten-bit significand is NOT IEEE binary16.
    magnitude = math.ldexp(raw & 1023, ((raw >> 10) & 31) - 31)
    return -magnitude if raw & 32768 else magnitude


class AnimCurve(Component):
    def read_keys(self, reader, duration):
        class TangentReader:
            def __getattr__(self, name):
                return getattr(reader, name)

            def unpack(self, fmt):
                if fmt in ('e', 'ee'):
                    return tuple(tangent(v) for v in reader.unpack('H' * len(fmt)))
                return reader.unpack(fmt)

        super().read_keys(TangentReader(), duration)
        if self.packed & 3 == 0:
            self.keys = [(int(i * 1000 / 30 + 1 / 6),) + k[1:]
                         for i, k in enumerate(self.keys)]

    def sample(self, time):
        if not self.keys:
            raise ValueError('Empty ANIM component')
        i = bisect.bisect_right([k[0] for k in self.keys], time) - 1
        if i < 0:
            return self.keys[0][1]
        if i >= len(self.keys) - 1:
            return self.keys[-1][1]
        a, b = self.keys[i:i + 2]
        span = b[0] - a[0]
        if span <= 0:
            return b[1]
        u = (time - a[0]) / span
        if self.packed & 3 == 0:
            return a[1] + (b[1] - a[1]) * u
        outgoing = a[2] if self.packed & 3 == 1 else a[3]
        return ((2*u**3 - 3*u*u + 1)*a[1]
                + (u**3 - 2*u*u + u)*span*outgoing
                + (-2*u**3 + 3*u*u)*b[1]
                + (u**3 - u*u)*span*b[2])


def read_anim(path):
    return decode(Path(path).read_bytes(), component_type=AnimCurve)


def dynamic(anim):
    src = source_skeleton()
    bones = dict(src.bones)
    for channel in anim['targets'][0]['channels']:
        name = channel['name']
        if name not in bones and 'handcontrol' in name and channel['attribute'] in (0, 1):
            bones[name] = dict(p=np.zeros(3), q=IDENTITY.copy(),
                              parent=name[:-3] if name.endswith('rot') else 'auskel')
    return Skeleton(bones)


def nlerp(a, b, weight):
    if np.dot(a, b) < 0:
        b = -b
    return unit(a*(1-weight) + b*weight)


def axes_quaternion(x, y, z):
    # Rotation matrix columns are the new local axes in world coordinates.
    m = np.column_stack((x, y, z))
    t = np.trace(m)
    if t > 0:
        s = math.sqrt(t+1)*2
        q = [(m[2,1]-m[1,2])/s, (m[0,2]-m[2,0])/s,
             (m[1,0]-m[0,1])/s, s/4]
    else:
        i = int(np.argmax(np.diag(m)))
        j, k = (i+1) % 3, (i+2) % 3
        s = math.sqrt(1+m[i,i]-m[j,j]-m[k,k])*2
        q = np.zeros(4)
        q[i], q[j], q[k], q[3] = s/4, (m[j,i]+m[i,j])/s, (m[k,i]+m[i,k])/s, (m[k,j]-m[j,k])/s
    return unit(q)


def solve_source_chain(rig, pose, side, foot, goal, pole, rotation, weight, memory):
    """TS2 hinge plane, upper/lower twist distribution, then local IK blend."""
    names = [side+'_'+n for n in (('thigh','calf','foot') if foot else
                                  ('upperarm','bicep','forearm','wrist','hand'))]
    start, middle, end = names[0], names[1 if foot else 2], names[-1]
    before = {n:pose[n][1].copy() for n in names}
    world = rig.world(pose)
    a = sum(float(pose[n][0][1]) for n in names[1:2 if foot else 3])
    b = sum(float(pose[n][0][1]) for n in names[2 if foot else 3:])
    delta = goal-world[start][0]
    distance = np.linalg.norm(delta)
    normal = np.cross(delta, pole-world[start][0])
    if min(a, b, distance, np.linalg.norm(normal)) <= 1e-10:
        raise ValueError('Degenerate original IK plane')
    axis = delta/distance
    normal = unit(normal)
    bend = unit(np.cross(normal, delta))
    cos_a = float(np.clip((a*a+distance*distance-b*b)/(2*a*distance), 0, 1))
    y = axis*cos_a + bend*math.sqrt(max(0, 1-cos_a*cos_a))
    x = -normal
    rig.set_world_rotation(pose, start, axes_quaternion(x, y, np.cross(x, y)))
    if not foot:
        q = pose[start][1]
        twist = math.asin(float(np.clip(2*(q[3]*q[1]-q[2]*q[0]), -1, 1)))
        pose[start] = (pose[start][0], unit(multiply(q, euler([0, -math.degrees(twist)*.65, 0]))))
        pose[names[1]] = (pose[names[1]][0], euler([0, math.degrees(twist)*.65, 0]))
    knee = math.pi-math.acos(float(np.clip((a*a+b*b-distance*distance)/(2*a*b), -1, 1)))
    pose[middle] = (pose[middle][0], euler([math.degrees(knee), 0, 0]))
    if rotation is not None:
        world = rig.world(pose)
        if foot:
            rig.set_world_rotation(pose, end, rotation)
        else:
            relative = unit(multiply(inverse(world[middle][1]), rotation))
            twist = 2*math.atan2(relative[1], relative[3])
            # q and -q describe one rotation. Splitting their raw angles
            # between wrist/hand must not turn that sign change into a roll.
            fk = before[names[3]]
            reference = memory.get(side, 2*math.atan2(fk[1],fk[3])/.75)
            twist += round((reference-twist)/(2*math.pi))*(2*math.pi)
            memory[side] = twist
            wrist = euler([0, math.degrees(twist)*.75, 0])
            pose[names[3]] = (pose[names[3]][0], wrist)
            pose[end] = (pose[end][0], unit(multiply(inverse(wrist), relative)))
    for name in names:
        pose[name] = (pose[name][0], nlerp(before[name], pose[name][1], weight))
    actual = rig.world(pose, (end,))[end][0]
    return dict(limb='foot' if foot else 'hand', weight=weight,
                error=float(np.linalg.norm(actual-goal)),
                unreachable=bool(distance > a+b+1e-5))


def scene_pose(src, anim, time, allow_peer=True, memory=None):
    memory = {} if memory is None else memory
    target = anim['targets'][0]
    names = {high_hash(n):n for n in src.names}
    names.update({c['crc']:c['name'] for c in target['channels']})
    attrs = {(c['name'],c['attribute']):c for c in target['channels']}
    bones = {n:dict(b) for n,b in src.bones.items()}
    is_rally = anim['name'].startswith('a2o-megaphone-')
    if is_rally:
        prop, _ = skeleton(RALLY/'accessoryMegaphone_cres.bin')
        prop_pose, _ = source_pose(prop, read_anim(RALLY/'o2a-megaphone-rally-rHand-pose_anim.bin'), 0, False)
        prop_names = {high_hash(n):'prop:'+n for n in prop.names}
        for n,b in prop.bones.items():
            bones['prop:'+n] = dict(p=prop_pose[n][0],q=prop_pose[n][1],
                parent='prop:'+b['parent'] if b['parent'] else 'r_hand_grip')
    if any(g['type']==2 for c in target['ik'] for g in c['targets']) and not is_rally:
        assert allow_peer
        peer = read_anim(HIRE/(anim['name'].removesuffix('_anim').replace('employee','employer')+'_anim.bin'))
        ps = dynamic(peer)
        pp,_ = scene_pose(ps, peer, time, False, memory.setdefault("peer",{}))
        bones['peerAnchor'] = dict(p=rotate(inverse(COORDINATES),np.array([0.,0.,1.])),
                                   q=np.array([0.,0.,1.,0.]),parent=None)
        for n,b in ps.bones.items():
            bones['peer:'+n] = dict(p=pp[n][0],q=pp[n][1],
                parent='peer:'+b['parent'] if b['parent'] else 'peerAnchor')
    for chain in target['ik']:
        for g in chain['targets']:
            assert g['actor']==0 and g['type'] in (0,1,2)
            if g['type']:
                reference = names[g['bone']] if g['type']==1 else prop_names[g['bone']] if is_rally else 'peer:'+names[g['bone']]
                assert reference in bones
                bones[names[g['translation']]]['parent'] = reference
    rig = Skeleton(bones)
    pose,_ = source_pose(rig, anim, time, False)
    rest = rig.world(rig.bind())
    results = []
    for chain in target['ik']:
        foot = names[chain['begin']].endswith('_thigh')
        weight_curve = attrs.get((names.get(chain['weight']),4))
        weight = float(np.clip(weight_curve['components'][0].sample(time),0,1)) if chain['weight'] else 1.
        if weight <= 0:
            continue
        world = rig.world(pose)
        points, rotations, weights = [], [], []
        for g in chain['targets']:
            controller = names[g['translation']]
            c = attrs.get((names.get(g['contact']),3))
            w = float(np.clip(c['components'][0].sample(time),0,1)) if g['contact'] else 1.
            if w <= 0:
                continue
            q = world[names[g['rotation2']]][1] if g['rotation2'] else world[controller][1]
            if foot:
                end = names[chain['end']]
                q = unit(multiply(q, multiply(inverse(rest[controller][1]),rest[end][1])))
            points.append(world[controller][0]);rotations.append(q);weights.append(w)
        total = sum(weights)
        if total <= 0:
            raise ValueError('No authored contact for weighted source IK')
        weights = [w/total for w in weights]
        goal = sum(p*w for p,w in zip(points,weights))
        q, used = rotations[0], weights[0]
        for r,w in zip(rotations[1:],weights[1:]):
            q = nlerp(q,r,w/(used+w));used += w
        result = solve_source_chain(rig,pose,names[chain['begin']][0],foot,goal,
                                    world[names[chain['twist']]][0],q,weight,memory)
        results.append(result)
    return {n:pose[n] for n in src.names},results
