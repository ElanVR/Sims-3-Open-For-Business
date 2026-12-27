using System;using System.Collections.Generic;using Elanvr.OpenForBusiness;
static class SessionHandoverTests
{
 static int checks;static BusinessData b;static Lot lot;static BusinessSession s;static Sim chef,waiter,guest,shopper;
 static void Check(bool ok,string what){checks++;if(!ok){Console.WriteLine("FAIL "+what);Environment.Exit(1);}}
 static Sim Person(ulong id,bool staff){var x=new Sim{LotCurrent=lot};SimDescription.All[id]=new SimDescription{CreatedSim=x};x.AssignRole(s);if(staff)s.Staff.Add(new WorkerHold{SimId=id,Held=true});else s.Customers.Add(new VisitData{SimId=id,Held=true,Sim=x});return x;}
 static void Reset(){Bootstrap.Ready=true;Bootstrap.Tasks.Clear();GameStates.IsGameShuttingDown=false;Market.Owned=true;Market.Sessions.Clear();Situation.sAllSituations.Clear();SimDescription.All.Clear();Registry.Data.Businesses.Clear();lot=new Lot();Registry.L=lot;b=new BusinessData{Open=true,StaffOnDuty=true};Registry.Data.Businesses.Add(b);s=new BusinessSession(b,lot);Market.Sessions.Add(s);s.DiningParties.Add(new RestaurantParty());chef=Person(1,true);waiter=Person(2,true);guest=Person(3,false);shopper=Person(4,false);}
 static BusinessSession Next(){return Market.Sessions[Market.Sessions.Count-1];}
 static void Main()
 {
  Reset();var old=s;foreach(Situation x in new List<Situation>(chef.Autonomy.SituationComponent.Situations))x.Exit();var n=Next();
  Check(old.SituationExited&&n!=old&&!n.SituationExited,"a new session takes over");Check(n.Customers.Count==2&&n.DiningParties.Count==1&&n.Staff.Count==2&&old.Removed==0,"with every guest, meal and employee");
  Check(old.Customers.Count==0&&old.DiningParties.Count==0,"the old one keeps nothing");Check(chef.Autonomy.SituationComponent.Situations.Count==0,"no role yet, so a reset that loops until none are left ends");
  chef.LotCurrent=new Lot();Bootstrap.Run();
  Check(n.Released.Count==1&&n.Released[0]==1,"only the employee taken home is let go");Check(n.Removed==0&&n.Holds(waiter)&&n.Holds(guest)&&n.Holds(shopper)&&!n.Holds(chef),"the others keep their roles");
  Check(!waiter.Autonomy.SituationComponent.Situations.Contains(old),"none on the old session");
  Reset();guest.Autonomy.SituationComponent.Situations[0].Exit();guest.LotCurrent=new Lot();Bootstrap.Run();n=Next();Check(n.Removed==1&&n.Released.Count==0&&n.Holds(shopper),"a guest taken home leaves alone");
  Reset();guest.LotCurrent=new Lot();s.Exit();Bootstrap.Run();Check(Next().Removed==0&&Next().Holds(guest),"a guest still on the way keeps coming");
  Reset();s.Exit();Next().Exit();Bootstrap.Run();n=Next();Check(Market.Sessions.Count==3&&!n.SituationExited&&n.Customers.Count==2&&n.Holds(guest),"two resets in a row");
  Reset();b.Open=false;b.StaffOnDuty=false;s.Exit();Check(Market.Sessions.Count==1&&s.Removed==2&&s.Released.Count==2,"dismissing the staff of a closed business still ends it");
  Reset();b.Open=false;s.Exit();Check(Market.Sessions.Count==2,"closed with staff still working is kept");
  Reset();BusinessSession.ReleaseAll();Check(Market.Sessions.Count==1&&s.Removed==2,"unloading or removing the mod ends it");s=new BusinessSession(b,lot);Market.Sessions.Add(s);s.Exit();Check(Market.Sessions.Count==3,"and only then");
  Reset();Bootstrap.Ready=false;s.Exit();Check(Market.Sessions.Count==1,"not while loading");Reset();GameStates.IsGameShuttingDown=true;s.Exit();Check(Market.Sessions.Count==1,"nor quitting");
  Reset();Market.Owned=false;s.Exit();Check(Market.Sessions.Count==1,"nor for a lost property");Reset();Registry.L=null;s.Exit();Check(Market.Sessions.Count==1,"nor a lost lot");Reset();Registry.Data.Businesses.Clear();s.Exit();Check(Market.Sessions.Count==1,"nor an ended business");Reset();Market.Sessions.Clear();s.Exit();Check(Market.Sessions.Count==0,"nor a duplicate session");
  Reset();shopper.IsSelectable=true;shopper.RemoveRole(s);s.Exit();Bootstrap.Run();Check(!Next().Holds(shopper),"player's Sims never get a role");
  Console.WriteLine("Session hand-over production PASS; checks="+checks+"; native_game_executed=false");
 }
}
namespace Elanvr.OpenForBusiness
{
 public class Lot{}public class RestaurantParty{}public class RestaurantOwnerDuty{}public class WorkerHold{public ulong SimId;public bool Held;}
 public class BusinessData{public bool Open,StaffOnDuty;public ulong LotId;}
 public class VisitData{public ulong SimId;public bool Held;public Sim Sim;}
 public class SituationComponent{public List<Situation> Situations=new List<Situation>();}public class Autonomy{public SituationComponent SituationComponent=new SituationComponent();}
 public class Sim{public bool IsSelectable,HasBeenDestroyed;public Lot LotCurrent;public Autonomy Autonomy=new Autonomy();public void AssignRole(Situation s){Autonomy.SituationComponent.Situations.Add(s);}public void RemoveRole(Situation s){Autonomy.SituationComponent.Situations.Remove(s);}}
 public class SimDescription{public static Dictionary<ulong,SimDescription> All=new Dictionary<ulong,SimDescription>();public Sim CreatedSim;public static SimDescription Find(ulong id){SimDescription d;return All.TryGetValue(id,out d)?d:null;}}
 // Same order as the native Situation.Exit: marked as exited first, then CleanUp > Destructor, then disposed.
 public abstract class Situation{public static List<Situation> sAllSituations=new List<Situation>();public bool SituationExited;public Lot Lot;protected Situation(Lot l){Lot=l;sAllSituations.Add(this);}public void Exit(){SituationExited=true;Destructor();sAllSituations.Remove(this);}public virtual void Destructor(){}}
 public static class GameStates{public static bool IsGameShuttingDown;}
 public class RegistryData{public List<BusinessData> Businesses=new List<BusinessData>();}public static class Registry{public static Lot L;public static RegistryData Data=new RegistryData();public static Lot Lot(BusinessData b){return L;}}
 public static class Market{public static bool Owned;public static readonly List<BusinessSession> Sessions=new List<BusinessSession>();public static bool OwnsBusinessProperty(BusinessData b){return Owned;}}
 public static class Bootstrap{public delegate void Step();public static bool Ready;public static List<Step> Tasks=new List<Step>();public static void Defer(Step t){Tasks.Add(t);}public static void Run(){foreach(Step t in new List<Step>(Tasks))t();Tasks.Clear();}public static void Trace(string s){}}
 public sealed partial class BusinessSession:Situation
 {
  public BusinessData Business;public List<VisitData> Customers=new List<VisitData>();public List<RestaurantParty> DiningParties=new List<RestaurantParty>();public List<RestaurantOwnerDuty> DiningDuties=new List<RestaurantOwnerDuty>();private List<WorkerHold> mWorkers=new List<WorkerHold>();
  public BusinessSession(BusinessData b,Lot l):base(l){Business=b;}public List<WorkerHold> Staff{get{return mWorkers;}}public int Removed;public List<ulong> Released=new List<ulong>();
  public bool Holds(Sim x){return x.Autonomy.SituationComponent.Situations.Contains(this);}
  private void Remove(VisitData v,bool home){Removed++;Customers.Remove(v);if(v.Sim!=null)v.Sim.RemoveRole(this);}private void ReleaseWorker(ulong id){Released.Add(id);foreach(WorkerHold h in mWorkers)if(h.SimId==id)h.Held=false;}
 }
}
