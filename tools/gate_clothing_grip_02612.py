"""Verify production garment-mask boundaries and protected 0.26.8 resources."""
import json,subprocess,sys
from prepare_clothing_grip_02612 import B,O,sha

def run(args,**kwargs):return subprocess.run([sys.executable,*map(str,args)],cwd=B,check=True,**kwargs)
def main():
 assert json.loads((B/'build/compile_manifest.json').read_text())['version']=='0.26.12.0'
 compiled=json.loads((B/'build/compile_manifest.json').read_text());old=json.loads((O/'baseline/compile_manifest.json').read_text())
 changed={p for p in compiled['sources']if compiled['sources'][p]!=old['sources'][p]}
 assert changed=={'src\\Bootstrap.cs','src\\ClothingFittingJourney.cs'},changed
 assert compiled['version']=='0.26.12.0'
 source=B/'src/ClothingSimPreview.cs';assert sha(source)==sha(O/'baseline/sources/src/ClothingSimPreview.cs')
 run([B/'tools/audit_clothing_grip_02612.py'])
 run([B/'tests/run_wardrobe_access_flow_0266.py'])
 awning=O/'awning_regression';awning.mkdir(exist_ok=True)
 s=(B/'tests/run_awning_input_tests.py').read_text(encoding='utf8').replace('B=Path(__file__).resolve().parents[1]','B=Path.cwd()').replace("O=Path('D:/TS3_Modding_Build/OFB/awning_input_0_22_2')",'O=Path('+repr(awning.as_posix())+')').replace("str(O/'baseline/AwningToolUI.cs')","'D:/TS3_Modding_Build/OFB/awning_input_0_22_2/baseline/AwningToolUI.cs'")
 runner=awning/'run_input.py';runner.write_text(s,encoding='utf8')
 for args,want in [(['--baseline'],1),(['--scenario'],0),([],0)]:
  p=subprocess.run([sys.executable,str(runner),*args],cwd=B,capture_output=True,text=True);assert p.returncode==want,(p.stdout,p.stderr)
 if '--reuse-verified-regression'not in sys.argv:run([B/'project.py','test','--suite','all'])
 import verify_ticket_0_21_2 as regression
 stamp=json.loads((B/'build/ticket_0_21_2_stamp.json').read_text());assert stamp['inputs']==regression.inputs()
 report=json.loads((B/'build/ticket_0_21_2_tests.json').read_text());assert len(report)==59 and all(r['exit_code']==0 for r in report)
 assert sha(B/'build/Elanvr_OpenForBusiness.dll')==compiled['assembly_sha256']==stamp['assembly_sha256']
 flow=next(r for r in report if 'Clothing booth managed flow PASS;'in r['output'])
 assert 'checks=1156;'in flow['output'],flow
 audit=dict(status='PASS',version='0.26.12',changed=sorted(changed),unchanged_sources=156,flow=flow,native_game_executed=False,render_pending_user=True)
 (O/'carry_flow_tests.json').write_text(json.dumps(audit,indent=2))
 proof=dict(status='PASS',version='0.26.12',assembly_sha256=compiled['assembly_sha256'],sources=compiled['sources'],regression_suites=59,regression_report_sha256=sha(B/'build/ticket_0_21_2_tests.json'),regression_stamp_sha256=sha(B/'build/ticket_0_21_2_stamp.json'),accepted_renderer_unchanged=True,evidence={p:sha(O/p) for p in ['carry_flow_tests.json','reference_0_26_6/comparison.json']},awning_evidence={p.name:sha(p)for p in awning.glob('*.json')},tool_sources={p.name:sha(p)for p in(B/'tools').glob('*02612*')if p.is_file()},flow_test_sources={p:sha(B/'tests'/p)for p in ['ClothingBoothFlowTests.cs','ClothingBoothEngineDoubles.cs','ClothingRuntimeTests.cs','run_clothing_booth_tests.py','verify_clothing_native_lifecycle.py']},in_game_tested=False)
 (O/'verification_stamp.json').write_text(json.dumps(proof,indent=2));print('0.26.12 PASS: 1156 managed flow checks, 59 suites, awning comparison; render pending user')
if __name__=='__main__':main()
