"""Gate normalized awning assets and native-facing topology; preserve accepted UI."""
from pathlib import Path
import json
import re
import subprocess
import sys
from prepare_awning_0271 import B, O, VERSION, sha
sys.path[:0] = [str(B), str(B / 'tools')]
from dbpf import read_index
from package_awning_tool_0_22_0 import resource_sha

TESTS = ['AwningInputBoundary.cs', 'AwningInputTests.cs', 'AwningInputBaselineTests.cs',
         'run_awning_tool_0270.py', 'AwningRuntimeBoundary.cs', 'AwningRuntimeTests.cs',
         'run_awning_runtime_tests.py', 'run_wardrobe_access_flow_0266.py',
         'ClothingWardrobeAccessFlowTests.cs', 'AwningOrientationTests0271.cs']
CHANGED = {'src\\Bootstrap.cs', 'src\\AwningGrid.cs', 'src\\AwningBuilder.cs', 'src\\CommercialObjects.cs'}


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


def input_regressions():
    target = O / 'input_regression_runner'
    target.mkdir(exist_ok=True)
    source = (B / 'tests/run_awning_tool_0270.py').read_text(encoding='utf8')
    source = source.replace('B = Path(__file__).resolve().parents[1]', 'B = Path.cwd()')
    old = "O = Path('D:/TS3_Modding_Build/OFB/awning_0_27_0')"
    assert old in source
    source = source.replace(old, 'O = Path(' + repr(O.as_posix()) + ')')
    old_layout = "layout_root = O / 'baseline/ui/awning_tool/layouts'"
    assert old_layout in source
    historical = Path('D:/TS3_Modding_Build/OFB/awning_0_27_0/baseline/ui/awning_tool/layouts')
    assert historical.is_dir()
    source = source.replace(old_layout, 'layout_root = Path(' + repr(historical.as_posix()) + ')')
    path = target / 'run_awning_tool_0270.py'
    path.write_text(source, encoding='utf8')
    for args, expected in [(['--baseline'], 1), (['--legacy-baseline'], 1),
                           (['--scenario'], 0), ([], 0)]:
        run([path, *args], expected)
    layout_failure = json.loads((O / 'baseline_layout_reproduction.json').read_text())
    assert layout_failure['compiled'] and layout_failure['exit_code'] == 1
    assert layout_failure['output'].count('ASSET_CONTRACT_REJECT') == 2
    assert Path(layout_failure['layout_root']) == historical
    assert 'placed 0 / 6' in json.loads((O / 'legacy_baseline.json').read_text())['output']
    assert 'placed 6 / 6' in json.loads((O / 'fixed_scenario.json').read_text())['output']
    assert 'PASS: 515 ' in json.loads((O / 'input_tests.json').read_text())['output']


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
    for name in ['AwningMarker', 'AwningSceneInput', 'AwningToolUI']:
        key = 'src\\' + name + '.cs'
        assert compiled['sources'][key] == baseline['sources'][key], key
    for path in (O / 'baseline/ui/awning_tool/layouts').glob('*.xml'):
        assert sha(path) == sha(B / 'ui/awning_tool/layouts' / path.name), path
    previous = Path(manifest['baseline']['package'])
    assert sha(previous) == manifest['baseline']['sha256']
    keys = {e[:3]: e for e in read_index(previous)}
    assert len(keys) == 3942
    assert 0 < len(manifest['resources']) <= 234
    for row in manifest['resources']:
        key = row['type'], row['group'], row['instance']
        assert row['type'] in {0x01661233, 0x01d10f34, 0x736884f1}
        assert key in keys and sha(O / row['file']) == row['sha256']
        assert resource_sha(previous, keys[key]) != row['sha256']
    run([B / 'tools/verify_awning_assets_0271.py'])
    assets = json.loads((O / 'asset_verification.json').read_text())
    assert assets['status'] == 'PASS' and not assets['native_game_executed']
    run([B / 'tools/verify_awning_topology_0271.py'])
    topology = json.loads((O / 'research/topology_contract.json').read_text())
    assert topology['executable']['exit_code'] == 0 and 'PASS 3972 ' in topology['executable']['stdout']
    assert not topology['native_game_render_executed']
    input_regressions()
    builder = isolated('run_awning_runtime_tests.py',
             "O=Path('D:/TS3_Modding_Build/OFB/awning_tool_0_22_0')", 'builder_tests')
    builder_match = re.search(r'PASS (\d+) awning assertions', builder.stdout)
    assert builder_match and int(builder_match.group(1)) > 3414
    builder_checks = int(builder_match.group(1))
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
    roots = [*sorted((O / 'research').glob('*')), *sorted(O.glob('*.json')),
             *sorted((O / 'builder_tests').glob('*.json')), *sorted((O / 'wardrobe_tests').glob('*.json')),
             *sorted((O / 'input_regression_runner').glob('*.py'))]
    for path in roots:
        if path.is_file() and path.name != 'verification_stamp.json':
            evidence[path.relative_to(O).as_posix()] = sha(path)
    proof = dict(status='PASS', version=VERSION, sources=compiled['sources'],
        assembly_sha256=compiled['assembly_sha256'], changed_sources=sorted(CHANGED),
        unchanged_sources=len(compiled['sources']) - len(CHANGED), regression_suites=59,
        regression_report_sha256=sha(B / 'build/ticket_0_21_2_tests.json'),
        regression_stamp_sha256=sha(B / 'build/ticket_0_21_2_stamp.json'),
        input_checks=515, builder_checks=builder_checks, topology_checks=3972, wardrobe_checks=230, evidence=evidence,
        tools={p.name: sha(p) for p in (B / 'tools').glob('*0271*') if p.is_file()},
        tests={p: sha(B / 'tests' / p) for p in TESTS},
        documentation_sha256=sha(B / 'docs/TOLDOS_0_27_1.md'), native_game_executed=False)
    (O / 'verification_stamp.json').write_text(json.dumps(proof, indent=2), encoding='utf8')
    print('0.27.1 PASS: assets/topology; preserved UI; 515 input, migration builder, 3972 topology, wardrobe230; 59 suites. Native render not executed.')


if __name__ == '__main__':
    main()
