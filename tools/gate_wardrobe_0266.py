"""Freeze wardrobe split proof, accepted renderer and required awning regression."""
import json,subprocess,sys
from prepare_wardrobe_0266 import B,O,sha
def main():
 assert sha(B/'src/ClothingSimPreview.cs')==sha(O/'baseline/ClothingSimPreview.cs'),'Accepted renderer must remain byte-identical'
 for runner in ['tests/run_wardrobe_access_flow_0266.py']:
  subprocess.run([sys.executable,str(B/runner)],cwd=B,check=True)
 awning=O/'awning_regression';awning.mkdir(exist_ok=True)
 s=(B/'tests/run_awning_input_tests.py').read_text(encoding='utf8').replace('B=Path(__file__).resolve().parents[1]','B=Path.cwd()').replace("O=Path('D:/TS3_Modding_Build/OFB/awning_input_0_22_2')",'O=Path('+repr(awning.as_posix())+')').replace("str(O/'baseline/AwningToolUI.cs')","'D:/TS3_Modding_Build/OFB/awning_input_0_22_2/baseline/AwningToolUI.cs'")
 runner=awning/'run_input.py';runner.write_text(s,encoding='utf8')
 for args,want in [(['--baseline'],1),(['--scenario'],0),([],0)]:
  p=subprocess.run([sys.executable,str(runner),*args],cwd=B,capture_output=True,text=True);assert p.returncode==want,(p.stdout,p.stderr)
 subprocess.run([sys.executable,str(B/'project.py'),'test','--suite','all'],cwd=B,check=True)
 import verify_ticket_0_21_2 as regression
 stamp=json.loads((B/'build/ticket_0_21_2_stamp.json').read_text());assert stamp['inputs']==regression.inputs()
 compiled=json.loads((B/'build/compile_manifest.json').read_text());assert compiled['version']=='0.26.6.0'
 for p,d in compiled['sources'].items():assert sha(B/p)==d,p
 assert sha(B/'build/Elanvr_OpenForBusiness.dll')==compiled['assembly_sha256']==stamp['assembly_sha256']
 report=json.loads((B/'build/ticket_0_21_2_tests.json').read_text());assert len(report)==stamp['test_suites']==59 and all(r['exit_code']==0 for r in report)
 assert stamp['report_sha256']==sha(B/'build/ticket_0_21_2_tests.json')
 proof=dict(status='PASS',version='0.26.6',assembly_sha256=compiled['assembly_sha256'],sources=compiled['sources'],regression_suites=59,regression_report_sha256=stamp['report_sha256'],regression_reused_with_identical_inputs=False,regression_stamp_sha256=sha(B/'build/ticket_0_21_2_stamp.json'),accepted_renderer_unchanged=True,accepted_renderer_sha256=sha(B/'src/ClothingSimPreview.cs'),evidence={'wardrobe_flow_tests.json':sha(O/'wardrobe_flow_tests.json')},awning_evidence={p.name:sha(p)for p in awning.glob('*.json')},tool_sources={p.name:sha(p)for p in(B/'tools').glob('*0266*')if p.is_file()},flow_test_sources={p.name:sha(p)for p in(B/'tests').glob('*0266*')if p.is_file()},in_game_tested=False)
 (O/'verification_stamp.json').write_text(json.dumps(proof,indent=2));print('0.26.6 PASS: wardrobe production flow, 59 suites, awnings and accepted renderer preservation')
if __name__=='__main__':main()
