"""Gate fresh native Enter -> Carry recovery, preserving accepted body/UI assets.

The managed boundary and the captured native timeout are separate evidence.
Neither the test doubles nor this gate establish the arm rendered in TS3.
"""
import json
import subprocess
import sys
from pathlib import Path
from prepare_clothing_recovery_02613 import B, O, sha

VERSION = '0.26.13'
FLOW_CHECKS = 1395
TEST_SOURCES = [
    'ClothingBoothFlowTests.cs', 'ClothingBoothEngineDoubles.cs',
    'ClothingRuntimeTests.cs', 'run_clothing_booth_tests.py',
    'verify_clothing_native_lifecycle.py', 'ClothingWardrobeAccessFlowTests.cs',
    'run_wardrobe_access_flow_0266.py', 'run_awning_input_tests.py',
    'AwningRuntimeBoundary.cs', 'AwningInputBoundary.cs',
    'AwningInputTests.cs', 'AwningInputBaselineTests.cs',
]


def run(args, **kwargs):
    return subprocess.run([sys.executable, *map(str, args)], cwd=B, check=True, **kwargs)


def isolated_wardrobe():
    folder = O / 'wardrobe_regression'
    folder.mkdir(exist_ok=True)
    source = (B / 'tests/run_wardrobe_access_flow_0266.py').read_text(encoding='utf8')
    assert "O=Path('D:/TS3_Modding_Build/OFB/wardrobe_0_26_6')" in source
    source = source.replace('B=Path(__file__).resolve().parents[1]', 'B=Path.cwd()')
    source = source.replace("O=Path('D:/TS3_Modding_Build/OFB/wardrobe_0_26_6')",
                            'O=Path(' + repr(folder.as_posix()) + ')')
    runner = folder / 'run_wardrobe.py'
    runner.write_text(source, encoding='utf8')
    run([runner])
    report = json.loads((folder / 'wardrobe_flow_tests.json').read_text())
    assert report['status'] == 'PASS' and report['exit_code'] == 0
    assert 'checks=230;' in report['stdout'], report
    return folder


def isolated_awning():
    folder = O / 'awning_regression'
    folder.mkdir(exist_ok=True)
    source = (B / 'tests/run_awning_input_tests.py').read_text(encoding='utf8')
    assert "O=Path('D:/TS3_Modding_Build/OFB/awning_input_0_22_2')" in source
    source = source.replace('B=Path(__file__).resolve().parents[1]', 'B=Path.cwd()')
    source = source.replace("O=Path('D:/TS3_Modding_Build/OFB/awning_input_0_22_2')",
                            'O=Path(' + repr(folder.as_posix()) + ')')
    source = source.replace("str(O/'baseline/AwningToolUI.cs')",
                            "'D:/TS3_Modding_Build/OFB/awning_input_0_22_2/baseline/AwningToolUI.cs'")
    runner = folder / 'run_input.py'
    runner.write_text(source, encoding='utf8')
    for args, expected in [(['--baseline'], 1), (['--scenario'], 0), ([], 0)]:
        result = subprocess.run([sys.executable, str(runner), *args], cwd=B,
                                capture_output=True, text=True)
        assert result.returncode == expected, (result.stdout, result.stderr)
    for name, expected in [('baseline_failure.json', 1), ('fixed_scenario.json', 0),
                           ('input_tests.json', 0)]:
        assert json.loads((folder / name).read_text())['exit_code'] == expected
    return folder


def native_evidence():
    report_path = O / 'native_carry_contract.json'
    report = json.loads(report_path.read_text(encoding='utf8'))
    assert report['package']['graph_sha256'] == 'd97aa3bd9b0be8a346c9748a7f95226abb352559d72394a43b530fdbf817d8ac'
    assert report['package']['carry_has_explicit_self_edge'] is False
    assert report['package']['enter_has_explicit_carry_edge'] is True
    assert report['native_timeout']['value_sim_minutes'] == 60
    failure = report['live_failure']
    assert 'SacsTimeoutException' in failure['exact_stack']
    assert 'ResumeCarryAfterScene' in failure['exact_stack']
    assert "state = 'Carry'" in failure['exact_stack']
    path = Path(failure['path'])
    assert path.is_file() and sha(path) == failure['sha256']
    for section in report['native_initialization']:
        assert sha(Path(section['path'])) == section['source_sha256']
    evidence = {'native_carry_contract.json': sha(report_path),
                path.relative_to(O).as_posix(): sha(path)}
    # A baseline reproduction is included only when it actually exists.
    for path in sorted(O.glob('baseline*reproduction*.json')):
        evidence[path.relative_to(O).as_posix()] = sha(path)
        reproduction = json.loads(path.read_text(encoding='utf8'))
        assert reproduction['status'] == 'PASS' and reproduction['expected_failure_reproduced'] is True
        assert reproduction['exit_code'] == 1 and reproduction['native_game_executed'] is False
        for name in ['baseline_carry_reproduction.log', 'run_baseline_carry_reproduction.py']:
            assert (O / name).is_file(), name
            evidence[name] = sha(O / name)
        runner = Path(reproduction['runner'])
        evidence[runner.relative_to(O).as_posix()] = sha(runner)
        for source in reproduction['sources']:
            source_path = Path(source['file'])
            assert sha(source_path) == source['sha256'], source_path
            if source_path.is_relative_to(O):
                evidence[source_path.relative_to(O).as_posix()] = source['sha256']
    return evidence


