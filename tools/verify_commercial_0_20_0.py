"""Feature gate plus all fifty approved business regression suites."""
from pathlib import Path
import sys,json,hashlib,subprocess
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B/'tools'),str(B/'tests'),str(B)]
import verify_restaurant_0_19_8 as regression
FEATURES=[('CommercialAdmission','tests/run_commercial_runtime_tests.py'),('CommercialVehicleSale','tests/run_commercial_vehicle_tests.py'),('CommercialCustomerDuty','tests/run_commercial_duty_tests.py'),('CommercialPackedAssets','tools/verify_commercial_assets.py')]
def sha(p):return hashlib.sha256(p.read_bytes()).hexdigest()
def inputs():
 result=regression.inputs();paths=[B/'docs/OBJETOS_COMERCIALES_0_20_0.md']
 paths += [p for pattern in ['*commercial*.py','Commercial*.cs']for p in (B/'tools').glob(pattern)]
 paths += [p for p in (B/'research/commercial_objects').rglob('*')if p.is_file()]
 paths += [B/'research/customer_audit/original_customer_tuning.json']
 for folder in ['local_ts3_commercial_objects','local_ts3_commercial_animations']:
  paths.append(B/folder/'manifest.json');paths += [B/folder/r['file']for r in json.loads((B/folder/'manifest.json').read_text(encoding='utf8'))['resources']]
 result.update({p.relative_to(B).as_posix():sha(p)for p in paths});return result
def main():
 before=inputs();regression.main();reports=json.loads((B/'build/restaurant_0_19_8_tests.json').read_text(encoding='utf8'))
 for name,file in FEATURES:
  p=subprocess.run([sys.executable,str(B/file)],capture_output=True,text=True);reports.append(dict(name=name,exit_code=p.returncode,output=p.stdout,stderr=p.stderr));print(name,p.returncode,p.stdout,p.stderr,flush=True)
 report=B/'build/commercial_0_20_0_tests.json';report.write_text(json.dumps(reports,indent=2),encoding='utf8')
 if any(r['exit_code']for r in reports)or before!=inputs():raise ValueError('Failed regression/feature or changed inputs')
 (B/'build/commercial_0_20_0_stamp.json').write_text(json.dumps(dict(status='PASS',version='0.20.0',assembly_sha256=sha(B/'build/Elanvr_OpenForBusiness.dll'),report_sha256=sha(report),inputs=before,test_suites=len(reports),native_game_executed=False),indent=2),encoding='utf8');print('Commercial gate PASS; suites=',len(reports))
if __name__=='__main__':main()
