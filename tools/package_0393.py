"""0.39.3 on the EXACT 0.39.2 package (17/12/2026). User request: produce bins with two modes.
- Manual: 21 containment slots (6 original + 15 in between) on GazeEase and VeggiStuf, with their RIG sockets.
- Bulk ("Abastecer ingredientes..." on an empty bin): the TS2 full look as 8 ProducePile objects (2 bins x 4 looks)
  placed over the bin, from tools/build_produce_piles_0393.py (D:/TS3_Modding_Build/OFB/elanvr_0_39_3/piles). The bin
  models stay exactly the 0.39.2 ones; produce/lab_manifest.json carries only the bin RIG + RSLT (21 slots) from
  tools/build_produce_bins_0393.py (built from the 0.39.2 package itself and checked there).
- Neon signs: tools/build_neon_signs_0393.py (lit parts FullBright, grocery off overlay hidden), 16 resources.
The DLL is the newly compiled one (version 0.39.3).
Checks: replaced resources are the 0.39.2 ones the builders started from (20); 73 resources added (8 objects x 9 + name map), nothing else changes;
read-back of every replaced/added resource; gate stamp of this DLL.
Dry run: OFB_PACKAGE_OUT=<dir> packs and checks there, without docs, checkpoint or delivery files.
"""
from pathlib import Path
import sys, json, shutil, os, hashlib
B = Path(__file__).resolve().parents[1]
sys.path[:0] = [str(B), str(B / 'tools')]
import package_workbenches_0350 as writer
from package_mod import script_resource
from dbpf import read_index, read_resource
from package_0391 import write_package

S = Path('D:/TS3_Modding_Build/OFB/elanvr_0_39_3')
P = S / 'produce'
PILES = S / 'piles'  # tools/build_produce_piles_0393.py: 8 ProducePile objects (TS2 full look)
NEON = S / 'neon'  # tools/build_neon_signs_0393.py: lit parts FullBright, grocery off overlay hidden
R = Path(os.environ.get('OFB_PACKAGE_OUT') or 'D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.39.3')
DRY = bool(os.environ.get('OFB_PACKAGE_OUT'))
BASE = Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.39.2/Elanvr_OpenForBusiness_TS3.package')
BASEHASH = '792fae8530b45d35da61bec4644583b6c7c33d66b07b0ac563f2b86129d567b2'
NAME = 'Elanvr_OpenForBusiness_TS3'
S3SA = 0x073FAA07


def sha(p):
    return writer.digest(Path(p))


def dump(p, d):
    p.parent.mkdir(exist_ok=True, parents=True)
    p.write_text(json.dumps(d, indent=2, ensure_ascii=False) + '\n', encoding='utf8')


def staged():
    out = {}
    for d in (P, PILES, NEON):
        for r in json.loads((d / 'lab_manifest.json').read_text(encoding='utf8'))['resources']:
            raw = (d / r['file']).read_bytes()
            assert hashlib.sha256(raw).hexdigest() == r['sha256'], r['file']
            key = (r['type'], r['group'], r['instance'])
            assert key not in out, key
            out[key] = (raw, r['replaces_sha256'])
    return out


def main():
    assert sha(BASE) == BASEHASH
    writer.BASE = BASE
    writer.VERSION = '0.39.3.0'
    dll, dllhash, stamp = writer.check_build()
    import verify_ticket_0_21_2 as regression
    assert stamp['inputs'] == regression.inputs(), 'Regression inputs changed after tests'
    import verify_text_catalog_03626 as catalog_check
    assert catalog_check.main() == 0, 'Localizable literal missing from the catalog'
    produce = json.loads((P / 'manifest.json').read_text(encoding='utf8'))
    assert produce['package_sha256'] == BASEHASH
    assert json.loads((NEON / 'lab_manifest.json').read_text(encoding='utf8'))['package_sha256'] == BASEHASH
    new = staged()
    base_index = read_index(BASE, raw_keys=True)
    entries, replaced, script = [], 0, 0
    for e in base_index:
        key = tuple(e[:3])
        if key[0] == S3SA:
            replacement = script_resource(dll)
            entries.append((key, replacement, len(replacement), 0x10000))
            script += 1
            continue
        raw = read_resource(BASE, e, raw_keys=True)
        if key in new:
            data, old = new[key]
            assert old == hashlib.sha256(raw).hexdigest(), 'base resource differs from the builder input %08x %016x' % (key[0], key[2])
            entries.append((key, data, len(data), 0x10000))
            replaced += 1
            continue
        entries.append((key, raw, len(raw), e[6]))
    have = {k for k, *_ in entries}
    added = [k for k, (data, old) in new.items() if old is None]
    for k in added:
        assert k not in have
        data = new[k][0]
        entries.append((k, data, len(data), 0x10000))
    assert script == 1 and replaced == 20 and len(added) == 73, (script, replaced, len(added))
    R.mkdir(exist_ok=True, parents=True)
    out = R / (NAME + '.package')
    pending = out.with_suffix('.package.pending')
    assert not out.exists() and not pending.exists()
    write_package(entries, pending)
    back = read_index(pending, raw_keys=True)
    assert len(back) == len(base_index) + 73
    keys = [tuple(e[:3]) for e in back]
    assert len(set(keys)) == len(keys)
    index = {tuple(e[:3]): e for e in back}
    for k, (data, _) in new.items():
        assert read_resource(pending, index[k], raw_keys=True) == data, 'read-back %08x %016x' % (k[0], k[2])
    report = dict(status='PASS', version='0.39.3', package=NAME + '.package', package_sha256=sha(pending),
                  assembly='Elanvr_OpenForBusiness.dll', assembly_sha256=dllhash, assembly_version='0.39.3.0',
                  resources=len(back), replaced_resources=replaced, added_resources=len(added),
                  produce_manifest=str(P / 'manifest.json'), base=str(BASE), base_sha256=BASEHASH,
                  regression_suites=stamp['test_suites'], native_game_executed='bench produce (lab overrides) before packaging')
    pending.rename(out)
    dump(out.with_suffix('.manifest.json'), report)
    if DRY:
        print('DRY RUN PASS:', json.dumps({k: report[k] for k in ['resources', 'replaced_resources', 'added_resources']}))
        return
    for name in ['Elanvr_OpenForBusiness.dll', 'compile_manifest.json', 'ticket_0_21_2_tests.json', 'ticket_0_21_2_stamp.json']:
        shutil.copy2(B / 'build' / name, S / name)
    shutil.copy2(B / 'docs/ELANVR_0_39_3.md', R / 'LEEME.md')
    dump(S / 'delivery.json', report)
    print('PASS:', json.dumps({k: report[k] for k in ['resources', 'replaced_resources', 'added_resources']}))
    print(report['package_sha256'])


if __name__ == '__main__':
    main()
