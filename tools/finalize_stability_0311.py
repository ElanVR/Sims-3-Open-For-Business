from pathlib import Path
import sys,json,shutil,hashlib
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B/'tools'),str(B/'tests'),str(B)]
from package_stability_0311 import O,sha
import verify_ticket_0_21_2 as gate

def member(source,signature):
 a=source.index(signature);z=source.index('{',a)+1;depth=1
 while depth:depth+=(source[z]=='{')-(source[z]=='}');z+=1
 return source[a:z]

def main():
 stamp=json.loads((B/'build/ticket_0_21_2_stamp.json').read_text(encoding='utf8'))
 report=B/'build/ticket_0_21_2_tests.json';rows=json.loads(report.read_text(encoding='utf8'))
 m=json.loads((O/'candidate/manifest.json').read_text(encoding='utf8'))
 assert stamp['status']=='PASS' and stamp['test_suites']==len(rows)==59 and all(r['exit_code']==0 for r in rows)
 assert stamp['report_sha256']==sha(report) and stamp['inputs']==gate.inputs()
 assert stamp['assembly_sha256']==m['assembly_sha256']==sha(B/'build/Elanvr_OpenForBusiness.dll')==sha(O/'Elanvr_OpenForBusiness.dll')
 assert sha(O/'candidate/Elanvr_OpenForBusiness_TS3.package')==m['package_sha256']
 compiled=json.loads((O/'compile_manifest.json').read_text(encoding='utf8'))
 assert all(sha(B/p)==h==sha(O/'sources'/p) for p,h in compiled['sources'].items())
 directed=[]
 for file,count in [('business_use.json',38),('watch_persistence.json',13),('community_staff.json',135),('employee_recovery.json',22),('visit_lifecycle.json',18)]:
  r=json.loads((O/'tests'/file).read_text(encoding='utf8'));assert r.get('status',r.get('result'))=='PASS' and str(count)+' checks' in r['output']
  for p,h in r.get('sources',{}).items():assert sha(B/p)==h
  directed.append(dict(report=file,sha256=sha(O/'tests'/file),checks=count))
 negatives=json.loads((O/'tests/negative_controls.json').read_text(encoding='utf8'));assert len(negatives)==6 and all(r['rejected'] and r['exit_code']!=0 for r in negatives)
 preserved={}
 for name,signatures in {
  'EmployeeNeedsRules.cs':['public static int Modifier(','public static bool MustStop(','public static double QuitChance(','public static double Pressure(','public static int MoodPercent('],
  'EmployeeNeeds.cs':['public static bool OwnerPresent(','private static bool MustStopWithJob(','public static bool Resume(','public static bool Review(','public static void StartBreak(']
 }.items():
  old=(O/'baseline/src'/name).read_text(encoding='utf8');new=(B/'src'/name).read_text(encoding='utf8')
  for signature in signatures:
   a=member(old,signature);assert a==member(new,signature);preserved[name+'::'+signature]=hashlib.sha256(a.encode()).hexdigest()
 old=(O/'baseline/src/Market.cs').read_text(encoding='utf8');new=(B/'src/Market.cs').read_text(encoding='utf8')
 expected=old.replace('double rest=SignRules.RemainingRest(e,Bootstrap.Now);Sim sim=d.CreatedSim;','EmployeeEmployment.Ensure(b,e);double rest=SignRules.RemainingRest(e,Bootstrap.Now);Sim sim=d.CreatedSim;').replace('BusinessManagers.Migrate(b);\n                Sim actor=Registry.Owner(b);','EmployeeEmployment.Maintain(b);BusinessManagers.Migrate(b);\n                Sim actor=Registry.Owner(b);')
 assert expected==new,'Market changes must be limited to employment maintenance hooks'
 for v in ['0310','0311']:
  il=(O/'research'/('BusinessUse_'+v+'.il')).read_text(encoding='utf8')
  assert "'<>c__DisplayClass2'::'<WatchSim>b__1'" in il
 for n in ['ticket_0_21_2_stamp.json','ticket_0_21_2_tests.json']:shutil.copyfile(B/'build'/n,O/'tests'/n)
 paths=[B/'tests'/n for n in ['BusinessUseRulesTests.cs','BusinessUsePersistenceTests0311.cs','CommunityStaffTests.cs','EmployeeRecoveryTests0311.cs','VisitLifecycleTests0311.cs']]
 paths += [B/'tools'/n for n in ['verify_watch_uniforms_0311.py','verify_employee_recovery_0311.py','verify_visit_lifecycle_0311.py','verify_recovery_negatives_0311.py','localization_test_support_0300.py']]
 verification=dict(status='PASS',regression_suites=59,directed=directed,directed_checks=sum(r['checks']for r in directed),negative_controls=6,source_hashes=compiled['sources'],test_input_hashes={p.relative_to(B).as_posix():sha(p)for p in paths},preserved_original_needs_methods=preserved,market_changes_limited_to_employment_hooks=True,legacy_saved_closure_identity_preserved=True,native_game_tested=False)
 (O/'tests/verification.json').write_text(json.dumps(verification,indent=2),encoding='utf8')
 m.update(status='PASS',regression_suites=59,directed_checks=226,negative_controls_rejected=6,verification_report=str(O/'tests/verification.json'),verification_sha256=sha(O/'tests/verification.json'))
 (O/'candidate/manifest.json').write_text(json.dumps(m,indent=2),encoding='utf8')
 print('PASS: 59 regression suites; 226 focused checks; 6 rejected negatives; frozen assembly/sources; original needs formulas and Market accounting preserved.')
if __name__=='__main__':main()
