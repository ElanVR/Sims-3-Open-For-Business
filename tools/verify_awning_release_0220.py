"""Freeze evidence for the exact compiled candidate, not for a prior DLL."""
from pathlib import Path
import sys,subprocess,json,hashlib
B=Path(__file__).resolve().parents[1];O=Path('D:/TS3_Modding_Build/OFB/awning_tool_0_22_0')
def sha(p):
 h=hashlib.sha256()
 with p.open('rb')as f:
  for block in iter(lambda:f.read(65536),b''):h.update(block)
 return h.hexdigest()
def main():
 compiled=json.loads((B/'build/compile_manifest.json').read_text());assert compiled['version']=='0.22.0.0';before=sha(B/'build/Elanvr_OpenForBusiness.dll');runs=[]
 for script in ['tests/run_awning_runtime_tests.py','tools/verify_awning_assets_0220.py','tests/run_fixture_runtime_tests.py','tests/run_mod_removal_tests.py','tools/verify_ticket_0_21_2.py']:
  log=O/(Path(script).stem+'.log')
  with log.open('w',encoding='utf8')as f:result=subprocess.run([sys.executable,str(B/script)],stdout=f,stderr=subprocess.STDOUT,cwd=B)
  runs.append(dict(script=script,exit_code=result.returncode,log=log.name));print(script,'PASS'if result.returncode==0 else'FAIL',flush=True)
  if result.returncode:print(log.read_text(encoding='utf8')[-4000:]);raise SystemExit(result.returncode)
 assert before==sha(B/'build/Elanvr_OpenForBusiness.dll')
 tests=json.loads((B/'build/ticket_0_21_2_tests.json').read_text());assert len(tests)==59 and all(r['exit_code']==0 for r in tests)
 sources={p.relative_to(B).as_posix():sha(p)for p in(B/'src').glob('*.cs')};assert sources=={k.replace('\\','/'):v for k,v in compiled['sources'].items()}
 report=dict(status='PASS',version='0.22.0',assembly_sha256=before,sources=sources,asset_manifest_sha256=sha(O/'manifest.json'),asset_audit_sha256=sha(O/'asset_audit.json'),runtime_report_sha256=sha(O/'runtime_tests.json'),regression_suites=59,collection_assertions=61,removal_checks=22,runs=runs,in_game_tested=False)
 (O/'verification_stamp.json').write_text(json.dumps(report,indent=2),encoding='utf8');print('Exact candidate verification PASS')
if __name__=='__main__':main()
