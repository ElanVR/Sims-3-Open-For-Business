from pathlib import Path
import sys,json,shutil
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B),str(B/'tools')]
from package_employee_yield_0315 import O,sha
import verify_ticket_0_21_2 as regression
def main():
 c=json.loads((B/'build/compile_manifest.json').read_text(encoding='utf8'));stamp=json.loads((B/'build/ticket_0_21_2_stamp.json').read_text(encoding='utf8'));rows=json.loads((B/'build/ticket_0_21_2_tests.json').read_text(encoding='utf8'));m=json.loads((O/'candidate/manifest.json').read_text(encoding='utf8'));v=json.loads((O/'yield_verification.json').read_text(encoding='utf8'))
 assert c['version']=='0.30.15.0'and len(c['sources'])==182
 assert len(rows)==59 and all(r['exit_code']==0 for r in rows)
 assert stamp['status']=='PASS'and stamp['inputs']==regression.inputs()and stamp['report_sha256']==sha(B/'build/ticket_0_21_2_tests.json')
 assert c['assembly_sha256']==stamp['assembly_sha256']==m['assembly_sha256']==sha(O/'Elanvr_OpenForBusiness.dll')==sha(B/'build/Elanvr_OpenForBusiness.dll')
 for p,h in c['sources'].items():assert sha(B/p)==sha(O/'sources'/p)==h
 old=json.loads((O/'baseline/compile_manifest.json').read_text(encoding='utf8'))['sources']
 changed={Path(p).name for p,h in c['sources'].items()if p in old and old[p]!=h};added=set(c['sources'])-set(old)
 assert changed=={'Bootstrap.cs','EmployeeDuty.cs','RestaurantHostDuty.cs','RestaurantChefDuty.cs','Interactions.cs','SalonWork.cs','RestaurantNative.cs','RestaurantReception.cs','RestaurantFlow.cs'},changed
 assert {Path(p).as_posix()for p in added}=={'src/EmployeeRouting.cs'}and not set(old)-set(c['sources'])
 assert v['status']=='PASS'and not v['native_game_executed']and len(v['negative_controls'])==4 and '59 employee yield checks passed'in v['output']
 for p,h in v['inputs'].items():assert sha(p)==h
 flow=next(r for r in rows if r['name']=='RestaurantFlowTests');assert '72 restaurant coordinator/accounting assertions passed'in flow['output']
 evidence=json.loads((O/'research/session_evidence.json').read_text(encoding='utf8'));assert evidence['sha256']==sha(evidence['trace'])
 assert any('step=FAIL Seat; member=171;'in r['text']and 'hostReturned=False'in r['text']for r in evidence['selected'])
 assert m['package_sha256']==sha(O/'candidate/Elanvr_OpenForBusiness_TS3.package')and m['unchanged_resources']==4715 and m['added_resources']==0 and m['changed_existing_resources']==1
 m.update(status='PASS',regression_suites=59,yield_checks=59,negative_controls=4,restaurant_flow_checks=72,game_validation_pending=True)
 (O/'candidate/manifest.json').write_text(json.dumps(m,indent=2),encoding='utf8')
 for n in ['ticket_0_21_2_tests.json','ticket_0_21_2_stamp.json']:shutil.copyfile(B/'build'/n,O/n)
 shutil.copyfile(B/'docs/EMPLEADOS_CEDER_PASO_0_30_15.md',O/'candidate/LEEME.md')
 print('0.30.15 gate PASS: 59 suites, 59 yield checks, 72 restaurant checks, four negatives, 4715 resources preserved')
if __name__=='__main__':main()
