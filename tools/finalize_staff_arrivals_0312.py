from pathlib import Path
import sys,json,shutil
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B/'tools'),str(B/'tests'),str(B)]
from package_staff_arrivals_0312 import O,sha
import verify_ticket_0_21_2 as gate
def main():
 stamp=json.loads((B/'build/ticket_0_21_2_stamp.json').read_text(encoding='utf8'));report=B/'build/ticket_0_21_2_tests.json';rows=json.loads(report.read_text(encoding='utf8'))
 m=json.loads((O/'candidate/manifest.json').read_text(encoding='utf8'));compiled=json.loads((O/'compile_manifest.json').read_text(encoding='utf8'))
 assert stamp['status']=='PASS' and stamp['test_suites']==len(rows)==59 and all(r['exit_code']==0 for r in rows)
 assert stamp['report_sha256']==sha(report) and stamp['inputs']==gate.inputs()
 assert stamp['assembly_sha256']==m['assembly_sha256']==sha(B/'build/Elanvr_OpenForBusiness.dll')==sha(O/'Elanvr_OpenForBusiness.dll')
 assert sha(O/'candidate/Elanvr_OpenForBusiness_TS3.package')==m['package_sha256']
 assert all(sha(B/p)==h==sha(O/'sources'/p)for p,h in compiled['sources'].items())
 directed=json.loads((O/'tests/staff_arrivals.json').read_text(encoding='utf8'));assert directed['status']=='PASS' and '110 checks' in directed['output']
 assert all(sha(p)==h for p,h in directed['sources'].items())
 for n in ['overlapping_spawn','idle_leak','old_checkout_guard']:assert (O/'tests'/(n+'.exe')).exists() and (O/'tests'/(n+'.cs')).exists()
 baseline=json.loads((O/'baseline/compile_manifest.json').read_text(encoding='utf8'))['sources']
 for p,h in baseline.items():
  if Path(p).name not in m['changed_sources']:assert compiled['sources'][p]==h
 for n in ['ticket_0_21_2_stamp.json','ticket_0_21_2_tests.json']:shutil.copyfile(B/'build'/n,O/'tests'/n)
 verification=dict(status='PASS',regression_suites=59,directed_checks=110,negative_controls_rejected=3,native_game_tested=False,native_crash_cause_identified=False,source_hashes=compiled['sources'],directed_report=directed,regression_report_sha256=sha(report),test_hashes={n:sha(B/n)for n in ['tools/verify_staff_arrivals_0312.py','tests/StaffArrivalsTests0312.cs','tools/localization_test_support_0300.py']})
 (O/'tests/verification.json').write_text(json.dumps(verification,indent=2),encoding='utf8');m.update(status='PASS',regression_suites=59,directed_checks=110,negative_controls_rejected=3,native_crash_cause_identified=False,verification_report=str(O/'tests/verification.json'),verification_sha256=sha(O/'tests/verification.json'))
 (O/'candidate/manifest.json').write_text(json.dumps(m,indent=2),encoding='utf8');print('PASS: 59 suites; 110 directed checks; 3 rejected negative controls. Native crash cause remains unproven.')
if __name__=='__main__':main()
