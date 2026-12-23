import json
from pathlib import Path
from prepare_salon_runtime_0284 import B,O,sha
def main():
 compiled=json.loads((B/'build/compile_manifest.json').read_text(encoding='utf8'));old=json.loads((O/'baseline/compile_manifest.json').read_text(encoding='utf8'))
 assert compiled['version']=='0.28.4.0'
 changed={p for p,h in old['sources'].items()if compiled['sources'][p]!=h};assert changed=={'src\\Bootstrap.cs','src\\SalonAppearance.cs','src\\SalonAnimation.cs','src\\SalonService.cs'},changed
 assert set(compiled['sources'])-set(old['sources'])=={'src\\SalonAppearanceDialog.cs'}
 for p,h in compiled['sources'].items():assert sha(B/p)==h,p
 assert sha(B/'build/Elanvr_OpenForBusiness.dll')==compiled['assembly_sha256']
 names=['runtime_verification.json','assets_verification.json','appearance_tests/appearance_tests.json','runtime_tests/runtime_tests.json','assets_manifest.json','animation_contract.json']
 for name in names[:4]:
  report=json.loads((O/name).read_text(encoding='utf8'));assert report.get('status','PASS'if report.get('passed')else'FAIL')=='PASS',name
  for part in [report]+list(report.get('reports',{}).values()):
   for field in ['inputs','sources']:
    for p,h in part.get(field,{}).items():assert sha(Path(p))==h,p
 import verify_ticket_0_21_2 as regression
 tests=json.loads((B/'build/ticket_0_21_2_tests.json').read_text(encoding='utf8'));stamp=json.loads((B/'build/ticket_0_21_2_stamp.json').read_text(encoding='utf8'))
 assert len(tests)==59 and all(t['exit_code']==0 for t in tests)
 assert stamp['inputs']==regression.inputs()and stamp['assembly_sha256']==compiled['assembly_sha256']
 assets=json.loads((O/'assets_manifest.json').read_text(encoding='utf8'))
 for r in assets['resources']:assert sha(O/r['file'])==r['sha256']
 proof=dict(status='PASS',version='0.28.4',sources=compiled['sources'],assembly_sha256=compiled['assembly_sha256'],regression_suites=59,regression_report_sha256=sha(B/'build/ticket_0_21_2_tests.json'),documentation_sha256=sha(B/'docs/PELUQUERIA_0_28_4.md'),evidence={n:sha(O/n)for n in names},tools={p.name:sha(p)for p in (B/'tools').glob('*0284*')if p.is_file()},tests={p.name:sha(p)for p in (B/'tests').glob('Salon*')if p.is_file()and p.suffix=='.cs'},native_game_executed=False)
 (O/'verification_stamp.json').write_text(json.dumps(proof,indent=2),encoding='utf8');print('0.28.4 gate PASS: original modal, distinct work states, transaction and service tests, 59 regression suites; native validation pending')
if __name__=='__main__':main()
