"""0.40.3 on the EXACT 0.40.2 package (23/12/2026). User request: «podrías re-diseñar la carta del restaurante y las
ventajas del negocio sin modificar los iconos de las ventajas?». Resources: the S3SA and the two layouts
(Elanvr.OpenForBusiness.Panel, Elanvr.OpenForBusiness.RestaurantMenu, both replaced) of
tools/build_perks_menu_native_ui_0403.py; every other resource byte-identical."""
from pathlib import Path
import sys, json, shutil, os
B = Path(__file__).resolve().parents[1]
sys.path[:0] = [str(B), str(B / 'tools')]
import package_workbenches_0350 as writer
from package_mod import script_resource
from dbpf import read_index, read_resource
from package_0391 import write_package

S = Path('D:/TS3_Modding_Build/OFB/elanvr_0_40_3')
R = Path(os.environ.get('OFB_PACKAGE_OUT') or 'D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.40.3')
DRY = bool(os.environ.get('OFB_PACKAGE_OUT'))
BASE = Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.40.2/Elanvr_OpenForBusiness_TS3.package')
BASEHASH = '980ff09bc57be232a340b30d50dae89870030b4346918da3d96c76e7c1837db4'
UI = Path('D:/TS3_Modding_Build/OFB/perks_menu_native_ui_0_40_3/manifest.json')
NAME = 'Elanvr_OpenForBusiness_TS3'
S3SA = 0x073FAA07


def sha(p):
    return writer.digest(Path(p))


def dump(p, d):
    p.parent.mkdir(exist_ok=True, parents=True)
    p.write_text(json.dumps(d, indent=2, ensure_ascii=False) + '\n', encoding='utf8')


def main():
    assert sha(BASE) == BASEHASH
    writer.BASE = BASE
    writer.VERSION = '0.40.3.0'
    dll, dllhash, stamp = writer.check_build()
    import verify_ticket_0_21_2 as regression
    assert stamp['inputs'] == regression.inputs(), 'Regression inputs changed after tests'
    import verify_text_catalog_03626 as catalog_check
    assert catalog_check.main() == 0, 'Localizable literal missing from the catalog'
    import hashlib
    ui = json.loads(UI.read_text(encoding='utf8'))['resources']
    layouts = {}
    for r in ui:
        raw = (UI.parent / r['file']).read_bytes()
        assert hashlib.sha256(raw).hexdigest() == r['sha256'], r['file']
        layouts[(r['type'], r['group'], r['instance'])] = (raw, r['replaces_sha256'])
    base_index = read_index(BASE, raw_keys=True)
    present = {tuple(e[:3]) for e in base_index}
    entries, script, replaced = [], 0, 0
    for e in base_index:
        key = tuple(e[:3])
        if key in layouts:
            raw, old = layouts[key]
            assert old is not None and hashlib.sha256(read_resource(BASE, e, raw_keys=True)).hexdigest() == old, 'layout base changed %016x' % key[2]
            entries.append((key, raw, len(raw), 0x10000))
            replaced += 1
            continue
        if key[0] == S3SA:
            replacement = script_resource(dll)
            entries.append((key, replacement, len(replacement), 0x10000))
            script += 1
            continue
        raw = read_resource(BASE, e, raw_keys=True)
        entries.append((key, raw, len(raw), e[6]))
    assert script == 1, script
    added = 0
    for key, (raw, old) in layouts.items():
        if key in present:
            continue
        assert old is None, 'missing base layout %016x' % key[2]
        entries.append((key, raw, len(raw), 0x10000))
        added += 1
    assert replaced == 2 and added == 0, (replaced, added)
    R.mkdir(exist_ok=True, parents=True)
    out = R / (NAME + '.package')
    pending = out.with_suffix('.package.pending')
    assert not out.exists() and not pending.exists()
    write_package(entries, pending)
    back = read_index(pending, raw_keys=True)
    assert len(back) == len(base_index) + added
    index = {tuple(e[:3]): e for e in back}
    for key, (raw, old) in layouts.items():
        assert read_resource(pending, index[key], raw_keys=True) == raw, 'layout read-back %016x' % key[2]
    for e in base_index:
        key = tuple(e[:3])
        if key[0] != S3SA and key not in layouts:
            assert read_resource(pending, index[key], raw_keys=True) == read_resource(BASE, e, raw_keys=True), 'read-back %08x %016x' % (key[0], key[2])
    report = dict(status='PASS', version='0.40.3', package=NAME + '.package', package_sha256=sha(pending),
                  assembly='Elanvr_OpenForBusiness.dll', assembly_sha256=dllhash, assembly_version='0.40.3.0',
                  resources=len(back), replaced_resources=replaced, added_resources=added, base=str(BASE), base_sha256=BASEHASH,
                  regression_suites=stamp['test_suites'], native_game_executed='bench ui_native (perks window: choose and accept a perk; restaurant menu: preview, add, cancel) before packaging')
    pending.rename(out)
    dump(out.with_suffix('.manifest.json'), report)
    if DRY:
        print('DRY RUN PASS:', report['resources'])
        return
    S.mkdir(exist_ok=True, parents=True)
    for name in ['Elanvr_OpenForBusiness.dll', 'compile_manifest.json', 'ticket_0_21_2_tests.json', 'ticket_0_21_2_stamp.json']:
        shutil.copy2(B / 'build' / name, S / name)
    shutil.copy2(B / 'docs/ELANVR_0_40_3.md', R / 'LEEME.md')
    dump(S / 'delivery.json', report)
    print('PASS:', report['resources'], 'resources')
    print(report['package_sha256'])


if __name__ == '__main__':
    main()
