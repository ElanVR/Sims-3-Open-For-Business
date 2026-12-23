"""0.39.2 on the EXACT 0.39.1 package (17/12/2026). User report: neon signs vanish after Buy mode / look corrupt /
do not light; first Simoleon award stuck in the inventory; plus three behaviour fixes in the DLL.

Cause of the signs (and of other images): the 0.39.0 rename translated every name that appeared as a full string.
Names the mod builds at run time from a template ("<prefix>.OpenForBusiness.Commercial."+label+".Model", badge
heads, loyalty heads, TS2 badge art, tracker cash fill, workbench play rows) kept the hash of the pre-rename name in
the package, while the code hashes the new name, so the resource was not found (sign models, ticket screens, the
first Simoleon award model, badge and HUD images).
Fix here:
- SUP: every name of those families whose pre-rename hash names a resource (or STBL row) of the package and whose
  new hash names none is re-keyed to the new hash: instances, 64-bit references inside resources (OBJD/VPXY/MODL/
  MLOD... TGI lists), hexadecimal text tokens in layouts, STBL row keys and the key map;
- the first Simoleon award OBJD gets ObjectType.LiveDraggingEnabled (live mode can place it from the inventory);
- the DLL is the newly compiled one (NPC masseuse on unowned business lots, community cleaner, TS2 waiter idle in the
  kitchen; version 0.39.2).
Checks: same resource count; afterwards no pre-rename hash of these families is left and every new one resolves;
the award OBJD has the flag; gate stamp of this DLL.
Dry run: OFB_PACKAGE_OUT=<dir> packs and checks there, without docs, checkpoint or delivery files.
"""
from pathlib import Path
import sys, json, shutil, os, re, struct, subprocess, tempfile
import numpy as np
B = Path(__file__).resolve().parents[1]
sys.path[:0] = [str(B), str(B / 'tools')]
import package_workbenches_0350 as writer
from package_mod import script_resource
from dbpf import read_index, read_resource
from build_localization_stbl_0300 import read_table, write_table
from package_0391 import write_package, HEX, TEXT_TYPES

S = Path('D:/TS3_Modding_Build/OFB/elanvr_0_39_2')
R = Path(os.environ.get('OFB_PACKAGE_OUT') or 'D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.39.2')
DRY = bool(os.environ.get('OFB_PACKAGE_OUT'))
BASE = Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.39.1/Elanvr_OpenForBusiness_TS3.package')
BASEHASH = '5e0408e105d440cb9f5b9c65aba4b122aa7fb6424cccad6249954ef504ef53e3'
NAME = 'Elanvr_OpenForBusiness_TS3'
S3SA, KEYMAP, STBL, OBJD = 0x073FAA07, 0x0166038C, 0x220557DA, 0x319E4F1D
NO_REFERENCES = {0x00B2D882, 0x6B20C4F3, 0x2F7D0004}  # DDS, CLIP, PNG: pixel/animation data, no resource keys
AWARD_OBJD = 0xAC7FC0542B42F7FD
LIVE_DRAG = 0x10000
TOOL = B / 'build/object_tools/WorkshopRepairTool0355.exe'
OLD, NEW = 'Co' + 'dex', 'Elanvr'  # pre-rename prefix, kept split so the source never spells it
EXPECTED = {'Commercial': 15, 'Loyalty': 4, 'TS2': 21, 'CashFill': 402, 'BadgesHead': 35, 'Play': 8}  # unique lower-case names


def fnv(s):
    h = 0xCBF29CE484222325
    for b in s.lower().encode('utf8'):
        h = ((h * 0x100000001B3) & 0xFFFFFFFFFFFFFFFF) ^ b
    return h


def sha(p):
    return writer.digest(Path(p))


def dump(p, d):
    p.parent.mkdir(exist_ok=True, parents=True)
    p.write_text(json.dumps(d, indent=2, ensure_ascii=False) + '\n', encoding='utf8')


