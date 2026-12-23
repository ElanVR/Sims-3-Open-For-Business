"""Collection/reload/consolidation regressions against actual production code."""
from pathlib import Path
import sys,json,hashlib,subprocess
B=Path(__file__).resolve().parents[1]
def sha(p):return hashlib.sha256(p.read_bytes()).hexdigest()
def inputs():
 paths=list((B/'src').glob('*.cs'))+[B/'tests'/x for x in ['run_fixture_runtime_tests.py','FixtureRuntimeTests.cs','run_mod_removal_tests.py','ModRemovalBoundary.cs','ModRemovalTests.cs']]+[Path(__file__)]
 return{p.relative_to(B).as_posix():sha(p)for p in paths}
def main():
 before=inputs();reports=[]
 for name,file in [('ProductionCollectionReloadAndMerge','run_fixture_runtime_tests.py'),('ModRemoval','run_mod_removal_tests.py')]:
  r=subprocess.run([sys.executable,str(B/'tests'/file)],capture_output=True,text=True);reports.append(dict(name=name,exit_code=r.returncode,output=r.stdout,stderr=r.stderr));print(name,r.returncode,r.stdout,r.stderr,flush=True)
 assert before==inputs()and all(r['exit_code']==0 for r in reports)
 compiled=json.loads((B/'build/compile_manifest.json').read_text());assert compiled['version']=='0.21.4.0'and compiled['assembly_sha256']==sha(B/'build/Elanvr_OpenForBusiness.dll')
 result=dict(status='PASS',version='0.21.4',inputs=before,assembly_sha256=compiled['assembly_sha256'],suites=reports,native_game_executed=False)
 (B/'build/collection_0_21_4_tests.json').write_text(json.dumps(result,indent=2));print('Collection gate PASS')
if __name__=='__main__':main()
