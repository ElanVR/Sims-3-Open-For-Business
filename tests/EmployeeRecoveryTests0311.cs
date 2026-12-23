using System;using System.Collections.Generic;using Elanvr.OpenForBusiness;using Sims3.Gameplay.Actors;using Sims3.Gameplay.CAS;using Sims3.Gameplay.Careers;using Sims3.Gameplay.Autonomy;using Sims3.Gameplay.Interactions;using Sims3.Gameplay.Objects.RabbitHoles;
namespace Sims3.SimIFace{public class PersistableAttribute:Attribute{public PersistableAttribute(bool b){}}public class ResetException:Exception{}}
namespace Sims3.Gameplay.Autonomy{public enum CommodityKind{Hunger,Energy,Bladder,Hygiene,Social,Fun}}
namespace Sims3.Gameplay.Interactions{public class InteractionInstanceParameters{public bool UserDirected;}public class InteractionInstance{public InteractionInstanceParameters Parameters=new InteractionInstanceParameters();public InteractionInstanceParameters GetInteractionParameters(){return Parameters;}}public class EatMeal:InteractionInstance{}public class Work:InteractionInstance{}}
namespace Sims3.Gameplay.Objects.RabbitHoles{public class WorkInRabbitHole:InteractionInstance{}}
namespace Sims3.Gameplay.CAS{public class Household{}public class SimDescription{public ulong SimDescriptionId=1;public bool IsDead;public Household Household=new Household();public Sim CreatedSim;public Occupation Occupation;public static SimDescription Current;public static SimDescription Find(ulong id){return Current;}}}
namespace Sims3.Gameplay.Actors{public class Motives{public float[] Values={-100,100,100,100,100,100};public float GetValue(CommodityKind kind){return Values[(int)kind];}}public class Mood{public int MoodValue=100;}public class Sim{public bool IsSelectable,IsSleeping;public object LotCurrent;public SimDescription SimDescription;public InteractionInstance CurrentInteraction;public Motives Motives=new Motives();public Mood MoodManager=new Mood();}}
namespace Sims3.Gameplay.Careers{
 public class Occupation{public SimDescription Owner;public int Calls;public virtual void LeaveJob(bool show,Career.LeaveJobReason why){if(show||why!=Career.LeaveJobReason.kQuit)throw new Exception("native quit contract");Calls++;Owner.Occupation=null;}}
 public class Career:Occupation{public enum LeaveJobReason{kQuit}public bool Waiting;public override void LeaveJob(bool show,LeaveJobReason why){Calls++;if(Owner.CreatedSim!=null&&Owner.CreatedSim.CurrentInteraction is WorkInRabbitHole)Waiting=true;else Owner.Occupation=null;}public void ExitWork(){if(Waiting)Owner.Occupation=null;}}
 public class Profession:Occupation{}
}
namespace Elanvr.OpenForBusiness{
 public class BusinessData{public bool PublicCommunity;public ulong LotId=10;public Household Owner=new Household();public object Lot=new object();public List<StaffData> Employees=new List<StaffData>();}
 public class StaffData{public ulong SimId=1;public bool OnBreak=true,Quit,SentHome;public int HourlyWage=20;public double BreakUntil,WorkPressureUntil;}
 public static class Bootstrap{public static bool Ready=true;public static int Generation=1;public static double Now;public static void Trace(string s){}public static void Error(string s,Exception e){throw new Exception(s,e);}}
 public static class ModRemoval{public static bool InProgress;}
 public static class Registry{public static Household Household(BusinessData b){return b.Owner;}public static object Lot(BusinessData b){return b.Lot;}}
 public static class Market{public static int FairWage(SimDescription d){return 20;}}
 public static class SignRules{public static int WageLevel(int wage,int fair){return 3;}}
 public static partial class EmployeeNeeds{private static readonly CommodityKind[] Kinds={CommodityKind.Hunger,CommodityKind.Energy,CommodityKind.Bladder,CommodityKind.Hygiene,CommodityKind.Social,CommodityKind.Fun};public static int JobBadge(StaffData e){return 0;}public static bool OwnerPresent(BusinessData b,Sim s){return false;}}
}
class EmployeeRecoveryTests0311{
 static int Checks;static BusinessData B;static StaffData E;static Sim S;static void Check(bool b,string why){if(!b)throw new Exception(why);Checks++;}
 static void Reset(){EmployeeBreaks.Stop();EmployeeEmployment.Stop();B=new BusinessData();E=new StaffData();B.Employees.Add(E);S=new Sim{LotCurrent=B.Lot,SimDescription=new SimDescription()};S.SimDescription.CreatedSim=S;SimDescription.Current=S.SimDescription;Bootstrap.Ready=true;Bootstrap.Now=0;}
 static void Main(){
  Reset();Check(!EmployeeBreaks.Unrecoverable(B,E,S,0)&&!EmployeeBreaks.Unrecoverable(B,E,S,59),"break gets a full grace period");Check(EmployeeBreaks.Unrecoverable(B,E,S,60),"idle unrecovered employee can rest at home instead of standing for days");
  Reset();EmployeeBreaks.Unrecoverable(B,E,S,0);S.Motives.Values[0]=-94;Check(!EmployeeBreaks.Unrecoverable(B,E,S,50)&&!EmployeeBreaks.Unrecoverable(B,E,S,100),"real motive progress restarts grace");
  Reset();EmployeeBreaks.Unrecoverable(B,E,S,0);S.IsSleeping=true;Check(!EmployeeBreaks.Unrecoverable(B,E,S,120),"sleeping employee is never sent home mid-recovery");S.IsSleeping=false;Check(!EmployeeBreaks.Unrecoverable(B,E,S,179)&&EmployeeBreaks.Unrecoverable(B,E,S,180),"grace continues after active recovery ends");
  Reset();EmployeeBreaks.Unrecoverable(B,E,S,0);S.CurrentInteraction=new EatMeal();Check(!EmployeeBreaks.Unrecoverable(B,E,S,500),"native eating protected");S.CurrentInteraction=new Work{Parameters=new InteractionInstanceParameters{UserDirected=true}};Check(!EmployeeBreaks.Unrecoverable(B,E,S,900),"explicit player action protected");
  Reset();E.BreakUntil=120;EmployeeBreaks.Unrecoverable(B,E,S,0);Check(!EmployeeBreaks.Unrecoverable(B,E,S,60)&&EmployeeBreaks.Unrecoverable(B,E,S,120),"manual break minimum retained");
  Reset();B.PublicCommunity=true;Check(!EmployeeBreaks.Unrecoverable(B,E,S,500),"public service NPC policy unchanged");B.PublicCommunity=false;S.IsSelectable=true;Check(!EmployeeBreaks.Unrecoverable(B,E,S,500),"active household control unchanged");S.IsSelectable=false;S.Motives.Values[0]=float.NaN;Check(!EmployeeBreaks.Unrecoverable(B,E,S,500),"invalid motive data cannot expel an employee");
  Reset();EmployeeBreaks.Unrecoverable(B,E,S,0);Bootstrap.Generation++;Check(!EmployeeBreaks.Unrecoverable(B,E,S,500),"loaded world receives fresh recovery observation");
  Reset();Career job=new Career{Owner=S.SimDescription};S.SimDescription.Occupation=job;Check(EmployeeEmployment.Ensure(B,E)&&job.Calls==1&&S.SimDescription.Occupation==null,"existing employee loses newly assigned native career through virtual API");
  Reset();job=new Career{Owner=S.SimDescription};S.SimDescription.Occupation=job;S.CurrentInteraction=new WorkInRabbitHole();Check(!EmployeeEmployment.Ensure(B,E)&&job.Waiting,"active career exits natively before employee duty resumes");Bootstrap.Now=2;EmployeeEmployment.Ensure(B,E);Check(job.Calls==1,"pending native quit not requested every maintenance");job.ExitWork();Check(EmployeeEmployment.Ensure(B,E),"native completion permits duty to resume");
  Reset();Profession profession=new Profession{Owner=S.SimDescription};S.SimDescription.Occupation=profession;Check(EmployeeEmployment.Ensure(B,E)&&profession.Calls==1,"profession-specific virtual cleanup preserved");
  Reset();job=new Career{Owner=S.SimDescription};S.SimDescription.Occupation=job;E.Quit=true;EmployeeEmployment.Ensure(B,E);Check(job.Calls==0,"former employee careers untouched");E.Quit=false;B.PublicCommunity=true;EmployeeEmployment.Ensure(B,E);Check(job.Calls==0,"generated public workers not assigned/quitted careers");B.PublicCommunity=false;S.IsSelectable=true;EmployeeEmployment.Ensure(B,E);Check(job.Calls==0,"player controlled Sims protected");S.IsSelectable=false;S.SimDescription.Household=B.Owner;EmployeeEmployment.Ensure(B,E);Check(job.Calls==0,"owner household careers protected");
  Reset();job=new Career{Owner=S.SimDescription};S.SimDescription.Occupation=job;E.SentHome=true;EmployeeEmployment.Maintain(B);Check(job.Calls==1,"off-shift contract cannot regain conflicting job before recall");
  Console.WriteLine("Employment and break recovery: "+Checks+" checks; native career/motive boundaries doubled");
 }
}
