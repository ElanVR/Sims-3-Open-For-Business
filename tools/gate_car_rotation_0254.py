"""Current asset validation plus the complete unchanged runtime regression gate."""
from pathlib import Path
import sys,json,subprocess
from build_car_rotation_0254 import B,O,sha
def main():
    subprocess.run([sys.executable,str(B/'tools/verify_car_rotation_0254.py')],cwd=B,check=True)
    awning=O/'awning_regression';awning.mkdir(exist_ok=True)
    s=(B/'tests/run_awning_input_tests.py').read_text(encoding='utf8').replace('B=Path(__file__).resolve().parents[1]','B=Path.cwd()').replace("O=Path('D:/TS3_Modding_Build/OFB/awning_input_0_22_2')",'O=Path('+repr(awning.as_posix())+')').replace("str(O/'baseline/AwningToolUI.cs')","'D:/TS3_Modding_Build/OFB/awning_input_0_22_2/baseline/AwningToolUI.cs'")
    runner=awning/'run_input.py';runner.write_text(s,encoding='utf8')
    for args,want in [(['--baseline'],1),(['--scenario'],0),([],0)]:
        p=subprocess.run([sys.executable,str(runner),*args],cwd=B,capture_output=True,text=True);assert p.returncode==want,(p.stdout,p.stderr)
    # No production/test/fixture inputs changed since the full 59-suite run.
    # Reuse that evidence only after rehashing every declared gate input.
    import verify_ticket_0_21_2 as regression
    stamp=json.loads((B/'build/ticket_0_21_2_stamp.json').read_text(encoding='utf8'));reused=stamp['inputs']==regression.inputs()
    if not reused:subprocess.run([sys.executable,str(B/'project.py'),'test','--suite','all'],cwd=B,check=True);stamp=json.loads((B/'build/ticket_0_21_2_stamp.json').read_text(encoding='utf8'))
    compiled=json.loads((B/'build/compile_manifest.json').read_text(encoding='utf8'))
    for p,d in compiled['sources'].items():assert sha(B/p)==d,p
    assert sha(B/'build/Elanvr_OpenForBusiness.dll')==compiled['assembly_sha256']==stamp['assembly_sha256']
    assert stamp['report_sha256']==sha(B/'build/ticket_0_21_2_tests.json')and stamp['test_suites']==59
    report=json.loads((B/'build/ticket_0_21_2_tests.json').read_text(encoding='utf8'));assert len(report)==59 and all(r['exit_code']==0 for r in report)
    previous=json.loads((Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.25.3')/'verification_stamp.json').read_text());assert previous['assembly_sha256']==compiled['assembly_sha256']and previous['sources']==compiled['sources']
    proof=dict(status='PASS',version='0.25.4',asset_manifest_sha256=sha(O/'manifest.json'),asset_test_sha256=sha(O/'tests.json'),assembly_sha256=compiled['assembly_sha256'],sources=compiled['sources'],regression_suites=59,regression_report_sha256=stamp['report_sha256'],regression_reused_with_identical_inputs=reused,regression_stamp_sha256=sha(B/'build/ticket_0_21_2_stamp.json'),awning_evidence={p.name:sha(p)for p in awning.glob('*.json')},tool_sources={p.name:sha(p)for p in(B/'tools').glob('*0254*')if p.is_file()},replay_evidence={p.name:sha(p)for p in O.glob('*_replay.json')},in_game_tested=False)
    (O/'verification_stamp.json').write_text(json.dumps(proof,indent=2));print('0.25.4 PASS; dense rotation verification; 59 runtime suites; unchanged regression inputs:',reused)
if __name__=='__main__':main()
