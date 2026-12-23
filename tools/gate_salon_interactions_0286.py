from pathlib import Path
import json,sys
from prepare_salon_interactions_0286 import B,O,sha
def checked(report):
 for field in ['inputs','sources']:
  for name,digest in report.get(field,{}).items():assert sha(Path(name))==digest,name
 for report in report.get('reports',{}).values():checked(report)
def main():
 sys.path[:0]=[str(B/'tools'),str(B)]
 from ts2_reader import Package
 import verify_ticket_0_21_2 as regression
 compiled=json.loads((B/'build/compile_manifest.json').read_text(encoding='utf8'));old=json.loads((O/'baseline/compile_manifest.json').read_text(encoding='utf8'))
 assert compiled['version']=='0.28.6.0'
 added=set(compiled['sources'])-set(old['sources']);assert added=={'src\\SalonWork.cs','src\\SalonRequest.cs','src\\SalonOffers.cs','src\\SalonBrowsing.cs'},added
 changed={p for p,h in old['sources'].items()if compiled['sources'][p]!=h}
 assert changed=={'src\\Bootstrap.cs','src\\SalonService.cs','src\\SalonAppearance.cs','src\\SalonAppearanceDialog.cs','src\\BusinessSession.cs','src\\CustomerIndicators.cs'},changed
 for name,digest in compiled['sources'].items():assert sha(B/name)==digest,name
 assert sha(B/'build/Elanvr_OpenForBusiness.dll')==compiled['assembly_sha256']
 evidence=['interactions_verification.json','offers_verification.json','modal_parity_verification.json','appearance_tests/appearance_tests.json','runtime_tests/runtime_tests.json','appearance_original_evidence.json']
 for name in evidence:
  report=json.loads((O/name).read_text(encoding='utf8'));assert report.get('status')=='PASS'or report.get('passed'),name;checked(report)
 interaction=json.loads((O/'interactions_verification.json').read_text());assert len(interaction['negative_controls'])==2 and all(r['rejected']for r in interaction['negative_controls'])
 offers=json.loads((O/'offers_verification.json').read_text());assert len(offers['negative_controls'])==3 and all(r['rejected']for r in offers['negative_controls'])
 # Re-read evidence from both owned game packages. These bytes, rather than
 # a narrative guide or generated fixture, define the interaction contract.
 original=json.loads((O/'research/original_chair_ep3_ep9.json').read_text(encoding='utf8'));packages={};verified=[]
 for row in original:
  path=row['source']
  if path not in packages:
   package=Package(path);packages[path]=(package,{e[:3]:e for e in package.entries})
  package,index=packages[path];key=tuple(int(x,16)for x in row['tgi'].split(':'));data=package.read(index[key]);import hashlib
  assert hashlib.sha256(data).hexdigest()==row['sha256'],row['tgi'];verified.append(dict(source=path,tgi=row['tgi'],sha256=row['sha256']))
 original_check=O/'original_recheck.json';original_check.write_text(json.dumps(dict(status='PASS',resources=verified,native_game_executed=False),indent=2),encoding='utf8');evidence.append(original_check.name)
 tests=json.loads((B/'build/ticket_0_21_2_tests.json').read_text(encoding='utf8'));stamp=json.loads((B/'build/ticket_0_21_2_stamp.json').read_text(encoding='utf8'))
 assert len(tests)==59 and all(r['exit_code']==0 for r in tests)
 assert stamp['inputs']==regression.inputs()and stamp['assembly_sha256']==compiled['assembly_sha256']
 evidence+=['research/'+p.name for p in (O/'research').glob('*.json')]
 proof=dict(status='PASS',version='0.28.6',sources=compiled['sources'],assembly_sha256=compiled['assembly_sha256'],regression_suites=59,regression_report_sha256=sha(B/'build/ticket_0_21_2_tests.json'),documentation_sha256=sha(B/'docs/PELUQUERIA_0_28_6.md'),evidence={name:sha(O/name)for name in evidence},tools={p.name:sha(p)for p in (B/'tools').glob('*0286*')if p.is_file()},tests={p.name:sha(p)for p in (B/'tests').glob('Salon*.cs')},native_game_executed=False)
 (O/'verification_stamp.json').write_text(json.dumps(proof,indent=2),encoding='utf8')
 print('0.28.6 gate PASS: original TS2 resources, queued requests, duties, offers, browsing, appearance and59 regressions; native game validation pending')
if __name__=='__main__':main()
