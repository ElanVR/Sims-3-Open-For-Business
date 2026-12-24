"""0.40.7 on the EXACT 0.40.6 package (24/12/2026). Player report: holes in the CAS-style mosaics (clothing, uniform,
salon) and Create a Style changes missing from the selected tile. Designs now fill every slot and recoloured designs
get their own thumbnail. Only the S3SA is replaced; every other resource byte-identical."""
from pathlib import Path
import sys, json, shutil, os, hashlib
B = Path(__file__).resolve().parents[1]
sys.path[:0] = [str(B), str(B / 'tools')]
import package_workbenches_0350 as writer
from package_mod import script_resource
from dbpf import read_index, read_resource
from package_0391 import write_package
from build_localization_stbl_0300 import read_table, write_table

S = Path('D:/TS3_Modding_Build/OFB/elanvr_0_40_7')
R = Path(os.environ.get('OFB_PACKAGE_OUT') or 'D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.40.7')
DRY = bool(os.environ.get('OFB_PACKAGE_OUT'))
BASE = Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.40.6/Elanvr_OpenForBusiness_TS3.package')
BASEHASH = 'a30b5f15a6a9e23084ad86360856ecc6dcc54d0d2ac914717fe016bff5becfe0'
NAME = 'Elanvr_OpenForBusiness_TS3'
S3SA, STBL = 0x073FAA07, 0x220557DA


def sha(p):
    return writer.digest(Path(p))


def dump(p, d):
    p.parent.mkdir(exist_ok=True, parents=True)
    p.write_text(json.dumps(d, indent=2, ensure_ascii=False) + '\n', encoding='utf8')


def main():
    assert sha(BASE) == BASEHASH
    writer.BASE = BASE
    writer.VERSION = '0.40.7.0'
    dll, dllhash, stamp = writer.check_build()
    import verify_ticket_0_21_2 as regression
    assert stamp['inputs'] == regression.inputs(), 'Regression inputs changed after tests'
    import verify_text_catalog_03626 as catalog_check
    assert catalog_check.main() == 0, 'Localizable literal missing from the catalog'
    base_index = read_index(BASE, raw_keys=True)
    entries, script, changed = [], 0, {}
    for e in base_index:
        key = tuple(e[:3])
        if key[0] == S3SA:
            replacement = script_resource(dll)
            entries.append((key, replacement, len(replacement), 0x10000))
            script += 1
            continue
        raw = read_resource(BASE, e, raw_keys=True)
        entries.append((key, raw, len(raw), e[6]))
    assert script == 1, script
    R.mkdir(exist_ok=True, parents=True)
    out = R / (NAME + '.package')
    pending = out.with_suffix('.package.pending')
    assert not out.exists() and not pending.exists()
    write_package(entries, pending)
    back = read_index(pending, raw_keys=True)
    assert len(back) == len(base_index)
    index = {tuple(e[:3]): e for e in back}
    for e in base_index:
        key = tuple(e[:3])
        if key[0] != S3SA and key not in changed:
            assert read_resource(pending, index[key], raw_keys=True) == read_resource(BASE, e, raw_keys=True), 'read-back %08x %016x' % (key[0], key[2])
    report = dict(status='PASS', version='0.40.7', package=NAME + '.package', package_sha256=sha(pending),
                  assembly='Elanvr_OpenForBusiness.dll', assembly_sha256=dllhash, assembly_version='0.40.7.0',
                  resources=len(back), replaced_resources=1, added_resources=0, base=str(BASE), base_sha256=BASEHASH,
                  regression_suites=stamp['test_suites'], native_game_executed='bench cas_tiles (clothing purchase, style, uniform, salon windows) before packaging')
    pending.rename(out)
    dump(out.with_suffix('.manifest.json'), report)
    if DRY:
        print('DRY RUN PASS:', report['resources'])
        return
    S.mkdir(exist_ok=True, parents=True)
    for name in ['Elanvr_OpenForBusiness.dll', 'compile_manifest.json', 'ticket_0_21_2_tests.json', 'ticket_0_21_2_stamp.json']:
        shutil.copy2(B / 'build' / name, S / name)
    shutil.copy2(B / 'docs/ELANVR_0_40_7.md', R / 'LEEME.md')
    dump(S / 'delivery.json', report)
    print('PASS:', report['resources'], 'resources')
    print(report['package_sha256'])


if __name__ == '__main__':
    main()
