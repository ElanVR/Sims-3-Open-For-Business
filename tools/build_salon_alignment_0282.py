"""Rebase existing salon body roots to the chair's already centered frame.

The original retarget writes C(world_actor) while the route origin subtracts
C(route-CENTER). Both actors consequently inherit C(CENTER) in world space.
Only those body translations change; object animation, rotations and events
retain the accepted 0.28.0 data. Historical exports are never rewritten.
"""
from pathlib import Path
import hashlib
import io
import json
import math
import struct
import sys

B = Path(__file__).resolve().parents[1]
sys.path[:0] = [str(B / 'tools'), str(B)]
import numpy as np
from animation_retarget import COORDINATES, rotate, inverse
from native_animation_slots import read_slots, slot_local
from s3py.animation import ClipResource
from s3py.helpers import FNV32
from dbpf import read_index, read_resource

O = Path('D:/TS3_Modding_Build/OFB/salon_alignment_0_28_2')
OLD = Path('D:/TS3_Modding_Build/OFB/salon_0_28_0')
OUT = O / 'animations'


def sha(path):
    return hashlib.sha256(Path(path).read_bytes()).hexdigest()


def loadclip(raw):
    clip = ClipResource()
    clip.read(io.BytesIO(raw))
    return clip


def historical_json(path):
    raw = Path(path).read_bytes()
    try:
        text = raw.decode('utf8')
    except UnicodeDecodeError:
        text = raw.decode('cp1252')
    return json.loads(text)


def root_position_region(raw):
    clip = 12 + struct.unpack_from('<I', raw, 12)[0]
    assert raw[clip:clip+8] == b'_pilC3S_'
    count, = struct.unpack_from('<I', raw, clip+24)
    curves, = struct.unpack_from('<I', raw, clip+32)
    for i in range(count):
        at = clip + curves + i*20
        pointer, key, offset, scale, frames, flags, kind = struct.unpack_from('<IIffHBB', raw, at)
        if key == FNV32.hash('b__ROOT_bind__') and kind == 1:
            assert flags & 7 == 2 and flags >> 4 == 1
            return at, clip+pointer, frames, scale
    raise AssertionError('No native packed root position curve')


def patch_root(raw, desired):
    # Write only the native packed POSITION curve. A full read/write would
    # needlessly quantize the unrelated orientation and hand curves again.
    data = bytearray(raw)
    header, start, frames, previous_scale = root_position_region(raw)
    minimum = min(0., float(np.min(desired)))
    maximum = max(0., float(np.max(desired)))
    offset, scale = (minimum+maximum)/2, (minimum-maximum)/2
    if scale == 0:
        scale = 1.
    struct.pack_into('<ff', data, header+8, offset, scale)
    offset, scale = struct.unpack_from('<ff', data, header+8)
    assert len(desired) == frames
    for i, position in enumerate(desired):
        frame, flags, packed = struct.unpack_from('<HHI', raw, start+i*8)
        assert frame == i
        flags &= ~7
        packed = 0
        for axis, value in enumerate(position):
            normalized = (value-offset)/scale
            if normalized < 0:
                flags |= 1 << axis
            encoded = min(1023, int(math.floor(abs(normalized)*1023)))
            packed |= encoded << (axis*10)
        struct.pack_into('<HHI', data, start+i*8, frame, flags, packed)
    return bytes(data), dict(header=header, frames_start=start, frames=frames,
                            position_quantization_bound_m=math.sqrt(3)*abs(scale)/1023+1e-7,
                            original_position_quantization_bound_m=math.sqrt(3)*abs(previous_scale)/1023+1e-7,
                            original_serialization_passes=3,
                            original_passes='make_clip, trade.add_clip_events, salon.save')


def main():
    previous = json.loads((O / 'manifest.json').read_text(encoding='utf8'))['baseline']
    package = Path(previous['package'])
    assert sha(package) == previous['sha256']
    index = {entry[:3]: entry for entry in read_index(package)}
    objects = historical_json(OLD / 'objects/manifest.json')
    chair = next(row for row in objects['objects'] if row['label'] == 'SalonChair')
    slotskey = (0xd3044521, 0, chair['keys']['Slots'])
    slots = read_slots(read_resource(package, index[slotskey]))
    center = np.array(chair['source_center'])
    world_bias = rotate(np.array(chair['axis']), center)
    assert np.linalg.norm(np.array(chair['axis']) - COORDINATES) < 1e-12
    assert np.linalg.norm(world_bias - [-.5, 0, .5]) < 1e-10
    animations = json.loads((OLD / 'animations/manifest.json').read_text(encoding='utf8'))
    OUT.mkdir(exist_ok=True)
    before = O / 'before/animations'
    before.mkdir(parents=True, exist_ok=True)
    rows = []
    for original in animations['clips']:
        if original['role'] not in ('x', 'y'):
            continue
        key = original['type'], original['group'], original['instance']
        raw = read_resource(package, index[key])
        assert hashlib.sha256(raw).hexdigest() == original['sha256']
        old = before / original['file']
        old.write_bytes(raw)
        clip = loadclip(raw)
        slotname = 'RoutingSlot_' + ('0' if original['role'] == 'x' else '1')
        slot = next(row for row in slots if row['name'] == FNV32.hash(slotname))
        position, heading = slot_local(slot)
        correction = rotate(inverse(heading), -world_bias)
        root = next(track for track in clip.clip.tracks if track.track_key == FNV32.hash('b__ROOT_bind__'))
        patched, encoding = patch_root(raw, np.array([frame.data for frame in root.positions.frames])+correction)
        target = OUT / original['file']
        target.write_bytes(patched)
        row = dict(original)
        row.update(previous_sha256=original['sha256'], sha256=sha(target),
                   before=old.relative_to(O).as_posix(), slot=slotname,
                   original_world_bias_m=list(world_bias), root_local_correction_m=list(correction),
                   root_encoding=encoding,
                   root_policy='C(world_actor-CENTER), rebased into unchanged native RSLT origin; root rotations and all other tracks unchanged.')
        rows.append(row)
    assert len(rows) == 20 and len({row['instance'] for row in rows}) == 20
    manifest = dict(version='0.28.2', resources=rows, graphs=animations['graphs'],
                    source_center=list(center), original_world_bias_m=list(world_bias),
                    baseline_package_sha256=previous['sha256'],
                    input_sha256={str(p): sha(p) for p in [Path(__file__), OLD / 'objects/manifest.json', OLD / 'animations/manifest.json']},
                    in_game_tested=False, render_verified=False)
    (OUT / 'manifest.json').write_text(json.dumps(manifest, indent=2), encoding='utf8')
    print('20 salon body CLIPs rebased; object clips, chair, routes, rotations and events preserved.')


if __name__ == '__main__':
    main()
