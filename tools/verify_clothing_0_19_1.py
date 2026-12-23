"""Clothing performance/dialog gate plus the 38 approved feature regressions."""
from pathlib import Path
import sys,json,hashlib,subprocess
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B/'tools'),str(B/'tests'),str(B)]
import verify_clothing_0_19_0 as regression
FEATURES=[('ClothingOriginalDialogsFlow','tests/run_clothing_ui_flow_tests.py'),('ClothingOriginalDialogsAssets','tests/verify_clothing_ui_0_19_1.py')]
def sha(p):return hashlib.sha256(p.read_bytes()).hexdigest()
def inputs():
 result=regression.inputs();paths=[B/'tools'/n for n in ['verify_clothing_0_19_1.py','build_clothing_0_19_1.py','build_clothing_ui_0_19_1.py']]
 paths+=[B/'docs/ROPA_RENDIMIENTO_UI_0_19_1.md',B/'local_ts3_clothing_ui_0_19_1/manifest.json',B/'local_ts3_clothing_ui_0_19_1/sources.json']
 m=json.loads((B/'local_ts3_clothing_ui_0_19_1/manifest.json').read_text(encoding='utf8'));paths+=[B/'local_ts3_clothing_ui_0_19_1'/r['file']for r in m['resources']];paths+=[B/r['file']for r in m['layouts']]
 result.update({p.relative_to(B).as_posix():sha(p)for p in paths});return result
def main():
 before=inputs();regression.main();reports=json.loads((B/'build/clothing_0_19_0_tests.json').read_text(encoding='utf8'))
 for name,file in FEATURES:
  p=subprocess.run([sys.executable,str(B/file)],capture_output=True,text=True);reports.append(dict(name=name,exit_code=p.returncode,output=p.stdout,stderr=p.stderr));print(name,p.returncode,p.stdout,p.stderr,flush=True)
 report=B/'build/clothing_0_19_1_tests.json';report.write_text(json.dumps(reports,indent=2),encoding='utf8')
 if any(r['exit_code']for r in reports)or before!=inputs():raise ValueError('Failed regression/feature or changed inputs during gate')
 stamp=dict(status='PASS',version='0.19.1',assembly_sha256=sha(B/'build/Elanvr_OpenForBusiness.dll'),report_sha256=sha(report),inputs=before,test_suites=len(reports),native_game_executed=False)
 (B/'build/clothing_0_19_1_stamp.json').write_text(json.dumps(stamp,indent=2),encoding='utf8');print('Clothing performance/dialog gate PASS; suites=',len(reports))
if __name__=='__main__':main()
