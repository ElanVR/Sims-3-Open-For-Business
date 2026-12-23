"""0.39.3 produce bins (GazeEase = TS2 foodDisplayProduce, VeggiStuf = foodDisplayProduceCenter), user request 17/12/2026.

Mode 2 ("Abastecer ingredientes..."): the TS2 FULL model look. TS2 swaps the whole object between its full and empty
mesh; both share the identical wood, the full one adds a 'produce' group (piles). Our wood carries the 0.21.3 swatch
material sets (MTST), so instead of a second model the piles are appended to the existing MLOD, one mesh per TS2
produce texture (oranges, apples, broccoli, carrots), each drawn only in its own geometry state. Wood draws in all.
Mode 1 (manual placement): 6 original containment slots + 15 in between (7 columns x 3 rows on the sloped bed).
The first six keep their names and positions, so items already placed in saved games stay where they are.

Inputs: the EXACT 0.39.2 package (model MLOD, RSLT) and the original TS2 assets in research/shop_fixtures.
Output: D:/TS3_Modding_Build/OFB/elanvr_0_39_3/produce/out (MLODs, RSLTs, DDS) + manifest.json + slots.json
(positions for FixtureCatalog). Nothing in the repository's baselines is modified.
"""
from pathlib import Path
import sys, json, subprocess, hashlib, io
B = Path(__file__).resolve().parents[1]
sys.path[:0] = [str(B / 'build/clothing_python'), str(B / 'tools'), str(B)]
import numpy as np
from PIL import Image
from animation_retarget import rotate
import build_shop_fixtures as f
import build_commercial_objects as c
import build_trade_objects as trade
from gmdc_tools import load_resource
from native_animation_slots import read_slots, matrix_quaternion
from s3py.animation.rig import SkeletonRig, Bone
from compress_fixture_dds import encode
from dbpf import read_index, read_resource

PACKAGE = Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.39.2/Elanvr_OpenForBusiness_TS3.package')
PACKAGE_SHA = '792fae8530b45d35da61bec4644583b6c7c33d66b07b0ac563f2b86129d567b2'
W = Path('D:/TS3_Modding_Build/OFB/elanvr_0_39_3/produce')
O = W / 'out'
TOOL = B / 'build/object_tools'
MLOD, RSLT, DDS, RIG, MODL = 0x01D10F34, 0xD3044521, 0x00B2D882, 0x8EAF13DE, 0x01661233
BINS = [  # label, OBJD, empty stem, full stem, model instance, RSLT instance (0.39.2 package)
    ('GazeEase', 0xD5776B613C30B617, 'foodDisplayProduceEmpty', 'foodDisplayProduce', 0x8914E16687867D40, 0x3D60299E5995EBB1),
    ('VeggiStuf', 0x13993FB9F77B9468, 'foodDisplayProduceCenterEmpty', 'foodDisplayProduceCenter', 0xAB780B4B15602FD7, 0xFB03CD6487D1FBA8),
]
VARIANTS = [  # look, TS2 material (props), TS2 texture
    ('oranges', 'fooddisplayproduce_produce_fruit', 'producebinproducecenter-produce-oranges'),
    ('apples', 'fooddisplayproduce_produce_fruitgreen', 'producebinproducecenter-produce-apples'),
    ('broccoli', 'fooddisplayproducecenter_produce_broccoli', 'producebinproducecenter-produce-broccoli'),
    ('carrots', 'fooddisplayproducecenter_produce_carrots', 'producebinproducecenter-produce-carrots'),
]
EMPTY_STATE = 'elanvrproduceempty'
COLUMNS = [-.375, -.25, -.125, 0, .125, .25, .375]
ROWS = [-.22, -.06, .1]
ORIGINAL = [(x, y) for x in [-.25, 0, .25] for y in [-.22, .1]]  # 0.20 sampling order = ContainmentSlot_0..5


def fnv64(s):
    h = 0xCBF29CE484222325
    for b in s.lower().encode('utf8'):
        h = ((h * 0x100000001B3) & 0xFFFFFFFFFFFFFFFF) ^ b
    return h


