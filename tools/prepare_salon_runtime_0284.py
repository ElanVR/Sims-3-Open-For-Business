"""Freeze 0.28.1 before fixing the reported salon positioning and service loop."""
from pathlib import Path
import hashlib
import json
import shutil

B = Path(__file__).resolve().parents[1]
O = Path('D:/TS3_Modding_Build/OFB/salon_runtime_0_28_4')

def sha(path):
    return hashlib.sha256(Path(path).read_bytes()).hexdigest()

def main():
    current = json.loads((B / '.project/current_release.json').read_text(encoding='utf8'))
    assert current['version'] == '0.28.3'
    assert sha(current['package']) == current['sha256']
    baseline = O / 'baseline'
    baseline.mkdir(parents=True, exist_ok=False)
    for name in ['current_release.json', 'current_resource_lock.json', 'current_sources.json']:
        shutil.copyfile(B / '.project' / name, baseline / name)
    for name in ['compile_manifest.json', 'ticket_0_21_2_tests.json', 'ticket_0_21_2_stamp.json']:
        shutil.copyfile(B / 'build' / name, baseline / name)
    compiled = json.loads((baseline / 'compile_manifest.json').read_text(encoding='utf8'))
    for name, digest in compiled['sources'].items():
        assert sha(B / name) == digest, name
        target = baseline / 'sources' / name
        target.parent.mkdir(parents=True, exist_ok=True)
        shutil.copyfile(B / name, target)
    for name in ['Recoger_diagnostico.cmd', 'Recoger_diagnostico.ps1']:
        source = Path(current['package']).parent / name
        if source.exists():shutil.copyfile(source, baseline / name)
    package = baseline / 'Elanvr_OpenForBusiness_TS3.package'
    shutil.copyfile(current['package'], package)
    assert sha(package) == current['sha256']
    current['package'] = str(package)
    logs = O / 'original_logs'
    logs.mkdir(exist_ok=True)
    rows = []
    for source in Path('D:/Sims 3 Saves/Los Sims 3').glob('ScriptError*.xml'):
        
        if not (logs / source.name).exists():shutil.copyfile(source, logs / source.name)
        rows.append(dict(file=source.name, sha256=sha(source), size=source.stat().st_size))
    (logs / 'manifest.json').write_text(json.dumps(rows, indent=2), encoding='utf8')
    screenshot = Path('C:/Users/adaf2/AppData/Local/Temp/elanvr-clipboard-ffc06e80-0be4-4e13-9dce-8662833c8079.png')
    if screenshot.exists():shutil.copyfile(screenshot, O / 'reported_alignment.png')
    (O / 'manifest.json').write_text(json.dumps(dict(version='0.28.4', candidate=True,
        baseline=current, resources=[], in_game_tested=False, saves_changed=False), indent=2), encoding='utf8')
    print('0.28.2 baseline, logs and user screenshot preserved; saves unchanged.')

if __name__ == '__main__':main()
