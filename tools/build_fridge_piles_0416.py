"""0.40.16 full looks of the freezer bin and the two fridges (28/12/2026), as ProducePile objects like the produce stands.
From the TS2 FULL models (foodDisplayFreezerBin, foodDisplayFreezerCase, foodDisplayFreezerCaseAlternate) only the food
groups are kept: every other triangle is already in the empty models the mod ships (checked below), so the pile sits
exactly over the display. Two assortments each, with the TS2 materials (contentA, contentB).
Output: D:/TS3_Modding_Build/OFB/elanvr_0_40_16/piles/{*.modl,...,manifest.json}
"""
from pathlib import Path
import sys, json, hashlib, struct
import numpy as np
B = Path(__file__).resolve().parents[1]
sys.path[:0] = [str(B), str(B / 'tools')]
import build_shop_fixtures as f
import build_commercial_objects as c

O = Path('D:/TS3_Modding_Build/OFB/elanvr_0_40_16/piles')
K = 'fooddisplayfreezercase_matte_yellowcontent'
BINS = [('PoleAir', 'foodDisplayFreezerBin', {'contents': 'fooddisplayfreezerbin_contents_content', 'slavecontents': 'fooddisplayfreezerbin_slavecontents_content'}),
        ('FoodShrine', 'foodDisplayFreezerCase', {K + 'b': K, 'matte': K}),
        ('FoodTemple', 'foodDisplayFreezerCaseAlternate', {'matte': 'fooddisplayfreezercasealternate_matte_yellowcontent'})]


def triangles(stem, only=None):
    geo = f.load_resource(str(f.original(stem + '_tslocator_gmdc')), 0).nodes[0].geometry
    out = set()
    for ix in geo.index_groups:
        if 'shadow' in ix.name.lower() or only is not None and ix.name not in only:
            continue
        v = np.array(geo.data_groups[ix.data_group_index].vertices)
        out |= {tuple(sorted(tuple(np.round(p, 2) + 0.) for p in v[list(t)])) for t in ix.indices}
    return out


def main():
    O.mkdir(parents=True, exist_ok=True)
    f.O = O; c.BY = f.BY; c.O = O; c.clothing.O = O; c.materials.O = O
    c.materials.original = f.original; c.trade.original = f.original
    c.materials.texture = lambda n: c.trade.texture(n)
    common = ['s3pi.Interfaces', 's3pi.Helpers', 's3pi.Settings', 'System.Custom']
    for name, deps in [('FixturePhysicsTool', common + ['s3pi.GenericRCOLResource', 's3pi.RCOLChunks', 's3pi.MeshChunks']),
                       ('FixtureCatalogTool', common + ['s3pi.CatalogResource', 's3pi.ObjKeyResource']),
                       ('CommercialMeshTool', common + ['s3pi.GenericRCOLResource', 's3pi.RCOLChunks', 's3pi.MeshChunks'])]:
        c.clothing.compile_tool(name, deps)
    raw, load = f.raw_groups, f.load_resource
    resources, objects = [], []
    try:
        for label, stem, groups in BINS:
            food, empty = triangles(stem, groups), triangles(stem + 'Empty')
            assert food and not food & empty, (label, len(food & empty))
            full, vacant = f.world(stem), f.world(stem + 'Empty')
            bind = next(iter(full))
            assert bind == next(iter(vacant)) and all(np.allclose(a, b) for a, b in zip(full[bind], vacant[bind]))

            def food_only(path, n, groups=groups):
                res = load(path, n)
                geo = res.nodes[0].geometry
                geo.index_groups = [ix for ix in geo.index_groups if ix.name in groups]
                return res
            for side in 'ab':
                def dressed(mesh, st, bd, indices, pi, groups=groups, side=side):
                    gs = raw(mesh, st, bd, indices, pi)
                    assert {g['name'] for g in gs} == set(groups), [g['name'] for g in gs]
                    for g in gs:
                        g['material'] = groups[g['name']] + side
                        g['properties'] = c.props(g['material'])
                    return gs
                f.load_resource, f.raw_groups = food_only, dressed
                name = 'ProducePile%sContent%s' % (label, side)
                obj = f.build(name, stem, stem + '_tslocator_gmdc', bind, 'ProducePile', name, 0, hidden=True, positions=[])
                f.load_resource, f.raw_groups = load, raw
                objects.append(dict(label=name, objd=obj['keys']['OBJD'], triangles=obj['triangles'], bounds=obj['bounds']))
                print(name, obj['triangles'], np.round(obj['bounds'], 2).tolist(), flush=True)
                for r in obj['resources']:
                    assert hashlib.sha256((O / r['file']).read_bytes()).hexdigest() == r['sha256']
                    resources.append(dict(type=r['type'], group=r['group'], instance=r['instance'], file=r['file'], sha256=r['sha256'], replaces_sha256=None))
    finally:
        f.raw_groups, f.load_resource = raw, load
    ngmp = O / 'FridgePiles.ngmp'
    ngmp.write_bytes(struct.pack('<II', 1, len(objects)) + b''.join(struct.pack('<QQ', c.fnv('ElanvrOFB' + o['label']), o['objd']) for o in objects))
    resources.append(dict(type=0xF3A38370, group=0, instance=c.fnv('Elanvr.OpenForBusiness.Commercial.FridgePiles'), file=ngmp.name,
                          sha256=hashlib.sha256(ngmp.read_bytes()).hexdigest(), replaces_sha256=None))
    for r in resources:
        assert bytes.fromhex('636f646578') not in (O / r['file']).read_bytes().lower(), r['file']
    keys = [(r['type'], r['group'], r['instance']) for r in resources]
    assert len(set(keys)) == len(keys)
    (O / 'manifest.json').write_text(json.dumps(dict(objects=objects, resources=resources), indent=1), encoding='utf8')
    print('PASS piles', len(objects), 'objects', len(resources), 'resources')


if __name__ == '__main__':
    main()
