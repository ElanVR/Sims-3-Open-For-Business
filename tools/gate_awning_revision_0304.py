from pathlib import Path
import sys,json,hashlib,shutil
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B),str(B/'tools')]
import verify_ticket_0_21_2 as regression
O=Path('D:/TS3_Modding_Build/OFB/awning_revision_0_30_4')
def sha(p):return hashlib.sha256(Path(p).read_bytes()).hexdigest()
def main():
 c=json.loads((B/'build/compile_manifest.json').read_text());stamp=json.loads((B/'build/ticket_0_21_2_stamp.json').read_text());rows=json.loads((B/'build/ticket_0_21_2_tests.json').read_text());m=json.loads((O/'candidate/manifest.json').read_text())
 assert len(rows)==59 and all(r['exit_code']==0 for r in rows)
 assert stamp['status']=='PASS'and stamp['inputs']==regression.inputs()and stamp['report_sha256']==sha(B/'build/ticket_0_21_2_tests.json')
 assert c['assembly_sha256']==stamp['assembly_sha256']==m['assembly_sha256']==sha(O/'Elanvr_OpenForBusiness.dll')==sha(B/'build/Elanvr_OpenForBusiness.dll')
 for p,h in c['sources'].items():assert sha(B/p)==sha(O/'sources'/p)==h
 verify=json.loads((O/'verification.json').read_text());assert verify['status']=='PASS'and len(verify['negative_controls'])==3
 for report in [verify['integration'],verify['world'],verify['orientation'],*verify['negative_controls']]:
  for p,h in report['sources'].items():assert sha(p)==h
 for row in m['patches']:assert sha(O/row['file'])==row['sha256']
 assert m['package_sha256']==sha(O/'candidate/Elanvr_OpenForBusiness_TS3.package')and m['unchanged_resources']==4163
 for n in ['Button','Catalog']:assert (O/'ui'/('Elanvr.OpenForBusiness.Awning.'+n+'.xml')).read_bytes()==(B/'ui/awning_tool/layouts'/('Elanvr.OpenForBusiness.Awning.'+n+'.xml')).read_bytes()
 m.update(status='PASS',regression_suites=59,negative_controls=3);(O/'candidate/manifest.json').write_text(json.dumps(m,indent=2))
 for n in ['ticket_0_21_2_tests.json','ticket_0_21_2_stamp.json']:shutil.copyfile(B/'build'/n,O/n)
 shutil.copyfile(B/'docs/TOLDOS_0_30_4.md',O/'candidate/LEEME.md');print('0.30.4 gate PASS: 59 suites, native catalog replay, transactional wall reflow, 3 negative controls')
if __name__=='__main__':main()
