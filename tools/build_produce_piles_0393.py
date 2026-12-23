"""0.39.3 produce piles as their own objects (17/12/2026).
Bench 17/12: appending the TS2 pile meshes to the bin model (geometry states) left the piles undrawn in the high LOD,
and the same meshes in the MODL's embedded medium LOD made the whole bin disappear. The bin model therefore stays
exactly as in 0.39.2. The TS2 full look is a separate object (script ProducePile) placed over the bin while it holds
bulk stock: 2 bins x 4 looks, built with the very same pipeline that built the bins (build_shop_fixtures._build,
CRES bind + native front axes), from the TS2 FULL model of each bin keeping only its 'produce' group with the TS2
material of the look. Same pipeline + same frame as the bin wood (checked in build_produce_bins_0393) = aligned.
Output: D:/TS3_Modding_Build/OFB/elanvr_0_39_3/piles/{*.modl,...,lab_manifest.json}
"""
from pathlib import Path
import sys, json, hashlib, struct
B = Path(__file__).resolve().parents[1]
sys.path[:0] = [str(B), str(B / 'tools')]
import build_shop_fixtures as f
import build_commercial_objects as c

W = Path('D:/TS3_Modding_Build/OFB/elanvr_0_39_3')
O = W / 'piles'
LIFO = W / 'produce' / 'ts2_lifo'
BINS = [('GazeEase', 'foodDisplayProduce'), ('VeggiStuf', 'foodDisplayProduceCenter')]
LOOKS = [('oranges', 'fooddisplayproduce_produce_fruit'), ('apples', 'fooddisplayproduce_produce_fruitgreen'),
         ('broccoli', 'fooddisplayproducecenter_produce_broccoli'), ('carrots', 'fooddisplayproducecenter_produce_carrots')]


def main():
    O.mkdir(parents=True, exist_ok=True)
    f.O = O; c.BY = f.BY; c.O = O; c.clothing.O = O; c.materials.O = O; c.materials.original = f.original
    lifo = {p.stem: p for p in LIFO.glob('producebinproducecenter-produce-*_lifo.bin')}
    assert len(lifo) == 8, sorted(lifo)
    c.trade.original = lambda n: lifo[n.lower()] if n.lower() in lifo else f.original(n)
    c.materials.texture = lambda n: c.trade.texture(n)
    # Always recompile the tools: a stale FixtureCatalogTool.exe (pre-rename) wrote the old script namespace (17/12).
    common = ['s3pi.Interfaces', 's3pi.Helpers', 's3pi.Settings', 'System.Custom']
    for name, deps in [('FixturePhysicsTool', common + ['s3pi.GenericRCOLResource', 's3pi.RCOLChunks', 's3pi.MeshChunks']),
                       ('FixtureCatalogTool', common + ['s3pi.CatalogResource', 's3pi.ObjKeyResource']),
                       ('CommercialMeshTool', common + ['s3pi.GenericRCOLResource', 's3pi.RCOLChunks', 's3pi.MeshChunks'])]:
        c.clothing.compile_tool(name, deps)
    raw = f.raw_groups
    load = f.load_resource

    def produce_only(path, n):
        # Only the TS2 'produce' group goes through raw_groups (the full model's wood material is not needed here).
        res = load(path, n)
        geo = res.nodes[0].geometry
        geo.index_groups = [ix for ix in geo.index_groups if ix.name == 'produce']
        return res
    f.load_resource = produce_only
    resources, objects = [], []
    try:
        for label, stem in BINS:
            for look, material in LOOKS:
                def only_produce(mesh, st, bind, indices, pi, material=material):
                    gs = raw(mesh, st, bind, indices, pi)
                    assert [g['name'] for g in gs] == ['produce'], [g['name'] for g in gs]
                    gs[0]['material'] = material
                    gs[0]['properties'] = c.props(material)
                    return gs
                f.raw_groups = only_produce
                name = 'ProducePile%s%s' % (label, look.capitalize())
                bind = next(iter(f.world(stem)))
                obj = f.build(name, stem, stem + '_tslocator_gmdc', bind, 'ProducePile', name, 0, hidden=True, positions=[])
                objects.append(dict(label=name, objd=obj['keys']['OBJD'], triangles=obj['triangles'], bounds=obj['bounds']))
                print(name, obj['triangles'], flush=True)
                for r in obj['resources']:
                    p = O / r['file']
                    assert hashlib.sha256(p.read_bytes()).hexdigest() == r['sha256']
                    resources.append(dict(type=r['type'], group=r['group'], instance=r['instance'], file=r['file'], sha256=r['sha256'], replaces_sha256=None))
    finally:
        f.raw_groups = raw
        f.load_resource = load
    # Name map (NGMP) so GlobalFunctions.CreateObjectOutOfWorld("ElanvrOFB<label>") finds each OBJD, as in
    # build_commercial_objects (CommercialObjects.ngmp).
    ngmp = O / 'ProducePiles.ngmp'
    ngmp.write_bytes(struct.pack('<II', 1, len(objects)) + b''.join(struct.pack('<QQ', c.fnv('ElanvrOFB' + o['label']), o['objd']) for o in objects))
    resources.append(dict(type=0xF3A38370, group=0, instance=c.fnv('Elanvr.OpenForBusiness.Commercial.ProducePiles'), file=ngmp.name,
                          sha256=hashlib.sha256(ngmp.read_bytes()).hexdigest(), replaces_sha256=None))
    for r in resources:
        assert b'codex' not in (O / r['file']).read_bytes().lower(), r['file']
    keys = [(r['type'], r['group'], r['instance']) for r in resources]
    assert len(set(keys)) == len(keys)
    (O / 'lab_manifest.json').write_text(json.dumps(dict(objects=objects, resources=resources), indent=1), encoding='utf8')
    print('PASS piles', len(objects), 'objects', len(resources), 'resources')


if __name__ == '__main__':
    main()
