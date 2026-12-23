from pathlib import Path
import sys,json,hashlib,shutil
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B),str(B/'tools')]
import verify_ticket_0_21_2 as regression
O=Path('D:/TS3_Modding_Build/OFB/awning_supports_0_30_7')
def sha(p):return hashlib.sha256(Path(p).read_bytes()).hexdigest()
def main():
 c=json.loads((B/'build/compile_manifest.json').read_text(encoding='utf8'));stamp=json.loads((B/'build/ticket_0_21_2_stamp.json').read_text(encoding='utf8'));rows=json.loads((B/'build/ticket_0_21_2_tests.json').read_text(encoding='utf8'));m=json.loads((O/'candidate/manifest.json').read_text(encoding='utf8'));v=json.loads((O/'verification.json').read_text(encoding='utf8'))
 assert len(rows)==59 and all(r['exit_code']==0 for r in rows)
 assert stamp['status']=='PASS'and stamp['inputs']==regression.inputs()and stamp['report_sha256']==sha(B/'build/ticket_0_21_2_tests.json')
 assert c['assembly_sha256']==stamp['assembly_sha256']==m['assembly_sha256']==sha(O/'Elanvr_OpenForBusiness.dll')==sha(B/'build/Elanvr_OpenForBusiness.dll')
 for p,h in c['sources'].items():assert sha(B/p)==sha(O/'sources'/p)==h
 changed={Path(p).name for p,h in c['sources'].items()if sha(O/'baseline'/p)!=h};assert changed=={'Bootstrap.cs','AwningGrid.cs','AwningBuilder.cs','CommercialObjects.cs'},changed
 assert v['status']=='PASS'and len(v['contacts'])==286 and v['negative_control']['exit_code']!=0 and {r['style']for r in v['old_geometry_rejections']}==set(range(13))
 for group in ['production','negative_control','runtime','old_geometry_export']:
  for p,h in v[group]['inputs'].items():assert sha(p)==h
 for p,h in {**v['inputs'],**v['resources']}.items():assert sha(p)==h
 assert sha(v['reader']['path'])==v['reader']['sha256']
 profiles=json.loads((O/'support_profiles.json').read_text(encoding='utf8'))
 for row in profiles['profiles']:
  for source in row['sources']:assert sha(source['path'])==source['sha256']
 for r in m['patches']:assert sha(O/r['file'])==r['sha256']
 assert m['package_sha256']==sha(O/'candidate/Elanvr_OpenForBusiness_TS3.package')and m['unchanged_resources']==4165 and m['changed_resources']==1
 m.update(status='PASS',regression_suites=59,geometry_contacts=286);(O/'candidate/manifest.json').write_text(json.dumps(m,indent=2),encoding='utf8')
 for n in ['ticket_0_21_2_tests.json','ticket_0_21_2_stamp.json']:shutil.copyfile(B/'build'/n,O/n)
 shutil.copyfile(B/'docs/PARALES_TOLDOS_0_30_7.md',O/'candidate/LEEME.md');print('0.30.7 gate PASS: 59 suites, 286 LOD contacts and prior geometry rejected in all 13 styles')
if __name__=='__main__':main()
