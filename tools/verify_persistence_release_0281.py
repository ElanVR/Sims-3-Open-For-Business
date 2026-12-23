"""Gate the persistence fix and the current full legacy regression result."""
import json
import re
import shutil
import subprocess
import sys
from prepare_persistence_0281 import B, O, sha

def run(path):
    result = subprocess.run([sys.executable, str(B / path)], cwd=B, capture_output=True, text=True)
    print(result.stdout, result.stderr, flush=True)
    assert result.returncode == 0, path

def main():
    compiled = json.loads((B / 'build/compile_manifest.json').read_text(encoding='utf8'))
    baseline = json.loads((O / 'baseline/compile_manifest.json').read_text(encoding='utf8'))
    assert compiled['version'] == '0.28.1.0'
    assert set(compiled['sources']) == set(baseline['sources'])
    changed = {p for p, digest in baseline['sources'].items() if compiled['sources'][p] != digest}
    assert changed == {'src\\Bootstrap.cs', 'src\\Market.cs'}, changed
    for path, digest in compiled['sources'].items():
        assert sha(B / path) == digest, path
    assert sha(B / 'build/Elanvr_OpenForBusiness.dll') == compiled['assembly_sha256']
    run('tools/verify_persistence_0281.py')
    run('tests/run_persistence_session_tests.py')
    import verify_ticket_0_21_2 as regression
    reports = json.loads((B / 'build/ticket_0_21_2_tests.json').read_text(encoding='utf8'))
    stamp = json.loads((B / 'build/ticket_0_21_2_stamp.json').read_text(encoding='utf8'))
    assert len(reports) == 59 and all(r['exit_code'] == 0 for r in reports)
    assert stamp['inputs'] == regression.inputs() and stamp['assembly_sha256'] == compiled['assembly_sha256']
    assert stamp['report_sha256'] == sha(B / 'build/ticket_0_21_2_tests.json')
    native = O / 'native_research'
    native.mkdir(exist_ok=True)
    for source in (B / 'research/persistence_0_28_1').iterdir():
        if source.suffix in ['.cs', '.json', '.md', '.py']:
            shutil.copyfile(source, native / source.name)
    persistence = json.loads((O / 'persistence_tests/persistence_tests.json').read_text(encoding='utf8'))
    recovery = json.loads((O / 'session_recovery/tests.json').read_text(encoding='utf8'))
    assert persistence['status'] == 'PASS' and persistence['baseline_negative_control_reproduced']
    assert recovery['passed'] and recovery['negative_control']['rejected']
    evidence = {}
    for folder in ['native_research', 'persistence_tests', 'session_recovery', 'save_evidence']:
        for path in (O / folder).rglob('*'):
            if path.is_file() and path.suffix in ['.json', '.cs', '.md', '.py', '.log', '.xml']:
                evidence[path.relative_to(O).as_posix()] = sha(path)
    proof = dict(status='PASS', version='0.28.1', sources=compiled['sources'],
        assembly_sha256=compiled['assembly_sha256'], changed_sources=sorted(changed),
        unchanged_sources=len(baseline['sources'])-len(changed), regression_suites=len(reports),
        regression_report_sha256=sha(B / 'build/ticket_0_21_2_tests.json'),
        regression_stamp_sha256=sha(B / 'build/ticket_0_21_2_stamp.json'),
        documentation_sha256=sha(B / 'docs/PERSISTENCIA_0_28_1.md'), evidence=evidence,
        tools={p.name:sha(p) for p in (B / 'tools').glob('*persistence*0281.py')},
        tests={p.name:sha(p) for p in (B / 'tests').glob('*ersistence*') if p.is_file()},
        persistence_checks=persistence['checks'], session_recovery_checks=int(re.search(r'checks=(\d+)', recovery['stdout'])[1]),
        negative_controls=True, fresh_processes=True, native_game_executed=False)
    for path, digest in compiled['sources'].items():
        assert sha(B / path) == digest, path
    (O / 'verification_stamp.json').write_text(json.dumps(proof, indent=2), encoding='utf8')
    print('Persistence 0.28.1 PASS: native root admission, fresh-process snapshots, legacy session recovery and 59 regression suites. Native game cycle pending.')

if __name__ == '__main__':
    main()
