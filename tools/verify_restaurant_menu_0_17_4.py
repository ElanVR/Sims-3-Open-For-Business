"""Focused production-method regression checks for reception modal acknowledgement."""
from pathlib import Path
import sys,json,hashlib,subprocess
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B/'tests'),str(B/'tools'),str(B)]
def sha(p):return hashlib.sha256(p.read_bytes()).hexdigest()
def inputs():return{p.relative_to(B).as_posix():sha(p)for folder in['tests','src']for p in sorted((B/folder).glob('*'))if p.suffix in('.cs','.py','.tsv')}
def main():
 initial=inputs()
 # Reuse the repository's exact compile/extraction case loop, selecting only
 # relevant cases. Do not present unrelated historical suites as new results.
 text=(B/'tests/run_tests.py').read_text();start=text.index('for name,models in cases:');end=text.index("p=subprocess.run([sys.executable,str(BASE/'tests/verify_native_sacs_request_contract.py')]")
 env={'__file__':str(B/'tests/run_tests.py'),'__name__':'focused_restaurant_menu_checks'}
 exec(text[:start],env)
 wanted={'RestaurantCustomerTests','RestaurantFlowTests','RestaurantDiagnosticsTests','RestaurantRulesTests','MetadataChecks'}
 env['cases']=[case for case in env['cases']if case[0]in wanted]
 if{case[0]for case in env['cases']}!=wanted:raise ValueError('Missing production-method cases')
 exec(text[start:end],env);reports=env['reports']
 for name,file in[('RestaurantCourseProductionTests','run_restaurant_course_tests.py'),('RestaurantServiceCycleTests','run_restaurant_service_cycle_tests.py')]:
  p=subprocess.run([sys.executable,str(B/'tests'/file)],capture_output=True,text=True);reports.append(dict(name=name,exit_code=p.returncode,output=p.stdout,stderr=p.stderr));print(name,p.returncode,p.stdout,p.stderr,flush=True)
 if any(r['exit_code']for r in reports)or inputs()!=initial:raise ValueError('Failed focused regression or inputs changed')
 report=B/'build/restaurant_menu_0_17_4_tests.json';report.write_text(json.dumps(reports,indent=2))
 stamp=dict(status='PASS',assembly_sha256=sha(B/'build/Elanvr_OpenForBusiness.dll'),inputs=initial,report_sha256=sha(report),test_suites=len(reports),native_game_executed=False)
 (B/'build/restaurant_menu_0_17_4_stamp.json').write_text(json.dumps(stamp,indent=2));print('Focused restaurant menu verification PASS; suites=',len(reports))
if __name__=='__main__':main()
