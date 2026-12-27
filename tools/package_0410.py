"""0.40.10 on the EXACT 0.40.9 package (25/12/2026). The TS2 differences chosen by the user one by one.
Resources: the S3SA (replaced), the 23 private STBL tables (38 rows added; every existing row unchanged) and the
converted scenes, toys and podium handset of the six manifests below (new keys, or a shipped resource replaced on purpose).
Every other resource byte-identical."""
from pathlib import Path
import sys, json, shutil, os, hashlib
B = Path(__file__).resolve().parents[1]
sys.path[:0] = [str(B), str(B / 'tools')]
import package_workbenches_0350 as writer
from package_mod import script_resource
from dbpf import read_index, read_resource
from package_0391 import write_package
from build_localization_stbl_0300 import read_table, write_table

S = Path('D:/TS3_Modding_Build/OFB/elanvr_0_40_10')
R = Path(os.environ.get('OFB_PACKAGE_OUT') or 'D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.40.10')
DRY = bool(os.environ.get('OFB_PACKAGE_OUT'))
BASE = Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.40.9/Elanvr_OpenForBusiness_TS3.package')
BASEHASH = '9efd009e9d66fc0f2738eb1874f77444fc6a5f695445d69de976bc80eef32044'
ADDED = Path('D:/TS3_Modding_Build/OFB/elanvr_0_40_10/localization/added_messages.json')
NAME = 'Elanvr_OpenForBusiness_TS3'
MANIFESTS = {'scene': 38, 'watch': 20, 'transfer': 9, 'toys': 25, 'clown_fix': 22, 'host': 40}
S3SA, STBL = 0x073FAA07, 0x220557DA
LOCALES = json.loads((B / 'resources/localization/catalog.json').read_text(encoding='utf8'))['locales']


def sha(p):
    return writer.digest(Path(p))


def dump(p, d):
    p.parent.mkdir(exist_ok=True, parents=True)
    p.write_text(json.dumps(d, indent=2, ensure_ascii=False) + '\n', encoding='utf8')


def authored():
    """key -> (bytes, may replace a shipped resource, name)"""
    found = {}
    for folder, count in MANIFESTS.items():
        rows = json.loads((S / folder / 'manifest.json').read_text(encoding='utf8'))['resources']
        assert len(rows) == count, (folder, len(rows))
        for r in rows:
            key, raw = (r['type'], r['group'], r['instance']), (S / folder / r['file']).read_bytes()
            assert key not in found and hashlib.sha256(raw).hexdigest() == r['sha256'], r['file']
            may = folder == 'clown_fix' or bool(r.get('replaces')) or r['file'] == 'ElanvrOFB0351ToyKitea.jazz'
            found[key] = (raw, may, r['file'], r.get('replaces'))
    return found


def main():
    assert sha(BASE) == BASEHASH
    writer.BASE = BASE
    writer.VERSION = '0.40.10.0'
    dll, dllhash, stamp = writer.check_build()
    import verify_ticket_0_21_2 as regression
    assert stamp['inputs'] == regression.inputs(), 'Regression inputs changed after tests'
    import verify_text_catalog_03626 as catalog_check
    assert catalog_check.main() == 0, 'Localizable literal missing from the catalog'
    added = json.loads(ADDED.read_text(encoding='utf8'))
    assert len(added) == 38
    codes = {l['stbl']: l['locale'] for l in LOCALES}
    anchor = 0xFE8CDDF5933123A1  # private row of an existing catalog message: marks the 23 private tables
    base_index = read_index(BASE, raw_keys=True)
    extra, replaced = authored(), 0
    entries, script, tables, changed = [], 0, set(), {}
    for e in base_index:
        key = tuple(e[:3])
        if key[0] == S3SA:
            replacement = script_resource(dll)
            entries.append((key, replacement, len(replacement), 0x10000))
            script += 1
            continue
        raw = read_resource(BASE, e, raw_keys=True)
        if key in extra:
            new, may, name, old = extra.pop(key)
            assert may and (not old or hashlib.sha256(raw).hexdigest() == old), name
            changed[key] = new
            replaced += new != raw
            entries.append((key, new, len(new), 0x10000))
            continue
        if key[0] == STBL:
            table = read_table(raw)
            if anchor in table:
                locale = codes[key[2] >> 56]
                assert locale not in tables, locale
                tables.add(locale)
                before = dict(table)
                for m in added:
                    k = int(m['private_stbl_key'], 16)
                    assert k not in table, (locale, m['source'])
                    table[k] = m['values'][locale]
                raw = write_table(table)
                assert read_table(raw) == table and {k: v for k, v in read_table(raw).items() if k in before} == before
                changed[key] = raw
                entries.append((key, raw, len(raw), 0x10000))
                continue
        entries.append((key, raw, len(raw), e[6]))
    assert script == 1, script
    assert len(tables) == 23, sorted(tables)
    assert replaced == 13 and not any(v[3] for v in extra.values()), replaced
    for key, (new, may, name, old) in extra.items():
        changed[key] = new
        entries.append((key, new, len(new), 0x10000))
    R.mkdir(exist_ok=True, parents=True)
    out = R / (NAME + '.package')
    pending = out.with_suffix('.package.pending')
    assert not out.exists() and not pending.exists()
    write_package(entries, pending)
    back = read_index(pending, raw_keys=True)
    assert len(back) == len(base_index) + len(extra)
    index = {tuple(e[:3]): e for e in back}
    for key, raw in changed.items():
        assert read_resource(pending, index[key], raw_keys=True) == raw, 'changed read-back %016x' % key[2]
    for e in base_index:
        key = tuple(e[:3])
        if key[0] != S3SA and key not in changed:
            assert read_resource(pending, index[key], raw_keys=True) == read_resource(BASE, e, raw_keys=True), 'read-back %08x %016x' % (key[0], key[2])
    report = dict(status='PASS', version='0.40.10', package=NAME + '.package', package_sha256=sha(pending),
                  assembly='Elanvr_OpenForBusiness.dll', assembly_sha256=dllhash, assembly_version='0.40.10.0',
                  resources=len(back), replaced_resources=1 + 23 + replaced, added_resources=len(extra), stbl_rows_added=len(added) * 23, base=str(BASE), base_sha256=BASEHASH,
                  regression_suites=stamp['test_suites'], native_game_executed='this package not launched; lab builds of the same sources were played in a disposable save')
    pending.rename(out)
    dump(out.with_suffix('.manifest.json'), report)
    if DRY:
        print('DRY RUN PASS:', report['resources'])
        return
    S.mkdir(exist_ok=True, parents=True)
    for name in ['Elanvr_OpenForBusiness.dll', 'compile_manifest.json', 'ticket_0_21_2_tests.json', 'ticket_0_21_2_stamp.json']:
        shutil.copy2(B / 'build' / name, S / name)
    shutil.copy2(B / 'docs/ELANVR_0_40_10.md', R / 'LEEME.md')
    dump(S / 'delivery.json', report)
    print('PASS:', report['resources'], 'resources')
    print(report['package_sha256'])


if __name__ == '__main__':
    main()
