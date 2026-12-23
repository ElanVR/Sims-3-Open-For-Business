"""Install the single complete 0.39.6 package in place of the installed 0.39.5 (TS3 must be closed).

Same file name: the installed file is checked to be exactly the 0.39.5 release (its release folder keeps it as
rollback) and replaced atomically; never two copies of the mod. The DLL changes, so scriptCache is moved aside (never
deleted). No DLL is written to Overrides. Saves and user collections are not touched by the installer (the mod updates
its own collection icon in game). .project/current_release.json is updated (the bench checks it).
"""
from pathlib import Path
import json, shutil, subprocess, os, hashlib
from datetime import datetime, timezone, timedelta
B = Path(__file__).resolve().parents[1]
S = Path('D:/TS3_Modding_Build/OFB/elanvr_0_39_5')
R = Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.39.6')
PREV = Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.39.5/Elanvr_OpenForBusiness_TS3.package')
PREVHASH = 'eb2d361af5910f5a1a1a71cda2eb3b58328d914c9905da9366e088dfee5d16ca'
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
    assert sha(PREV) == PREVHASH and sha(TARGET) == PREVHASH, 'installed package is not exactly 0.39.5'
    # Only .package files load; the user's own archive copy (Elanvr_OpenForBusiness_TS3.7z, 15/12/2026) stays untouched.
    left = sorted(p.name for p in PACKAGES.glob('*OpenForBusiness*.package'))
    assert left == [TARGET.name], left
    overrides = GAME / 'Mods/Overrides'
    assert not any(overrides.glob('*OpenForBusiness*.dll')) if overrides.exists() else True
    pending = TARGET.with_suffix('.package.update-0395')
    assert not pending.exists()
    shutil.copy2(package, pending)
    assert sha(pending) == report['package_sha256']
    closed()
    os.replace(pending, TARGET)
    assert sha(TARGET) == report['package_sha256']
    moved = {}
    cache = GAME / 'scriptCache.package'
    if cache.exists():
        dest = S / 'cache_previous_0395' / cache.name
        dest.parent.mkdir(exist_ok=True, parents=True)
        assert not dest.exists()
        os.replace(cache, dest)
        moved[cache.name] = str(dest)
    assert sorted(p.name for p in PACKAGES.glob('*OpenForBusiness*.package')) == [TARGET.name]
    receipt = dict(version='0.39.6', installed_package=str(TARGET), installed_sha256=sha(TARGET), replaced_version='0.39.5',
                   backup=str(PREV), backup_sha256=PREVHASH, game_was_closed=True,
                   in_game_tested=report['native_game_executed'] + '; user validation pending', saves_changed=False,
                   caches_moved=moved, installed_at=datetime.now(timezone(timedelta(hours=-6))).isoformat())
    S.mkdir(exist_ok=True, parents=True)
    for p in [S / 'installation.json', R / 'installation.json']:
        p.write_text(json.dumps(receipt, indent=2) + '\n', encoding='utf8')
    cr = B / '.project/current_release.json'
    cur = json.loads(cr.read_text(encoding='utf8'))
    cur.update(version='0.39.6', package=str(package).replace('\\', '/'), sha256=report['package_sha256'],
               assembly_version='0.39.6.0', in_game_tested=False, installation=receipt, elanvr_status='0396_installed')
    cr.write_text(json.dumps(cur, indent=2, ensure_ascii=False) + '\n', encoding='utf8')
    print('Installed 0.39.6 over 0.39.5 (rollback kept in 0.39.5 release); caches moved aside:', moved, '; saves unchanged.')


if __name__ == '__main__':
    main()
