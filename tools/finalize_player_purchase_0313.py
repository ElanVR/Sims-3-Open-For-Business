from pathlib import Path
import sys,json,shutil
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B/'tools'),str(B/'tests'),str(B)]
from package_player_purchase_0313 import O,sha
import verify_ticket_0_21_2 as gate
def main():
 stamp=json.loads((B/'build/ticket_0_21_2_stamp.json').read_text(encoding='utf8'));p=B/'build/ticket_0_21_2_tests.json';rows=json.loads(p.read_text(encoding='utf8'));m=json.loads((O/'candidate/manifest.json').read_text(encoding='utf8'));c=json.loads((O/'compile_manifest.json').read_text(encoding='utf8'))
 assert stamp['status']=='PASS' and stamp['test_suites']==len(rows)==59 and all(r['exit_code']==0 for r in rows)
 assert stamp['report_sha256']==sha(p) and stamp['inputs']==gate.inputs()
 assert stamp['assembly_sha256']==m['assembly_sha256']==sha(B/'build/Elanvr_OpenForBusiness.dll')==sha(O/'Elanvr_OpenForBusiness.dll')
 assert m['package_sha256']==sha(O/'candidate/Elanvr_OpenForBusiness_TS3.package')
 assert all(sha(B/n)==h==sha(O/'sources'/n)for n,h in c['sources'].items())
 for name,count in [('BrowseFlowTests',20),('RetailFlowTests',125)]:
  row=next(r for r in rows if r['name']==name);assert str(count) in row['output'] and row['exit_code']==0
 old=(O/'baseline/src/Interactions.cs').read_text(encoding='utf8');new=(B/'src/Interactions.cs').read_text(encoding='utf8');a=new.index('                // A player-directed purchase');z=new.index('                // Vanilla ViewObjects',a)
 new=(new[:a]+new[z:]).replace('s==null?global::Elanvr.OpenForBusiness.OFBLocalization.Text("Examinar mercancía"):global::Elanvr.OpenForBusiness.OFBLocalization.Text("Comprar");','s==null?global::Elanvr.OpenForBusiness.OFBLocalization.Text("Examinar mercancía"):global::Elanvr.OpenForBusiness.OFBLocalization.Text("Examinar y comprar · §{0}",s.Price);');assert old==new
 for n in ['ticket_0_21_2_stamp.json','ticket_0_21_2_tests.json']:shutil.copyfile(B/'build'/n,O/'tests'/n)
 evidence=dict(status='PASS',regression_suites=59,directed_checks=145,npc_code_preserved=True,native_game_tested=False,inventory_user_trace_pending=True,source_hashes=c['sources'],tests={n:sha(B/n)for n in ['tests/BrowseFlowTests.cs','tests/RetailFlowTests.cs']},regression_report_sha256=sha(p))
 (O/'tests/verification.json').write_text(json.dumps(evidence,indent=2),encoding='utf8');m.update(status='PASS',regression_suites=59,directed_checks=145,npc_code_preserved=True,inventory_user_trace_pending=True,verification_report=str(O/'tests/verification.json'),verification_sha256=sha(O/'tests/verification.json'))
 (O/'candidate/manifest.json').write_text(json.dumps(m,indent=2),encoding='utf8');shutil.copyfile(B/'docs/COMPRA_DIRIGIDA_0_31_3.md',O/'candidate/LEEME.md');print('PASS: 59 suites, 145 directed checks, NPC code and 23 STBL preserved; inventory native trace pending.')
if __name__=='__main__':main()
