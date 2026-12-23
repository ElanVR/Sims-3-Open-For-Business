"""Freeze proof for the video-reported salon corrections after current tests."""
from pathlib import Path
import hashlib,json,sys
from prepare_salon_video_0287 import B,O,sha,BASELINE_SHA256,diagnostic_sources

def checked(report):
 for field in ['inputs','sources']:
  for name,digest in report.get(field,{}).items():assert sha(Path(name))==digest,name
 for item in report.get('reports',{}).values():checked(item)

def main():
 sys.path[:0]=[str(B/'tools'),str(B)]
 from ts2_reader import Package
 import verify_ticket_0_21_2 as regression
 manifest=json.loads((O/'manifest.json').read_text(encoding='utf8'))
 assert manifest['version']=='0.28.7' and manifest['baseline']['version']=='0.28.6'
 assert sha(manifest['baseline']['package'])==manifest['baseline']['sha256']==BASELINE_SHA256
 compiled=json.loads((B/'build/compile_manifest.json').read_text(encoding='utf8'))
 old=json.loads((O/'baseline/compile_manifest.json').read_text(encoding='utf8'))
 assert compiled['version']=='0.28.7.0' and old['version']=='0.28.6.0'
 assert set(compiled['sources'])==set(old['sources'])
 changed={name for name,digest in old['sources'].items() if compiled['sources'][name]!=digest}
 assert changed=={'src\\Bootstrap.cs','src\\SalonAnimation.cs','src\\SalonAppearance.cs','src\\SalonAppearanceDialog.cs'},changed
 for name,digest in compiled['sources'].items():assert sha(B/name)==digest,name
 assert sha(B/'build/Elanvr_OpenForBusiness.dll')==compiled['assembly_sha256']
 evidence=['interactions_verification.json','offers_verification.json',
  'appearance_tests/appearance_tests.json','runtime_tests/runtime_tests.json',
  'acceptance_verification.json','dispatch_verification.json','acceptance_diagnosis.json',
  'video_review/review.json']
 for name in evidence[:6]:
  report=json.loads((O/name).read_text(encoding='utf8'))
  assert report.get('status')=='PASS' or report.get('passed'),name
  checked(report)
 interactions=json.loads((O/'interactions_verification.json').read_text(encoding='utf8'))
 offers=json.loads((O/'offers_verification.json').read_text(encoding='utf8'))
 assert len(interactions['negative_controls'])==2 and all(row['rejected'] for row in interactions['negative_controls'])
 assert len(offers['negative_controls'])==3 and all(row['rejected'] for row in offers['negative_controls'])
 acceptance=json.loads((O/'acceptance_verification.json').read_text(encoding='utf8'))
 assert acceptance['real_cache_name'] and acceptance['negative_control']['rejected']
 assert sha(acceptance['negative_control']['dialog'])==acceptance['negative_control']['dialog_sha256']
 assert sha(acceptance['negative_control']['log'])==acceptance['negative_control']['log_sha256']
 dispatch=json.loads((O/'dispatch_verification.json').read_text(encoding='utf8'))
 assert dispatch['negative_controls'] and all(row['rejected'] for row in dispatch['negative_controls'])
 # Preserve original interaction evidence and re-read its source bytes. No
 # research, assets or reports under the old staging directory are rewritten.
 original_path=Path('D:/TS3_Modding_Build/OFB/salon_interactions_0_28_6/research/original_chair_ep3_ep9.json')
 original=json.loads(original_path.read_text(encoding='utf8'));packages={};verified=[]
 for row in original:
  path=row['source']
  if path not in packages:
   package=Package(path);packages[path]=(package,{entry[:3]:entry for entry in package.entries})
  package,index=packages[path];key=tuple(int(x,16) for x in row['tgi'].split(':'))
  assert hashlib.sha256(package.read(index[key])).hexdigest()==row['sha256'],row['tgi']
  verified.append(dict(source=path,tgi=row['tgi'],sha256=row['sha256']))
 recheck=O/'original_recheck.json'
 recheck.write_text(json.dumps(dict(status='PASS',resources=verified,native_game_executed=False),indent=2),encoding='utf8')
 evidence.append(recheck.name)
 tests=json.loads((B/'build/ticket_0_21_2_tests.json').read_text(encoding='utf8'))
 stamp=json.loads((B/'build/ticket_0_21_2_stamp.json').read_text(encoding='utf8'))
 assert len(tests)==59 and all(row['exit_code']==0 for row in tests)
 assert stamp['status']=='PASS' and stamp['inputs']==regression.inputs()
 assert stamp['assembly_sha256']==compiled['assembly_sha256']
 assert stamp['report_sha256']==sha(B/'build/ticket_0_21_2_tests.json')
 proof=dict(status='PASS',version='0.28.7',sources=compiled['sources'],
  assembly_sha256=compiled['assembly_sha256'],regression_suites=59,
  regression_report_sha256=sha(B/'build/ticket_0_21_2_tests.json'),
  regression_stamp_sha256=sha(B/'build/ticket_0_21_2_stamp.json'),
  documentation_sha256=sha(B/'docs/PELUQUERIA_0_28_7.md'),
  evidence={name:sha(O/name) for name in evidence},
  auxiliary_inputs={str(path):sha(path) for path in [original_path,*diagnostic_sources().values()]},
  tools={path.name:sha(path) for path in (B/'tools').glob('*0287*') if path.is_file()},
  tests={path.name:sha(path) for path in (B/'tests').glob('Salon*.cs')},
  native_game_executed=False)
 (O/'verification_stamp.json').write_text(json.dumps(proof,indent=2),encoding='utf8')
 print('0.28.7 gate PASS: production cache accept, isolated actor dispatch, original resources and 59 regressions; native game validation pending')

if __name__=='__main__':main()
