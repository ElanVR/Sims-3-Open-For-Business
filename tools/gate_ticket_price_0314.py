from pathlib import Path
import sys,json,shutil
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B),str(B/'tools')]
from package_ticket_price_0314 import O,sha
from dbpf import read_index,read_resource
from build_localization_stbl_0300 import read_table
from verify_ticket_flow_0312 import member
import verify_ticket_0_21_2 as regression
def main():
 c=json.loads((B/'build/compile_manifest.json').read_text(encoding='utf8'));stamp=json.loads((B/'build/ticket_0_21_2_stamp.json').read_text(encoding='utf8'));rows=json.loads((B/'build/ticket_0_21_2_tests.json').read_text(encoding='utf8'));m=json.loads((O/'candidate/manifest.json').read_text(encoding='utf8'));v=json.loads((O/'price_verification.json').read_text(encoding='utf8'))
 assert c['version']=='0.30.14.0'and len(c['sources'])==181
 assert len(rows)==59 and all(r['exit_code']==0 for r in rows)
 assert stamp['status']=='PASS'and stamp['inputs']==regression.inputs()and stamp['report_sha256']==sha(B/'build/ticket_0_21_2_tests.json')
 assert c['assembly_sha256']==stamp['assembly_sha256']==m['assembly_sha256']==sha(B/'build/Elanvr_OpenForBusiness.dll')==sha(O/'Elanvr_OpenForBusiness.dll')
 for p,h in c['sources'].items():assert sha(B/p)==sha(O/'sources'/p)==h
 old=json.loads((O/'baseline/compile_manifest.json').read_text(encoding='utf8'))['sources'];added=set(c['sources'])-set(old);changed={Path(p).name for p,h in c['sources'].items()if p in old and old[p]!=h}
 assert {Path(p).name for p in added}=={'TicketPriceDialog.cs','TicketPriceRules.cs'}
 assert changed=={'Bootstrap.cs','BusinessModel.cs','CommercialBusiness.cs','OFBLocalization.cs'},changed
 assert v['status']=='PASS'and v['negative_controls']==5 and not v['native_game_executed']
 assert '114 ticket price UI/rule checks passed'in v['output']and '50284 numeric localization checks'in v['numeric_output']
 for p,h in v['inputs'].items():assert sha(p)==h
 # The proven numeric API/formatter stays identical; only its generated key tree grows.
 oldsource=(O/'baseline/sources/src/OFBLocalization.cs').read_text(encoding='utf8');source=(B/'src/OFBLocalization.cs').read_text(encoding='utf8')
 for label in ('public static string Locale','public static bool NativeFontRequired','public static string Text('):assert member(source,label)==member(oldsource,label)
 base=O/'baseline/Elanvr_OpenForBusiness_TS3.package';new=O/'candidate/Elanvr_OpenForBusiness_TS3.package';ni={e[:3]:e for e in read_index(new)}
 for e in read_index(base):
  if e[0]!=0x220557da:continue
  a=read_table(read_resource(base,e));b=read_table(read_resource(new,ni[e[:3]]));assert len(b)==len(a)+7 and all(b[k]==value for k,value in a.items())
 assert m['package_sha256']==sha(new)and m['unchanged_resources']==4632 and m['resources']==4716
 m.update(status='PASS',regression_suites=59,ui_checks=114,localization_checks=50284,negative_controls=5,game_validation_pending=True)
 (O/'candidate/manifest.json').write_text(json.dumps(m,ensure_ascii=False,indent=2),encoding='utf8')
 for name in ('ticket_0_21_2_tests.json','ticket_0_21_2_stamp.json'):shutil.copyfile(B/'build'/name,O/name)
 shutil.copyfile(B/'docs/ELECTRON_TICKET_PRECIOS_0_30_14.md',O/'candidate/LEEME.md');print('0.30.14 gate PASS: 59 suites, 114 UI checks, 50284 numeric localization checks, 5 negative controls')
if __name__=='__main__':main()
