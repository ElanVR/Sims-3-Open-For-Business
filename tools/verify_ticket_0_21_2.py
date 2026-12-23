"""Complete approved regression gate plus original ticket bytecode and adapter."""
from pathlib import Path
import sys,json,hashlib,subprocess
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B/'tools'),str(B/'tests'),str(B)]
import verify_shop_fixtures_0_21_0 as regression
FEATURES=[('OriginalTicketLua','tools/ticket_lua_oracle.py'),('TicketNativeVenueAdapter','tests/run_ticket_venue_tests.py')]
def sha(p):return hashlib.sha256(p.read_bytes()).hexdigest()
def inputs():
 result=regression.inputs();paths=[B/'tools/CatalogRepairTool.cs',B/'tools/build_preset_id_repairs.py',B/'tools/verify_ticket_0_21_2.py',B/'tools/ticket_lua_oracle.py']
 paths += list((B/'research/ticket_0_21_2').glob('*.json'))
 manifest=B/'local_ts3_ticket_0_21_2/manifest.json';paths.append(manifest)
 paths += [manifest.parent/r['file']for r in json.loads(manifest.read_text())['resources']]
 result.update({p.relative_to(B).as_posix():sha(p)for p in paths});return result
def main():
 before=inputs();regression.main();reports=json.loads((B/'build/shop_fixtures_0_21_0_tests.json').read_text())
 for name,file in FEATURES:
  p=subprocess.run([sys.executable,str(B/file)],capture_output=True,text=True);reports.append(dict(name=name,exit_code=p.returncode,output=p.stdout,stderr=p.stderr));print(name,p.returncode,p.stdout,p.stderr,flush=True)
 report=B/'build/ticket_0_21_2_tests.json';report.write_text(json.dumps(reports,indent=2))
 if any(r['exit_code']for r in reports)or before!=inputs():raise ValueError('Failed tests or changed verification inputs')
 stamp=dict(status='PASS',version='0.21.2',assembly_sha256=sha(B/'build/Elanvr_OpenForBusiness.dll'),report_sha256=sha(report),inputs=before,test_suites=len(reports),native_game_executed=False)
 (B/'build/ticket_0_21_2_stamp.json').write_text(json.dumps(stamp,indent=2));print('Ticket gate PASS; suites=',len(reports))
if __name__=='__main__':main()
