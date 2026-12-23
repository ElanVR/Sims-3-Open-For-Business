"""Freeze 0.27.0 before correcting the modular awning coordinate frame."""
from pathlib import Path
import hashlib
import json
import shutil

B = Path(__file__).resolve().parents[1]
O = Path('D:/TS3_Modding_Build/OFB/awning_orientation_0_27_1')
VERSION = '0.27.1'


def sha(path):
    return hashlib.sha256(path.read_bytes()).hexdigest()


def main():
    current = json.loads((B / '.project/current_release.json').read_text())
    assert current['version'] == '0.27.0'
    assert current['sha256'] == '117dd9d2b2b5653420f56fa1c28c6b98e37ffa56a1fe72e7b1af3dc13560cbea'
    assert sha(Path(current['package'])) == current['sha256']
    baseline = O / 'baseline'
    baseline.mkdir(parents=True, exist_ok=False)
    for name in ['current_release.json', 'current_resource_lock.json', 'current_sources.json']:
        shutil.copyfile(B / '.project' / name, baseline / name)
    for name in ['compile_manifest.json', 'ticket_0_21_2_tests.json', 'ticket_0_21_2_stamp.json']:
        shutil.copyfile(B / 'build' / name, baseline / name)
    compiled = json.loads((baseline / 'compile_manifest.json').read_text())
    for name, digest in compiled['sources'].items():
        assert sha(B / name) == digest, name
        target = baseline / 'sources' / name
        target.parent.mkdir(parents=True, exist_ok=True)
        shutil.copyfile(B / name, target)
    for source in [*(B / 'tests').glob('*Awning*'), *(B / 'tests').glob('*awning*'),
                   *(B / 'ui/awning_tool/layouts').glob('*.xml')]:
        target = baseline / source.relative_to(B)
        target.parent.mkdir(parents=True, exist_ok=True)
        shutil.copyfile(source, target)
    for name in ['Recoger_diagnostico.cmd', 'Recoger_diagnostico.ps1']:
        source = Path(current['package']).parent / name
        if source.exists():
            shutil.copyfile(source, baseline / name)
    package = baseline / 'Elanvr_OpenForBusiness_TS3.package'
    shutil.copyfile(current['package'], package)
    assert sha(package) == current['sha256']
    current['package'] = str(package)
    (O / 'manifest.json').write_text(json.dumps(dict(
        version=VERSION, candidate=True, baseline=current, resources=[],
        native_build_layout_overwritten=False, in_game_tested=False), indent=2), encoding='utf8')
    print('0.27.0 baseline preserved: sources, tests, UI layouts and shipped package.')


if __name__ == '__main__':
    main()
