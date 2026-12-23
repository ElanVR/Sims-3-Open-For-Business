"""Freeze the complete localization after real compilation and the 59-suite gate."""
import json,shutil,subprocess,sys
from pathlib import Path
from prepare_localization_0300 import B,O,sha,BASELINE_SHA256
sys.path[:0]=[str(B),str(B/'tools')]
def main():
 import verify_ticket_0_21_2 as regression
 compiled=json.loads((B/'build/compile_manifest.json').read_text(encoding='utf8'));assert compiled['version']=='0.30.0.0'and len(compiled['sources'])==174
 assert all(sha(B/p)==digest for p,digest in compiled['sources'].items());assert sha(B/'build/Elanvr_OpenForBusiness.dll')==compiled['assembly_sha256']
 tests=json.loads((B/'build/ticket_0_21_2_tests.json').read_text(encoding='utf8'));stamp=json.loads((B/'build/ticket_0_21_2_stamp.json').read_text(encoding='utf8'))
 assert len(tests)==59 and all(row['exit_code']==0 for row in tests)
 assert stamp['status']=='PASS'and stamp['inputs']==regression.inputs()and stamp['assembly_sha256']==compiled['assembly_sha256']and stamp['report_sha256']==sha(B/'build/ticket_0_21_2_tests.json')
 assert sha(O/'baseline/Elanvr_OpenForBusiness_TS3.package')==BASELINE_SHA256
 semantic=subprocess.run([sys.executable,str(B/'tests/localization_source_plan_test.py')],cwd=str(B),capture_output=True,text=True)
 assert semantic.returncode==0,semantic.stdout+semantic.stderr
 (O/'source_plan_tests.json').write_text(json.dumps(dict(status='PASS',version='0.30.0',tests=11,output=semantic.stdout+semantic.stderr,test_sha256=sha(B/'tests/localization_source_plan_test.py')),indent=2),encoding='utf8')
 reports=['localization_runtime_verification.json','layout_localization_verification.json','collection_localization_verification.json','translation_catalog_verification.json','source_scope_verification.json','source_plan_tests.json','research/ledger_localization_verification.json','research/original_ts2_translation_verification.json','research/native_runtime/evidence.json','research/west_validation.json','research/east_final_review.json','research/north_review/final_verification.json','strings_manifest.json']
 inputs={}
 def collect(path):inputs[str(path)]=sha(path)
 for name in reports:
  path=O/name;report=json.loads(path.read_text(encoding='utf8'));assert report.get('status')=='PASS',(name,report.get('status'));collect(path)
  for p,digest in report.get('inputs',{}).items():
   if isinstance(digest,str)and len(digest)==64:assert sha(p)==digest,p
 for folder in ('resources/localization','tests'):
  for path in (B/folder).rglob('*'):
   if path.is_file()and path.suffix in('.json','.cs','.py','.tsv'):collect(path)
 for path in (B/'tools').glob('*0300*'):
  if path.is_file():collect(path)
 for path in[B/'project.py',B/'AGENTS.md',B/'docs/IDIOMAS_0_30_0.md',B/'build/compile_manifest.json',B/'build/ticket_0_21_2_tests.json',B/'build/ticket_0_21_2_stamp.json',O/'legacy_compiler_boundaries.jsonl',B/'tests/localization_bootstrap/sitecustomize.py']:collect(path)
 strings=json.loads((O/'strings_manifest.json').read_text(encoding='utf8'));assert strings['locales']==23 and strings['messages']==1021 and strings['preserved_catalog_keys']==288
 for row in strings['resources']:
  path=O/row['file'];assert sha(path)==row['sha256'];collect(path);assert sha(B/'resources/localization/locales'/(row['locale']+'.json'))==row['source_sha256']
 assert sha(B/'resources/localization/catalog.json')==strings['catalog_sha256']
 snapshot=O/'sources'
 for name,digest in compiled['sources'].items():
  target=snapshot/name
  if target.exists():assert sha(target)==digest,'Frozen source changed '+name
  else:target.parent.mkdir(parents=True,exist_ok=True);shutil.copyfile(B/name,target)
 manifest=O/'compile_manifest.json'
 if manifest.exists():assert sha(manifest)==sha(B/'build/compile_manifest.json')
 else:shutil.copyfile(B/'build/compile_manifest.json',manifest)
 for path in (B/'resources/localization').rglob('*.json'):
  target=O/'localization_sources'/path.relative_to(B/'resources/localization')
  if target.exists():assert sha(target)==sha(path),'Frozen translation changed '+str(path)
  else:target.parent.mkdir(parents=True,exist_ok=True);shutil.copyfile(path,target)
 proof=dict(status='PASS',version='0.30.0',sources=compiled['sources'],assembly_sha256=compiled['assembly_sha256'],regression_suites=59,locales=23,messages=1021,preserved_catalog_keys=288,inputs=inputs,native_game_executed=False,limits='Managed and resource verification; translated native UI rendering and fit remain for user observation.')
 (O/'verification_stamp.json').write_text(json.dumps(proof,ensure_ascii=False,indent=2),encoding='utf8')
 print('0.30.0 gate PASS: 174 sources, 23 complete native locale slots, 1021 messages, 288 catalog keys, 59 suites. Native visual validation pending.')
if __name__=='__main__':main()
