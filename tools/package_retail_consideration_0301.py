"""Build/read back one DLL replacement over the frozen localized release."""
import json
import shutil
import struct
import sys
from pathlib import Path
from prepare_retail_consideration_0301 import (
    B, O, VERSION, ASSEMBLY_VERSION, BASELINE_SHA256, RESOURCE_COUNT, DOCUMENT, sha)
sys.path[:0] = [str(B), str(B / 'tools')]
from dbpf import read_index, read_resource
from package_mod import script_resource


def main():
    manifest = json.loads((O / 'manifest.json').read_text(encoding='utf8'))
    proof = json.loads((O / 'verification_stamp.json').read_text(encoding='utf8'))
    compiled = json.loads((B / 'build/compile_manifest.json').read_text(encoding='utf8'))
    assert proof['status'] == 'PASS' and manifest['version'] == proof['version'] == VERSION
    assert compiled['version'] == ASSEMBLY_VERSION and compiled['sources'] == proof['sources']
    assert sha(B / 'build/Elanvr_OpenForBusiness.dll') == compiled['assembly_sha256'] == proof['assembly_sha256']
    assert sha(O / 'after/Elanvr_OpenForBusiness.dll') == proof['assembly_sha256']
    for path, digest in proof['inputs'].items():
        assert sha(path) == digest, path
    for path, digest in proof['sources'].items():
        assert sha(B / path) == sha(O / 'sources' / path) == digest, path
    for path, digest in proof['localization_sources'].items():
        assert sha(B / 'resources/localization' / path) == digest, path
    baseline = Path(manifest['baseline']['package'])
    assert sha(baseline) == manifest['baseline']['sha256'] == BASELINE_SHA256
    original = read_index(baseline)
    assert len(original) == RESOURCE_COUNT
    script_key, = [entry[:3] for entry in original if entry[0] == 0x073faa07]
    assert sum(entry[0] == 0x220557da for entry in original) == 23
    script = O / ('after/Script_' + VERSION + '.bin')
    script.write_bytes(script_resource((O / 'after/Elanvr_OpenForBusiness.dll').read_bytes()))
    patch = dict(type=script_key[0], group=script_key[1], instance=script_key[2],
                 file=script.relative_to(O).as_posix(), sha256=sha(script), size=script.stat().st_size)
    replacement = script.read_bytes()
    target = O / 'candidate'
    target.mkdir(exist_ok=True)
    output = target / 'Elanvr_OpenForBusiness_TS3.package'
    pending = output.with_suffix('.package.pending')
    assert not output.exists() and not pending.exists(), 'Existing candidate must be reviewed before rebuilding'
    entries = []
    with pending.open('wb') as dest:
        dest.write(bytes(96))
        for entry in original:
            raw = replacement if entry[:3] == script_key else read_resource(baseline, entry)
            dest.write(bytes((-dest.tell()) % 4))
            offset = dest.tell()
            dest.write(raw)
            entries.append((entry[:3], offset, len(raw)))
        dest.write(bytes((-dest.tell()) % 4))
        position = dest.tell()
        raw = bytes(4) + b''.join(struct.pack('<8I', key[0], key[1], key[2] >> 32,
                         key[2] & 0xffffffff, offset, size | 0x80000000, size, 0x10000)
                         for key, offset, size in entries)
        dest.write(raw)
        header = bytearray(96)
        header[:4] = b'DBPF'
        struct.pack_into('<II', header, 4, 2, 0)
        for offset, value in [(36, len(entries)), (44, len(raw)), (60, 3), (64, position)]:
            struct.pack_into('<I', header, offset, value)
        dest.seek(0)
        dest.write(header)
    updated = read_index(pending)
    assert len(updated) == RESOURCE_COUNT
    assert [entry[:3] for entry in updated] == [entry[:3] for entry in original]
    changed, preserved_strings = [], []
    for old, new in zip(original, updated):
        before, after = read_resource(baseline, old), read_resource(pending, new)
        assert after == (replacement if old[:3] == script_key else before), old[:3]
        if after != before:
            changed.append(old[:3])
        if old[0] == 0x220557da:
            import hashlib
            preserved_strings.append(dict(type=old[0], group=old[1], instance=old[2],
                sha256=hashlib.sha256(after).hexdigest(), size=len(after)))
    assert changed == [script_key] and len(preserved_strings) == 23
    pending.rename(output)
    report = dict(version=VERSION, assembly_version=ASSEMBLY_VERSION, candidate=True,
                  package_sha256=sha(output), baseline_sha256=BASELINE_SHA256,
                  resources=RESOURCE_COUNT, unchanged_resources=RESOURCE_COUNT - 1,
                  changed_existing_resources=1, new_resources=0, removed_resources=[],
                  patches=[patch], preserved_locale_tables=preserved_strings,
                  regression_suites=59, verification=proof, in_game_tested=False, saves_changed=False)
    manifest['resources'] = [patch]
    (O / 'manifest.json').write_text(json.dumps(manifest, ensure_ascii=False, indent=2), encoding='utf8')
    (target / 'manifest.json').write_text(json.dumps(report, ensure_ascii=False, indent=2), encoding='utf8')
    shutil.copyfile(O / 'verification_stamp.json', target / 'verification_stamp.json')
    shutil.copyfile(DOCUMENT, target / 'LEEME.md')
    print(json.dumps({k: report[k] for k in ('version', 'resources', 'unchanged_resources',
                                           'changed_existing_resources', 'package_sha256')}, indent=2))


if __name__ == '__main__':
    main()
