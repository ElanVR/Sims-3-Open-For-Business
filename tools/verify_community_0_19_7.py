"""Public player shopping plus private business and checkout regressions."""
from pathlib import Path
import sys,json,hashlib,subprocess
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B/'tools'),str(B/'tests'),str(B)]
import verify_clothing_0_19_6 as regression
FEATURES=[('CommunityRestaurantStaff','tests/run_community_restaurant_tests.py')]
def sha(p):return hashlib.sha256(p.read_bytes()).hexdigest()
def inputs():
 result=regression.inputs();paths=[B/'tools/verify_community_0_19_7.py',B/'tools/build_community_0_19_7.py',B/'docs/RESTAURANTES_COMUNITARIOS_0_19_7.md']
 result.update({p.relative_to(B).as_posix():sha(p)for p in paths});return result
def main():
 before=inputs();regression.main();reports=json.loads((B/'build/clothing_0_19_6_tests.json').read_text(encoding='utf8'))
 for name,file in FEATURES:
  p=subprocess.run([sys.executable,str(B/file)],capture_output=True,text=True);reports.append(dict(name=name,exit_code=p.returncode,output=p.stdout,stderr=p.stderr));print(name,p.returncode,p.stdout,p.stderr,flush=True)
 report=B/'build/community_0_19_7_tests.json';report.write_text(json.dumps(reports,indent=2),encoding='utf8')
 if any(r['exit_code']for r in reports)or before!=inputs():raise ValueError('Failed regression or changed verification inputs')
 (B/'build/community_0_19_7_stamp.json').write_text(json.dumps(dict(status='PASS',version='0.19.7',assembly_sha256=sha(B/'build/Elanvr_OpenForBusiness.dll'),report_sha256=sha(report),inputs=before,test_suites=len(reports),native_game_executed=False),indent=2),encoding='utf8');print('Community restaurant staffing gate PASS; suites=',len(reports))
if __name__=='__main__':main()
