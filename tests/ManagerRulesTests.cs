using System;
using System.IO;
using System.Xml.Serialization;
using Elanvr.OpenForBusiness;
class ManagerRulesTests
{
 static int checks;
 static void Check(bool ok,string name){if(!ok)throw new Exception(name);checks++;}
 static StaffData Copy(StaffData value){var x=new XmlSerializer(typeof(StaffData));using(var s=new MemoryStream()){x.Serialize(s,value);s.Position=0;return (StaffData)x.Deserialize(s);}}
 static void Main()
 {try{
  var legacy=new StaffData{SimId=42,Job=StaffJob.Manager,HourlyWage=123,UnpaidWages=42.5,WorkedMinutes=101,ShiftWorkedMinutes=22,PreferredRegisterId=50,BusinessUniformId=91,OnBreak=true,SentHome=true,Unassigned=true};
  Check(legacy.IsManager,"legacy manager is recognized before migration");legacy.EnsureManagerRank();
  Check(legacy.Manager&&legacy.IsManager&&legacy.ManagerMindStore&&legacy.ManagerSchema==1&&legacy.Job==StaffJob.Sales,"legacy rank migrates once to active management with deterministic old-task fallback");
  Check(legacy.SimId==42&&legacy.HourlyWage==123&&legacy.UnpaidWages==42.5&&legacy.WorkedMinutes==101&&legacy.ShiftWorkedMinutes==22&&legacy.PreferredRegisterId==50&&legacy.BusinessUniformId==91,"migration preserves identity duty bindings pay and uniform");
  Check(legacy.OnBreak&&legacy.SentHome&&legacy.Unassigned,"migration does not resurrect or reset temporary worker states");
  legacy.Job=StaffJob.Chef;legacy.ManagerMindStore=false;legacy.EnsureManagerRank();Check(legacy.Job==StaffJob.Chef&&!legacy.ManagerMindStore&&legacy.Manager,"repeated migration cannot erase later specialist duty or explicit mind-store state");
  foreach(StaffJob job in Enum.GetValues(typeof(StaffJob)))if(job!=StaffJob.Manager){var normal=new StaffData{Job=job,Manager=true,HourlyWage=65};normal.EnsureManagerRank();Check(normal.Job==job&&normal.Manager&&normal.HourlyWage==65,"new-rank manager preserves specialist duty "+job);}
  var staff=new StaffData{Job=StaffJob.Stylist,HourlyWage=81,Unassigned=true};staff.EnsureManagerRank();Check(!staff.Manager&&!staff.IsManager&&staff.Job==StaffJob.Stylist&&staff.Unassigned,"ordinary employee migrates without promotion or reassignment");
  var saved=Copy(legacy);Check(saved.Manager&&saved.IsManager&&saved.ManagerSchema==1&&saved.Job==StaffJob.Chef&&!saved.ManagerMindStore&&saved.OnBreak&&saved.SentHome,"public persisted rank/task/mind-store fields survive XML boundary roundtrip");saved.EnsureManagerRank();Check(saved.Job==StaffJob.Chef&&!saved.ManagerMindStore,"post-load migration remains idempotent");
  var business=new BusinessData{World=1,LotId=42,ManagementSchema=1,LastManagerCheck=100,LastManagerScan=200,LastManagerReportProfit=700,LastManagerOwnerVisit=50,Open=true,RemoteManagement=true};business.Employees.Add(saved);var serializer=new XmlSerializer(typeof(BusinessData));BusinessData loaded;using(var stream=new MemoryStream()){serializer.Serialize(stream,business);stream.Position=0;loaded=(BusinessData)serializer.Deserialize(stream);}Check(loaded.ManagementSchema==1&&loaded.LastManagerCheck==100&&loaded.LastManagerScan==200&&loaded.LastManagerReportProfit==700&&loaded.LastManagerOwnerVisit==50&&loaded.Open&&loaded.RemoteManagement&&loaded.Employees[0].Manager,"business management fields survive independent serialization boundary");
  var talent=new TalentData{BadgeSchema=1};Check(!talent.CanManage,"unskilled employee not promotion-qualified");talent.Experience[0]=999;talent.Experience[1]=333;Check(!talent.CanManage,"gold plus bronze four levels is insufficient");talent.Experience[1]=666;Check(talent.CanManage,"gold plus silver reaches original five-level requirement");talent.Experience[0]=666;talent.Experience[1]=333;talent.Experience[2]=333;talent.Experience[3]=333;Check(talent.CanManage,"five levels may span business badge categories");talent.Experience[3]=332;Check(!talent.CanManage,"partial progress does not count as a badge level");
  Check(ManagerRules.ManagerWageBonus==70&&ManagerRules.ScanMinutes==30,"original fair-wage bonus and manager scan cadence");
  int[] callMinutes={70,70,60,55,50,45,35,25,17,12,7};for(int rank=0;rank<11;rank++)Check(ManagerRules.CheckInMinutes(rank)==callMinutes[rank],"original check-in duration rank "+rank);Check(ManagerRules.CheckInMinutes(-1)==35&&ManagerRules.CheckInMinutes(99)==7,"negative rank duration and max clamp");
  StaffJob[] jobs={StaffJob.Chef,StaffJob.Host,StaffJob.Waiter,StaffJob.Cashier,StaffJob.Stylist,StaffJob.Clean,StaffJob.Restock,StaffJob.Sales,StaffJob.Craft};
  int[,] priorities={{1,370,480},{1,390,490},{1,380,470},{1,465,500},{20,300,399},{290,395,495},{100,340,405},{1,190,375},{1,430,330}};
  for(int i=0;i<jobs.Length;i++){Check(ManagerRules.Priority(jobs[i],0)==0&&ManagerRules.Priority(jobs[i],-1)==0,"no demand has no priority "+jobs[i]);for(int level=1;level<=3;level++)Check(ManagerRules.Priority(jobs[i],level)==priorities[i,level-1],"original BCON0162 priority "+jobs[i]+" "+level);Check(ManagerRules.Priority(jobs[i],99)==priorities[i,2],"urgent clamp "+jobs[i]);}
  Check(ManagerRules.Priority(StaffJob.Manager,3)==0&&ManagerRules.Priority((StaffJob)999,3)==0,"rank or unknown duty cannot become a work need");
  Check(ManagerRules.BadgeFor(StaffJob.Cashier)==BadgeKind.Cashier&&ManagerRules.BadgeFor(StaffJob.Restock)==BadgeKind.Restock&&ManagerRules.BadgeFor(StaffJob.Stylist)==BadgeKind.Cosmetology&&ManagerRules.BadgeFor(StaffJob.Sales)==BadgeKind.Sales,"business duties use matching badge");
  Check(ManagerRules.Prefer(true,true,0,-100,500,false,false,3,100,1),"free worker wins before all other comparisons");
  Check(ManagerRules.Prefer(true,false,0,-100,500,true,true,3,100,1),"free nonmanager preferred to manager regardless badge");
  Check(ManagerRules.Prefer(false,false,0,-100,100,false,false,3,100,300),"lower current busy-job priority considered before talent");
  Check(ManagerRules.Prefer(true,false,3,-100,1,true,false,2,100,500),"talent comparison independent of unrelated current priority when both free");
  Check(ManagerRules.Prefer(true,false,3,50,1,true,false,3,40,1)&&!ManagerRules.Prefer(true,false,3,40,1,true,false,3,40,1),"mood breaks exact badge ties, exact tie preserves enumeration");
  Console.WriteLine(checks+" manager rule and persistent-field boundary assertions passed; XML roundtrip is not native TS3 serialization.");
 }catch(Exception error){Console.Error.WriteLine(error);Environment.ExitCode=1;}}
}
