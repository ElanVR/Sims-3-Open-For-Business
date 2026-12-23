from pathlib import Path
import sys,json,shutil,re
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B),str(B/'tools')]
from package_ticket_flow_0312 import O,sha
import verify_ticket_0_21_2 as regression
def main():
 c=json.loads((B/'build/compile_manifest.json').read_text(encoding='utf8'));stamp=json.loads((B/'build/ticket_0_21_2_stamp.json').read_text(encoding='utf8'));rows=json.loads((B/'build/ticket_0_21_2_tests.json').read_text(encoding='utf8'));m=json.loads((O/'candidate/manifest.json').read_text(encoding='utf8'));v=json.loads((O/'flow_verification.json').read_text(encoding='utf8'))
 assert len(rows)==59 and all(r['exit_code']==0 for r in rows)
 assert stamp['status']=='PASS'and stamp['inputs']==regression.inputs()and stamp['report_sha256']==sha(B/'build/ticket_0_21_2_tests.json')
 assert c['assembly_sha256']==stamp['assembly_sha256']==m['assembly_sha256']==sha(O/'Elanvr_OpenForBusiness.dll')==sha(B/'build/Elanvr_OpenForBusiness.dll')
 for p,h in c['sources'].items():assert sha(B/p)==sha(O/'sources'/p)==h
 old=json.loads((O/'baseline/compile_manifest.json').read_text(encoding='utf8'))['sources'];added=set(c['sources'])-set(old);changed={Path(p).name for p,h in c['sources'].items()if p in old and old[p]!=h}
 assert {Path(p).name for p in added}=={'TicketVisitors.cs','TicketBrowsing.cs','TicketDates.cs'}
 assert changed=={'Bootstrap.cs','BusinessSession.cs','MixedBusiness.cs','TicketAdmission.cs','BusinessSocial.cs','CommercialBusiness.cs','OFBDebug.cs'},changed
 assert v['status']=='PASS'and not v['native_game_executed']and v['negative_controls']>=1
 for p,h in v['sources'].items():assert sha(p)==h
 # Existing numeric keys and all language tables are reused byte for byte.
 keys=json.loads(Path('D:/TS3_Modding_Build/OFB/localization_load_0_30_3/key_manifest.json').read_text(encoding='utf8'))['keys'];used=[]
 for name in ('TicketBrowsing.cs','BusinessSocial.cs'):
  source=(B/'src'/name).read_text(encoding='utf8')
  for literal in re.findall(r'OFBLocalization\.Text\("((?:[^"\\]|\\.)*)"',source):
   text=json.loads('"'+literal+'"');assert text in keys,(name,text);used.append(text)
 assert m['package_sha256']==sha(O/'candidate/Elanvr_OpenForBusiness_TS3.package')and m['unchanged_resources']==4655 and m['added_resources']==0 and m['changed_existing_resources']==1
 m.update(status='PASS',regression_suites=59,negative_controls=v['negative_controls'],flow_checks=v['output'].split(' ticket flow checks')[0],localized_existing_phrases=len(set(used)),game_validation_pending=True)
 (O/'candidate/manifest.json').write_text(json.dumps(m,indent=2),encoding='utf8')
 for n in ['ticket_0_21_2_tests.json','ticket_0_21_2_stamp.json']:shutil.copyfile(B/'build'/n,O/n)
 shutil.copyfile(B/'docs/ELECTRON_TICKET_0_30_12.md',O/'candidate/LEEME.md');print('0.30.12 gate PASS: 59 regressions, production ticket flow and original Lua, 4655 other resources preserved')
if __name__=='__main__':main()
