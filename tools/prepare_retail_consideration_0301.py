"""Freeze installed 0.30.0 before the retail consideration correction."""
from pathlib import Path
import hashlib
import json
import shutil

B = Path(__file__).resolve().parents[1]
O = Path('D:/TS3_Modding_Build/OFB/retail_consideration_0_30_1')
PREVIOUS = Path('D:/TS3_Modding_Build/OFB/localization_0_30_0')
VERSION = '0.30.1'
ASSEMBLY_VERSION = VERSION + '.0'
BASELINE_VERSION = '0.30.0'
BASELINE_SHA256 = '96a585b83d338ecaa33439cbe4db7056de3178255cc40da429736dff75316993'
RESOURCE_COUNT = 4166
DOCUMENT = B / 'docs/EXAMEN_COMPRA_0_30_1.md'
INSTALLED = Path('D:/Sims 3 Saves/Los Sims 3/Mods/Packages/Elanvr_OpenForBusiness_TS3.package')


def sha(path):
    digest = hashlib.sha256()
    with Path(path).open('rb') as stream:
        for block in iter(lambda: stream.read(1024 * 1024), b''):
            digest.update(block)
    return digest.hexdigest()


def freeze(source, target, digest=None):
    source, target = Path(source), Path(target)
    digest = digest or sha(source)
    assert sha(source) == digest, source
    if target.exists():
        assert sha(target) == digest, target
    else:
        target.parent.mkdir(parents=True, exist_ok=True)
        shutil.copyfile(source, target)
    assert sha(target) == digest, target


def main():
    baseline = O / 'baseline'
    # The immutable installed snapshot is authoritative even if a new compile
    # has already replaced build/compile_manifest.json in the working tree.
    for name, source in [
        ('current_release.json', B / '.project/current_release.json'),
        ('current_resource_lock.json', B / '.project/current_resource_lock.json'),
        ('compile_manifest.json', PREVIOUS / 'compile_manifest.json'),
    ]:
        freeze(source, baseline / name)
    release = json.loads((baseline / 'current_release.json').read_text(encoding='utf8'))
    compiled = json.loads((baseline / 'compile_manifest.json').read_text(encoding='utf8'))
    lock = json.loads((baseline / 'current_resource_lock.json').read_text(encoding='utf8'))
    assert release['version'] == lock['version'] == BASELINE_VERSION
    assert release['sha256'] == lock['package_sha256'] == BASELINE_SHA256
    assert compiled['version'] == BASELINE_VERSION + '.0'
    assert len(lock['resources']) == RESOURCE_COUNT
    assert sha(INSTALLED) == BASELINE_SHA256, 'Installed release differs'
    freeze(release['package'], baseline / 'Elanvr_OpenForBusiness_TS3.package', BASELINE_SHA256)
    for name, digest in compiled['sources'].items():
        freeze(PREVIOUS / 'sources' / name, baseline / 'sources' / name, digest)
    localization = {}
    for source in sorted((PREVIOUS / 'localization_sources').rglob('*.json')):
        relative = source.relative_to(PREVIOUS / 'localization_sources').as_posix()
        digest = sha(source)
        assert sha(B / 'resources/localization' / relative) == digest, relative
        localization[relative] = digest
    assert localization, 'Missing frozen localization source evidence'
    target = baseline / 'localization_sources.json'
    serialized = json.dumps(localization, ensure_ascii=False, indent=2)
    if target.exists():
        assert json.loads(target.read_text(encoding='utf8')) == localization
    else:
        target.write_text(serialized, encoding='utf8')
    manifest = dict(version=VERSION, candidate=True, baseline=dict(
        version=BASELINE_VERSION, package=str(baseline / 'Elanvr_OpenForBusiness_TS3.package'),
        sha256=BASELINE_SHA256), resources=[])
    target = O / 'manifest.json'
    if target.exists():
        old = json.loads(target.read_text(encoding='utf8'))
        assert old['version'] == VERSION and old['baseline'] == manifest['baseline']
    else:
        target.write_text(json.dumps(manifest, indent=2), encoding='utf8')
    print('0.30.0 baseline frozen: %s sources, %s resources, localization unchanged.' %
          (len(compiled['sources']), RESOURCE_COUNT))


if __name__ == '__main__':
    main()
