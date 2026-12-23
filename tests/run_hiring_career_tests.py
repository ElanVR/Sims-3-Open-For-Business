"""Production recruitment and commit; native LeaveJob dispatch/deferral bodies."""
from pathlib import Path
import subprocess,json,hashlib,sys
B=Path(__file__).resolve().parents[1];O=Path('D:/TS3_Modding_Build/OFB/hiring_0_23_3');PREVIOUS=Path('D:/TS3_Modding_Build/OFB/hiring_0_23_1')
def sha(p):return hashlib.sha256(p.read_bytes()).hexdigest()
def method(text,decl):
 start=text.index(decl);end=text.index('{',start)+1;depth=1
 while depth:depth+=(text[end]=='{')-(text[end]=='}');end+=1
 return text[start:end]
def main():
 boundary=(B/'tests/HiringNativeBoundary.cs').read_text(encoding='utf8')
 boundary='using Sims3.Gameplay.Careers;\n'+boundary
 boundary=boundary.replace('public static int Calls;','public static int Calls;public static Queue<int> Forced=new Queue<int>();').replace('Calls++;return s.Next(min,max+1);','Calls++;if(Forced.Count>0){int v=Forced.Dequeue();if(v<min||v>max)throw new Exception("RNG fixture range");return v;}return s.Next(min,max+1);')
 boundary=boundary.replace('public static class RandomUtil{','public class Lot{public ulong LotId=100;public bool IsResidentialLot=true;}\n public static class RandomUtil{')
 boundary=boundary.replace('public ulong HouseholdId;','public Sims3.Gameplay.Core.Lot LotHome=new Sims3.Gameplay.Core.Lot();public bool IsSpecialHousehold;public ulong HouseholdId;')
 boundary=boundary.replace(' public class Occupation{public string CareerName="Science";}','')
 boundary=boundary.replace('public static List<SimDescription> All=', 'public bool IsValidDescription=true,IsContactable=true,ShowSocialsOnSim=true,IsServicePerson;public Sim CreatedSim;public Sims3.Gameplay.Core.Lot LotHome{get{return Household==null?null:Household.LotHome;}}public Sims3.Gameplay.Core.Lot VirtualLotHome;public ulong CachedHomeId;public static List<SimDescription> All=')
 boundary=boundary.replace('public class Sim{}','public class Sim{public object CurrentInteraction;public int ExitRequests;public void AddExitReason(ExitReason reason){ExitRequests++;}}')
 boundary=boundary.replace('public static double Now=100;','public static double Now=100;public static int Errors;public static void Error(string source,Exception ex){Errors++;}')
 native=O/'api';career=(native/'Sims3.Gameplay.Careers.Career.cs').read_text(encoding='utf8');active=(native/'Sims3.Gameplay.ActiveCareer.ActiveCareer.cs').read_text(encoding='utf8');skill=(native/'Sims3.Gameplay.Careers.SkillBasedCareer.cs').read_text(encoding='utf8')
 bodies=[method(career,'public override void LeaveJob(bool'),method(career,'public void LeaveJobOnExitCheck()')]
 extra='''
namespace Sims3.SimIFace {public class ResetException:Exception{}public enum ExitReason{CanceledByScript}}
namespace Sims3.Gameplay.Objects.RabbitHoles{public class WorkInRabbitHole{}}
namespace Sims3.Gameplay.Careers {
 public enum OccupationNames{Undefined}
 public class Occupation {
  public string CareerName="Science";public Sims3.Gameplay.CAS.SimDescription OwnerDescription;public int Calls,Cleanups;public bool ShowedTNS;public Action OnLeaving;
  public virtual void LeaveJob(bool showTNS,Career.LeaveJobReason reason){Calls++;ShowedTNS=showTNS;if(OnLeaving!=null)OnLeaving();}
  protected virtual void LeaveJobNow(Career.LeaveJobReason reason){Cleanups++;OwnerDescription.Occupation=null;}
 }
 public class Career:Occupation {
  public enum LeaveJobReason{kNone,kQuit}protected LeaveJobReason mLeaveJobOnExit;private OccupationNames mTransferCareer;private string mTransferBranchName;private int mTransferLevel;private void DoTransferCareer(){}
'''+''.join(bodies)+'''}
 public class School:Career{}
 public class SkillBasedCareer:Occupation{'''+method(skill,'public override void LeaveJob(bool')+'''}
}
namespace Sims3.Gameplay.ActiveCareer{public class ActiveCareer:Sims3.Gameplay.Careers.Occupation{'''+method(active,'public override void LeaveJob(bool').replace('Career.LeaveJobReason','Sims3.Gameplay.Careers.Career.LeaveJobReason')+'''}}
'''
 boundary='using Sims3.Gameplay.Objects.RabbitHoles;\n'+boundary+extra;host=O/'HiringNativeBoundary.cs';host.write_text(boundary,encoding='utf8')
 text=(B/'src/Market.cs').read_text(encoding='utf8');part=''.join(method(text,d)for d in ['public static bool Hire(','public static int DescriptionSkill(','public static int FairWage(']);market=O/'HiringMarketHost.cs';market.write_text('using Sims3.Gameplay.CAS;using Sims3.Gameplay.Skills;namespace Elanvr.OpenForBusiness{public static partial class Market{'+part+'}}',encoding='utf8')
 sources=[B/'tests/HiringCareerTests.cs',host,market]+[B/'src'/(n+'.cs')for n in ['EmployeeRecruitment','BusinessModel','BusinessDialog','BusinessPresentation']];exe=O/'HiringCareerTests.exe'
 p=subprocess.run([r'C:\Windows\Microsoft.NET\Framework\v3.5\csc.exe','/nologo','/define:GAME','/reference:System.Core.dll','/out:'+str(exe),*map(str,sources)],capture_output=True,text=True);print(p.stdout,p.stderr);assert not p.returncode
 p=subprocess.run([str(exe),str(PREVIOUS/'badge_oracle.tsv'),str(PREVIOUS/'ui/Elanvr.OpenForBusiness.Hire.xml')],capture_output=True,text=True);print(p.stdout,p.stderr)
 report=dict(exit_code=p.returncode,output=p.stdout,stderr=p.stderr,native_game_executed=False,sources={str(p.relative_to(B)):sha(p)for p in sources if p.is_relative_to(B)},market_sha256=sha(B/'src/Market.cs'),boundary_sha256=sha(host),api={p.name:sha(p)for p in native.glob('*.cs')},oracle_sha256=sha(PREVIOUS/'badge_oracle.tsv'),layout_sha256=sha(PREVIOUS/'ui/Elanvr.OpenForBusiness.Hire.xml'));(O/'tests.json').write_text(json.dumps(report,indent=2));assert not p.returncode
if __name__=='__main__':main()
