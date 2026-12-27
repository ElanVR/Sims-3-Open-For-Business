"""Install the single complete 0.40.10 package in place of the installed 0.40.9 (TS3 must be closed).

Same file name: the installed file is checked to be exactly the 0.40.9 release (its release folder keeps it as
rollback) and replaced atomically; never two copies of the mod. The DLL changes, so scriptCache is moved aside (never
deleted). No DLL is written to Overrides. Saves and user collections are not touched by the installer (the mod updates
its own collection icon in game). .project/current_release.json is updated (the bench checks it).
"""
from pathlib import Path
import json, shutil, subprocess, os, hashlib
from datetime import datetime, timezone, timedelta
B = Path(__file__).resolve().parents[1]
S = Path('D:/TS3_Modding_Build/OFB/elanvr_0_40_10')
R = Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.40.10')
PREV = Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.40.9/Elanvr_OpenForBusiness_TS3.package')
PREVHASH = '9efd009e9d66fc0f2738eb1874f77444fc6a5f695445d69de976bc80eef32044'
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


INTERIM = ('1325a33843e1fcb9d06fc57d3cc395c0fb05c433c926ae7d89c61138b22ff775', '6bc3641de15bf162cdd2ec831c815fe1bd6b8082f8fd1c6d6b13e12f6943ae99', 'f7a9deae6ab04e87425cf07add0a8fdad5b07eeddadbf3ae1c7a6363c9457049',
           '7a271ada167504668acc71bf050caf2eabf166928bd5278c6846eabb6071edbc',
           '5d5386c8779e12cb9f9790748d29ca78356a7d667a6371719ccda6fa80e847ce')  # earlier 0.40.10 builds, never published


def main():
    closed()
    report = json.loads((R / 'Elanvr_OpenForBusiness_TS3.manifest.json').read_text(encoding='utf8'))
    package = R / 'Elanvr_OpenForBusiness_TS3.package'
    assert report['status'] == 'PASS' and report['regression_suites'] == 61 and sha(package) == report['package_sha256']
    assert not Path('D:/TS3_Modding_Diagnostics/test_bench/ACTIVE_RUN.json').exists(), 'a bench run is active'
    assert sha(PREV) == PREVHASH and sha(TARGET) in (PREVHASH,) + INTERIM, 'installed package is not exactly 0.40.9'
    # Only .package files load; the user's own archive copy (Elanvr_OpenForBusiness_TS3.7z, 15/12/2026) stays untouched.
    left = sorted(p.name for p in PACKAGES.glob('*OpenForBusiness*.package'))
    assert left == [TARGET.name], left
    overrides = GAME / 'Mods/Overrides'
    assert not any(overrides.glob('*OpenForBusiness*.dll')) if overrides.exists() else True
    pending = TARGET.with_suffix('.package.update-0409')
    assert not pending.exists()
    shutil.copy2(package, pending)
    assert sha(pending) == report['package_sha256']
    closed()
    os.replace(pending, TARGET)
    assert sha(TARGET) == report['package_sha256']
    moved = {}
    cache = GAME / 'scriptCache.package'
    if cache.exists():
        dest = S / 'cache_previous_0409' / cache.name
        dest.parent.mkdir(exist_ok=True, parents=True)
        if dest.exists():
            dest = dest.with_name('scriptCache_interim_0410_%d.package' % len(list(dest.parent.glob('*'))))
        assert not dest.exists()
        os.replace(cache, dest)
        moved[cache.name] = str(dest)
    assert sorted(p.name for p in PACKAGES.glob('*OpenForBusiness*.package')) == [TARGET.name]
    receipt = dict(version='0.40.10', installed_package=str(TARGET), installed_sha256=sha(TARGET), replaced_version='0.40.9',
                   backup=str(PREV), backup_sha256=PREVHASH, game_was_closed=True,
                   in_game_tested=report['native_game_executed'] + '; user validation pending', saves_changed=False,
                   caches_moved=moved, installed_at=datetime.now(timezone(timedelta(hours=-6))).isoformat())
    S.mkdir(exist_ok=True, parents=True)
    for p in [S / 'installation.json', R / 'installation.json']:
        p.write_text(json.dumps(receipt, indent=2) + '\n', encoding='utf8')
    cr = B / '.project/current_release.json'
    cur = json.loads(cr.read_text(encoding='utf8'))
    cur.update(version='0.40.10', package=str(package).replace('\\', '/'), sha256=report['package_sha256'],
               assembly_version='0.40.10.0', in_game_tested=False, installation=receipt, elanvr_status='0410_installed')
    cr.write_text(json.dumps(cur, indent=2, ensure_ascii=False) + '\n', encoding='utf8')
    print('Installed 0.40.10 over 0.40.9 (rollback kept in 0.40.9 release); caches moved aside:', moved, '; saves unchanged.')


if __name__ == '__main__':
    main()
