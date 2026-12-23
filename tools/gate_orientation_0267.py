"""Freeze native frame proof and the full required managed regression."""
import json,subprocess,sys
from prepare_orientation_0267 import B,O,sha
def main():
 for name in ['asset_verification.json','factory_verification.json']:assert json.loads((O/name).read_text())['status']=='PASS'
 compiled=json.loads((B/'build/compile_manifest.json').read_text());old=json.loads((O/'baseline/compile_manifest.json').read_text());a=old['sources'];z=compiled['sources'];assert set(a)==set(z)
 changed={p for p in z if z[p]!=a[p]};assert changed=={'src\\Bootstrap.cs','src\\ClothingRackUse.cs','src\\ClothingBoothRouting.cs'},changed
 source_scope=dict(changed=sorted(changed),unchanged_sources=len(z)-len(changed),renderer_unchanged=True,wardrobe_plan_change_unchanged=True);(O/'source_scope.json').write_text(json.dumps(source_scope,indent=2))
 subprocess.run([sys.executable,str(B/'tests/run_wardrobe_access_flow_0266.py')],cwd=B,check=True)
 awning=O/'awning_regression';awning.mkdir(exist_ok=True)
 s=(B/'tests/run_awning_input_tests.py').read_text(encoding='utf8').replace('B=Path(__file__).resolve().parents[1]','B=Path.cwd()').replace("O=Path('D:/TS3_Modding_Build/OFB/awning_input_0_22_2')",'O=Path('+repr(awning.as_posix())+')').replace("str(O/'baseline/AwningToolUI.cs')","'D:/TS3_Modding_Build/OFB/awning_input_0_22_2/baseline/AwningToolUI.cs'")
 runner=awning/'run_input.py';runner.write_text(s,encoding='utf8')
 for args,want in [(['--baseline'],1),(['--scenario'],0),([],0)]:
  p=subprocess.run([sys.executable,str(runner),*args],cwd=B,capture_output=True,text=True);assert p.returncode==want,(p.stdout,p.stderr)
 subprocess.run([sys.executable,str(B/'project.py'),'test','--suite','all'],cwd=B,check=True)
 import verify_ticket_0_21_2 as regression
 stamp=json.loads((B/'build/ticket_0_21_2_stamp.json').read_text());assert stamp['inputs']==regression.inputs();assert compiled['version']=='0.26.7.0'
 for p,d in compiled['sources'].items():assert sha(B/p)==d,p
 assert sha(B/'build/Elanvr_OpenForBusiness.dll')==compiled['assembly_sha256']==stamp['assembly_sha256']
 report=json.loads((B/'build/ticket_0_21_2_tests.json').read_text());assert len(report)==stamp['test_suites']==59 and all(r['exit_code']==0 for r in report);assert stamp['report_sha256']==sha(B/'build/ticket_0_21_2_tests.json')
 tools={p.name:sha(p)for p in(B/'tools').glob('*0267*')if p.is_file()};tools.update({n:sha(B/'tools'/n)for n in ['build_clothing_objects.py','build_clothing_animations.py','ClothingPhysicsTool.cs','OrientationResourceTool0215.cs']})
 assets=json.loads((O/'manifest.json').read_text())['resources']
 for r in assets:assert sha(O/r['file'])==r['sha256']and sha(O/r['before'])==r['previous_sha256']
 proof=dict(status='PASS',version='0.26.7',assembly_sha256=compiled['assembly_sha256'],sources=compiled['sources'],source_scope=source_scope,regression_suites=59,regression_report_sha256=stamp['report_sha256'],regression_stamp_sha256=sha(B/'build/ticket_0_21_2_stamp.json'),evidence={p:sha(O/p)for p in ['asset_verification.json','factory_verification.json','source_scope.json']},awning_evidence={p.name:sha(p)for p in awning.glob('*.json')},tool_sources=tools,assets=[dict(type=r['type'],group=r['group'],instance=r['instance'],sha256=r['sha256'],file=r['file'])for r in assets],in_game_tested=False)
 (O/'verification_stamp.json').write_text(json.dumps(proof,indent=2));print('0.26.7 PASS: native source frame, complete object motion, factories, 59 suites and protected wardrobe/3D')
if __name__=='__main__':main()
