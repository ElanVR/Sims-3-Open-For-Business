using System;using System.Collections.Generic;using Elanvr.OpenForBusiness;
static class EmployeeDepartureTests
{
 static int checks;static BusinessData b;static StaffData e;static Sim sim;static Lot lot;
 static void Check(bool ok,string what){checks++;if(!ok){Console.WriteLine("FAIL "+what);Environment.Exit(1);}}
 static void Reset(){Bootstrap.Generation++;Bootstrap.Now=1000;lot=new Lot();sim=new Sim{LotCurrent=lot,LotHome=new Lot()};SimDescription.One=new SimDescription{CreatedSim=sim};e=new StaffData{SimId=7,SentHome=true};b=new BusinessData();b.Employees.Add(e);LeaveForHome.Sent=0;LeaveForHome.Accept=true;}
 static void At(double now){Bootstrap.Now=now;EmployeeDeparture.Tick(b,lot,now);}
 static void Tell(double now){Bootstrap.Now=now;CustomerSendHome.Tick(b,lot,now);}
 static void Main()
 {
  Reset();EmployeeDeparture.Send(sim,7);Check(LeaveForHome.Sent==1,"sent through the journey that tired Sims accept");At(1011);Check(LeaveForHome.Sent==1,"already on the way: not sent twice");
  Reset();LeaveForHome.Accept=false;EmployeeDeparture.Send(sim,7);At(1005);Check(LeaveForHome.Sent==1,"not every tick");At(1010);Check(LeaveForHome.Sent==2,"refused journey is asked again");LeaveForHome.Accept=true;At(1020);Check(LeaveForHome.Sent==3&&sim.InteractionQueue.InteractionList.Count==1,"until it is accepted");
  sim.InteractionQueue.InteractionList.Clear();At(1030);Check(LeaveForHome.Sent==4,"a lost journey is queued again");sim.LotCurrent=sim.LotHome;At(1041);sim.LotCurrent=lot;sim.InteractionQueue.InteractionList.Clear();At(1100);Check(LeaveForHome.Sent==4,"once gone, a later visit is not interrupted");
  Reset();LeaveForHome.Accept=false;EmployeeDeparture.Send(sim,7);e.SentHome=false;At(1011);e.SentHome=true;At(1022);Check(LeaveForHome.Sent==1,"called back to work: stays");
  Reset();sim.IsSelectable=true;EmployeeDeparture.Send(sim,7);Check(LeaveForHome.Sent==0,"player's Sims are never moved");sim.IsSelectable=false;sim.LotHome=null;EmployeeDeparture.Send(sim,7);Check(LeaveForHome.Sent==0,"nobody without a home");
  Reset();LeaveForHome.Accept=false;EmployeeDeparture.Send(sim,7);Bootstrap.Generation++;At(1011);Check(LeaveForHome.Sent==1,"a loaded world starts clean");
  Reset();b.Employees.Clear();CustomerSendHome.Watch(sim,9,lot);Tell(1005);Check(LeaveForHome.Sent==0,"customer: the first journey has its time");LeaveForHome.Accept=false;Tell(1010);Tell(1020);Tell(1030);Tell(1040);Tell(1050);Check(LeaveForHome.Sent==3,"customer: told again three times at most");
  Reset();b.Employees.Clear();CustomerSendHome.Watch(sim,9,lot);sim.InteractionQueue.InteractionList.Add(new GoHome());Tell(1010);Check(LeaveForHome.Sent==0,"customer: on the way, not told again");sim.InteractionQueue.InteractionList.Clear();Tell(1011);Check(LeaveForHome.Sent==1,"customer: interrupted journey resumes");
  Reset();b.Employees.Clear();CustomerSendHome.Watch(sim,9,lot);Market.Current=new object();Tell(1010);Market.Current=null;Tell(1020);Check(LeaveForHome.Sent==0,"customer: back as a customer, stays");
  Reset();CustomerSendHome.Watch(sim,7,lot);Tell(1010);Check(LeaveForHome.Sent==0,"customer: hired meanwhile, stays");
  Reset();b.Employees.Clear();sim.IsSelectable=true;CustomerSendHome.Watch(sim,9,lot);sim.IsSelectable=false;Tell(1010);Check(LeaveForHome.Sent==0,"customer: player's Sims are never moved");
  Console.WriteLine("Employee departure production PASS; checks="+checks+"; native_game_executed=false");
 }
}
namespace Elanvr.OpenForBusiness
{
 public class Lot{public ulong LotId;}public static class Market{public static object Current;public static object Visit(Sim s){return Current;}}public enum InteractionTestResult{Pass}
 public class InteractionInstance{public bool Cancelled;}public class GoHome:InteractionInstance{}
 public class InteractionQueue{public List<InteractionInstance> InteractionList=new List<InteractionInstance>();}
 public class Sim{public bool IsSelectable,HasBeenDestroyed;public Lot LotHome,LotCurrent;public InteractionInstance CurrentInteraction;public InteractionQueue InteractionQueue=new InteractionQueue();}
 public class SimDescription{public static SimDescription One;public Sim CreatedSim;public static SimDescription Find(ulong id){return One;}}
 public class StaffData{public ulong SimId;public bool SentHome;}public class BusinessData{public List<StaffData> Employees=new List<StaffData>();public StaffData Employee(ulong id){foreach(StaffData x in Employees)if(x.SimId==id)return x;return null;}}
 public static class Bootstrap{public static int Generation;public static double Now;public static void Trace(string s){}}
 public static class EmployeeDuty{public static void CancelBreakSocials(Sim s){}}
 public static class LeaveForHome{public static int Sent;public static bool Accept;public static bool Send(Sim s,out InteractionTestResult t,out bool f,out string d){t=InteractionTestResult.Pass;f=false;d="";Sent++;if(Accept)s.InteractionQueue.InteractionList.Add(new GoHome());return Accept;}}
}
