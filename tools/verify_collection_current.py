"""The existing collection/removal gate against the current compiled version."""
from pathlib import Path
import sys,json,subprocess,hashlib
B=Path(__file__).resolve().parents[1]
def main():
    compiled=json.loads((B/'build/compile_manifest.json').read_text())
    digest=hashlib.sha256((B/'build/Elanvr_OpenForBusiness.dll').read_bytes()).hexdigest()
    assert compiled['assembly_sha256']==digest
    reports=[]
    for script in ['run_fixture_runtime_tests.py','run_mod_removal_tests.py']:
        p=subprocess.run([sys.executable,str(B/'tests'/script)],capture_output=True,text=True)
        reports.append(dict(script=script,exit_code=p.returncode,output=p.stdout,stderr=p.stderr));print(p.stdout,p.stderr,flush=True)
        assert p.returncode==0,script
    result=dict(status='PASS',version=compiled['version'],assembly_sha256=digest,suites=reports,native_game_executed=False)
    (B/'build/collection_current_tests.json').write_text(json.dumps(result,indent=2))
    print('Current collection gate PASS:',compiled['version'])
if __name__=='__main__':main()
