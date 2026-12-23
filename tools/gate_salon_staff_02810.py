"""Freeze the source, original contract, reported failures and regression proof."""
import json,sys
from pathlib import Path
from prepare_salon_staff_02810 import B,O,sha,BASELINE_SHA256,diagnostic_sources
def checked(report):
 for section in ['inputs','sources']:
  for name,digest in report.get(section,{}).items():assert sha(name)==digest,name
 for child in report.get('reports',{}).values():checked(child)
def main():
 sys.path[:0]=[str(B/'tools'),str(B)]
 import verify_ticket_0_21_2 as regression
 manifest=json.loads((O/'manifest.json').read_text());assert manifest['version']=='0.28.10' and manifest['baseline']['version']=='0.28.9'
 assert sha(manifest['baseline']['package'])==manifest['baseline']['sha256']==BASELINE_SHA256
 compiled=json.loads((B/'build/compile_manifest.json').read_text());old=json.loads((O/'baseline/compile_manifest.json').read_text())
 assert compiled['version']=='0.28.10.0' and set(compiled['sources'])==set(old['sources'])
 changes={p for p,h in old['sources'].items()if compiled['sources'][p]!=h}
 assert changes=={'src\\Bootstrap.cs','src\\SalonAppearance.cs','src\\SalonService.cs','src\\SalonAnimation.cs'},changes
 assert all(sha(B/p)==h for p,h in compiled['sources'].items()) and sha(B/'build/Elanvr_OpenForBusiness.dll')==compiled['assembly_sha256']
 evidence=['appearance_eligibility_verification.json','admission_eligibility_verification.json','priority_verification.json','dispatch_verification.json','prior_salon_regressions.json','research/staff_control_flow_audit.json','research/appearance_original_audit.json','research/alignment/current_alignment_audit.json','research/alignment/chair_contract.json','research/alignment/runtime_binding_findings.json','research/video_review/review.json']
 for name in evidence[:5]:
  report=json.loads((O/name).read_text());assert report['status']=='PASS',name;checked(report)
 for name in evidence[:4]:
  report=json.loads((O/name).read_text());assert report['negative_controls'] and all(x['rejected']for x in report['negative_controls']),name
 priority=json.loads((O/'priority_verification.json').read_text());assert priority['changed_resources']==2 and priority['all_clip_frames_events_equal'] and priority['clips_checked']==667
 video=json.loads((O/'research/video_review/review.json').read_text());assert video['version_observed']=='0.28.9' and len(video['standing_pulses'])==3
 assert sha(video['video'])==video['video_sha256']
 tests=json.loads((B/'build/ticket_0_21_2_tests.json').read_text());stamp=json.loads((B/'build/ticket_0_21_2_stamp.json').read_text())
 assert len(tests)==59 and all(x['exit_code']==0 for x in tests)
 assert stamp['status']=='PASS' and stamp['inputs']==regression.inputs() and stamp['assembly_sha256']==compiled['assembly_sha256'] and stamp['report_sha256']==sha(B/'build/ticket_0_21_2_tests.json')
 assets=json.loads((O/'priority_assets_manifest.json').read_text());assert len(assets['resources'])==2 and assets['baseline_sha256']==BASELINE_SHA256
 paths=[O/'priority_assets_manifest.json']
 for row in assets['resources']:
  path=O/row['file'];assert sha(path)==row['sha256'] and path.stat().st_size==row['size'];paths.append(path)
 proof=dict(status='PASS',version='0.28.10',sources=compiled['sources'],assembly_sha256=compiled['assembly_sha256'],regression_suites=59,regression_report_sha256=sha(B/'build/ticket_0_21_2_tests.json'),regression_stamp_sha256=sha(B/'build/ticket_0_21_2_stamp.json'),documentation_sha256=sha(B/'docs/PELUQUERIA_0_28_10.md'),evidence={name:sha(O/name)for name in evidence},assets={str(path):sha(path)for path in paths},auxiliary_inputs={str(path):sha(path)for path in diagnostic_sources().values()},tools={path.name:sha(path)for path in (B/'tools').glob('*02810*')if path.is_file()},tests={path.name:sha(path)for path in (B/'tests').glob('Salon*.cs')},native_game_executed=False)
 (O/'verification_stamp.json').write_text(json.dumps(proof,indent=2));print('0.28.10 gate PASS; appearance, service admission, native priority and59 general suites. Native render validation pending.')
if __name__=='__main__':main()
