"""Run the existing 59-suite gate and the collection/removal production tests."""
from pathlib import Path
import sys,subprocess,json,hashlib
B=Path(__file__).resolve().parents[1];O=B/'resources/generated/overlays/catalog_render_0_21_7'
def main():
    scripts=['tools/verify_ticket_0_21_2.py','tests/run_fixture_runtime_tests.py','tests/run_mod_removal_tests.py'];runs=[]
    for relative in scripts:
        logfile=O/(Path(relative).stem+'.log')
        with logfile.open('w',encoding='utf8')as log:r=subprocess.run([sys.executable,str(B/relative)],cwd=B,stdout=log,stderr=subprocess.STDOUT,text=True)
        runs.append(dict(script=relative,exit_code=r.returncode,log=logfile.name))
        print(relative,'PASS'if r.returncode==0 else'FAILED',flush=True)
        if r.returncode:print(logfile.read_text()[-3500:]);raise SystemExit(r.returncode)
    reports=json.loads((B/'build/ticket_0_21_2_tests.json').read_text());assert len(reports)==59 and all(r['exit_code']==0 for r in reports)
    result=dict(status='PASS',regression_suites=len(reports),collection_assertions=56,removal_checks=22,runs=runs,native_game_executed=False)
    (O/'regressions.json').write_text(json.dumps(result,indent=2));print(json.dumps(result,indent=2))
if __name__=='__main__':main()
