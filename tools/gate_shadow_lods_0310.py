from pathlib import Path
import sys,json,shutil
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B),str(B/'tools')]
from prepare_shadow_lods_0310 import O,sha
import verify_ticket_0_21_2 as regression
def main():
 c=json.loads((B/'build/compile_manifest.json').read_text(encoding='utf8'));stamp=json.loads((B/'build/ticket_0_21_2_stamp.json').read_text(encoding='utf8'));rows=json.loads((B/'build/ticket_0_21_2_tests.json').read_text(encoding='utf8'));m=json.loads((O/'candidate/manifest.json').read_text(encoding='utf8'));v=json.loads((O/'verification.json').read_text(encoding='utf8'))
 assert len(rows)==59 and all(r['exit_code']==0 for r in rows)
 assert stamp['status']=='PASS'and stamp['inputs']==regression.inputs()and stamp['report_sha256']==sha(B/'build/ticket_0_21_2_tests.json')
 assert c['assembly_sha256']==stamp['assembly_sha256']==m['assembly_sha256']==sha(O/'Elanvr_OpenForBusiness.dll')==sha(B/'build/Elanvr_OpenForBusiness.dll')
 for p,h in c['sources'].items():assert sha(B/p)==sha(O/'sources'/p)==h
 changed={Path(p).name for p,h in c['sources'].items()if sha(O/'baseline'/p)!=h};expected={Path(p).name for p in json.loads((O/'source_changes.json').read_text(encoding='utf8'))['files']};assert changed==expected and len(changed)==14,changed
 assert v['status']=='PASS'and v['negative_controls']==3 and v['models']==245 and v['shadow_lod_entries']==490 and v['high_visible_meshes_checked']==245
 for p,h in v['inputs'].items():assert sha(p)==h
 for r in m['patches']:assert sha(O/r['file'])==r['sha256']
 assert m['package_sha256']==sha(O/'candidate/Elanvr_OpenForBusiness_TS3.package')and m['unchanged_resources']==4410 and m['added_resources']==0 and m['changed_existing_resources']==246
 m.update(status='PASS',regression_suites=59,negative_controls=3);(O/'candidate/manifest.json').write_text(json.dumps(m,indent=2),encoding='utf8')
 for n in ['ticket_0_21_2_tests.json','ticket_0_21_2_stamp.json']:shutil.copyfile(B/'build'/n,O/n)
 shutil.copyfile(B/'docs/SOMBRAS_LOD_0_30_10.md',O/'candidate/LEEME.md');print('0.30.10 gate PASS: 59 suites, 245 complete LOD chains, native sentinels, 25 world enables, three negative controls')
if __name__=='__main__':main()
