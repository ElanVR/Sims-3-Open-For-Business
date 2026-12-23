"""0.39.1 on the EXACT 0.39.0 package (15/12/2026). User report: icons missing after the 0.39.0 rename.

Cause: some UI layouts store image keys as hexadecimal text. The 0.39.0 rename translated binary keys but left those
text keys pointing at the image keys from before the rename, which no longer exist, so:
- the awning tool button/thumbnail icons, the catalog badge (Icon24) and other panel icons did not show.
Fix here:
- every 16-digit hexadecimal token in a text resource that names no resource of the package, and whose rename
  (D:/TS3_Modding_Build/OFB/elanvr_0_39_0/mapping.json) names one, is replaced by that key (same letter case);
- the DLL is the newly compiled one (collection icon saved before 0.39.0 is now recognized and moved to the current
  icon; version 0.39.1).
Every other resource stays byte-identical. Checks: same resource count and keys; afterwards no text token anywhere
names a pre-rename key; gate stamp of this DLL.
Dry run: OFB_PACKAGE_OUT=<dir> packs and checks there, without docs, checkpoint or delivery files.
"""
from pathlib import Path
import sys, json, shutil, os, re, struct
B = Path(__file__).resolve().parents[1]
sys.path[:0] = [str(B), str(B / 'tools')]
import project
import package_workbenches_0350 as writer
from package_mod import script_resource
from dbpf import read_index, read_resource

S = Path('D:/TS3_Modding_Build/OFB/elanvr_0_39_1')
MAPPING = Path('D:/TS3_Modding_Build/OFB/elanvr_0_39_0/mapping.json')
R = Path(os.environ.get('OFB_PACKAGE_OUT') or 'D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.39.1')
DRY = bool(os.environ.get('OFB_PACKAGE_OUT'))
BASE = Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.39.0/Elanvr_OpenForBusiness_TS3.package')
BASEHASH = '98167001e8e344d70c2fb6185f99828acd565c864e72db9c4e7f320b7aac86ea'
NAME = 'Elanvr_OpenForBusiness_TS3'
S3SA = 0x073FAA07
HEX = re.compile(rb'(?i)(?<![0-9a-f])([0-9a-f]{16})(?![0-9a-f])')
TEXT_TYPES = {0x025C95B6, 0x0333406C}  # UI layout, XML


def sha(p):
    return writer.digest(Path(p))


def dump(p, d):
    p.parent.mkdir(exist_ok=True, parents=True)
    p.write_text(json.dumps(d, indent=2, ensure_ascii=False) + '\n', encoding='utf8')


def fix_text(raw, renamed, keys):
    fixes = []

    def sub(m):
        token = m.group(1)
        value = int(token, 16)
        new = renamed.get(value)
        if value in keys or new is None or new not in keys:
            return m.group(0)
        text = '%016x' % new if token == token.lower() else '%016X' % new
        fixes.append((token.decode(), text))
        return m.group(0).replace(token, text.encode())

    return HEX.sub(sub, raw), fixes


def stale_tokens(raw, renamed, keys):
    return [m.group(1) for m in HEX.finditer(raw) if int(m.group(1), 16) not in keys and
            renamed.get(int(m.group(1), 16)) in keys]


def main():
    assert sha(BASE) == BASEHASH
    writer.BASE = BASE
    writer.VERSION = '0.39.1.0'
    dll, dllhash, stamp = writer.check_build()
    import verify_ticket_0_21_2 as regression
    assert stamp['inputs'] == regression.inputs(), 'Regression inputs changed after tests'
    import verify_text_catalog_03626 as catalog_check
    assert catalog_check.main() == 0, 'Localizable literal missing from the catalog'
    renamed = {int(k): v for k, v in json.loads(MAPPING.read_text(encoding='utf8'))['h64'].items()}
    base_index = read_index(BASE, raw_keys=True)
    keys = {e[2] for e in base_index}
    entries, fixed, script = [], {}, 0
    with BASE.open('rb') as f:
        for kind, group, instance, offset, size, memory, flags in base_index:
            key = (kind, group, instance)
            if kind == S3SA:
                replacement = script_resource(dll)
                entries.append((key, replacement, len(replacement), 0x10000))
                script += 1
                continue
            if kind in TEXT_TYPES:
                raw = read_resource(BASE, (kind, group, instance, offset, size, memory, flags), raw_keys=True)
                out, fixes = fix_text(raw, renamed, keys)
                if fixes:
                    fixed['%08x:%08x:%016x' % key] = fixes
                    entries.append((key, out, len(out), 0x10000))
                    continue
            f.seek(offset)
            entries.append((key, f.read(size), memory, flags))
    assert script == 1
    R.mkdir(exist_ok=True, parents=True)
    out = R / (NAME + '.package')
    pending = out.with_suffix('.package.pending')
    assert not out.exists() and not pending.exists()
    write_package(entries, pending)
    back = read_index(pending, raw_keys=True)
    assert [e[:3] for e in back] == [e[:3] for e in base_index]
    for e in back:
        raw = read_resource(pending, e, raw_keys=True)
        left = stale_tokens(raw, renamed, keys)
        if left:
            raise SystemExit('stale key text left in %08x %016x: %s' % (e[0], e[2], left[:3]))
    report = dict(status='PASS', version='0.39.1', package=NAME + '.package', package_sha256=sha(pending),
                  assembly='Elanvr_OpenForBusiness.dll', assembly_sha256=dllhash, assembly_version='0.39.1.0',
                  resources=len(back), fixed_text_resources=len(fixed),
                  fixed_tokens=sum(len(v) for v in fixed.values()), fixes=fixed,
                  base=str(BASE), base_sha256=BASEHASH, regression_suites=stamp['test_suites'],
                  native_game_executed='not yet (bench pending)')
    pending.rename(out)
    dump(out.with_suffix('.manifest.json'), report)
    if DRY:
        print('DRY RUN PASS:', len(back), 'resources;', len(fixed), 'text resources fixed;', report['package_sha256'])
        return
    S.mkdir(exist_ok=True, parents=True)
    for name in ['Elanvr_OpenForBusiness.dll', 'compile_manifest.json', 'ticket_0_21_2_tests.json', 'ticket_0_21_2_stamp.json']:
        shutil.copy2(B / 'build' / name, S / name)
    shutil.copy2(B / 'docs/ELANVR_0_39_1.md', R / 'LEEME.md')
    dump(S / 'delivery.json', report)
    print('PASS:', len(back), 'resources;', len(fixed), 'text resources fixed;', report['fixed_tokens'], 'keys')
    print(report['package_sha256'])


def write_package(entries, dest):
    """entries: list of (key, raw, memory, flags) in order; raw is stored as given."""
    index = []
    with dest.open('xb') as out:
        out.write(bytes(96))
        for (kind, group, instance), raw, memory, flags in entries:
            out.write(bytes(-out.tell() % 4))
            offset = out.tell()
            out.write(raw)
            index.append(struct.pack('<8I', kind, group, instance >> 32, instance & 0xFFFFFFFF, offset,
                                     len(raw) | 0x80000000, memory, flags))
        out.write(bytes(-out.tell() % 4))
        start = out.tell()
        out.write(bytes(4))
        for row in index:
            out.write(row)
        header = bytearray(96)
        header[:4] = b'DBPF'
        struct.pack_into('<II', header, 4, 2, 0)
        for position, value in [(36, len(index)), (44, 4 + len(index) * 32), (60, 3), (64, start)]:
            struct.pack_into('<I', header, position, value)
        out.seek(0)
        out.write(header)


if __name__ == '__main__':
    main()
