from pathlib import Path
import subprocess,json
B=Path(__file__).resolve().parents[1];O=Path('D:/TS3_Modding_Build/OFB/stability_0_31_1');C='C:/Windows/Microsoft.NET/Framework/v3.5/csc.exe'
def member(s,name):
 a=s.index(name);z=s.index('{',a)+1;depth=1
 while depth:depth+=(s[z]=='{')-(s[z]=='}');z+=1
 return s[a:z]
def main():
 needs=(B/'modules/shared/employees/EmployeeNeeds.cs').read_text(encoding='utf8');recruit=(B/'modules/shared/employees/EmployeeRecruitment.cs').read_text(encoding='utf8')
 p=O/'tests/EmployeeRecoveryProduction.cs';p.write_text('using System;using Sims3.Gameplay.Actors;using Sims3.Gameplay.CAS;using Sims3.Gameplay.Careers;using Sims3.Gameplay.Objects.RabbitHoles;using Sims3.SimIFace;namespace Elanvr.OpenForBusiness{public static partial class EmployeeNeeds{'+member(needs,'public static double RecoveryScore(')+'}public static class EmployeeRecruitment{'+member(recruit,'public static bool ReleaseOccupation(')+'}}',encoding='utf8');exe=O/'tests/EmployeeRecoveryTests.exe'
 files=[p,B/'modules/shared/employees/EmployeeBreaks.cs',B/'modules/shared/employees/EmployeeEmployment.cs',B/'modules/shared/employees/EmployeeNeedsRules.cs',B/'tests/EmployeeRecoveryTests0311.cs']
 for args in[[C,'/nologo','/out:'+str(exe)]+list(map(str,files)),[str(exe)]]:
  r=subprocess.run(args,capture_output=True,text=True);print(r.stdout,r.stderr);assert r.returncode==0
 (O/'tests/employee_recovery.json').write_text(json.dumps(dict(status='PASS',output=r.stdout,native_game_tested=False),indent=2),encoding='utf8')
if __name__=='__main__':main()
