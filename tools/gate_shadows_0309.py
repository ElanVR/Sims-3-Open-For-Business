from pathlib import Path
import sys,json,shutil
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B),str(B/'tools')]
from prepare_shadows_0309 import O,sha
import verify_ticket_0_21_2 as regression
def main():
 c=json.loads((B/'build/compile_manifest.json').read_text(encoding='utf8'));stamp=json.loads((B/'build/ticket_0_21_2_stamp.json').read_text(encoding='utf8'));rows=json.loads((B/'build/ticket_0_21_2_tests.json').read_text(encoding='utf8'));m=json.loads((O/'candidate/manifest.json').read_text(encoding='utf8'));v=json.loads((O/'verification.json').read_text(encoding='utf8'))
 assert len(rows)==59 and all(r['exit_code']==0 for r in rows)
 assert stamp['status']=='PASS'and stamp['inputs']==regression.inputs()and stamp['report_sha256']==sha(B/'build/ticket_0_21_2_tests.json')
 assert c['assembly_sha256']==stamp['assembly_sha256']==m['assembly_sha256']==sha(O/'Elanvr_OpenForBusiness.dll')==sha(B/'build/Elanvr_OpenForBusiness.dll')
 for p,h in c['sources'].items():assert sha(B/p)==sha(O/'sources'/p)==h
 changed={Path(p).name for p,h in c['sources'].items()if sha(O/'baseline'/p)!=h};assert changed=={'Bootstrap.cs'},changed
 before=(O/'baseline/src/Bootstrap.cs').read_text(encoding='utf8');after=(B/'src/Bootstrap.cs').read_text(encoding='utf8');assert before.replace('0.30.8','0.30.9')==after
 assert v['status']=='PASS'and v['negative_controls']==2 and v['physical_models']==245 and v['resources']==490
 for p,h in v['inputs'].items():assert sha(p)==h
 for r in m['patches']:assert sha(O/r['file'])==r['sha256']
 assert m['package_sha256']==sha(O/'candidate/Elanvr_OpenForBusiness_TS3.package')and m['unchanged_resources']==3675 and m['added_resources']==490 and m['changed_existing_resources']==491
 m.update(status='PASS',regression_suites=59,negative_controls=2);(O/'candidate/manifest.json').write_text(json.dumps(m,indent=2),encoding='utf8')
 for n in ['ticket_0_21_2_tests.json','ticket_0_21_2_stamp.json']:shutil.copyfile(B/'build'/n,O/n)
 shutil.copyfile(B/'docs/SOMBRAS_0_30_9.md',O/'candidate/LEEME.md');print('0.30.9 gate PASS: 59 suites, 245 physical models, 490 shadow LODs, exact visible asset preservation, two negative controls')
if __name__=='__main__':main()
