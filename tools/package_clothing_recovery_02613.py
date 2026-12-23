"""Replace S3SA only after the fresh carry gate; retain 3941 accepted resources."""
from pathlib import Path
import json
import shutil
import struct
import sys
from prepare_clothing_recovery_02613 import B, O, sha

sys.path[:0] = [str(B), str(B / 'tools')]
from dbpf import read_index
from package_mod import script_resource
from package_awning_tool_0_22_0 import resource_sha

VERSION = '0.26.13'
BASELINE_SHA = '92897c8cfae4952df6f5d8c3e06717c5dee0ce5ce8b01d1ab015f117bf035fd2'


def main():
    stage = json.loads((O / 'manifest.json').read_text())
    proof = json.loads((O / 'verification_stamp.json').read_text())
    assert proof['status'] == 'PASS' and proof['version'] == VERSION
    previous = Path(stage['baseline']['package'])
    assert sha(previous) == stage['baseline']['sha256'] == BASELINE_SHA
    for path, digest in proof['sources'].items():
        assert sha(B / path) == digest, path
    for path, digest in proof['tool_sources'].items():
        assert sha(B / 'tools' / path) == digest, path
    assert set(proof['tool_sources']) == {p.name for p in (B / 'tools').glob('*02613*') if p.is_file()}
    for path, digest in proof['evidence'].items():
        assert sha(O / path) == digest, path
    for folder, field in [('awning_regression', 'awning_evidence'),
                           ('wardrobe_regression', 'wardrobe_evidence')]:
        for path, digest in proof[field].items():
            assert sha(O / folder / path) == digest, path
    for path, digest in proof['flow_test_sources'].items():
        assert sha(B / 'tests' / path) == digest, path
    for path, digest in proof['doc_sources'].items():
        assert sha(B / 'docs' / path) == digest, path
    assert proof['accepted_renderer_unchanged'] and proof['accepted_body_handoff_unchanged']
    for name in ['ClothingSimPreview.cs', 'ClothingAnimationHandoff.cs']:
        assert sha(B / 'src' / name) == sha(O / 'baseline/sources/src' / name), name
    assert proof['regression_suites'] == 59
    assert proof['regression_report_sha256'] == sha(B / 'build/ticket_0_21_2_tests.json')
    assert proof['regression_stamp_sha256'] == sha(B / 'build/ticket_0_21_2_stamp.json')
    assert proof['native_lifecycle_sha256'] == sha(B / 'build/clothing_native_lifecycle_audit.json')
    compiled = json.loads((B / 'build/compile_manifest.json').read_text())
    assert compiled['version'] == VERSION + '.0' and compiled['sources'] == proof['sources']
    dll = B / 'build/Elanvr_OpenForBusiness.dll'
    assert sha(dll) == proof['assembly_sha256'] == compiled['assembly_sha256']
    index = read_index(previous)
    keys = {entry[:3]: entry for entry in index}
    assert len(index) == len(keys) == 3942
    scripts = [key for key in keys if key[0] == 0x073FAA07]
    assert len(scripts) == 1
    script_key = scripts[0]
    after = O / 'after'
    after.mkdir(exist_ok=True)
    script = after / 'Elanvr_OpenForBusiness.S3SA'
    script.write_bytes(script_resource(dll.read_bytes()))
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
            if key == script_key:
                data = script.read_bytes()
                dest.write(data)
                size = len(data)
            else:
                assert entry[4] == entry[5] and entry[6] == 0x10000
                size = entry[5]
                remaining = size
                source.seek(entry[3])
                while remaining:
                    data = source.read(min(remaining, 65536))
                    assert data
                    dest.write(data)
                    remaining -= len(data)
            entries.append(struct.pack('<8I', key[0], key[1], key[2] >> 32,
                                       key[2] & 0xFFFFFFFF, offset,
                                       size | 0x80000000, size, 0x10000))
        dest.write(bytes((-dest.tell()) % 4))
        position = dest.tell()
        raw_index = bytes(4) + b''.join(entries)
        dest.write(raw_index)
        header = bytearray(96)
        header[:4] = b'DBPF'
        struct.pack_into('<II', header, 4, 2, 0)
        struct.pack_into('<I', header, 36, len(entries))
        struct.pack_into('<I', header, 44, len(raw_index))
        struct.pack_into('<I', header, 60, 3)
        struct.pack_into('<I', header, 64, position)
        dest.seek(0)
        dest.write(header)
    updated = read_index(pending)
    assert len(updated) == 3942 and {entry[:3] for entry in updated} == set(keys)
    unchanged = 0
    for entry in updated:
        key = entry[:3]
        if key == script_key:
            assert resource_sha(pending, entry) == sha(script)
            assert resource_sha(pending, entry) != resource_sha(previous, keys[key])
        else:
            assert resource_sha(pending, entry) == resource_sha(previous, keys[key]), key
            unchanged += 1
    assert unchanged == 3941
    pending.rename(output)
    report = dict(
        version=VERSION, candidate=True, package_sha256=sha(output),
        baseline_sha256=BASELINE_SHA, resources=3942, unchanged_resources=unchanged,
        changed_existing_resources=1, new_resources=0, removed_resources=[],
        assembly_version=VERSION + '.0', verification=proof, regression_suites=59,
        script_resource=dict(type=script_key[0], group=script_key[1], instance=script_key[2],
                             file='after/' + script.name, sha256=sha(script)),
        in_game_tested=False, saves_changed=False)
    (release / 'manifest.json').write_text(json.dumps(report, indent=2), encoding='utf8')
    for name in ['carry_flow_tests.json', 'verification_stamp.json']:
        shutil.copyfile(O / name, release / name)
    for name in proof['evidence']:
        archived = release / 'evidence' / name
        archived.parent.mkdir(parents=True, exist_ok=True)
        shutil.copyfile(O / name, archived)
    shutil.copyfile(B / 'build/ticket_0_21_2_tests.json', release / 'regression_tests.json')
    shutil.copyfile(B / 'build/compile_manifest.json', release / 'compile_manifest.json')
    shutil.copyfile(B / 'docs/RECUPERACION_TRANSPORTE_0_26_13.md', release / 'LEEME.md')
    for name in ['Recoger_diagnostico.cmd', 'Recoger_diagnostico.ps1']:
        source = O / 'baseline' / name
        assert source.is_file(), source
        text = source.read_text(encoding='utf-8-sig')
        text = text.replace('0.26.12', VERSION).replace('clothing_grip_0_26_12', 'clothing_recovery_0_26_13')
        (release / name).write_text(text, encoding='utf-8-sig')
    print(json.dumps({key: report[key] for key in ['version', 'package_sha256', 'resources',
                                                 'unchanged_resources', 'changed_existing_resources']}, indent=2))


if __name__ == '__main__':
    main()
