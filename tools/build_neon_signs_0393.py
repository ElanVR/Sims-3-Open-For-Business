"""0.39.3 neon signs (17/12/2026). User report with photos: lit signs do not glow at night, and the
grocery sign turned off shows a flat grey silhouette instead of the cornucopia.
Cause: every TS2 sign material was ported as Phong (darkened by TS3 night lighting); the TS2 lit parts are
emissive. The grocery "off" state maps the lit overlay to signgrocery_null, which TS2 draws with alpha 0 and
TS3 draws opaque grey.
Fix, on the EXACT 0.39.2 resources:
- "on" models: the lit part (grocery overlay, game controller + its light, clothing shirt) uses the native
  FullBright shader with BloomFactor 0 (Late Night neon shader; bloom 1 washed white textures out by day; base Phong parts are untouched).
- grocery "off" model (18/12, second bench): hiding the null overlay also hid the cornucopia (TS2 draws nothing
  there when off). The off model now uses the "on" model's ORIGINAL 0.39.2 MODL/MLODs (same geometry and
  textures, all Phong): unlit by day, darkened by TS3 night lighting, never glowing. Only the model instance
  inside those resources is rewritten from the "on" model to the "off" model.
- The two distant LODs (0x18010000/0x18010001) merge both parts into one mesh, so they become byte copies of
  the patched near LOD MLOD (about 1000 vertices per sign).
Output: D:/TS3_Modding_Build/OFB/elanvr_0_39_3/neon/{out/*.bin,lab_manifest.json}
"""
from pathlib import Path
import sys, json, hashlib, subprocess
B = Path(__file__).resolve().parents[1]
sys.path[:0] = [str(B), str(B / "tools")]
from dbpf import read_index, read_resource
from package_mod import fnv

PACKAGE = Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.39.2/Elanvr_OpenForBusiness_TS3.package')
PKGHASH = '792fae8530b45d35da61bec4644583b6c7c33d66b07b0ac563f2b86129d567b2'
W = Path('D:/TS3_Modding_Build/OFB/elanvr_0_39_3/neon')
O = W / 'out'
TOOL = B / 'build/object_tools/NeonSignTool0393.exe'
MODL, MLOD = 0x01661233, 0x01D10F34
# label -> [(mode, vertex count of the mesh in the near LOD)]
PLAN = {'ProduceMarketSign': [('lit', 468)],
        'SynapseSign': [('lit', 984), ('lit', 24)], 'ClothingSaleSign': [('lit', 154)]}
# label -> label whose original (unpatched) model it takes
COPY = {'ProduceMarketSignOff': 'ProduceMarketSign'}


def sha(b):
    return hashlib.sha256(b).hexdigest()


def patch(raw, steps, name):
    src = W / 'work' / (name + '.in')
    src.write_bytes(raw)
    for i, (mode, n) in enumerate(steps):
        dst = W / 'work' / ('%s.%d' % (name, i))
        log = subprocess.check_output([str(TOOL), str(src), str(dst), mode, str(n)], text=True)
        assert log.startswith('NEON %s vertices=%d' % (mode, n)), log
        src = dst
    return src.read_bytes()


def main():
    assert sha(PACKAGE.read_bytes()) == PKGHASH
    (W / 'work').mkdir(parents=True, exist_ok=True)
    O.mkdir(parents=True, exist_ok=True)
    index = {tuple(e[:3]): e for e in read_index(PACKAGE, raw_keys=True)}
    resources = []

    def emit(key, data, fname):
        old = sha(read_resource(PACKAGE, index[key], raw_keys=True))
        assert old != sha(data), fname
        (O / fname).write_bytes(data)
        resources.append(dict(type=key[0], group=key[1], instance=key[2], file='out/' + fname, sha256=sha(data), replaces_sha256=old))

    for label, steps in PLAN.items():
        inst = fnv('Elanvr.OpenForBusiness.Commercial.%s.Model' % label)
        mk, near = (MODL, 0x18000001, inst), (MLOD, 0x18000000, inst)
        far = [(MLOD, g, inst) for g in (0x18010000, 0x18010001)]
        for k in [mk, near] + far:
            assert k in index, (label, k)
        emit(mk, patch(read_resource(PACKAGE, index[mk], raw_keys=True), steps, label + '_modl'), '%s_modl.bin' % label)
        lod = patch(read_resource(PACKAGE, index[near], raw_keys=True), steps, label + '_mlod')
        emit(near, lod, '%s_mlod0.bin' % label)
        for k in far:
            emit(k, lod, '%s_mlod_%08X.bin' % (label, k[1]))
    for label, source in COPY.items():
        a, b = fnv('Elanvr.OpenForBusiness.Commercial.%s.Model' % source), fnv('Elanvr.OpenForBusiness.Commercial.%s.Model' % label)
        for t, g, fname in [(MODL, 0x18000001, 'modl'), (MLOD, 0x18000000, 'mlod0'), (MLOD, 0x18010000, 'mlod_18010000'), (MLOD, 0x18010001, 'mlod_18010001')]:
            data = read_resource(PACKAGE, index[(t, g, a)], raw_keys=True)
            n = data.count(a.to_bytes(8, 'little'))
            data = data.replace(a.to_bytes(8, 'little'), b.to_bytes(8, 'little'))
            assert b'\x00' * 0 + a.to_bytes(8, 'little') not in data
            emit((t, g, b), data, '%s_%s.bin' % (label, fname))
            print(label, fname, 'instance refs', n)
    for f in (W / 'work').iterdir():
        f.unlink()
    (W / 'work').rmdir()
    (W / 'lab_manifest.json').write_text(json.dumps(dict(package_sha256=PKGHASH, resources=resources), indent=1), encoding='utf8')
    print('PASS neon', len(resources), 'resources')


if __name__ == '__main__':
    main()
