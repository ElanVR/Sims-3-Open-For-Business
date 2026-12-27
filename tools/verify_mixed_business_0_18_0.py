"""Feature and regression gate; no game control or native engine execution."""
from pathlib import Path
import sys,json,hashlib,subprocess
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B/'tests'),str(B/'tools'),str(B)]
CASES={'MetadataChecks','BootstrapTests','RestaurantCustomerTests','RestaurantFlowTests','RestaurantDiagnosticsTests','RestaurantSeatedTests','RestaurantHandoffTests','RestaurantChefDutyTests','RestaurantReceptionRouteTests','CheckoutRebuildTests','SoloTradeAnimationTests','ShoppingBagPostureTests','ClothingRuntimeTests','ClothingRulesTests','ClothingRomanceRulesTests','RestaurantRegistrationTests','BusinessLotScopeTests','SignFlowTests','RetailFlowTests','BrowseFlowTests','CustomerRuntimeTests','EmployeeFeelingsTests'}
EXTRAS=[('RestaurantServiceCycleTests','tests/run_restaurant_service_cycle_tests.py'),('RestaurantAnimationBridgeTests','tests/run_restaurant_animation_bridge_tests.py'),('RestaurantCourseProductionTests','tests/run_restaurant_course_tests.py'),('RestaurantBatchProductionTests','tests/run_restaurant_batch_tests.py'),('NativeSacsRequestContractTests','tests/verify_native_sacs_request_contract.py'),('MixedBusinessRuntimeTests','tests/run_mixed_business_tests.py'),('SaleTalkTests0410','tests/run_sale_talk_tests_0410.py')]
def sha(p):return hashlib.sha256(p.read_bytes()).hexdigest()
def inputs():
 files=[p for folder in ['src','tests']for p in (B/folder).glob('*')if p.suffix in ('.cs','.py','.tsv')]
 files+=[B/'tools/verify_mixed_business_0_18_0.py',B/'tools/build_mixed_business_0_18_0.py']
 return {p.relative_to(B).as_posix():sha(p)for p in sorted(files)if p.is_file()}
def main():
 initial=inputs();source=(B/'tests/run_tests.py').read_text();start=source.index('for name,models in cases:');end=source.index("p=subprocess.run([sys.executable,str(BASE/'tests/verify_native_sacs_request_contract.py')]")
 env={'__file__':str(B/'tests/run_tests.py'),'__name__':'mixed_business_regression_checks'};exec(source[:start],env);env['cases']=[c for c in env['cases']if c[0]in CASES]
 if {c[0]for c in env['cases']}!=CASES:raise ValueError('Missing regression cases')
 exec(source[start:end],env);reports=env['reports']
 for name,file in EXTRAS:
  p=subprocess.run([sys.executable,str(B/file)],capture_output=True,text=True);reports.append(dict(name=name,exit_code=p.returncode,output=p.stdout,stderr=p.stderr));print(name,p.returncode,p.stdout,p.stderr,flush=True)
 report=B/'build/mixed_business_0_18_0_tests.json';report.write_text(json.dumps(reports,indent=2))
 if any(r['exit_code']for r in reports)or inputs()!=initial:raise ValueError('Regression failed or inputs changed')
 stamp=dict(status='PASS',assembly_sha256=sha(B/'build/Elanvr_OpenForBusiness.dll'),inputs=initial,report_sha256=sha(report),test_suites=len(reports),native_game_executed=False)
 (B/'build/mixed_business_0_18_0_stamp.json').write_text(json.dumps(stamp,indent=2));print('Mixed business verification PASS; suites=',len(reports))
if __name__=='__main__':main()