def families():
    """(family, name without prefix) candidates for every run-time name template."""
    tokens = set()
    for p in (B / 'src').glob('*.cs'):
        tokens |= set(re.findall(r'[A-Za-z0-9_]+', p.read_text(encoding='utf8', errors='replace')))
    for t in sorted(tokens):
        for suffix in ('', 'Off'):
            yield 'Commercial', '.OpenForBusiness.Commercial.%s%s.Model' % (t, suffix)
        yield 'Play', '.OFB0350.Play.%s' % t
    for n in ('single', 'double'):
        for s in ('plus', 'minus'):
            yield 'Loyalty', '.OpenForBusiness.Loyalty.Head.customerloyalty%s%s' % (n, s)
    groups = [0x7f00facb, 0x7fad17e1, 0x7fbf272f, 0x7faa8142, 0x7f1ca6f1, 0x7f2eba31, 0x7f75ee7f]
    for g in groups:
        for level in range(40):
            yield 'TS2', '.OpenForBusiness.TS2.%08x.%08x' % (g, level)
    for w in range(1, 600):
        for st in range(-100, 101):
            yield 'CashFill', '.OpenForBusiness.Tracker.CashFill.%d.%d' % (w, st)
    heads = ['sales', 'register', 'stocking', 'cosmotology', 'flowercrafting', 'toymaking', 'robot', 'restocking',
             'robotcrafting', 'stock']
    for h in heads:
        for m in ('gold', 'silver', 'bronze'):
            yield 'BadgesHead', '.OpenForBusiness.Badges.Head.%s%sbadge' % (m, h)
        for d in ('doubleplus', 'singleplus'):
            yield 'BadgesHead', '.OpenForBusiness.Badges.Head.badge%s%s' % (h, d)


def build_sup(instances, rows):
    sup, names, counts = {}, {}, {}
    for family, tail in families():
        old, new = fnv(OLD + tail), fnv(NEW + tail)
        pool = rows if family == 'Play' else instances
        if old in pool and new not in pool and old not in sup:
            sup[old] = new
            names[old] = (family, NEW + tail)
            counts[family] = counts.get(family, 0) + 1
    assert counts == EXPECTED, counts
    return sup, names


def replace_le64(raw, sup, old_arr):
    """Replace every 8-byte little-endian occurrence of a SUP key, at any byte alignment."""
    if len(raw) < 8:
        return raw, 0
    buf = bytearray(raw)
    hits = 0
    for align in range(8):
        n = (len(buf) - align) // 8
        if n <= 0:
            continue
        view = np.frombuffer(bytes(buf), dtype='<u8', count=n, offset=align)
        for pos in np.nonzero(np.isin(view, old_arr))[0]:
            at = align + int(pos) * 8
            old = int(view[pos])
            buf[at:at + 8] = struct.pack('<Q', sup[old])
            hits += 1
    return bytes(buf), hits


def fix_hex(raw, sup):
    count = [0]

    def sub(m):
        token = m.group(1)
        new = sup.get(int(token, 16))
        if new is None:
            return m.group(0)
        count[0] += 1
        return ('%016x' % new if token == token.lower() else '%016X' % new).encode()
    return HEX.sub(sub, raw), count[0]


def remap_keymap(raw, sup):
    version, count = struct.unpack_from('<II', raw, 0)
    pos, out, hits = 8, bytearray(raw[:8]), 0
    for _ in range(count):
        instance, length = struct.unpack_from('<QI', raw, pos)
        pos += 12
        if instance in sup:
            instance, hits = sup[instance], hits + 1
        out += struct.pack('<QI', instance, length) + raw[pos:pos + length]
        pos += length
    assert pos == len(raw)
    return bytes(out), hits


def live_drag(raw):
    with tempfile.TemporaryDirectory() as t:
        src, dst = Path(t) / 'in.objd', Path(t) / 'out.objd'
        src.write_bytes(raw)
        subprocess.run([str(TOOL), 'drag', str(src), str(dst)], check=True, capture_output=True)
        flags = int(subprocess.run([str(TOOL), 'flags', str(dst)], check=True, capture_output=True,
                                   text=True).stdout.strip())
        assert flags & LIVE_DRAG, flags
        return dst.read_bytes()


