from pathlib import Path
import json
from prepare_salon_start_0285 import B,O,sha
def inputs(report):
 for field in ['inputs','sources']:
  for p,h in report.get(field,{}).items():assert sha(Path(p))==h,p
def main():
 compiled=json.loads((B/'build/compile_manifest.json').read_text(encoding='utf8'));old=json.loads((O/'baseline/compile_manifest.json').read_text(encoding='utf8'))
 assert compiled['version']=='0.28.5.0'and set(compiled['sources'])==set(old['sources'])
 changed={p for p,h in old['sources'].items()if compiled['sources'][p]!=h};assert changed=={'src\\Bootstrap.cs','src\\SalonAnimation.cs','src\\SalonService.cs','src\\ClothingDiagnostics.cs','src\\SalonChair.cs'},changed
 for p,h in compiled['sources'].items():assert sha(B/p)==h,p
 assert sha(B/'build/Elanvr_OpenForBusiness.dll')==compiled['assembly_sha256']
 targeted=json.loads((O/'start_verification.json').read_text(encoding='utf8'));assert targeted['status']=='PASS'and targeted['negative_rejected']and targeted['startup_negative_rejected'];inputs(targeted)
 for p,h in targeted['native_audit'].items():assert sha(O/p)==h,p
 runtime=json.loads((O/'runtime_tests/runtime_tests.json').read_text(encoding='utf8'));assert runtime['status']=='PASS';inputs(runtime)
 assert sha(O/'runtime_tests/runtime_tests.json')==targeted['service_report_sha256']
 import verify_ticket_0_21_2 as regression
 tests=json.loads((B/'build/ticket_0_21_2_tests.json').read_text(encoding='utf8'));stamp=json.loads((B/'build/ticket_0_21_2_stamp.json').read_text(encoding='utf8'))
 assert len(tests)==59 and all(t['exit_code']==0 for t in tests)
 assert stamp['inputs']==regression.inputs()and stamp['assembly_sha256']==compiled['assembly_sha256']
 names=['start_verification.json','runtime_tests/runtime_tests.json']+list(targeted['native_audit'])
 proof=dict(status='PASS',version='0.28.5',sources=compiled['sources'],assembly_sha256=compiled['assembly_sha256'],regression_suites=59,regression_report_sha256=sha(B/'build/ticket_0_21_2_tests.json'),documentation_sha256=sha(B/'docs/PELUQUERIA_0_28_5.md'),evidence={n:sha(O/n)for n in names},tools={p.name:sha(p)for p in (B/'tools').glob('*0285*')if p.is_file()},tests={p.name:sha(p)for p in [B/'tests/SalonGlobalRequestTests.cs',B/'tests/SalonRuntimeTests.cs',B/'tests/SalonRuntimeBoundary.cs']},native_game_executed=False)
 (O/'verification_stamp.json').write_text(json.dumps(proof,indent=2),encoding='utf8');print('0.28.5 gate PASS: global scene request, native method replay, read-only diagnostics and 59 general suites; native game validation pending')
if __name__=='__main__':main()
