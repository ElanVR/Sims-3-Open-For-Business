from pathlib import Path
import sys,json,shutil
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B),str(B/'tools')]
from prepare_shadow_streams_0311 import O,sha
import verify_ticket_0_21_2 as regression
def main():
 c=json.loads((B/'build/compile_manifest.json').read_text(encoding='utf8'));stamp=json.loads((B/'build/ticket_0_21_2_stamp.json').read_text(encoding='utf8'));rows=json.loads((B/'build/ticket_0_21_2_tests.json').read_text(encoding='utf8'));m=json.loads((O/'candidate/manifest.json').read_text(encoding='utf8'));v=json.loads((O/'verification.json').read_text(encoding='utf8'))
 assert len(rows)==59 and all(r['exit_code']==0 for r in rows)
 assert stamp['status']=='PASS'and stamp['inputs']==regression.inputs()and stamp['report_sha256']==sha(B/'build/ticket_0_21_2_tests.json')
 assert c['assembly_sha256']==stamp['assembly_sha256']==m['assembly_sha256']==sha(O/'Elanvr_OpenForBusiness.dll')==sha(B/'build/Elanvr_OpenForBusiness.dll')
 for p,h in c['sources'].items():assert sha(B/p)==sha(O/'sources'/p)==h
 changed={Path(p).name for p,h in c['sources'].items()if sha(O/'baseline'/p)!=h};assert changed=={'Bootstrap.cs'},changed
 before=(O/'baseline/src/Bootstrap.cs').read_text(encoding='utf8');after=(B/'src/Bootstrap.cs').read_text(encoding='utf8');assert before.replace('0.30.10','0.30.11')==after
 assert v['status']=='PASS'and v['negative_controls']==3 and v['corrected_shadow_lods']==490 and v['corrected_active_buffers']==980 and v['exact_factory_reproductions']==490
 for p,h in v['inputs'].items():assert sha(p)==h
 native=json.loads((O/'research/native_type_checks.json').read_text(encoding='utf8'));assert native['status']=='PASS'and native['bounded_static_instruction_replay']and not native['game_process_called_or_modified']and len(native['checks'])==4
 binary=Path(native['binary']);assert sha(binary)==native['binary_sha256'];raw=binary.read_bytes()
 import hashlib
 for case in native['checks']:
  code=bytes.fromhex(case['bytes']);at=case['file_offset'];assert raw[at:at+len(code)]==code and hashlib.sha256(code).hexdigest()==case['bytes_sha256']and case['own_result']=='0x12345678'and case['other_result']==0
 for r in m['patches']:assert sha(O/r['file'])==r['sha256']
 assert m['package_sha256']==sha(O/'candidate/Elanvr_OpenForBusiness_TS3.package')and m['unchanged_resources']==4165 and m['added_resources']==0 and m['changed_existing_resources']==491
 m.update(status='PASS',regression_suites=59,negative_controls=3,native_type_evidence='research/native_type_checks.json',native_type_evidence_sha256=sha(O/'research/native_type_checks.json'));(O/'candidate/manifest.json').write_text(json.dumps(m,indent=2),encoding='utf8')
 for n in ['ticket_0_21_2_tests.json','ticket_0_21_2_stamp.json']:shutil.copyfile(B/'build'/n,O/n)
 shutil.copyfile(B/'docs/SOMBRAS_STREAMS_0_30_11.md',O/'candidate/LEEME.md');print('0.30.11 gate PASS: 59 suites, 980 native buffer aliases, 490 exact factory reproductions, three negative controls')
if __name__=='__main__':main()
