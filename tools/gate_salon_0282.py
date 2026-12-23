"""Freeze verified root corrections, retry tests and the full regression result."""
from pathlib import Path
import json
from prepare_salon_0282 import B, O, sha

def checked_inputs(report):
    for field in ['inputs', 'sources']:
        for name, digest in report.get(field, {}).items():
            assert sha(Path(name)) == digest, name

def main():
    compiled = json.loads((B / 'build/compile_manifest.json').read_text(encoding='utf8'))
    baseline = json.loads((O / 'baseline/compile_manifest.json').read_text(encoding='utf8'))
    assert compiled['version'] == '0.28.2.0'
    assert set(compiled['sources']) == set(baseline['sources'])
    changed = {p for p,h in baseline['sources'].items() if compiled['sources'][p] != h}
    assert changed == {'src\\Bootstrap.cs', 'src\\SalonService.cs', 'src\\MixedBusiness.cs'}, changed
    for name, digest in compiled['sources'].items():assert sha(B / name) == digest, name
    assert sha(B / 'build/Elanvr_OpenForBusiness.dll') == compiled['assembly_sha256']
    assert '[assembly:PersistableStatic]' in (B / 'src/Bootstrap.cs').read_text(encoding='utf8')
    names = ['alignment_verification.json','salon_retry_verification.json',
             'runtime_tests/runtime_tests.json','salon_runtime_independent_review.json']
    results = {name:json.loads((O / name).read_text(encoding='utf8')) for name in names}
    for result in results.values():
        assert result['status'] == 'PASS'
        checked_inputs(result)
    alignment = results['alignment_verification.json']
    assert alignment['root_frames'] == alignment['negative_control_failed_frames'] == 4086
    assert len(alignment['clips']) == 20 and alignment['checks'] == 43266
    retry = results['salon_retry_verification.json']
    assert retry['runtime_checks'] == 875 and len(retry['negative_controls']) == 4
    assert retry['mixed_runtime_checks'] == 80
    assert retry['mixed_runtime_report_sha256'] == sha(O / 'mixed_runtime_tests.json')
    assert all(r['status'] == 'REJECTED_AS_EXPECTED' for r in retry['negative_controls'])
    assert retry['runtime_report_sha256'] == sha(O / 'runtime_tests/runtime_tests.json')
    assets = json.loads((O / 'animations/manifest.json').read_text(encoding='utf8'))
    assert assets['version'] == '0.28.2' and len(assets['resources']) == 20
    for row in assets['resources']:assert sha(O / 'animations' / row['file']) == row['sha256']
    import verify_ticket_0_21_2 as regression
    reports = json.loads((B / 'build/ticket_0_21_2_tests.json').read_text(encoding='utf8'))
    stamp = json.loads((B / 'build/ticket_0_21_2_stamp.json').read_text(encoding='utf8'))
    assert len(reports) == 59 and all(r['exit_code'] == 0 for r in reports)
    assert stamp['inputs'] == regression.inputs() and stamp['assembly_sha256'] == compiled['assembly_sha256']
    assert stamp['report_sha256'] == sha(B / 'build/ticket_0_21_2_tests.json')
    evidence = {name:sha(O / name) for name in names+['animations/manifest.json','native_audit.json','mixed_runtime_tests.json']}
    for folder in ['native_audit','repeat_audit','repeat_negative_controls']:
        for path in (O / folder).rglob('*'):
            if path.is_file() and path.suffix in ['.json','.cs','.diff']:
                evidence[path.relative_to(O).as_posix()] = sha(path)
    toolpaths = list((B / 'tools').glob('*salon*0282*')) + [B / 'tools/verify_salon_runtime_0280.py']
    proof = dict(status='PASS', version='0.28.2', sources=compiled['sources'],
        assembly_sha256=compiled['assembly_sha256'], changed_sources=sorted(changed),
        unchanged_sources=len(baseline['sources'])-len(changed), regression_suites=59,
        regression_report_sha256=sha(B / 'build/ticket_0_21_2_tests.json'),
        regression_stamp_sha256=sha(B / 'build/ticket_0_21_2_stamp.json'),
        documentation_sha256=sha(B / 'docs/PELUQUERIA_0_28_2.md'), evidence=evidence,
        tools={p.name:sha(p) for p in toolpaths if p.is_file()},
        tests={name:sha(B / 'tests' / name) for name in ['SalonRuntimeTests.cs','SalonRuntimeBoundary.cs','MixedBusinessRuntimeTests.cs','run_mixed_business_tests.py']},
        alignment_checks=alignment['checks'], root_frames=alignment['root_frames'],
        salon_runtime_checks=retry['runtime_checks'], mixed_runtime_checks=retry['mixed_runtime_checks'], negative_controls=True,
        native_game_executed=False, saves_changed=False)
    (O / 'verification_stamp.json').write_text(json.dumps(proof,indent=2),encoding='utf8')
    print('Salon 0.28.2 PASS: 20 body clips, 4086 original frames, 875 salon/80 dispatcher checks, negative controls and 59 regression suites; native render pending.')

if __name__ == '__main__':main()
