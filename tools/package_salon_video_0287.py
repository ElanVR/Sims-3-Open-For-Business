"""Replace only the script assembly in the verified frozen 0.28.6 package."""
from pathlib import Path
import json
import shutil
import struct
import sys

from prepare_salon_video_0287 import B, O, sha, BASELINE_SHA256, diagnostic_sources
sys.path[:0] = [str(B), str(B / 'tools')]
from dbpf import read_index, read_resource
from package_mod import script_resource

def main():
    manifest = json.loads((O / 'manifest.json').read_text(encoding='utf8'))
    proof = json.loads((O / 'verification_stamp.json').read_text(encoding='utf8'))
    compiled = json.loads((B / 'build/compile_manifest.json').read_text(encoding='utf8'))
    assert proof['status'] == 'PASS' and proof['version'] == manifest['version'] == '0.28.7'
    assert compiled['version'] == '0.28.7.0' and compiled['sources'] == proof['sources']
    assert sha(B / 'build/Elanvr_OpenForBusiness.dll') == compiled['assembly_sha256'] == proof['assembly_sha256']
    for name, digest in proof['sources'].items():
        assert sha(B / name) == digest, name
    for name, digest in proof['evidence'].items():
        assert sha(O / name) == digest, name
    for name, digest in proof['auxiliary_inputs'].items():
        assert sha(Path(name)) == digest, name
    for name, digest in proof['tools'].items():
        assert sha(B / 'tools' / name) == digest, name
    for name, digest in proof['tests'].items():
        assert sha(B / 'tests' / name) == digest, name
    assert sha(B / 'docs/PELUQUERIA_0_28_7.md') == proof['documentation_sha256']
    assert sha(B / 'build/ticket_0_21_2_tests.json') == proof['regression_report_sha256']
    assert sha(B / 'build/ticket_0_21_2_stamp.json') == proof['regression_stamp_sha256']
    diagnostics = {name:path.read_text(encoding='utf-8-sig').replace('0.28.6', '0.28.7').replace('salon_interactions_0_28_6', 'salon_video_0_28_7') for name,path in diagnostic_sources().items()}
    previous = Path(manifest['baseline']['package'])
    assert sha(previous) == manifest['baseline']['sha256'] == BASELINE_SHA256
    original = read_index(previous)
    assert len(original) == 4161
    key, = [e[:3] for e in original if e[0] == 0x073faa07]
    script = O / 'after/Script_0.28.7.bin'
    script.parent.mkdir(exist_ok=True)
    script.write_bytes(script_resource((B / 'build/Elanvr_OpenForBusiness.dll').read_bytes()))
    target = O / 'candidate'
    target.mkdir(exist_ok=True)
    output = target / 'Elanvr_OpenForBusiness_TS3.package'
    pending = output.with_suffix('.package.pending')
    assert not output.exists() and not pending.exists()
    entries = []
    with pending.open('wb') as dest:
        dest.write(bytes(96))
        for entry in original:
            data = script.read_bytes() if entry[:3] == key else read_resource(previous, entry)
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
        expected = script.read_bytes() if before[:3] == key else read_resource(previous, before)
        assert read_resource(pending, after) == expected, before[:3]
    pending.rename(output)
    patch = dict(type=key[0], group=key[1], instance=key[2], file=script.relative_to(O).as_posix(),
        sha256=sha(script), size=script.stat().st_size)
    report = dict(version='0.28.7', assembly_version='0.28.7.0', candidate=True,
        package_sha256=sha(output), baseline_sha256=manifest['baseline']['sha256'],
        resources=4161, unchanged_resources=4160, changed_existing_resources=1,
        new_resources=0, removed_resources=[], patches=[patch], regression_suites=proof['regression_suites'],
        verification=proof, in_game_tested=False, saves_changed=False)
    manifest['resources'] = [patch]
    (O / 'manifest.json').write_text(json.dumps(manifest, indent=2), encoding='utf8')
    (target / 'manifest.json').write_text(json.dumps(report, indent=2), encoding='utf8')
    shutil.copyfile(O / 'verification_stamp.json', target / 'verification_stamp.json')
    shutil.copyfile(B / 'docs/PELUQUERIA_0_28_7.md', target / 'LEEME.md')
    for name, text in diagnostics.items():
        (target / name).write_text(text, encoding='utf-8-sig')
    print(json.dumps({k:report[k] for k in ['version','resources','unchanged_resources','package_sha256']}, indent=2))

if __name__ == '__main__':
    main()
