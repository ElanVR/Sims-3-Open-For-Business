"""Run the required awning control and unchanged gameplay regressions."""
from pathlib import Path
import json,subprocess,sys
from build_swatch_binding_0251 import B,O,sha
def main():
    awning=O/'awning_regression';awning.mkdir(exist_ok=True)
    s=(B/'tests/run_awning_input_tests.py').read_text(encoding='utf8')
    s=s.replace('B=Path(__file__).resolve().parents[1]','B=Path.cwd()').replace("O=Path('D:/TS3_Modding_Build/OFB/awning_input_0_22_2')",'O=Path('+repr(awning.as_posix())+')').replace("str(O/'baseline/AwningToolUI.cs')","'D:/TS3_Modding_Build/OFB/awning_input_0_22_2/baseline/AwningToolUI.cs'")
    runner=awning/'run_input.py';runner.write_text(s,encoding='utf8')
    for args,want in [(['--baseline'],1),(['--scenario'],0),([],0)]:
        r=subprocess.run([sys.executable,str(runner),*args],cwd=B,capture_output=True,text=True);print(r.stdout,flush=True);assert r.returncode==want,(r.stderr,r.returncode)
    subprocess.run([sys.executable,str(B/'project.py'),'test','--suite','all'],cwd=B,check=True)
    sources=json.loads((B/'build/compile_manifest.json').read_text(encoding='utf8'))
    for p,d in sources['sources'].items():assert sha(B/p)==d,p
    assert sha(B/'build/Elanvr_OpenForBusiness.dll')==sources['assembly_sha256']
    report=json.loads((B/'build/ticket_0_21_2_tests.json').read_text(encoding='utf8'));assert len(report)==59 and all(r['exit_code']==0 for r in report)
    tests=json.loads((O/'tests.json').read_text());assert tests['status']=='PASS'
    proof=dict(status='PASS',version='0.25.1',asset_manifest_sha256=sha(O/'manifest.json'),asset_test_sha256=sha(O/'tests.json'),assembly_sha256=sources['assembly_sha256'],sources=sources['sources'],regression_suites=59,regression_report_sha256=sha(B/'build/ticket_0_21_2_tests.json'),awning_evidence={p.name:sha(p)for p in awning.glob('*.json')},tool_sources={p.name:sha(p)for p in (B/'tools').glob('*0251*')if p.is_file()},in_game_tested=False)
    (O/'verification_stamp.json').write_text(json.dumps(proof,indent=2));print('0.25.1 asset and gameplay gates PASS')
if __name__=='__main__':main()
