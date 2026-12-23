"""Add private salon resources and replace only S3SA in the frozen 0.27.1 package."""
from pathlib import Path
import hashlib
import json
import shutil
import struct
import sys

B = Path(__file__).resolve().parents[1]
O = Path('D:/TS3_Modding_Build/OFB/salon_0_28_0')
sys.path[:0] = [str(B), str(B / 'tools')]
from dbpf import read_index
from package_mod import script_resource, string_table, fnv
from package_awning_tool_0_22_0 import resource_sha

def sha(path):
    return hashlib.sha256(Path(path).read_bytes()).hexdigest()

def collect():
    manifest = json.loads((O / 'manifest.json').read_text())
    previous = Path(manifest['baseline']['package'])
    assert sha(previous) == manifest['baseline']['sha256']
    original = {e[:3]: e for e in read_index(previous)}
    assert len(original) == 3942
    additions = []
    for folder in ['objects', 'animations']:
        source = json.loads((O / folder / 'manifest.json').read_text())
        assert source['version'] == '0.28.0'
        for row in source['resources']:
            path = O / folder / row['file']
            assert sha(path) == row['sha256'], str(path)
            key = row['type'], row['group'], row['instance']
            assert key not in original, key
            additions.append(dict(row, file=folder + '/' + row['file'], size=path.stat().st_size))
    strings = json.loads((O / 'objects/manifest.json').read_text())['strings']
    text = O / 'localization'
    text.mkdir(exist_ok=True)
    instance = fnv('Elanvr.OpenForBusiness.Salon.Strings.0.28.0') & 0x00ffffffffffffff
    for language in [0, 0x13, 0x14]:
        file = text / (str(language) + '.stbl')
        file.write_bytes(string_table(strings))
        additions.append(dict(type=0x220557da, group=0, instance=(language << 56) | instance,
            file=file.relative_to(O).as_posix(), size=file.stat().st_size, sha256=sha(file), label='SalonLocalization'))
    keys = [(r['type'], r['group'], r['instance']) for r in additions]
    assert len(keys) == len(set(keys))
    manifest['resources'] = additions
    (O / 'manifest.json').write_text(json.dumps(manifest, indent=2), encoding='utf8')
    return manifest

def main():
    manifest = collect()
    proof = json.loads((O / 'verification_stamp.json').read_text())
    assert proof['status'] == 'PASS' and proof['version'] == '0.28.0'
    compiled = json.loads((B / 'build/compile_manifest.json').read_text())
    assert compiled['sources'] == proof['sources'] and compiled['version'] == '0.28.0.0'
    assert sha(B / 'build/Elanvr_OpenForBusiness.dll') == compiled['assembly_sha256'] == proof['assembly_sha256']
    for path, digest in proof['sources'].items():
        assert sha(B / path) == digest, path
    for path, digest in proof['evidence'].items():
        assert sha(O / path) == digest, path
    for name, digest in proof['tools'].items():
        assert sha(B / 'tools' / name) == digest, name
    for name, digest in proof['tests'].items():
        assert sha(B / 'tests' / name) == digest, name
    assert sha(B / 'docs/PELUQUERIA_0_28_0.md') == proof['documentation_sha256']
    assert sha(O / 'manifest.json') == proof['manifest_sha256']
    assert sha(B / 'build/ticket_0_21_2_tests.json') == proof['regression_report_sha256']
    previous = Path(manifest['baseline']['package'])
    index = read_index(previous)
    original = {e[:3]: e for e in index}
    key, = [k for k in original if k[0] == 0x073faa07]
    target = O / 'candidate'
    target.mkdir(exist_ok=True)
    script = O / 'after/Script_0.28.0.bin'
    script.parent.mkdir(exist_ok=True)
    script.write_bytes(script_resource((B / 'build/Elanvr_OpenForBusiness.dll').read_bytes()))
    replacements = {key: script}
    additions = {(r['type'], r['group'], r['instance']): O / r['file'] for r in manifest['resources']}
    output = target / 'Elanvr_OpenForBusiness_TS3.package'
    pending = output.with_suffix('.package.pending')
    assert not output.exists() and not pending.exists()
    entries = []
    with pending.open('wb') as dest, previous.open('rb') as source:
        dest.write(bytes(96))
        for entry in index:
            tgi = entry[:3]
            dest.write(bytes((-dest.tell()) % 4))
            offset = dest.tell()
            if tgi in replacements:
                data = replacements[tgi].read_bytes()
            else:
                assert entry[4] == entry[5] and entry[6] == 0x10000
                source.seek(entry[3])
                data = source.read(entry[5])
                assert len(data) == entry[5]
            dest.write(data)
            entries.append((tgi, offset, len(data)))
        for tgi, path in sorted(additions.items()):
            assert tgi not in original
            data = path.read_bytes()
            dest.write(bytes((-dest.tell()) % 4))
            offset = dest.tell()
            dest.write(data)
            entries.append((tgi, offset, len(data)))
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
    assert len(updated) == len(original) + len(additions)
    assert {e[:3] for e in updated} == set(original) | set(additions)
    for entry in updated:
        tgi = entry[:3]
        digest = resource_sha(pending, entry)
        expected = replacements.get(tgi, additions.get(tgi))
        assert digest == (sha(expected) if expected else resource_sha(previous, original[tgi])), tgi
    pending.rename(output)
    rows = [dict(type=k[0], group=k[1], instance=k[2], file=p.relative_to(O).as_posix(),
        sha256=sha(p), size=p.stat().st_size) for k,p in replacements.items()]
    report = dict(version='0.28.0', assembly_version='0.28.0.0', candidate=True,
        package_sha256=sha(output), baseline_sha256=manifest['baseline']['sha256'],
        resources=len(updated), unchanged_resources=len(original)-1, changed_existing_resources=1,
        new_resources=len(additions), removed_resources=[], patches=rows + manifest['resources'],
        regression_suites=proof['regression_suites'], verification=proof,
        in_game_tested=False, saves_changed=False)
    (target / 'manifest.json').write_text(json.dumps(report, indent=2), encoding='utf8')
    for name in proof['evidence']:
        dest = target / 'evidence' / name
        dest.parent.mkdir(parents=True, exist_ok=True)
        shutil.copyfile(O / name, dest)
    for source, name in [(O / 'verification_stamp.json','verification_stamp.json'),
                          (B / 'docs/PELUQUERIA_0_28_0.md','LEEME.md')]:
        shutil.copyfile(source, target / name)
    for name in ['Recoger_diagnostico.cmd','Recoger_diagnostico.ps1']:
        text = (O / 'baseline' / name).read_text(encoding='utf-8-sig').replace('0.27.1','0.28.0').replace('awning_orientation_0_27_1','salon_0_28_0')
        (target / name).write_text(text,encoding='utf-8-sig')
    print(json.dumps({k:report[k] for k in ['version','resources','new_resources','unchanged_resources','package_sha256']},indent=2))

if __name__ == '__main__':
    main()
