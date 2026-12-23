"""Replace S3SA and normalized awning models; preserve every other resource."""
import json
import shutil
import struct
import sys
from pathlib import Path
from prepare_awning_0271 import B, O, VERSION, sha
sys.path[:0] = [str(B), str(B / 'tools')]
from dbpf import read_index
from package_mod import script_resource
from package_awning_tool_0_22_0 import resource_sha


def main():
    manifest = json.loads((O / 'manifest.json').read_text())
    proof = json.loads((O / 'verification_stamp.json').read_text())
    assert proof['status'] == 'PASS' and proof['version'] == VERSION
    for path, digest in proof['sources'].items():
        assert sha(B / path) == digest, path
    for key, root in [('tools', B / 'tools'), ('tests', B / 'tests'), ('evidence', O)]:
        for path, digest in proof[key].items():
            assert sha(root / path) == digest, path
    assert set(proof['tools']) == {p.name for p in (B / 'tools').glob('*0271*') if p.is_file()}
    assert sha(B / 'docs/TOLDOS_0_27_1.md') == proof['documentation_sha256']
    assert sha(B / 'build/ticket_0_21_2_tests.json') == proof['regression_report_sha256']
    assert sha(B / 'build/ticket_0_21_2_stamp.json') == proof['regression_stamp_sha256']
    compiled = json.loads((B / 'build/compile_manifest.json').read_text())
    assert compiled['sources'] == proof['sources'] and compiled['version'] == VERSION + '.0'
    assert sha(B / 'build/Elanvr_OpenForBusiness.dll') == proof['assembly_sha256'] == compiled['assembly_sha256']
    previous = Path(manifest['baseline']['package'])
    assert sha(previous) == manifest['baseline']['sha256']
    index = read_index(previous)
    keys = {e[:3]: e for e in index}
    assert len(index) == len(keys) == 3942
    script_key, = [k for k in keys if k[0] == 0x073FAA07]
    after = O / 'after'
    after.mkdir(exist_ok=True)
    script = after / 'Script_0.27.1.bin'
    script.write_bytes(script_resource((B / 'build/Elanvr_OpenForBusiness.dll').read_bytes()))
    patches = {script_key: script}
    for row in manifest['resources']:
        key = row['type'], row['group'], row['instance']
        assert key in keys and sha(O / row['file']) == row['sha256']
        patches[key] = O / row['file']
    assert len(patches) == len(manifest['resources']) + 1
    assert 1 < len(patches) <= 235
    release = O / 'candidate'
    release.mkdir(exist_ok=True)
    output = release / 'Elanvr_OpenForBusiness_TS3.package'
    pending = output.with_suffix('.package.pending')
    assert not output.exists() and not pending.exists()
    entries = []
    with pending.open('wb') as dest, previous.open('rb') as source:
        dest.write(bytes(96))
        for entry in index:
            key = entry[:3]
            dest.write(bytes((-dest.tell()) % 4))
            offset = dest.tell()
            if key in patches:
                data = patches[key].read_bytes()
                dest.write(data)
                size = len(data)
            else:
                assert entry[4] == entry[5] and entry[6] == 0x10000
                size = entry[5]
                source.seek(entry[3])
                remaining = size
                while remaining:
                    data = source.read(min(remaining, 65536))
                    assert data
                    dest.write(data)
                    remaining -= len(data)
            entries.append(struct.pack('<8I', key[0], key[1], key[2] >> 32,
                key[2] & 0xFFFFFFFF, offset, size | 0x80000000, size, 0x10000))
        dest.write(bytes((-dest.tell()) % 4))
        position = dest.tell()
        raw = bytes(4) + b''.join(entries)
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
    assert len(updated) == 3942 and {e[:3] for e in updated} == set(keys)
    for entry in updated:
        key = entry[:3]
        digest = resource_sha(pending, entry)
        if key in patches:
            assert digest == sha(patches[key]) and digest != resource_sha(previous, keys[key])
        else:
            assert digest == resource_sha(previous, keys[key]), key
    pending.rename(output)
    rows = [dict(type=k[0], group=k[1], instance=k[2], file=p.relative_to(O).as_posix(),
                 sha256=sha(p), size=p.stat().st_size) for k, p in patches.items()]
    report = dict(version=VERSION, candidate=True, assembly_version=VERSION + '.0',
        package_sha256=sha(output), baseline_sha256=manifest['baseline']['sha256'],
        resources=3942, unchanged_resources=3942 - len(patches), changed_existing_resources=len(patches),
        new_resources=0, removed_resources=[], patches=rows, regression_suites=59,
        verification=proof, in_game_tested=False, saves_changed=False)
    (release / 'manifest.json').write_text(json.dumps(report, indent=2), encoding='utf8')
    for name in proof['evidence']:
        dest = release / 'evidence' / name
        dest.parent.mkdir(parents=True, exist_ok=True)
        shutil.copyfile(O / name, dest)
    for source, name in [(O / 'verification_stamp.json', 'verification_stamp.json'),
                         (B / 'build/compile_manifest.json', 'compile_manifest.json'),
                         (B / 'build/ticket_0_21_2_tests.json', 'regression_tests.json'),
                         (B / 'docs/TOLDOS_0_27_1.md', 'LEEME.md')]:
        shutil.copyfile(source, release / name)
    for name in ['Recoger_diagnostico.cmd', 'Recoger_diagnostico.ps1']:
        text = (O / 'baseline' / name).read_text(encoding='utf-8-sig')
        text = text.replace('0.27.0', VERSION).replace('awning_0_27_0', 'awning_orientation_0_27_1')
        (release / name).write_text(text, encoding='utf-8-sig')
    print(json.dumps({k: report[k] for k in ['version', 'package_sha256', 'resources',
                       'unchanged_resources', 'changed_existing_resources']}, indent=2))


if __name__ == '__main__':
    main()
