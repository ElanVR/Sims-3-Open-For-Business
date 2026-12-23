"""Fresh runtime regression, native preview lifecycle and modal integration."""
from pathlib import Path
import sys,json,subprocess
from build_sim_preview_0262 import B,O,sha

def main():
    for runner in ['tools/probe_preview_namespace_0262.py','tools/verify_sim_preview_0262.py','tests/run_sim_preview_tests_0262.py','tests/run_clothing_preview_dialog_tests_0262.py','tests/run_employee_preview_tests_0262.py']:
        subprocess.run([sys.executable,str(B/runner)],cwd=B,check=True)
    awning=O/'awning_regression';awning.mkdir(exist_ok=True)
    s=(B/'tests/run_awning_input_tests.py').read_text(encoding='utf8').replace('B=Path(__file__).resolve().parents[1]','B=Path.cwd()').replace("O=Path('D:/TS3_Modding_Build/OFB/awning_input_0_22_2')",'O=Path('+repr(awning.as_posix())+')').replace("str(O/'baseline/AwningToolUI.cs')","'D:/TS3_Modding_Build/OFB/awning_input_0_22_2/baseline/AwningToolUI.cs'")
    runner=awning/'run_input.py';runner.write_text(s,encoding='utf8')
    for args,want in [(['--baseline'],1),(['--scenario'],0),([],0)]:
        p=subprocess.run([sys.executable,str(runner),*args],cwd=B,capture_output=True,text=True)
        assert p.returncode==want,(p.stdout,p.stderr)
    subprocess.run([sys.executable,str(B/'project.py'),'test','--suite','all'],cwd=B,check=True)
    import shutil
    import verify_ticket_0_21_2 as regression
    stamp=json.loads((B/'build/ticket_0_21_2_stamp.json').read_text())
    assert stamp['inputs']==regression.inputs()
    compiled=json.loads((B/'build/compile_manifest.json').read_text())
    assert compiled['version']=='0.26.2.0'
    for p,d in compiled['sources'].items():assert sha(B/p)==d,p
    assert sha(B/'build/Elanvr_OpenForBusiness.dll')==compiled['assembly_sha256']==stamp['assembly_sha256']
    report=json.loads((B/'build/ticket_0_21_2_tests.json').read_text())
    assert len(report)==stamp['test_suites']==59 and all(r['exit_code']==0 for r in report)
    assert stamp['report_sha256']==sha(B/'build/ticket_0_21_2_tests.json')
    proof=dict(status='PASS',version='0.26.2',native_namespace_probe_sha256=sha(O/'namespace_probe.json'),native_render_status='pending',asset_manifest_sha256=sha(O/'manifest.json'),asset_test_sha256=sha(O/'asset_tests.json'),runtime_test_sha256=sha(O/'runtime_tests.json'),dialog_test_sha256=sha(O/'dialog_tests.json'),employee_test_sha256=sha(O/'employee_tests.json'),assembly_sha256=compiled['assembly_sha256'],sources=compiled['sources'],regression_suites=59,regression_report_sha256=stamp['report_sha256'],regression_reused_with_identical_inputs=False,regression_stamp_sha256=sha(B/'build/ticket_0_21_2_stamp.json'),awning_evidence={p.name:sha(p)for p in awning.glob('*.json')},tool_sources={p.name:sha(p)for p in(B/'tools').glob('*0262*')if p.is_file()},in_game_tested=False)
    (O/'verification_stamp.json').write_text(json.dumps(proof,indent=2))
    print('0.26.2 PASS: fresh 59-suite regression, preview lifecycle, three dialogs and asset checks')

if __name__=='__main__':main()
