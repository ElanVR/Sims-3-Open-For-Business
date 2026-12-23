"""Verify local consideration, immutable source boundaries and required regressions."""
import json,sys
from pathlib import Path
from prepare_salon_browse_0289 import B,O,sha,BASELINE_SHA256,diagnostic_sources
def checked(report):
 for field in ['inputs','sources']:
  for name,digest in report.get(field,{}).items():assert sha(Path(name))==digest,name
 for item in report.get('reports',{}).values():checked(item)
def main():
 sys.path[:0]=[str(B/'tools'),str(B)]
 import verify_ticket_0_21_2 as regression
 manifest=json.loads((O/'manifest.json').read_text());assert manifest['version']=='0.28.9' and manifest['baseline']['version']=='0.28.8'
 assert sha(manifest['baseline']['package'])==manifest['baseline']['sha256']==BASELINE_SHA256
 compiled=json.loads((B/'build/compile_manifest.json').read_text());old=json.loads((O/'baseline/compile_manifest.json').read_text())
 assert compiled['version']=='0.28.9.0' and set(compiled['sources'])==set(old['sources'])
 assert {p for p,h in old['sources'].items()if compiled['sources'][p]!=h}=={'src\\Bootstrap.cs','src\\SalonService.cs','src\\SalonRequest.cs','src\\SalonBrowsing.cs','src\\SalonOffers.cs','src\\BusinessSession.cs'}
 assert all(sha(B/p)==h for p,h in compiled['sources'].items())
 assert compiled['assembly_sha256']==sha(B/'build/Elanvr_OpenForBusiness.dll')
 evidence=['local_browsing_verification.json','interactions_verification.json','runtime_tests/runtime_tests.json','offers_verification.json','original_browse_audit.json','native_exit_reasons.json','native_routing_api.json','native_timed_loop_audit.json']
 for name in evidence[:4]:
  report=json.loads((O/name).read_text());assert report.get('status')=='PASS',name;checked(report)
 local=json.loads((O/evidence[0]).read_text());assert len(local['negative_controls'])>=3 and all(n['rejected']for n in local['negative_controls'])
 original=json.loads((O/'original_browse_audit.json').read_text());assert original['version']=='0.28.9'
 assert sha(original['source_record'])==original['source_record_sha256']
 for row in original['primitive_source']:assert sha(row['local'])==row['sha256'],row['local']
 timer=original['time_parameter_audit'];assert sha(timer['source'])==timer['source_sha256']
 native=json.loads((O/'native_exit_reasons.json').read_text());assert native['status']=='PASS' and native['default_includes_finished'] and native['default_includes_stage_complete']
 assert sha(native['assembly'])==native['assembly_sha256'] and sha(native['probe_source'])==native['probe_source_sha256']
 routing=json.loads((O/'native_routing_api.json').read_text());assert sha(routing['source'])==routing['source_sha256']
 loop=json.loads((O/'native_timed_loop_audit.json').read_text());assert sha(loop['source'])==loop['decompiled_source_sha256'] and sha(loop['assembly'])==loop['assembly_sha256']
 tests=json.loads((B/'build/ticket_0_21_2_tests.json').read_text());stamp=json.loads((B/'build/ticket_0_21_2_stamp.json').read_text())
 assert len(tests)==59 and all(r['exit_code']==0 for r in tests)
 assert stamp['status']=='PASS' and stamp['inputs']==regression.inputs() and stamp['assembly_sha256']==compiled['assembly_sha256'] and stamp['report_sha256']==sha(B/'build/ticket_0_21_2_tests.json')
 proof=dict(status='PASS',version='0.28.9',sources=compiled['sources'],assembly_sha256=compiled['assembly_sha256'],regression_suites=59,regression_report_sha256=sha(B/'build/ticket_0_21_2_tests.json'),regression_stamp_sha256=sha(B/'build/ticket_0_21_2_stamp.json'),documentation_sha256=sha(B/'docs/PELUQUERIA_0_28_9.md'),evidence={n:sha(O/n)for n in evidence},auxiliary_inputs={str(p):sha(p)for p in diagnostic_sources().values()},tools={p.name:sha(p)for p in (B/'tools').glob('*0289*')if p.is_file()},tests={p.name:sha(p)for p in (B/'tests').glob('Salon*.cs')},native_game_executed=False)
 (O/'verification_stamp.json').write_text(json.dumps(proof,indent=2));print('0.28.9 gate PASS: queued local consideration, wait, safe handoff, original audit and59 suites; native visual validation pending.')
if __name__=='__main__':main()
