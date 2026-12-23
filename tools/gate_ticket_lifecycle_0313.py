from pathlib import Path
import sys,json,shutil,re
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B),str(B/'tools')]
from package_ticket_lifecycle_0313 import O,sha
import verify_ticket_0_21_2 as regression

def main():
 c=json.loads((B/'build/compile_manifest.json').read_text(encoding='utf8'));stamp=json.loads((B/'build/ticket_0_21_2_stamp.json').read_text(encoding='utf8'));rows=json.loads((B/'build/ticket_0_21_2_tests.json').read_text(encoding='utf8'));m=json.loads((O/'candidate/manifest.json').read_text(encoding='utf8'));v=json.loads((O/'lifecycle_verification.json').read_text(encoding='utf8'))
 assert c['version']=='0.30.13.0'and len(c['sources'])==179
 assert len(rows)==59 and all(r['exit_code']==0 for r in rows)
 assert stamp['status']=='PASS'and stamp['inputs']==regression.inputs()and stamp['report_sha256']==sha(B/'build/ticket_0_21_2_tests.json')
 assert c['assembly_sha256']==stamp['assembly_sha256']==m['assembly_sha256']==sha(O/'Elanvr_OpenForBusiness.dll')==sha(B/'build/Elanvr_OpenForBusiness.dll')
 for p,h in c['sources'].items():assert sha(B/p)==sha(O/'sources'/p)==h
 old=json.loads((O/'baseline/compile_manifest.json').read_text(encoding='utf8'))['sources'];assert set(c['sources'])==set(old)
 changed={Path(p).name for p,h in c['sources'].items()if old[p]!=h}
 assert changed=={'Bootstrap.cs','BusinessModel.cs','BusinessSession.cs','BusinessUI.cs','CommercialBusiness.cs','TicketAdmission.cs','TicketVisitors.cs'},changed
 assert v['status']=='PASS'and not v['native_game_executed']and v['negative_controls']==5
 assert '45 ticket flow checks passed' in v['output']and '29 lifecycle checks passed'in v['output']
 for p,h in v['sources'].items():assert sha(p)==h
 evidence=json.loads((O/'research/session_evidence.json').read_text(encoding='utf8'));assert evidence['sha256']==sha(evidence['trace'])
 assert any(s['open']=='False'and s['admissionEnabled']=='True'for s in evidence['business_states'])
 # Shared creation reuses its existing numeric localized phrase. No STBL changes.
 keys=json.loads(Path('D:/TS3_Modding_Build/OFB/localization_load_0_30_3/key_manifest.json').read_text(encoding='utf8'))['keys']
 assert 'Negocio de {0}'in keys
 assert m['package_sha256']==sha(O/'candidate/Elanvr_OpenForBusiness_TS3.package')and m['unchanged_resources']==4655 and m['added_resources']==0 and m['changed_existing_resources']==1
 m.update(status='PASS',regression_suites=59,negative_controls=5,flow_checks=45,lifecycle_checks=29,localized_existing_phrases=1,game_validation_pending=True)
 (O/'candidate/manifest.json').write_text(json.dumps(m,indent=2),encoding='utf8')
 for n in ['ticket_0_21_2_tests.json','ticket_0_21_2_stamp.json']:shutil.copyfile(B/'build'/n,O/n)
 shutil.copyfile(B/'docs/ELECTRON_TICKET_0_30_13.md',O/'candidate/LEEME.md')
 print('0.30.13 gate PASS: 59 suites, 74 production flow/lifecycle checks, 5 negative controls, 4655 other resources preserved')
if __name__=='__main__':main()
