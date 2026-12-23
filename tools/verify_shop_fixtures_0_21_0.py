"""Original commercial regressions plus production fixture and packed-resource checks."""
from pathlib import Path
import sys,json,hashlib,subprocess
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B/'tools'),str(B/'tests'),str(B)]
import verify_commercial_0_20_0 as regression
FEATURES=[('ShopFixtureRuntime','tests/run_fixture_runtime_tests.py'),('ShopFixtureAssets','tools/verify_fixture_assets.py'),('CarDisplayPlacementAssets','tools/verify_car_display_fix.py')]
def sha(p):return hashlib.sha256(p.read_bytes()).hexdigest()
def inputs():
 result=regression.inputs();paths=[B/'docs/EXPOSITORES_0_21_0.md',B/'tools/generate_fixture_catalog.py',B/'tools/build_fixture_motion.py',B/'tools/build_car_display_fix.py',B/'tools/verify_car_display_fix.py']
 paths += [p for pattern in ['*fixture*.py','Fixture*.cs']for p in(B/'tools').glob(pattern)]
 paths += [p for p in (B/'research/shop_fixtures').rglob('*')if p.is_file()]
 for folder in ['local_ts3_shop_fixtures','local_ts3_fixture_motion','local_ts3_car_display_fix']:
  manifest=B/folder/'manifest.json';paths.append(manifest);paths +=[B/folder/r['file']for r in json.loads(manifest.read_text(encoding='utf8'))['resources']]
 result.update({p.relative_to(B).as_posix():sha(p)for p in paths});return result
def main():
 before=inputs();regression.main();reports=json.loads((B/'build/commercial_0_20_0_tests.json').read_text(encoding='utf8'))
 for name,file in FEATURES:
  p=subprocess.run([sys.executable,str(B/file)],capture_output=True,text=True);reports.append(dict(name=name,exit_code=p.returncode,output=p.stdout,stderr=p.stderr));print(name,p.returncode,p.stdout,p.stderr,flush=True)
 report=B/'build/shop_fixtures_0_21_0_tests.json';report.write_text(json.dumps(reports,indent=2),encoding='utf8')
 if any(r['exit_code']for r in reports)or before!=inputs():raise ValueError('Failed regression/feature or changed inputs')
 (B/'build/shop_fixtures_0_21_0_stamp.json').write_text(json.dumps(dict(status='PASS',version='0.21.0',assembly_sha256=sha(B/'build/Elanvr_OpenForBusiness.dll'),report_sha256=sha(report),inputs=before,test_suites=len(reports),native_game_executed=False),indent=2),encoding='utf8');print('Shop fixtures gate PASS; suites=',len(reports))
if __name__=='__main__':main()
