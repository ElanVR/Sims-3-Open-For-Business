"""Replay each serialized body root against original ANIM/CRES and chair slots.

This deliberately reproduces the actual pre-fix half-tile displacement. The
test reads native RSLT, chair RIG and object CLIPs, rather than deriving a
successful result from the patched translation alone. It cannot certify the
game's renderer, routing or native animation blending.
"""
from pathlib import Path
import io
import json
import math
import struct
import sys

B = Path(__file__).resolve().parents[1]
sys.path[:0] = [str(B / 'tools'), str(B)]
import numpy as np
from animation_retarget import COORDINATES, source_pose, source_skeleton, rotate, multiply, unit, euler
from build_trade_objects import skeleton
from native_animation_slots import read_slots, slot_local
from s3py.animation.rig import SkeletonRig
from s3py.helpers import FNV32
from dbpf import read_index, read_resource
from ts2_anim import decode
from build_salon_alignment_0282 import O, OLD, OUT, sha, loadclip, historical_json, root_position_region

checks = 0


def check(value, message):
    global checks
    checks += 1
    if not value:
        raise AssertionError(message)


def qerror(a, b):
    return min(np.linalg.norm(np.array(a) - b), np.linalg.norm(np.array(a) + b))


def values(curve):
    return np.array([frame.data for frame in curve.frames])


def rig_slot(rig, clip, frame, name):
    tracks = {track.track_key: track for track in clip.clip.tracks}
    world = {}
    def resolve(bone):
        if bone.name in world:
            return world[bone.name]
        p, q = np.array(bone.position), np.array(bone.orientation)
        track = tracks.get(FNV32.hash(bone.name))
        if track is not None:
            if track.positions:
                p = np.array(track.positions.frames[frame].data)
            if track.orientations:
                q = np.array(track.orientations.frames[frame].data)
        if bone.parent is not None:
            pp, pq = resolve(bone.parent)
            p, q = pp + rotate(pq, p), unit(multiply(pq, q))
        world[bone.name] = p, q
        return p, q
    return resolve(next(bone for bone in rig.bones if bone.name == name))


def slot_encoding_bound(rig, raw, clip, name):
    """Conservative accumulated native10-bit position/12-bit rotation error."""
    at = 12 + struct.unpack_from('<I', raw, 12)[0]
    count, = struct.unpack_from('<I', raw, at+24)
    curves, = struct.unpack_from('<I', raw, at+32)
    packed = {}
    for i in range(count):
        _, key, offset, scale, frames, flags, kind = struct.unpack_from('<IIffHBB', raw, at+curves+i*20)
        packed[key, kind] = abs(scale)
    tracks = {t.track_key: t for t in clip.clip.tracks}
    bone = next(b for b in rig.bones if b.name == name)
    downstream = 0.
    error = 1e-6
    while bone is not None:
        key = FNV32.hash(bone.name)
        error += math.sqrt(3)*packed.get((key, 1), 0)/1023
        # Four quaternion components each incur scale/4095. Twice their
        # Euclidean error bounds angle; double again covers normalization.
        error += 8*packed.get((key, 2), 0)/4095*downstream
        track = tracks.get(key)
        positions = values(track.positions) if track is not None and track.positions else [bone.position]
        downstream += max(np.linalg.norm(p) for p in positions)
        bone = bone.parent
    return error


