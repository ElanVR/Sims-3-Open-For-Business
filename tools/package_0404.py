"""0.40.4 on the EXACT 0.40.3 package (23/12/2026). Player reports: slow restaurant host for the active Sim,
the waiter only stands while waiting for the order and has no idle, store customers browse all day.
Resources: the S3SA (replaced) and the six new waiter idle resources of tools/build_waiter_idle_0404.py
(original TS2 a-idle-server-cleanGlass / cleanTable; added, never present before). Every other resource
byte-identical."""
from pathlib import Path
import sys, json, shutil, os, hashlib
B = Path(__file__).resolve().parents[1]
sys.path[:0] = [str(B), str(B / 'tools')]
import package_workbenches_0350 as writer
from package_mod import script_resource
from dbpf import read_index, read_resource
from package_0391 import write_package

S = Path('D:/TS3_Modding_Build/OFB/elanvr_0_40_4')
R = Path(os.environ.get('OFB_PACKAGE_OUT') or 'D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.40.4')
DRY = bool(os.environ.get('OFB_PACKAGE_OUT'))
BASE = Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.40.3/Elanvr_OpenForBusiness_TS3.package')
BASEHASH = '45c1058e9f815ee0987fbafae1bce26fa4bca4dcd39a4e32c8eb97cb8279fa3d'
IDLE = Path('D:/TS3_Modding_Build/OFB/waiter_idle_0_40_4/manifest.json')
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
    writer.VERSION = '0.40.4.0'
    dll, dllhash, stamp = writer.check_build()
    import verify_ticket_0_21_2 as regression
    assert stamp['inputs'] == regression.inputs(), 'Regression inputs changed after tests'
    import verify_text_catalog_03626 as catalog_check
    assert catalog_check.main() == 0, 'Localizable literal missing from the catalog'
    new = {}
    for r in json.loads(IDLE.read_text(encoding='utf8'))['resources']:
        raw = (IDLE.parent / r['file']).read_bytes()
        assert hashlib.sha256(raw).hexdigest() == r['sha256'], r['file']
        assert r['replaces_sha256'] is None
        new[(r['type'], r['group'], r['instance'])] = raw
    assert len(new) == 6, len(new)
    base_index = read_index(BASE, raw_keys=True)
    present = {tuple(e[:3]) for e in base_index}
    assert not (set(new) & present), 'waiter idle resource already in the base package'
    entries, script = [], 0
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
    for key, raw in new.items():
        entries.append((key, raw, len(raw), 0x10000))
    added = len(new)
    R.mkdir(exist_ok=True, parents=True)
    out = R / (NAME + '.package')
    pending = out.with_suffix('.package.pending')
    assert not out.exists() and not pending.exists()
    write_package(entries, pending)
    back = read_index(pending, raw_keys=True)
    assert len(back) == len(base_index) + added
    index = {tuple(e[:3]): e for e in back}
    for key, raw in new.items():
        assert read_resource(pending, index[key], raw_keys=True) == raw, 'idle read-back %016x' % key[2]
    for e in base_index:
        key = tuple(e[:3])
        if key[0] != S3SA:
            assert read_resource(pending, index[key], raw_keys=True) == read_resource(BASE, e, raw_keys=True), 'read-back %08x %016x' % (key[0], key[2])
    report = dict(status='PASS', version='0.40.4', package=NAME + '.package', package_sha256=sha(pending),
                  assembly='Elanvr_OpenForBusiness.dll', assembly_sha256=dllhash, assembly_version='0.40.4.0',
                  resources=len(back), replaced_resources=1, added_resources=added, base=str(BASE), base_sha256=BASEHASH,
                  regression_suites=stamp['test_suites'], native_game_executed='bench shop (checkout rule) and restaurant (host, waiter chat and idle) before packaging')
    pending.rename(out)
    dump(out.with_suffix('.manifest.json'), report)
    if DRY:
        print('DRY RUN PASS:', report['resources'])
        return
    S.mkdir(exist_ok=True, parents=True)
    for name in ['Elanvr_OpenForBusiness.dll', 'compile_manifest.json', 'ticket_0_21_2_tests.json', 'ticket_0_21_2_stamp.json']:
        shutil.copy2(B / 'build' / name, S / name)
    shutil.copy2(B / 'docs/ELANVR_0_40_4.md', R / 'LEEME.md')
    dump(S / 'delivery.json', report)
    print('PASS:', report['resources'], 'resources')
    print(report['package_sha256'])


if __name__ == '__main__':
    main()