def fnv32(s):
    h = 0x811C9DC5
    for b in s.lower().encode('ascii'):
        h = ((h * 0x01000193) & 0xFFFFFFFF) ^ b
    return h


def sha(b):
    return hashlib.sha256(b).hexdigest()


def texture_key(look):
    return fnv64('Elanvr.OpenForBusiness.Commercial.ProducePile.%s.Texture' % look)


def state(look):
    return 'elanvrproduce' + look


def group(stem, name):
    """TS2 group in the frame CommercialMeshTool received for the wood (bind-bone world transform)."""
    geo = load_resource(str(f.original(stem + '_tslocator_gmdc')), 0).nodes[0].geometry
    assert geo.inverse_transforms is None
    w = f.world(stem)
    p, q = w[next(iter(w))]
    ix = next(i for i in geo.index_groups if i.name == name)
    d = geo.data_groups[ix.data_group_index]
    used = sorted({i for face in ix.indices for i in face})
    remap = {v: i for i, v in enumerate(used)}
    vs = [list(rotate(q, np.array(d.vertices[i])) + p) for i in used]
    ns = [list(rotate(q, np.array(d.normals[i]))) for i in used]
    return dict(vertices=vs, normals=ns, uv=[list(d.tex_coords[i]) for i in used], faces=[[remap[i] for i in face] for face in ix.indices])


def ts3(v):
    """TS2 z-up -> TS3 y-up with the native front flip ('animated-front' of CommercialMeshTool)."""
    return np.array([-v[0], v[2], v[1]])


def heights(stem):
    geo = load_resource(str(f.original(stem + '_tslocator_gmdc')), 0).nodes[0].geometry

    def top(x, y):
        values = []
        for ix in geo.index_groups:
            if 'shadow' in ix.name.lower() or 'glass' in ix.name.lower():
                continue
            d = geo.data_groups[ix.data_group_index]
            for face in ix.indices:
                v = np.array([d.vertices[i] for i in face])
                m = np.vstack([v[:, :2].T, np.ones(3)])
                if abs(np.linalg.det(m)) < 1e-8:
                    continue
                bary = np.linalg.solve(m, [x, y, 1])
                if min(bary) >= -1e-6:
                    values.append(float(bary @ v[:, 2]))
        return max(v for v in sorted(set(round(v, 5) for v in values)) if v < 2)
    return top


