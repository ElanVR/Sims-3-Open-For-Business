"""Retain prior salon contracts in new staging without overwriting old proof."""
from pathlib import Path
import importlib.util,json,subprocess,sys
from prepare_salon_staff_02810 import B,O,sha
def main():
 out=O/'regressions';out.mkdir(exist_ok=True)
 scripts=['verify_salon_local_browsing_0289.py','verify_salon_runtime_0280.py','verify_salon_offers_0289.py']
 for script in scripts:
  subprocess.run([sys.executable,str(B/'tools'/script),'--stage',str(out)],check=True,cwd=B)
 path=B/'tools/verify_salon_interactions_0289.py'
 spec=importlib.util.spec_from_file_location('salon_staff_prior_interactions',path)
 module=importlib.util.module_from_spec(spec);spec.loader.exec_module(module)
 module.O=out;module.T=out/'interaction_tests';module.T.mkdir(exist_ok=True)
 module.main()
 names=['local_browsing_verification.json','runtime_tests/runtime_tests.json','offers_verification.json','interactions_verification.json']
 reports={name:json.loads((out/name).read_text())for name in names}
 assert all(r['status']=='PASS'for r in reports.values())
 report=dict(status='PASS',reports=reports,inputs={str(B/'tools'/name):sha(B/'tools'/name)for name in scripts+['verify_salon_interactions_0289.py',Path(__file__).name]},native_game_executed=False)
 (O/'prior_salon_regressions.json').write_text(json.dumps(report,indent=2))
 print('Prior salon browsing, offers, service payment and paired-scene regressions PASS.')
if __name__=='__main__':main()
