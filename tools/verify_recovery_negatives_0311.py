from pathlib import Path
import subprocess,json
B=Path(__file__).resolve().parents[1];O=Path('D:/TS3_Modding_Build/OFB/stability_0_31_1');T=O/'tests';C='C:/Windows/Microsoft.NET/Framework/v3.5/csc.exe'
def main():
 cases=[]
 cases.append(('old_saved_callback',(O/'baseline/src/BusinessUseRules.cs').read_text(encoding='utf8'),[B/'tests/BusinessUseRulesTests.cs',B/'tests/BusinessUsePersistenceTests0311.cs'],['/main:BusinessUsePersistenceTests0311','/r:'+str(T/'BusinessUseNativeBoundary.dll')]))
 cases.append(('old_uniforms',(O/'baseline/src/CommunityStaff.cs').read_text(encoding='utf8'),[B/'tests/CommunityStaffTests.cs'],[]))
 v=(B/'modules/shared/customers/VisitLifecycle.cs').read_text(encoding='utf8')
 cases.append(('retain_failed_arrival',v.replace('return Drop(session,visit,"arrival_no_longer_queued");','return false;'),[T/'VisitCleanupProduction.cs',B/'tests/VisitLifecycleTests0311.cs'],[]))
 cases.append(('retain_released_party',v.replace('if(linked)return false;','if(linked||party.ReservationReleased)return false;'),[T/'VisitCleanupProduction.cs',B/'tests/VisitLifecycleTests0311.cs'],[]))
 paths=[T/'EmployeeRecoveryProduction.cs',B/'modules/shared/employees/EmployeeNeedsRules.cs',B/'tests/EmployeeRecoveryTests0311.cs']
 e=(B/'modules/shared/employees/EmployeeEmployment.cs').read_text(encoding='utf8');cases.append(('retain_conflicting_job',e.replace('Occupation job=description.Occupation;','Occupation job=null;'),paths+[B/'modules/shared/employees/EmployeeBreaks.cs'],[]))
 e=(B/'modules/shared/employees/EmployeeBreaks.cs').read_text(encoding='utf8');cases.append(('break_without_progress',e.replace('Clear(employee.SimId);return true;','Clear(employee.SimId);return false;'),paths+[B/'modules/shared/employees/EmployeeEmployment.cs'],[]))
 reports=[]
 for name,code,files,options in cases:
  p=T/('negative_'+name+'.cs');p.write_text(code,encoding='utf8');exe=T/('negative_'+name+'.exe');r=subprocess.run([C,'/nologo','/out:'+str(exe)]+options+[str(p)]+list(map(str,files)),capture_output=True,text=True);assert r.returncode==0,(name,r.stdout,r.stderr)
  r=subprocess.run([str(exe)],capture_output=True,text=True);assert r.returncode!=0,name;reports.append(dict(name=name,rejected=True,exit_code=r.returncode,error=r.stderr.splitlines()[:4]))
 (T/'negative_controls.json').write_text(json.dumps(reports,indent=2),encoding='utf8');print('Six negative controls rejected: original null callback, missing uniforms, failed arrival, released party, native job conflict and endless break')
if __name__=='__main__':main()
