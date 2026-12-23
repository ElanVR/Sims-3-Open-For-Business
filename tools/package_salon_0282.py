"""Replace the script assembly and twenty corrected salon body clips in frozen 0.28.1."""
from pathlib import Path
import json
import shutil
import struct
import sys

from prepare_salon_0282 import B, O, sha
sys.path[:0] = [str(B), str(B / 'tools')]
from dbpf import read_index, read_resource
from package_mod import script_resource

def main():
    manifest = json.loads((O / 'manifest.json').read_text(encoding='utf8'))
    proof = json.loads((O / 'verification_stamp.json').read_text(encoding='utf8'))
    compiled = json.loads((B / 'build/compile_manifest.json').read_text(encoding='utf8'))
    assert proof['status'] == 'PASS' and proof['version'] == manifest['version'] == '0.28.2'
    assert compiled['version'] == '0.28.2.0' and compiled['sources'] == proof['sources']
    assert sha(B / 'build/Elanvr_OpenForBusiness.dll') == compiled['assembly_sha256'] == proof['assembly_sha256']
    for name, digest in proof['sources'].items():
        assert sha(B / name) == digest, name
    for name, digest in proof['evidence'].items():
        assert sha(O / name) == digest, name
    for name, digest in proof['tools'].items():
        assert sha(B / 'tools' / name) == digest, name
    for name, digest in proof['tests'].items():
        assert sha(B / 'tests' / name) == digest, name
    assert sha(B / 'docs/PELUQUERIA_0_28_2.md') == proof['documentation_sha256']
    assert sha(B / 'build/ticket_0_21_2_tests.json') == proof['regression_report_sha256']
    previous = Path(manifest['baseline']['package'])
    assert sha(previous) == manifest['baseline']['sha256']
    original = read_index(previous)
    assert len(original) == 4092
    key, = [e[:3] for e in original if e[0] == 0x073faa07]
    old = {e[:3]:e for e in original}
    clips = json.loads((O / 'animations/manifest.json').read_text(encoding='utf8'))
    assert clips['version'] == '0.28.2' and len(clips['resources']) == 20
    original_clips = json.loads(Path('D:/TS3_Modding_Build/OFB/salon_0_28_0/animations/manifest.json').read_text(encoding='utf8'))
    expected_body = {(r['type'],r['group'],r['instance']) for r in original_clips['clips'] if r.get('role') in ['x','y']}
    assert len(expected_body) == 20
    assert {(r['type'],r['group'],r['instance']) for r in clips['resources']} == expected_body
    replacements = {}
    patches = []
    for row in clips['resources']:
        tgi = row['type'], row['group'], row['instance']
        path = O / 'animations' / row['file']
        assert tgi in old and tgi[0] == 0x6b20c4f3 and sha(path) == row['sha256']
        assert path.read_bytes() != read_resource(previous, old[tgi])
        replacements[tgi] = path
        patches.append(dict(row, file=path.relative_to(O).as_posix(), size=path.stat().st_size))
    script = O / 'after/Script_0.28.2.bin'
    script.parent.mkdir(exist_ok=True)
    script.write_bytes(script_resource((B / 'build/Elanvr_OpenForBusiness.dll').read_bytes()))
    replacements[key] = script
    assert len(replacements) == 21
    target = O / 'candidate'
    target.mkdir(exist_ok=True)
    output = target / 'Elanvr_OpenForBusiness_TS3.package'
    pending = output.with_suffix('.package.pending')
    assert not output.exists() and not pending.exists()
    entries = []
    with pending.open('wb') as dest:
        dest.write(bytes(96))
        for entry in original:
            data = replacements[entry[:3]].read_bytes() if entry[:3] in replacements else read_resource(previous, entry)
            dest.write(bytes((-dest.tell()) % 4))
            offset = dest.tell()
            dest.write(data)
            entries.append((entry[:3], offset, len(data)))
        dest.write(bytes((-dest.tell()) % 4))
        position = dest.tell()
        raw = bytes(4) + b''.join(struct.pack('<8I', k[0], k[1], k[2] >> 32,
            k[2] & 0xffffffff, offset, size | 0x80000000, size, 0x10000) for k, offset, size in entries)
        dest.write(raw)
        header = bytearray(96)
        header[:4] = b'DBPF'
        struct.pack_into('<II', header, 4, 2, 0)
        struct.pack_into('<I', header, 36, len(entries))
        struct.pack_into('<I', header, 44, len(raw))
        struct.pack_into('<I', header, 60, 3)
        struct.pack_into('<I', header, 64, position)
        dest.seek(0)
        dest.write(header)
    updated = read_index(pending)
    assert len(updated) == len(original) and {e[:3] for e in updated} == {e[:3] for e in original}
    for before, after in zip(original, updated):
        assert before[:3] == after[:3]
        expected = replacements[before[:3]].read_bytes() if before[:3] in replacements else read_resource(previous, before)
        assert read_resource(pending, after) == expected, before[:3]
    pending.rename(output)
    patch = dict(type=key[0], group=key[1], instance=key[2], file=script.relative_to(O).as_posix(),
        sha256=sha(script), size=script.stat().st_size)
    report = dict(version='0.28.2', assembly_version='0.28.2.0', candidate=True,
        package_sha256=sha(output), baseline_sha256=manifest['baseline']['sha256'],
        resources=4092, unchanged_resources=4071, changed_existing_resources=21,
        new_resources=0, removed_resources=[], patches=[patch]+patches, regression_suites=proof['regression_suites'],
        verification=proof, in_game_tested=False, saves_changed=False)
    manifest['resources'] = [patch]+patches
    (O / 'manifest.json').write_text(json.dumps(manifest, indent=2), encoding='utf8')
    (target / 'manifest.json').write_text(json.dumps(report, indent=2), encoding='utf8')
    shutil.copyfile(O / 'verification_stamp.json', target / 'verification_stamp.json')
    shutil.copyfile(B / 'docs/PELUQUERIA_0_28_2.md', target / 'LEEME.md')
    for name in ['Recoger_diagnostico.cmd', 'Recoger_diagnostico.ps1']:
        text = (O / 'baseline' / name).read_text(encoding='utf-8-sig').replace('0.28.1', '0.28.2').replace('persistence_0_28_1', 'salon_alignment_0_28_2')
        (target / name).write_text(text, encoding='utf-8-sig')
    print(json.dumps({k:report[k] for k in ['version','resources','unchanged_resources','package_sha256']}, indent=2))

if __name__ == '__main__':
    main()
