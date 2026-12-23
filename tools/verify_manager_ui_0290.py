"""Production employee interaction and manager UI method integration against explicit native/collaborator boundaries."""
from pathlib import Path
import argparse,hashlib,json,subprocess
B=Path(__file__).resolve().parents[1]
CSC='C:/Windows/Microsoft.NET/Framework/v3.5/csc.exe'
def sha(p):return hashlib.sha256(p.read_bytes()).hexdigest()
def method(text,declaration):
 start=text.index(declaration);body=text.index('{',start);end=body+1;depth=1
 while depth:
  depth+=(text[end]=='{')-(text[end]=='}');end+=1
 return text[start:end]
def main():
 parser=argparse.ArgumentParser();parser.add_argument('--stage',type=Path,default=Path('D:/TS3_Modding_Build/OFB/manager_0_29_0'));args=parser.parse_args();out=args.stage/'ui_tests';out.mkdir(parents=True,exist_ok=True)
 production=B/'ui/business_hud/scripts/BusinessUI.cs';interaction=B/'modules/shared/employees/EmployeeManagement.cs';model=B/'modules/core/business/BusinessModel.cs';boundary=B/'tests/ManagerUiBoundary.cs';test=B/'tests/ManagerUiTests.cs'
 declarations=['public static bool StartBusiness(','public static void PhoneAction(','public static void CheckInBusiness(','private static void Managers(','private static void Schedule(','public static string StaffRank(','public static string StaffTask(']
 inputs=[production,interaction,model,boundary,test,Path(__file__)];before={str(p):sha(p)for p in inputs}
 ui=production.read_text(encoding='utf8');host='using System;using System.Collections.Generic;using Sims3.Gameplay.Actors;using Sims3.Gameplay.CAS;using Sims3.Gameplay.Core;using Sims3.UI;namespace Elanvr.OpenForBusiness{public static partial class BusinessUI{'+''.join(method(ui,d)for d in declarations)+'}}'
 hostfile=out/'ManagerUiHost.cs';hostfile.write_text(host,encoding='utf8')
 def run(interactionfile,hostpath,exe):
  args=[CSC,'/nologo','/out:'+str(exe),str(interactionfile),str(model),str(boundary),str(test),str(hostpath)]
  r=subprocess.run(args,capture_output=True,text=True)
  if r.returncode:raise RuntimeError(r.stdout+r.stderr)
  return subprocess.run([str(exe)],capture_output=True,text=True)
 r=run(interaction,hostfile,out/'ManagerUiTests.exe');print(r.stdout,r.stderr);assert r.returncode==0,r.stdout+r.stderr
 controls=[]
 variants=[('missing_salon_guard','interaction','||SalonService.ReservedWorker(employee.SimId)',''),('rank_releases_service','interaction','if(d.Action==Command.Promote)return BusinessManagers.Promote(b,employee);','if(d.Action==Command.Promote){Market.Session(b,false).ReleaseEmployee(employee.SimId,false);return BusinessManagers.Promote(b,employee);}'),('missing_phone_generation','host','chosen==null||generation!=Bootstrap.Generation||!Valid(actor,chosen)','chosen==null||!Valid(actor,chosen)'),('missing_phone_ownership','host','||!Valid(actor,chosen)',''),('rank_reads_task','host','return BusinessManagers.IsManager(employee)?global::Elanvr.OpenForBusiness.OFBLocalization.Text("Gerente"):global::Elanvr.OpenForBusiness.OFBLocalization.Text("Empleado");','return employee.Job==StaffJob.Manager?"Gerente":"Empleado";')]
 original=interaction.read_text(encoding='utf8')
 for name,target,anchor,replacement in variants:
  text=original if target=='interaction'else host;assert anchor in text,name;p=out/(name+'.cs');p.write_text(text.replace(anchor,replacement),encoding='utf8');result=run(p if target=='interaction'else interaction,p if target=='host'else hostfile,out/(name+'.exe'));assert result.returncode!=0,'negative control unexpectedly passed: '+name;controls.append(dict(name=name,rejected=True,output=result.stdout+result.stderr,source_sha256=sha(p)))
 assert before=={str(p):sha(p)for p in inputs},'Verification inputs changed during test run'
 report=dict(status='PASS',version='0.29.0',output=r.stdout,negative_controls=controls,inputs=before,generated_source_sha256=sha(hostfile),native_game_executed=False,boundaries='EmployeeManagement compiled unchanged. PhoneAction, CheckInBusiness, Managers, Schedule and rank/task formatters copied byte-for-byte from production BusinessUI. Native UI/modal windows, Sim objects and manager collaborator are explicit spies; real manager rules/coordination are exercised separately by verify_managers_0290. This does not exercise native game menus or animation.')
 (args.stage/'manager_ui_verification.json').write_text(json.dumps(report,ensure_ascii=False,indent=2),encoding='utf8');print('Manager UI integration PASS; five negative controls rejected')
if __name__=='__main__':main()
