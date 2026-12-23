"""Focused animation/lifecycle regression gate. Does not run or control TS3."""
from pathlib import Path
import sys,json,hashlib,subprocess
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B/'tests'),str(B/'tools'),str(B)]
CASES={'MetadataChecks','BootstrapTests','RestaurantCustomerTests','RestaurantFlowTests','RestaurantDiagnosticsTests','RestaurantSeatedTests','RestaurantHandoffTests','RestaurantChefDutyTests','RestaurantReceptionRouteTests','CheckoutRebuildTests','SoloTradeAnimationTests','ShoppingBagPostureTests','ClothingRuntimeTests','ClothingRulesTests','ClothingRomanceRulesTests'}
EXTRAS=[('RestaurantServiceCycleTests','tests/run_restaurant_service_cycle_tests.py'),('RestaurantAnimationBridgeTests','tests/run_restaurant_animation_bridge_tests.py'),('RestaurantCourseProductionTests','tests/run_restaurant_course_tests.py'),('RestaurantBatchProductionTests','tests/run_restaurant_batch_tests.py'),('AnimationTransitionsAssetTests','tests/verify_animation_transitions.py'),('NativeSacsRequestContractTests','tests/verify_native_sacs_request_contract.py')]

def sha(p):return hashlib.sha256(p.read_bytes()).hexdigest()
def inputs():
 files=[p for folder in['src','tests']for p in(B/folder).glob('*')if p.suffix in('.cs','.py','.tsv')]
 files+=list((B/'local_ts3_animation_transitions').glob('*'))
 files+=[B/'tools'/n for n in['build_animation_transitions_0_17_5.py','verify_animation_transitions_0_17_5.py','build_animation_candidate_0_17_5.py']]
 return{p.relative_to(B).as_posix():sha(p)for p in sorted(files)if p.is_file()}

def main():
 initial=inputs();text=(B/'tests/run_tests.py').read_text();start=text.index('for name,models in cases:');end=text.index("p=subprocess.run([sys.executable,str(BASE/'tests/verify_native_sacs_request_contract.py')]")
 env={'__file__':str(B/'tests/run_tests.py'),'__name__':'focused_animation_checks'};exec(text[:start],env);env['cases']=[c for c in env['cases']if c[0]in CASES]
 if{c[0]for c in env['cases']}!=CASES:raise ValueError('Missing production-method cases')
 exec(text[start:end],env);reports=env['reports']
 for name,file in EXTRAS:
  p=subprocess.run([sys.executable,str(B/file)],capture_output=True,text=True);reports.append(dict(name=name,exit_code=p.returncode,output=p.stdout,stderr=p.stderr));print(name,p.returncode,p.stdout,p.stderr,flush=True)
 report=B/'build/animation_transitions_0_17_5_tests.json';report.write_text(json.dumps(reports,indent=2))
 if any(r['exit_code']for r in reports)or inputs()!=initial:raise ValueError('Focused regression failed or inputs changed')
 stamp=dict(status='PASS',assembly_sha256=sha(B/'build/Elanvr_OpenForBusiness.dll'),inputs=initial,report_sha256=sha(report),test_suites=len(reports),native_game_executed=False)
 (B/'build/animation_transitions_0_17_5_stamp.json').write_text(json.dumps(stamp,indent=2));print('Animation transition verification PASS; suites=',len(reports))
if __name__=='__main__':main()
