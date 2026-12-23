"""Install the single complete 0.39.0 package (Elanvr name) in place of the installed 0.38.44 (TS3 must be closed).

The package file name changes, so the old Mods/Packages file is removed after checking it is exactly the 0.38.44
release (the 0.38.44 release folder keeps it as rollback); never two copies of the mod at once. The assembly name
changes, so scriptCache and compositorCache are moved aside (never deleted). No DLL is written to Overrides.
Saves are not touched. .project/current_release.json is updated (the bench checks it).
"""
from pathlib import Path
import json, shutil, subprocess, os, hashlib
from datetime import datetime, timezone, timedelta
B = Path(__file__).resolve().parents[1]
S = Path('D:/TS3_Modding_Build/OFB/elanvr_0_39_0')
R = Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.39.0')
PREV = Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.38.44/Elanvr_OpenForBusiness_TS3.package')
PREVHASH = 'dac61e58a34329792193b49d5c029b8dc836e06147d7dca863f49ee1a1d6afcf'
GAME = Path('D:/Sims 3 Saves/Los Sims 3')
PACKAGES = GAME / 'Mods/Packages'
TARGET = PACKAGES / 'Elanvr_OpenForBusiness_TS3.package'


def sha(p):
    h = hashlib.sha256()
    with p.open('rb') as f:
        for b in iter(lambda: f.read(1 << 20), b''):
            h.update(b)
    return h.hexdigest()


def closed():
    p = subprocess.run(['powershell.exe', '-NoProfile', '-Command',
                        'if(Get-Process -Name TS3,TS3W -ErrorAction SilentlyContinue){exit 9}else{exit 0}'], capture_output=True)
    assert p.returncode == 0, 'TS3 is open; installation not performed'


def main():
    closed()
    report = json.loads((R / 'Elanvr_OpenForBusiness_TS3.manifest.json').read_text(encoding='utf8'))
    package = R / 'Elanvr_OpenForBusiness_TS3.package'
    assert report['status'] == 'PASS' and report['regression_suites'] == 59 and sha(package) == report['package_sha256']
    assert not Path('D:/TS3_Modding_Diagnostics/test_bench/ACTIVE_RUN.json').exists(), 'a bench run is active'
    assert sha(PREV) == PREVHASH
    # The installed 0.38.44 file still carries its old name: find it by content, not by name.
    old = [p for p in PACKAGES.glob('*.package') if p.stat().st_size == PREV.stat().st_size and sha(p) == PREVHASH]
    assert len(old) == 1, ('installed 0.38.44 not found exactly once', old)
    others = [p for p in PACKAGES.glob('*OpenForBusiness*') if p != old[0]]
    assert not others, others
    overrides = GAME / 'Mods/Overrides'
    assert not any(overrides.glob('*OpenForBusiness*.dll')) if overrides.exists() else True
    pending = TARGET.with_suffix('.package.update-0390')
    assert not pending.exists() and not TARGET.exists()
    shutil.copy2(package, pending)
    assert sha(pending) == report['package_sha256']
    closed()
    os.replace(pending, TARGET)
    assert sha(TARGET) == report['package_sha256']
    old[0].unlink()
    moved = {}
    for name in ['scriptCache.package', 'compositorCache.package']:
        cache = GAME / name
        if cache.exists():
            dest = S / 'cache_previous_0390' / name
            dest.parent.mkdir(exist_ok=True, parents=True)
            assert not dest.exists()
            os.replace(cache, dest)
            moved[name] = str(dest)
    left = sorted(p.name for p in PACKAGES.glob('*OpenForBusiness*'))
    assert left == ['Elanvr_OpenForBusiness_TS3.package'], left
    receipt = dict(version='0.39.0', installed_package=str(TARGET), installed_sha256=sha(TARGET), removed_previous=str(old[0]),
                   backup=str(PREV), backup_sha256=PREVHASH, game_was_closed=True,
                   in_game_tested=report['native_game_executed'] + '; user validation pending', saves_changed=False,
                   caches_moved=moved, installed_at=datetime.now(timezone(timedelta(hours=-6))).isoformat())
    for p in [S / 'installation.json', R / 'installation.json']:
        p.write_text(json.dumps(receipt, indent=2) + '\n', encoding='utf8')
    cr = B / '.project/current_release.json'
    cur = json.loads(cr.read_text(encoding='utf8'))
    cur.update(version='0.39.0', package=str(package).replace('\\', '/'), sha256=report['package_sha256'],
               assembly_version='0.39.0.0', in_game_tested=False, installation=receipt, elanvr_status='0390_installed')
    cr.write_text(json.dumps(cur, indent=2, ensure_ascii=False) + '\n', encoding='utf8')
    print('Installed 0.39.0 as', TARGET.name, '; previous package removed (rollback kept in 0.38.44 release); caches moved aside:', moved, '; saves unchanged.')


if __name__ == '__main__':
    main()