def main():
    manifest = json.loads((OUT / 'manifest.json').read_text(encoding='utf8'))
    baseline = json.loads((O / 'manifest.json').read_text(encoding='utf8'))['baseline']
    package = Path(baseline['package'])
    check(sha(package) == baseline['sha256'] == manifest['baseline_package_sha256'], 'Frozen baseline package')
    index = {entry[:3]: entry for entry in read_index(package)}
    objects = historical_json(OLD / 'objects/manifest.json')
    original = json.loads((OLD / 'animations/manifest.json').read_text(encoding='utf8'))
    byname = {row['name']: row for row in original['clips']}
    chair = next(row for row in objects['objects'] if row['label'] == 'SalonChair')
    slotsraw = read_resource(package, index[(0xd3044521, 0, chair['keys']['Slots'])])
    slots = read_slots(slotsraw)
    rigraw = read_resource(package, index[(0x8eaf13de, 0, chair['keys']['Model'])])
    rig = SkeletonRig()
    rig.read(io.BytesIO(rigraw))
    assets = {row['name'].lower(): Path(row['file']) for row in json.loads((OLD / 'research/assets/assets.json').read_text(encoding='utf8'))}
    chairsource, _ = skeleton(assets['chairsalon_cres'])
    bind = chairsource.world(chairsource.bind())
    center = np.array(chair['source_center'])
    origins = {'x': bind['route_chairdining_0_n'], 'y': bind['route_chairsalon_0_s']}
    sources = {row['name']: row for row in json.loads((OLD / 'research/animations/sources.json').read_text(encoding='utf8'))}
    skels = {'a': source_skeleton(), 'c': source_skeleton('cuSkel_controls.cres')}
    results = []
    samples = 0
    negative_failures = 0
    for row in manifest['resources']:
        before = (O / row['before']).read_bytes()
        raw = (OUT / row['file']).read_bytes()
        check(sha(O / row['before']) == row['previous_sha256'], 'Before SHA ' + row['name'])
        check(sha(OUT / row['file']) == row['sha256'], 'After SHA ' + row['name'])
        check(read_resource(package, index[(row['type'], row['group'], row['instance'])]) == before, 'Before is exact frozen package resource')
        old, new = loadclip(before), loadclip(raw)
        header, start, framecount, _ = root_position_region(before)
        check(root_position_region(raw)[:3] == (header, start, framecount), 'Native file layout and frame positions unchanged')
        masked = bytearray(raw)
        masked[header+8:header+16] = before[header+8:header+16]
        masked[start:start+framecount*8] = before[start:start+framecount*8]
        check(bytes(masked) == before, 'Every byte outside root position encoding is identical')
        check(old.actor_name == new.actor_name == row['role'], 'Actor lookup preserved')
        check(old.clip.name == new.clip.name == row['name'], 'CLIP lookup preserved')
        check(old.clip.max_frame_count == new.clip.max_frame_count, 'Every original frame retained')
        check(old.clip.frame_duration == new.clip.frame_duration, 'Original frame clock')
        events = lambda clip: [(type(e).__name__, e.id, e.time_code, e.name) for e in clip.event_table.events]
        check(events(old) == events(new), 'Original prop and phase terminal events unchanged')
        check(len(old.clip.tracks) == len(new.clip.tracks), 'Bone tracks preserved')
        roots = []
        for a, b in zip(old.clip.tracks, new.clip.tracks):
            check(a.track_key == b.track_key, 'Identical bone track order')
            for oldcurve, newcurve in [(a.positions, b.positions), (a.orientations, b.orientations)]:
                check(bool(oldcurve) == bool(newcurve), 'Curve presence')
                if not oldcurve:
                    continue
                check([v.frame_index for v in oldcurve.frames] == [v.frame_index for v in newcurve.frames], 'Full serialized frame indices')
                expected = values(oldcurve)
                tolerance = 0.
                if a.track_key == FNV32.hash('b__ROOT_bind__') and oldcurve is a.positions:
                    roots = a, b
                    expected = expected + np.array(row['root_local_correction_m'])
                    tolerance = row['root_encoding']['position_quantization_bound_m']
                check(np.allclose(values(newcurve), expected, atol=tolerance, rtol=0), 'Only original root translation changes within exact native encoding bound; all other curves identical')
        check(bool(roots), 'Actual root position curve present')
        source = sources[row['source'] + '_anim']
        check(sha(source['file']) == source['sha256'] == row['source_sha256'], 'Original actor ANIM source')
        anim = decode(Path(source['file']).read_bytes())
        skel = skels[row['age']]
        graph = next(g for g in original['graphs'] if g['age'] == ('c' if row['name'].startswith('c_') or 'childCustomer' in row['name'] else 'a'))
        chairrow = byname[graph['states'][row['phase']]['chair']]
        chairraw = read_resource(package, index[(chairrow['type'], chairrow['group'], chairrow['instance'])])
        check(__import__('hashlib').sha256(chairraw).hexdigest() == chairrow['sha256'], 'Original chair CLIP unchanged')
        chairclip = loadclip(chairraw)
        chair_seat_tolerance = slot_encoding_bound(rig, chairraw, chairclip, 'ContainmentSlot_0')
        chairanimrow = sources[chairrow['source'] + '_anim']
        check(sha(chairanimrow['file']) == chairanimrow['sha256'], 'Original chair ANIM source')
        chairanim = decode(Path(chairanimrow['file']).read_bytes())
        slot = next(s for s in slots if s['name'] == FNV32.hash(row['slot']))
        nativep, nativeq = slot_local(slot)
        oldroot, newroot = roots
        # The historical factory wrote each body CLIP three times: initial
        # make_clip, original behavioral events, then salon terminal event.
        # Each write floors packed10-bit coordinates. This patch performs a
        # single extra POSITION encoding and retains every other byte.
        source_tolerance = row['root_encoding']['position_quantization_bound_m'] + 3*row['root_encoding']['original_position_quantization_bound_m'] + 1e-6
        max_old = max_new = max_slot = 0.
        for frame, (a, b) in enumerate(zip(oldroot.positions.frames, newroot.positions.frames)):
            check(a.frame_index == b.frame_index == frame, 'Consecutive 30fps root samples')
            time = min(frame * 1000 / 30, anim['duration_ms'])
            sp, _ = source_pose(skel, anim, time, False)
            localp, localq = skel.world(sp, ['root_rot'])['root_rot']
            anchorp, anchorq = origins[row['role']]
            if row['role'] == 'x' and row['phase'] in ('Start2', 'Loop'):
                cp, _ = source_pose(chairsource, chairanim, min(time, chairanim['duration_ms']), False)
                anchorp, anchorq = chairsource.world(cp, ['slot_chairsalon_0'])['slot_chairsalon_0']
                packedp, packedq = rig_slot(rig, chairclip, frame, 'ContainmentSlot_0')
                expectedseat = rotate(COORDINATES, anchorp - center)
                error = float(np.linalg.norm(packedp - expectedseat))
                max_slot = max(max_slot, error)
                check(error < chair_seat_tolerance, 'Actual animated native chair seat agrees with original CRES/ANIM within accumulated encoding bound')
            wanted = rotate(COORDINATES, anchorp + rotate(anchorq, localp) - center)
            wantedq = unit(multiply(COORDINATES, multiply(anchorq, localq)))
            oldworld = nativep + rotate(nativeq, a.data)
            newworld = nativep + rotate(nativeq, b.data)
            olderror = float(np.linalg.norm((oldworld - wanted)[[0, 2]]))
            newerror = float(np.linalg.norm((newworld - wanted)[[0, 2]]))
            max_old, max_new = max(max_old, olderror), max(max_new, newerror)
            check(olderror > .70, 'Negative control reproduces actual half-tile offset before fix')
            negative_failures += 1
            check(newerror < source_tolerance, 'Serialized root composes with unchanged RSLT into original centered actor frame within native quantization '+row['name']+' '+str(frame)+' '+str(newerror)+' '+str(source_tolerance)+' '+str(newworld)+' '+str(wanted))
            check(abs(oldworld[1] - newworld[1]) < row['root_encoding']['position_quantization_bound_m'], 'Existing physical-foot vertical adaptation retained within native quantization')
            q = unit(multiply(nativeq, newroot.orientations.frames[frame].data))
            check(qerror(q, wantedq) < .0006, 'Original actor world rotation retained')
            # The correction is object-relative and remains valid on rotated lots.
            for yaw in [45, 90, 180, 270]:
                turn = euler([0, yaw, 0])
                check(np.linalg.norm((rotate(turn, newworld) - rotate(turn, wanted))[[0, 2]]) < source_tolerance, 'Rebased root remains aligned after rotating the chair')
            samples += 1
        results.append(dict(name=row['name'], frames=new.clip.max_frame_count,
                            baseline_max_horizontal_error_m=max_old,
                            corrected_max_horizontal_error_m=max_new,
                            original_seat_packed_max_error_m=max_slot))
    check(len(results) == 20, 'All adult and child customer/stylist body phases verified')
    report = dict(status='PASS', version='0.28.2', checks=checks, root_frames=samples,
                  negative_control_failed_frames=negative_failures, clips=results,
                  inputs={str(p): sha(p) for p in [Path(__file__), B / 'tools/build_salon_alignment_0282.py', OUT / 'manifest.json', assets['chairsalon_cres']]},
                  native_game_executed=False, render_verified=False,
                  limitation='Resource transforms and source replay only; TS3 render, synchronization and routing require in-game validation.')
    (O / 'alignment_verification.json').write_text(json.dumps(report, indent=2), encoding='utf8')
    print(json.dumps({k: report[k] for k in ['status', 'version', 'checks', 'root_frames', 'negative_control_failed_frames', 'native_game_executed']}))


if __name__ == '__main__':
    main()