def main():
    assert sha(PACKAGE.read_bytes()) == PACKAGE_SHA
    O.mkdir(parents=True, exist_ok=True)
    c.BY = f.BY
    c.materials.original = f.original
    # The large mip levels (LIFO) of the four TS2 produce textures were not part of the 0.20 asset extraction; they come
    # from the original TS2 Base Sims3D/Objects09.package (extracted by name into W/ts2_lifo, read-only here).
    lifo = {p.stem: p for p in (W / 'ts2_lifo').glob('producebinproducecenter-produce-*_lifo.bin')}
    assert len(lifo) == 8, sorted(lifo)
    trade.original = lambda n: lifo[n.lower()] if n.lower() in lifo else f.original(n)
    index = {e[:3]: e for e in read_index(PACKAGE, raw_keys=True)}
    manifest = dict(package=str(PACKAGE), package_sha256=PACKAGE_SHA, empty_state=EMPTY_STATE, bins=[], textures=[])
    # Textures: one DXT5 per TS2 produce texture, shared by both bins.
    for look, material, tex in VARIANTS:
        image = Image.open(io.BytesIO(bytes(trade.texture(tex + '_txtr')))).convert('RGBA')  # TS2 DXT + mips as DDS
        raw = encode(image)
        path = O / ('ProducePile_%s.dds' % look)
        path.write_bytes(raw)
        manifest['textures'].append(dict(look=look, type=DDS, group=0, instance=texture_key(look), file=path.name, sha256=sha(raw), size=list(image.size), source=tex))
    for label, objd, empty, full, model, slots in BINS:
        # Self-check: the full model's wood, mapped like the piles, must coincide with the package wood bounds.
        wood = np.array([ts3(v) for v in group(full, 'wood')['vertices']])
        lo, hi = wood.min(0), wood.max(0)
        mlod_in = W / ('%s_main.mlod' % label)
        mlod_in.write_bytes(read_resource(PACKAGE, index[(MLOD, 0x18000000, model)], raw_keys=True))
        info = subprocess.check_output([str(TOOL / 'ProducePileTool.exe'), 'inspect', str(mlod_in)], text=True)
        line = next(l for l in info.splitlines() if 'material=MTST' in l)
        nums = [float(t) for t in line.split('bounds=[ Min: {')[1].split('}')[0].split(';')] + [float(t) for t in line.split('Max: {')[1].split('}')[0].split(';')]
        assert np.allclose(nums[:3], lo, atol=2e-3) and np.allclose(nums[3:], hi, atol=2e-3), (label, nums, lo, hi)
        pile = group(full, 'produce')
        piles = []
        for look, material, tex in VARIANTS:
            props = c.props(material)
            piles.append(dict(state=state(look), empty_state=EMPTY_STATE, texture='%016X' % texture_key(look), properties={k: props[k] for k in ('stdMatSpecCoef', 'stdMatSpecPower', 'stdMatAlphaTestEnabled', 'stdMatAlphaRefValue')}, **pile))
        js = W / ('%s_piles.json' % label)
        js.write_text(json.dumps(piles), encoding='utf8')
        out = O / ('%s_main.mlod' % label)
        log = subprocess.check_output([str(TOOL / 'ProducePileTool.exe'), 'append', str(mlod_in), str(js), str(out), '%016X' % fnv64('Elanvr.OpenForBusiness.Commercial.%s.ProducePiles' % label)], text=True)
        assert log.count('PILE state=') == 4, log
        # The MODL embeds its own MLOD (same wood mesh): it is the one drawn up close, so it gets the piles too.
        modl_in = W / ('%s.modl' % label)
        modl_in.write_bytes(read_resource(PACKAGE, index[(MODL, 0x18000001, model)], raw_keys=True))
        modl_out = O / ('%s.modl' % label)
        log = subprocess.check_output([str(TOOL / 'ProducePileTool.exe'), 'append', str(modl_in), str(js), str(modl_out), '%016X' % fnv64('Elanvr.OpenForBusiness.Commercial.%s.ProducePilesModl' % label)], text=True)
        assert log.count('PILE state=') == 4, log
        # Slots: package RSLT rows + 15 in-between containers on the sloped bed (same bone, flags, orientation).
        rslt_raw = read_resource(PACKAGE, index[(RSLT, 0, slots)], raw_keys=True)
        rows = read_slots(rslt_raw)
        containers = {r['name']: r for r in rows if r['kind'] == 'container'}
        top = heights(empty)
        positions = {}
        for i, (x, y) in enumerate(ORIGINAL):
            positions[i] = (x, y)
        extra = [(x, y) for y in ROWS for x in COLUMNS if (x, y) not in ORIGINAL]
        assert len(extra) == 15
        for n, xy in enumerate(extra):
            positions[6 + n] = xy
        sample = containers[fnv32('ContainmentSlot_0')]
        # 0.21 catalog repairs: every slot also has a concrete RIG socket (_ctnm_ofb_<i>, parent transformBone, at the
        # slot transform); animated parenting uses the RIG bone, the RSLT matrix is the fallback. Same for the new ones.
        rig_raw = read_resource(PACKAGE, index[(RIG, 0, model)], raw_keys=True)
        rig = SkeletonRig()
        rig.read(io.BytesIO(rig_raw))
        stream = io.BytesIO()
        rig.write(stream)
        assert stream.getvalue() == rig_raw, 'RIG does not round-trip'
        anchor = next(b for b in rig.bones if b.name == 'transformBone')
        names = [b.name for b in rig.bones]
        for i in range(6):
            assert fnv32('_ctnm_ofb_%d' % i) == containers[fnv32('ContainmentSlot_%d' % i)]['bone'], (label, i)
        out_rows, slot_meta = [], []
        for r in rows:
            if r['kind'] == 'route':
                out_rows.append(dict(slot_hash=r['name'], bone_hash=r['bone'], matrix=[float(v) for v in r['matrix'].reshape(-1)]))
        for i in range(21):
            x, y = positions[i]
            h = top(x, y) + .005
            p = [-x, h, y]
            name = fnv32('ContainmentSlot_%d' % i)
            if i < 6:  # the original six must be reproduced exactly
                m = containers[name]['matrix']
                assert np.allclose(m[:, 3], p, atol=1e-4), (label, i, m[:, 3], p)
            src = containers.get(name, sample)
            m = np.array(src['matrix'], dtype=float)
            bone_hash = src['bone']
            if i >= 6:
                m[:, 3] = p
                bone_name = '_ctnm_ofb_%d' % i
                assert bone_name not in names
                bone = Bone(rig)
                bone.name = bone_name
                bone.flags = 0x23
                bone.parent = anchor
                bone.position = list(m[:, 3])
                bone.orientation = list(matrix_quaternion(m[:, :3]))
                rig.bones.append(bone)
                bone.opposite = bone
                bone_hash = fnv32(bone_name)
            out_rows.append(dict(slot_hash=name, bone_hash=bone_hash, matrix=[float(v) for v in m.reshape(-1)], container=True, flags=src['flags']))
            slot_meta.append(dict(index=i, name='ContainmentSlot_%d' % i, hash=name, catalog_position=[x, h, -y], package_position=p))
        assert len(containers) == 6
        stream = io.BytesIO()
        rig.write(stream)
        rig_out = O / ('%s.rig' % label)
        rig_out.write_bytes(stream.getvalue())
        check = SkeletonRig()
        check.read(io.BytesIO(rig_out.read_bytes()))
        assert [b.name for b in check.bones][:len(names)] == names and len(check.bones) == len(names) + 15
        sj = W / ('%s_slots.json' % label)
        sj.write_text(json.dumps(out_rows), encoding='utf8')
        template = W / ('%s_template.rslt' % label)
        template.write_bytes(rslt_raw)
        rslt = O / ('%s.rslt' % label)
        c.tool('FixturePhysicsTool', 'slots', template, rslt, '%016X' % slots, sj)
        back = read_slots(rslt.read_bytes())
        assert sum(1 for r in back if r['kind'] == 'container') == 21 and sum(1 for r in back if r['kind'] == 'route') == sum(1 for r in rows if r['kind'] == 'route')
        for r in back:
            if r['kind'] == 'container' and r['name'] in containers:
                assert np.allclose(r['matrix'], containers[r['name']]['matrix'], atol=1e-5) and r['bone'] == containers[r['name']]['bone'] and r['flags'] == containers[r['name']]['flags']
        manifest['bins'].append(dict(label=label, objd=objd, model=model, rslt=slots,
                                     mlod=dict(type=MLOD, group=0x18000000, instance=model, file=out.name, sha256=sha(out.read_bytes())),
                                     modl=dict(type=MODL, group=0x18000001, instance=model, file=modl_out.name, sha256=sha(modl_out.read_bytes())),
                                     rig=dict(type=RIG, group=0, instance=model, file=rig_out.name, sha256=sha(rig_out.read_bytes())),
                                     slots_resource=dict(type=RSLT, group=0, instance=slots, file=rslt.name, sha256=sha(rslt.read_bytes())),
                                     states={look: [state(look), fnv32(state(look))] for look, _, _ in VARIANTS}, slots=slot_meta,
                                     wood_bounds=[list(lo), list(hi)], pile_faces=len(pile['faces'])))
        print(label, 'piles', len(pile['faces']), 'slots 21', flush=True)
    (W / 'manifest.json').write_text(json.dumps(manifest, indent=2), encoding='utf8')
    print('PASS', W / 'manifest.json')


if __name__ == '__main__':
    main()