def main():
    compiled = json.loads((B / 'build/compile_manifest.json').read_text())
    previous = json.loads((O / 'baseline/compile_manifest.json').read_text())
    changed = {path for path in compiled['sources']
               if compiled['sources'][path] != previous['sources'][path]}
    assert set(compiled['sources']) == set(previous['sources'])
    assert compiled['version'] == VERSION + '.0'
    assert changed == {'src\\Bootstrap.cs', 'src\\ClothingFittingJourney.cs'}, changed
    for name in ['ClothingSimPreview.cs', 'ClothingAnimationHandoff.cs']:
        assert sha(B / 'src' / name) == sha(O / 'baseline/sources/src' / name), name
    evidence = native_evidence()
    wardrobe = isolated_wardrobe()
    awning = isolated_awning()
    if '--reuse-verified-regression' not in sys.argv:
        run([B / 'project.py', 'test', '--suite', 'all'])
    import verify_ticket_0_21_2 as regression
    stamp = json.loads((B / 'build/ticket_0_21_2_stamp.json').read_text())
    assert stamp['inputs'] == regression.inputs()
    report_path = B / 'build/ticket_0_21_2_tests.json'
    reports = json.loads(report_path.read_text())
    assert len(reports) == 59 and all(item['exit_code'] == 0 for item in reports)
    assert sha(B / 'build/Elanvr_OpenForBusiness.dll') == compiled['assembly_sha256'] == stamp['assembly_sha256']
    flow = next(item for item in reports if 'Clothing booth managed flow PASS;' in item['output'])
    assert 'checks=' + str(FLOW_CHECKS) + ';' in flow['output'], flow
    lifecycle_path = B / 'build/clothing_native_lifecycle_audit.json'
    lifecycle = json.loads(lifecycle_path.read_text())
    assert lifecycle['status'] == 'PASS' and lifecycle['checks'] == 36
    audit = dict(status='PASS', version=VERSION, changed=sorted(changed),
                 unchanged_sources=len(compiled['sources']) - len(changed),
                 flow=flow, native_lifecycle=lifecycle, wardrobe_checks=230,
                 same_parcel_across_replacement=True, new_driver_at_both_route_boundaries=True,
                 accepted_body_handoff_unchanged=True, native_game_executed=False,
                 render_pending_user=True)
    (O / 'carry_flow_tests.json').write_text(json.dumps(audit, indent=2), encoding='utf8')
    evidence['carry_flow_tests.json'] = sha(O / 'carry_flow_tests.json')
    proof = dict(
        status='PASS', version=VERSION, assembly_sha256=compiled['assembly_sha256'],
        sources=compiled['sources'], regression_suites=59,
        regression_report_sha256=sha(report_path),
        regression_stamp_sha256=sha(B / 'build/ticket_0_21_2_stamp.json'),
        native_lifecycle_sha256=sha(lifecycle_path),
        accepted_renderer_unchanged=True, accepted_body_handoff_unchanged=True,
        evidence=evidence,
        awning_evidence={p.name: sha(p) for p in awning.glob('*.json')},
        wardrobe_evidence={p.name: sha(p) for p in wardrobe.glob('*.json')},
        tool_sources={p.name: sha(p) for p in (B / 'tools').glob('*02613*') if p.is_file()},
        flow_test_sources={p: sha(B / 'tests' / p) for p in TEST_SOURCES},
        doc_sources={'RECUPERACION_TRANSPORTE_0_26_13.md': sha(B / 'docs/RECUPERACION_TRANSPORTE_0_26_13.md')},
        in_game_tested=False)
    (O / 'verification_stamp.json').write_text(json.dumps(proof, indent=2), encoding='utf8')
    print('0.26.13 PASS: 1395 managed flow checks, lifecycle36, wardrobe230, 59 suites, isolated awning comparison; render pending user')


if __name__ == '__main__':
    main()
