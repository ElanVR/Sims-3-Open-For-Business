"""Freeze the choreography readback and required isolated regressions."""
import subprocess,json,sys
from build_clothing_choreography_0268 import B,O,sha
def main():
 reuse='--assets-only'in sys.argv
 if reuse:
  previous=json.loads((O/'verification_stamp.json').read_text());assert previous['status']=='PASS'and previous['regression_suites']==59
  for p,d in previous['sources'].items():assert sha(B/p)==d,'Managed input changed: '+p
  assert sha(B/'build/Elanvr_OpenForBusiness.dll')==previous['assembly_sha256']
  assert sha(B/'build/ticket_0_21_2_tests.json')==previous['regression_report_sha256']
  assert sha(B/'build/ticket_0_21_2_stamp.json')==previous['regression_stamp_sha256']
  for p,d in previous['awning_evidence'].items():assert sha(O/'awning_regression'/p)==d
 subprocess.run([sys.executable,str(B/'tools/verify_clothing_choreography_0268.py')],cwd=B,check=True)
 if not reuse:subprocess.run([sys.executable,str(B/'project.py'),'compile'],cwd=B,check=True)
 compiled=json.loads((B/'build/compile_manifest.json').read_text());old=json.loads((O/'baseline/compile_manifest.json').read_text())
 changed={p for p in compiled['sources']if compiled['sources'][p]!=old['sources'][p]}
 assert changed=={'src\\Bootstrap.cs','src\\ClothingAnimationSession.cs','src\\ClothingFittingJourney.cs','src\\ClothingWardrobe.cs','src\\ClothingBoothSocials.cs'},changed
 (O/'source_scope.json').write_text(json.dumps(dict(changed=sorted(changed),unchanged_sources=len(compiled['sources'])-len(changed),renderer_unchanged=True,dresser_planning_unchanged=True,routing_slots_and_meshes_unchanged=True),indent=2))
 if not reuse:subprocess.run([sys.executable,str(B/'tests/run_wardrobe_access_flow_0266.py')],cwd=B,check=True)
 awning=O/'awning_regression';awning.mkdir(exist_ok=True)
 s=(B/'tests/run_awning_input_tests.py').read_text(encoding='utf8').replace('B=Path(__file__).resolve().parents[1]','B=Path.cwd()').replace("O=Path('D:/TS3_Modding_Build/OFB/awning_input_0_22_2')",'O=Path('+repr(awning.as_posix())+')').replace("str(O/'baseline/AwningToolUI.cs')","'D:/TS3_Modding_Build/OFB/awning_input_0_22_2/baseline/AwningToolUI.cs'")
 runner=awning/'run_input.py';runner.write_text(s,encoding='utf8')
 for args,want in ([]if reuse else[(['--baseline'],1),(['--scenario'],0),([],0)]):
  p=subprocess.run([sys.executable,str(runner),*args],cwd=B,capture_output=True,text=True);assert p.returncode==want,(p.stdout,p.stderr)
 if not reuse:subprocess.run([sys.executable,str(B/'project.py'),'test','--suite','all'],cwd=B,check=True)
 import verify_ticket_0_21_2 as regression
 stamp=json.loads((B/'build/ticket_0_21_2_stamp.json').read_text());assert stamp['inputs']==regression.inputs();assert compiled['version']=='0.26.8.0'
 report=json.loads((B/'build/ticket_0_21_2_tests.json').read_text());assert len(report)==59 and all(r['exit_code']==0 for r in report)
 assert sha(B/'build/Elanvr_OpenForBusiness.dll')==compiled['assembly_sha256']==stamp['assembly_sha256']
 assets=json.loads((O/'manifest.json').read_text())['resources']
 for r in assets:assert sha(O/r['file'])==r['sha256']and sha(O/r['before'])==r['previous_sha256']
 proof=dict(status='PASS',version='0.26.8',assembly_sha256=compiled['assembly_sha256'],sources=compiled['sources'],regression_suites=59,regression_report_sha256=sha(B/'build/ticket_0_21_2_tests.json'),regression_stamp_sha256=sha(B/'build/ticket_0_21_2_stamp.json'),evidence={p:sha(O/p)for p in ['asset_verification.json','source_scope.json','video_audit.json']},awning_evidence={p.name:sha(p)for p in awning.glob('*.json')},tool_sources={p.name:sha(p)for p in(B/'tools').glob('*0268*')if p.is_file()},assets=assets,in_game_tested=False,managed_regression_reused_without_source_or_test_changes=reuse)
 (O/'verification_stamp.json').write_text(json.dumps(proof,indent=2));print('0.26.8 PASS: serialized motion, visibility flow, protected wardrobe/3D, awning comparison and 59 suites')
if __name__=='__main__':main()
