"""Gate real-layout awning input, native history leases and preserved systems."""
from pathlib import Path
import json
import subprocess
import sys
from prepare_awning_0270 import B, O, VERSION, sha

sys.path[:0] = [str(B), str(B / 'tools')]
from dbpf import read_index
from package_awning_tool_0_22_0 import resource_sha

TESTS = ['AwningInputBoundary.cs', 'AwningInputTests.cs', 'AwningInputBaselineTests.cs',
         'run_awning_tool_0270.py', 'AwningRuntimeBoundary.cs', 'AwningRuntimeTests.cs',
         'run_awning_runtime_tests.py', 'run_wardrobe_access_flow_0266.py',
         'ClothingWardrobeAccessFlowTests.cs']
CHANGED = {'src\\Bootstrap.cs', 'src\\AwningMarker.cs',
           'src\\AwningSceneInput.cs', 'src\\AwningToolUI.cs'}


def run(args, expected=0):
    result = subprocess.run([sys.executable, *map(str, args)], cwd=B,
                            capture_output=True, text=True)
    print(result.stdout, result.stderr, flush=True)
    assert result.returncode == expected, (args, result.returncode)
    return result


def isolated(runner, original, folder):
    target = O / folder
    target.mkdir(exist_ok=True)
    source = (B / 'tests' / runner).read_text(encoding='utf8')
    assert original in source
    source = source.replace('B=Path(__file__).resolve().parents[1]', 'B=Path.cwd()')
    source = source.replace(original, 'O=Path(' + repr(target.as_posix()) + ')')
    path = target / runner
    path.write_text(source, encoding='utf8')
    return run([path])


def main():
    manifest = json.loads((O / 'manifest.json').read_text())
    compiled = json.loads((B / 'build/compile_manifest.json').read_text())
    baseline = json.loads((O / 'baseline/compile_manifest.json').read_text())
    assert compiled['version'] == VERSION + '.0'
    assert compiled['sources'].keys() == baseline['sources'].keys()
    assert {p for p in compiled['sources'] if compiled['sources'][p] != baseline['sources'][p]} == CHANGED
    assert sha(B / 'build/Elanvr_OpenForBusiness.dll') == compiled['assembly_sha256']
    for path, digest in compiled['sources'].items():
        assert sha(B / path) == digest, path
    old_package = Path(manifest['baseline']['package'])
    keys = {e[:3]: e for e in read_index(old_package)}
    assert len(keys) == 3942
    assert len(manifest['resources']) == 2
    for row in manifest['resources']:
        path = O / row['file']
        assert sha(path) == row['sha256']
        assert path.read_bytes() == (B / 'ui/awning_tool/layouts' / path.name).read_bytes()
        old = O / 'baseline/ui/awning_tool/layouts' / path.name
        assert resource_sha(old_package, keys[row['type'], row['group'], row['instance']]) == sha(old)
        assert row['sha256'] != sha(old)
    for name in ['native_tools.json', 'original_contract.json']:
        report = json.loads((O / 'research' / name).read_text())
        if name == 'native_tools.json':
            for row in report['sources'].values():
                assert sha(Path(row['path'])) == row['sha256']
    for args, expected in [(['--baseline'], 1), (['--legacy-baseline'], 1),
                           (['--scenario'], 0), ([], 0)]:
        run([B / 'tests/run_awning_tool_0270.py', *args], expected)
    layout_failure = json.loads((O / 'baseline_layout_reproduction.json').read_text())
    assert layout_failure['compiled'] and layout_failure['exit_code'] == 1
    assert layout_failure['output'].count('ASSET_CONTRACT_REJECT') == 2
    assert 'placed 0 / 6' in json.loads((O / 'legacy_baseline.json').read_text())['output']
    assert 'placed 6 / 6' in json.loads((O / 'fixed_scenario.json').read_text())['output']
    assert 'PASS: 515 ' in json.loads((O / 'input_tests.json').read_text())['output']
    isolated('run_awning_runtime_tests.py',
             "O=Path('D:/TS3_Modding_Build/OFB/awning_tool_0_22_0')", 'builder_tests')
    wardrobe = isolated('run_wardrobe_access_flow_0266.py',
             "O=Path('D:/TS3_Modding_Build/OFB/wardrobe_0_26_6')", 'wardrobe_tests')
    assert 'checks=230;' in wardrobe.stdout
    run([B / 'project.py', 'test', '--suite', 'all'])
    import verify_ticket_0_21_2 as regression
    stamp = json.loads((B / 'build/ticket_0_21_2_stamp.json').read_text())
    reports = json.loads((B / 'build/ticket_0_21_2_tests.json').read_text())
    assert len(reports) == 59 and all(r['exit_code'] == 0 for r in reports)
    assert stamp['inputs'] == regression.inputs()
    assert stamp['assembly_sha256'] == compiled['assembly_sha256']
    evidence = {}
    for path in [*sorted((O / 'research').glob('*')), *sorted(O.glob('*.json')),
                 *sorted((O / 'builder_tests').glob('*.json')),
                 *sorted((O / 'wardrobe_tests').glob('*.json'))]:
        if path.is_file() and path.name != 'verification_stamp.json':
            evidence[path.relative_to(O).as_posix()] = sha(path)
    proof = dict(status='PASS', version=VERSION, sources=compiled['sources'],
        assembly_sha256=compiled['assembly_sha256'], changed_sources=sorted(CHANGED),
        unchanged_sources=len(compiled['sources']) - len(CHANGED), regression_suites=59,
        regression_report_sha256=sha(B / 'build/ticket_0_21_2_tests.json'),
        regression_stamp_sha256=sha(B / 'build/ticket_0_21_2_stamp.json'),
        input_checks=515, wardrobe_checks=230, evidence=evidence,
        tools={p.name: sha(p) for p in (B / 'tools').glob('*0270*') if p.is_file()},
        tests={p: sha(B / 'tests' / p) for p in TESTS},
        documentation_sha256=sha(B / 'docs/TOLDOS_0_27_0.md'),
        native_game_executed=False)
    (O / 'verification_stamp.json').write_text(json.dumps(proof, indent=2), encoding='utf8')
    print('0.27.0 PASS: real XML IDs; baseline failures; 515 input checks; builder; wardrobe230; 59 suites. Native render not executed.')


if __name__ == '__main__':
    main()
