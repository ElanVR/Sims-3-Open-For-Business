"""0.40.4 (23/12/2026): original TS2 idle animations of the restaurant server for TS3.

User request: «Cuando está idle el mesero hace animaciones de limpiar un vaso por ejemplo»; approved
option «Portar las de TS2». Sources (TS2 EP3 Sims00.package, catalogued in research/animations/ts2_catalog.json):
  a-idle-server-cleanGlass  (TS2 7FDFFE55:2058 CT - Server - Clean Glass; glass snapped to R_Hand_grip)
  a-idle-server-cleanTable
The glass uses the already ported in-hand pose o2a-glasswareBlueGlass-drinkDN-pose and the shipped
ElanvrOFBPropRestaurantWaterGlass prop. Conversion reuses the accepted restaurant scene pipeline
(tools/build_restaurant_completion_assets.py), but writes ONLY the new resources to OUT; the accepted
restaurant assets and research folders are not modified.
"""
from pathlib import Path
import sys, json, shutil, hashlib, inspect
B = Path(__file__).resolve().parents[1]
sys.path[:0] = [str(B / 'tools'), str(B)]
import build_restaurant_completion_assets as base
from ts2_reader import Package
from ts2_anim import decode

OUT = Path('D:/TS3_Modding_Build/OFB/waiter_idle_0_40_4')
SRC = OUT / 'sources'
NEW = ['a-idle-server-cleanTable']
COPY = ['a-idle-server-cleanGlass', 'o2a-glasswareBlueGlass-drinkDN-pose']
GRAPHS = ['ElanvrOFBRestaurantCleanGlass', 'ElanvrOFBRestaurantCleanTable']


def sha(p):
    return hashlib.sha256(Path(p).read_bytes()).hexdigest()


def sources():
    SRC.mkdir(parents=True, exist_ok=True)
    rows = []
    for n in COPY:
        f = base.S / (n + '_anim.bin')
        shutil.copyfile(f, SRC / f.name)
        rows.append(dict(name=n, file=f.name, sha256=sha(f), origin=str(f)))
    catalog = json.loads((B / 'research/animations/ts2_catalog.json').read_text())
    for n in NEW:
        r = next(r for r in catalog if r['name'] == n + '_anim')
        p = Package(r['package'])
        t = tuple(int(x, 16) for x in r['tgi'])
        raw = p.read(next(e for e in p.entries if e[:3] == t))
        assert hashlib.sha256(raw).hexdigest() == r['sha256'], n
        (SRC / (n + '_anim.bin')).write_bytes(raw)
        a = decode(raw)
        rows.append(dict(name=n, file=n + '_anim.bin', sha256=r['sha256'], origin=r['package'], tgi=r['tgi'],
                         duration_ms=a['duration_ms'], events=a['events']))
    return rows


def setup():
    """Exactly the motion configuration of base.main(), retargeted to OUT."""
    base.O = OUT
    base.S = SRC
    base.obj.OUT = OUT
    base.obj.original = base.original
    code = inspect.getsource(base.main)
    start = code.index(' motion.OUT=O')
    end = code.index(' configure_bodies()')
    body = '\n'.join(l[1:] for l in code[start:end].splitlines())
    exec(body, base.__dict__)
    base.configure_bodies()


def main():
    rows = sources()
    setup()
    m = base.motion
    glass = base.animation('a-idle-server-cleanGlass')['duration_ms']
    base.graph(GRAPHS[0], {'x': m.body_clip('a-idle-server-cleanGlass', 'x'),
                           'glass': base.object_clip('o2a-glasswareBlueGlass-drinkDN-pose', 'RestaurantWaterGlass', 'glass',
                                                     'r_hand_grip', duration=glass, variant='CleanGlass')})
    base.graph(GRAPHS[1], {'x': m.body_clip('a-idle-server-cleanTable', 'x')})
    res = m.RESOURCES
    keys = {(r['type'], r['group'], r['instance']) for r in res}
    assert len(keys) == len(res), 'duplicate resource'
    for r in res:
        assert sha(OUT / r['file']) == r['sha256'], r['file']
        r['replaces_sha256'] = None
    manifest = dict(version='0.40.4', graphs=GRAPHS, resources=res, clips=m.CLIPS, sources=rows,
                    replaces_sha256=None, in_game_tested=False)
    (OUT / 'manifest.json').write_text(json.dumps(manifest, indent=1, default=str), encoding='utf8')
    print('waiter idle', len(res), 'resources', [r['file'] for r in res])


if __name__ == '__main__':
    main()