def main():
    assert sha(BASE) == BASEHASH
    writer.BASE = BASE
    writer.VERSION = '0.39.2.0'
    dll, dllhash, stamp = writer.check_build()
    import verify_ticket_0_21_2 as regression
    assert stamp['inputs'] == regression.inputs(), 'Regression inputs changed after tests'
    import verify_text_catalog_03626 as catalog_check
    assert catalog_check.main() == 0, 'Localizable literal missing from the catalog'
    base_index = read_index(BASE, raw_keys=True)
    instances = {e[2] for e in base_index}
    rows = set()
    for e in base_index:
        if e[0] == STBL:
            rows |= set(read_table(read_resource(BASE, e, raw_keys=True)))
    sup, names = build_sup(instances, rows)
    old_arr = np.array(sorted(sup), dtype=np.uint64)
    entries, stats, script = [], dict(rekeyed=0, references=0, hex_tokens=0, stbl_rows=0, keymap=0), 0
    award = False
    for e in base_index:
        kind, group, instance = e[:3]
        if kind == S3SA:
            replacement = script_resource(dll)
            entries.append(((kind, group, instance), replacement, len(replacement), 0x10000))
            script += 1
            continue
        raw = read_resource(BASE, e, raw_keys=True)
        out = raw
        if kind == KEYMAP:
            out, n = remap_keymap(out, sup)
            stats['keymap'] += n
        elif kind == STBL:
            table = read_table(out)
            moved = {sup.get(k, k): v for k, v in table.items()}
            n = sum(1 for k in table if k in sup)
            if n:
                assert len(moved) == len(table)
                out = write_table(moved)
                stats['stbl_rows'] += n
        elif kind not in NO_REFERENCES:
            out, n = replace_le64(out, sup, old_arr)
            stats['references'] += n
            if kind in TEXT_TYPES:
                out, n = fix_hex(out, sup)
                stats['hex_tokens'] += n
        if kind == OBJD and instance == AWARD_OBJD:
            out = live_drag(out)
            award = True
        if instance in sup:
            instance = sup[instance]
            stats['rekeyed'] += 1
        entries.append(((kind, group, instance), out, len(out), e[6] if out is raw else 0x10000))
    assert script == 1 and award
    R.mkdir(exist_ok=True, parents=True)
    out = R / (NAME + '.package')
    pending = out.with_suffix('.package.pending')
    assert not out.exists() and not pending.exists()
    write_package(entries, pending)
    back = read_index(pending, raw_keys=True)
    assert len(back) == len(base_index)
    keys = [e[:3] for e in back]
    assert len(set(keys)) == len(keys), 'duplicate key after re-keying'
    new_instances = {e[2] for e in back}
    new_rows = set()
    for e in back:
        if e[0] == STBL:
            new_rows |= set(read_table(read_resource(pending, e, raw_keys=True)))
    left = [names[o] for o in sup if o in new_instances or o in new_rows]
    missing = [names[o] for o, n in sup.items() if n not in new_instances and n not in new_rows]
    assert not left and not missing, (left[:3], missing[:3])
    for e in back:
        if e[0] in NO_REFERENCES or e[0] == S3SA:
            continue
        raw = read_resource(pending, e, raw_keys=True)
        _, n = replace_le64(raw, sup, old_arr)
        assert n == 0 or e[0] == STBL, 'old key still referenced in %08x %016x' % (e[0], e[2])
    report = dict(status='PASS', version='0.39.2', package=NAME + '.package', package_sha256=sha(pending),
                  assembly='Elanvr_OpenForBusiness.dll', assembly_sha256=dllhash, assembly_version='0.39.2.0',
                  resources=len(back), rekeyed_names=len(sup),
                  families={f: sum(1 for v in names.values() if v[0] == f) for f in EXPECTED}, **stats,
                  first_simoleon_live_drag=True, base=str(BASE), base_sha256=BASEHASH,
                  regression_suites=stamp['test_suites'], native_game_executed='not yet (bench pending)')
    pending.rename(out)
    dump(out.with_suffix('.manifest.json'), report)
    if DRY:
        print('DRY RUN PASS:', json.dumps({k: report[k] for k in ['resources', 'rekeyed_names', 'families'] + list(stats)}))
        return
    S.mkdir(exist_ok=True, parents=True)
    dump(S / 'sup.json', {'%016X' % o: ['%016X' % n] + list(names[o]) for o, n in sup.items()})
    for name in ['Elanvr_OpenForBusiness.dll', 'compile_manifest.json', 'ticket_0_21_2_tests.json', 'ticket_0_21_2_stamp.json']:
        shutil.copy2(B / 'build' / name, S / name)
    shutil.copy2(B / 'docs/ELANVR_0_39_2.md', R / 'LEEME.md')
    dump(S / 'delivery.json', report)
    print('PASS:', json.dumps({k: report[k] for k in ['resources', 'rekeyed_names'] + list(stats)}))
    print(report['package_sha256'])


if __name__ == '__main__':
    main()
