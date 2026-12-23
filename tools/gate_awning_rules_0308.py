from pathlib import Path
import sys,json,hashlib,shutil
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B),str(B/'tools')]
import verify_ticket_0_21_2 as regression
O=Path('D:/TS3_Modding_Build/OFB/awning_rules_0_30_8')
def sha(p):return hashlib.sha256(Path(p).read_bytes()).hexdigest()
def main():
 c=json.loads((B/'build/compile_manifest.json').read_text(encoding='utf8'));stamp=json.loads((B/'build/ticket_0_21_2_stamp.json').read_text(encoding='utf8'));rows=json.loads((B/'build/ticket_0_21_2_tests.json').read_text(encoding='utf8'));m=json.loads((O/'candidate/manifest.json').read_text(encoding='utf8'))
 assert len(rows)==59 and all(r['exit_code']==0 for r in rows)
 assert stamp['status']=='PASS'and stamp['inputs']==regression.inputs()and stamp['report_sha256']==sha(B/'build/ticket_0_21_2_tests.json')
 assert c['assembly_sha256']==stamp['assembly_sha256']==m['assembly_sha256']==sha(O/'Elanvr_OpenForBusiness.dll')==sha(B/'build/Elanvr_OpenForBusiness.dll')
 for p,h in c['sources'].items():assert sha(B/p)==sha(O/'sources'/p)==h
 changed={Path(p).name for p,h in c['sources'].items()if not (O/'baseline'/p).exists()or sha(O/'baseline'/p)!=h};assert changed=={'Bootstrap.cs','AwningToolUI.cs','AwningBuilder.cs','CommercialObjects.cs','AwningVisibility.cs'},changed
 v=json.loads((O/'verification.json').read_text(encoding='utf8'));assert v['status']=='PASS'and len(v['negative_controls'])==2
 for p,h in {**v['inputs'],**v['layouts']}.items():assert sha(p)==h
 for case in list(v['cases'].values())+list(v['negative_controls'].values()):
  for p,h in case['inputs'].items():assert sha(p)==h
 original=json.loads((O/'original_rules.json').read_text(encoding='utf8'));assert original['status']=='PASS'and len(original['original_pieces'])==156
 for piece in original['original_pieces']:
  for row in piece['sources']:assert sha(row['path'])==row['sha256']
 assert all(r['exit_code']==0 for r in v['cases'].values())and all(r['exit_code']!=0 for r in v['negative_controls'].values())
 for r in m['patches']:assert sha(O/r['file'])==r['sha256']
 assert m['package_sha256']==sha(O/'candidate/Elanvr_OpenForBusiness_TS3.package')and m['unchanged_resources']==4164 and m['changed_resources']==2
 assert (O/'ui/Elanvr.OpenForBusiness.Awning.Catalog.xml').read_bytes()==(B/'ui/awning_tool/layouts/Elanvr.OpenForBusiness.Awning.Catalog.xml').read_bytes()
 m.update(status='PASS',regression_suites=59,negative_controls=2);(O/'candidate/manifest.json').write_text(json.dumps(m,indent=2),encoding='utf8')
 for n in ['ticket_0_21_2_tests.json','ticket_0_21_2_stamp.json']:shutil.copyfile(B/'build'/n,O/n)
 shutil.copyfile(B/'docs/TOLDOS_REGLAS_0_30_8.md',O/'candidate/LEEME.md');print('0.30.8 gate PASS: 59 suites, wall/visibility/Ctrl/lifecycle regressions and two compiled 0.30.7 negative controls')
if __name__=='__main__':main()
