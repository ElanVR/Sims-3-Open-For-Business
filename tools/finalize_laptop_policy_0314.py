from pathlib import Path
import sys,json,shutil
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B/'tools'),str(B/'tests'),str(B)]
from package_laptop_policy_0314 import O,sha
import verify_ticket_0_21_2 as gate
def main():
 stamp=json.loads((B/'build/ticket_0_21_2_stamp.json').read_text(encoding='utf8'));p=B/'build/ticket_0_21_2_tests.json';rows=json.loads(p.read_text(encoding='utf8'));m=json.loads((O/'candidate/manifest.json').read_text(encoding='utf8'));c=json.loads((O/'compile_manifest.json').read_text(encoding='utf8'))
 assert stamp['status']=='PASS' and stamp['test_suites']==len(rows)==59 and all(r['exit_code']==0 for r in rows)
 assert stamp['report_sha256']==sha(p) and stamp['inputs']==gate.inputs()
 assert stamp['assembly_sha256']==m['assembly_sha256']==sha(B/'build/Elanvr_OpenForBusiness.dll')==sha(O/'Elanvr_OpenForBusiness.dll')
 assert m['package_sha256']==sha(O/'candidate/Elanvr_OpenForBusiness_TS3.package')
 assert all(sha(B/n)==h==sha(O/'sources'/n)for n,h in c['sources'].items())
 focused=json.loads((O/'tests/verification.json').read_text(encoding='utf8'));assert focused['status']=='PASS' and focused['checks']==56
 assert all(sha(n)==h for n,h in focused['sources'].items())
 before=(O/'baseline/src/BusinessUseRules.cs').read_text(encoding='utf8');after=(B/'src/BusinessUseRules.cs').read_text(encoding='utf8');assert before.replace('target is Computer||','target is ComputerLaptop||')==after
 for n in ['ticket_0_21_2_stamp.json','ticket_0_21_2_tests.json']:shutil.copyfile(B/'build'/n,O/'tests'/n)
 m.update(status='PASS',regression_suites=59,directed_checks=56,verification_report=str(O/'tests/verification.json'),verification_sha256=sha(O/'tests/verification.json'))
 (O/'candidate/manifest.json').write_text(json.dumps(m,indent=2),encoding='utf8');shutil.copyfile(B/'docs/LAPTOPS_0_31_4.md',O/'candidate/LEEME.md');print('PASS: 59 suites, 56 focused checks; only laptop classifier/version changed; native game test pending.')
if __name__=='__main__':main()
