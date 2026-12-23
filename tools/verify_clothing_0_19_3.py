"""Exact UI selection -> visible trial outfit, plus the approved regression gate."""
from pathlib import Path
import sys,json,hashlib,subprocess
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B/'tools'),str(B/'tests'),str(B)]
import verify_clothing_0_19_2 as regression
FEATURES=[('ClothingSelectedVisibleTrial','tests/run_clothing_selected_trial_tests.py')]
def sha(p):return hashlib.sha256(p.read_bytes()).hexdigest()
def inputs():
 result=regression.inputs();paths=[B/'tools/verify_clothing_0_19_3.py',B/'tools/build_clothing_0_19_3.py',B/'docs/ROPA_SELECCION_PROBADOR_0_19_3.md']
 paths += [B/p for p in ['research/object_clone/Sim.cs','research/clothing/native/SimDescriptionCore.cs','research/clothing/native/OutfitUtils.cs','research/clothing/native/SimBuilder.cs']]
 result.update({p.relative_to(B).as_posix():sha(p)for p in paths});return result
def main():
 before=inputs();regression.main();reports=json.loads((B/'build/clothing_0_19_2_tests.json').read_text(encoding='utf8'))
 for name,file in FEATURES:
  p=subprocess.run([sys.executable,str(B/file)],capture_output=True,text=True);reports.append(dict(name=name,exit_code=p.returncode,output=p.stdout,stderr=p.stderr));print(name,p.returncode,p.stdout,p.stderr,flush=True)
 report=B/'build/clothing_0_19_3_tests.json';report.write_text(json.dumps(reports,indent=2),encoding='utf8')
 if any(r['exit_code']for r in reports)or before!=inputs():raise ValueError('Failed regression/feature or changed inputs during verification')
 stamp=dict(status='PASS',version='0.19.3',assembly_sha256=sha(B/'build/Elanvr_OpenForBusiness.dll'),report_sha256=sha(report),inputs=before,test_suites=len(reports),native_game_executed=False)
 (B/'build/clothing_0_19_3_stamp.json').write_text(json.dumps(stamp,indent=2),encoding='utf8');print('Selected visible clothing trial gate PASS; suites=',len(reports))
if __name__=='__main__':main()
