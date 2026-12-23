"""Freeze the installed 0.29.3 input without touching gameplay or shared tests."""
from pathlib import Path
import hashlib
import json
import shutil

B = Path(__file__).resolve().parents[1]
O = Path('D:/TS3_Modding_Build/OFB/attendance_0_29_4')
VERSION = '0.29.4'
ASSEMBLY_VERSION = VERSION + '.0'
BASELINE_VERSION = '0.29.3'
BASELINE_SHA256 = 'ff5458e52cdea0807bd82318f6cba15a9aab5c4c261ffb8f6c19251f4beffe69'
DOCUMENT = B / 'docs/ASISTENCIA_0_29_4.md'
PREVIOUS = Path('D:/TS3_Modding_Build/OFB/staff_0_29_3')


def sha(path):
    return hashlib.sha256(Path(path).read_bytes()).hexdigest()


def freeze(source, target, expected=None):
    source, target = Path(source), Path(target)
    digest = sha(source)
    if expected is not None:
        assert digest == expected, str(source)
    if target.exists():
        assert sha(target) == digest, 'Existing frozen input differs: ' + str(target)
    else:
        target.parent.mkdir(parents=True, exist_ok=True)
        shutil.copyfile(source, target)
    assert sha(target) == digest


def main():
    baseline = O / 'baseline'
    release = json.loads((baseline / 'current_release.json').read_text(encoding='utf8'))
    compiled = json.loads((baseline / 'compile_manifest.json').read_text(encoding='utf8'))
    assert release['version'] == BASELINE_VERSION and release['sha256'] == BASELINE_SHA256
    assert compiled['version'] == BASELINE_VERSION + '.0' and len(compiled['sources']) == 172
    frozen_package = baseline / 'Elanvr_OpenForBusiness_TS3.package'
    freeze(release['package'], frozen_package, BASELINE_SHA256)
    # Read the old frozen candidate, not the mutable working checkout.
    for name, digest in compiled['sources'].items():
        freeze(PREVIOUS / 'sources' / name, baseline / 'sources' / name, digest)
    freeze(PREVIOUS / 'research/native_log_contract.json', O / 'research/native_log_contract.json')
    manifest = dict(version=VERSION, candidate=True, baseline=dict(
        version=BASELINE_VERSION, package=str(frozen_package), sha256=BASELINE_SHA256), resources=[])
    output = O / 'manifest.json'
    if output.exists():
        current = json.loads(output.read_text(encoding='utf8'))
        assert current['version'] == VERSION and current['baseline'] == manifest['baseline']
    else:
        output.write_text(json.dumps(manifest, ensure_ascii=False, indent=2), encoding='utf8')
    print('0.29.4 baseline frozen: 172 sources and exact 0.29.3 package; no game files changed.')


if __name__ == '__main__':
    main()
