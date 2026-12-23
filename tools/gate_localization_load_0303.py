"""Finalize the prepared numeric-localization candidate after the full gate."""
from pathlib import Path
import json,sys,hashlib,shutil
B=Path(__file__).resolve().parents[1];O=Path('D:/TS3_Modding_Build/OFB/localization_load_0_30_3')
sys.path[:0]=[str(B),str(B/'tools')]
import verify_ticket_0_21_2 as gate
def sha(p):return hashlib.sha256(Path(p).read_bytes()).hexdigest()
def main():
 compiled=json.loads((B/'build/compile_manifest.json').read_text());stamp=json.loads((B/'build/ticket_0_21_2_stamp.json').read_text());tests=json.loads((B/'build/ticket_0_21_2_tests.json').read_text())
 assert len(tests)==59 and all(r['exit_code']==0 for r in tests)
 assert stamp['status']=='PASS'and stamp['inputs']==gate.inputs()and stamp['report_sha256']==sha(B/'build/ticket_0_21_2_tests.json')
 assert compiled['version']=='0.30.3.0'and compiled['assembly_sha256']==stamp['assembly_sha256']==sha(O/'Elanvr_OpenForBusiness.dll')==sha(B/'build/Elanvr_OpenForBusiness.dll')
 for p,h in compiled['sources'].items():assert sha(B/p)==sha(O/'sources'/p)==h
 report=json.loads((O/'numeric_verification.json').read_text());assert report['status']=='PASS'and report['locales']==23 and len(report['negative_controls'])==2
 for p,h in report['inputs'].items():assert sha(p)==h
 native=json.loads((O/'native_contract_verification.json').read_text());assert native['status']=='PASS'and all(native['compiled_checks'].values())and native['python_numeric_key_parity']==1023
 m=json.loads((O/'candidate/manifest.json').read_text());assert m['package_sha256']==sha(O/'candidate/Elanvr_OpenForBusiness_TS3.package')and m['assembly_sha256']==compiled['assembly_sha256']and m['unchanged_resources']==4142 and m['translations_changed']==0
 proof=dict(status='PASS',version='0.30.3',regression_suites=59,numeric_checks=49962,negative_controls=2,sources=compiled['sources'],assembly_sha256=compiled['assembly_sha256'],package_sha256=m['package_sha256'],native_game_tested=False)
 (O/'verification_stamp.json').write_text(json.dumps(proof,indent=2));m.update(status='PASS',regression_suites=59,numeric_checks=49962,negative_controls=2);(O/'candidate/manifest.json').write_text(json.dumps(m,indent=2))
 for n in ['ticket_0_21_2_tests.json','ticket_0_21_2_stamp.json']:shutil.copyfile(B/'build'/n,O/n)
 print('0.30.3 gate PASS; native save loading still pending.')
if __name__=='__main__':main()
