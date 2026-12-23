"""0.39.7 on the EXACT 0.39.6 package (19/12/2026). User request: fabric swapping in Create a Style, and "Reponer"
greyed out with "Fondos insuficientes." when the owner cannot pay. Resources: the S3SA and the six layouts of
tools/build_cas_parity_ui_0396.py (only the Create a Style window changes; the other five are byte-identical to 0.39.6);
every other resource byte-identical. Checks: base is the 0.39.6 release; each replaced layout is exactly the 0.39.6 one;
read-back; gate stamp of this DLL. Dry run: OFB_PACKAGE_OUT=<dir> packs and checks there, without docs or delivery files.
"""
from pathlib import Path
import sys, json, shutil, os
B = Path(__file__).resolve().parents[1]
sys.path[:0] = [str(B), str(B / 'tools')]
import package_workbenches_0350 as writer
from package_mod import script_resource
from dbpf import read_index, read_resource
from package_0391 import write_package

S = Path('D:/TS3_Modding_Build/OFB/elanvr_0_39_6')
R = Path(os.environ.get('OFB_PACKAGE_OUT') or 'D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.39.7')
DRY = bool(os.environ.get('OFB_PACKAGE_OUT'))
BASE = Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.39.6/Elanvr_OpenForBusiness_TS3.package')
BASEHASH = 'ec09ac5a4923155d3fcf33f68fb5672bfdcc2b18e8dcd8d473c0bd3cfcd116d6'
UI = Path('D:/TS3_Modding_Build/OFB/cas_parity_ui_0_39_6/manifest.json')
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
    writer.VERSION = '0.39.7.0'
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
    assert replaced == 6 and added == 0, (replaced, added)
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
    report = dict(status='PASS', version='0.39.7', package=NAME + '.package', package_sha256=sha(pending),
                  assembly='Elanvr_OpenForBusiness.dll', assembly_sha256=dllhash, assembly_version='0.39.7.0',
                  resources=len(back), replaced_resources=replaced, added_resources=added, base=str(BASE), base_sha256=BASEHASH,
                  regression_suites=stamp['test_suites'], native_game_executed='bench cas_parity (salon, hair colour, clothing purchase, style, uniform windows) before packaging')
    pending.rename(out)
    dump(out.with_suffix('.manifest.json'), report)
    if DRY:
        print('DRY RUN PASS:', report['resources'])
        return
    S.mkdir(exist_ok=True, parents=True)
    for name in ['Elanvr_OpenForBusiness.dll', 'compile_manifest.json', 'ticket_0_21_2_tests.json', 'ticket_0_21_2_stamp.json']:
        shutil.copy2(B / 'build' / name, S / name)
    shutil.copy2(B / 'docs/ELANVR_0_39_7.md', R / 'LEEME.md')
    dump(S / 'delivery.json', report)
    print('PASS:', report['resources'], 'resources')
    print(report['package_sha256'])


if __name__ == '__main__':
    main()
