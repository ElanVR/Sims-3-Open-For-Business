using System;
using System.Collections.Generic;
using Elanvr.OpenForBusiness;
using Sims3.Gameplay.Abstracts;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.CAS;
using Sims3.Gameplay.Core;
namespace Sims3.SimIFace{public static class GameUtils{public static int World=1;public static int GetCurrentWorld(){return World;}}}
namespace Sims3.Gameplay.Skills{public enum SkillNames{Cooking,Charisma,Handiness,Athletic,Logic,Painting,Guitar}}
namespace Sims3.Gameplay.Utilities{public static class SimClock{public static int Hours24=12;}}
namespace Sims3.Gameplay.ObjectComponents{public class CleanableComponent{public bool NeedsToBeCleaned;}public class RepairableComponent{public bool Broken;}}
namespace Sims3.Gameplay.Abstracts{public class GameObject{public bool HasBeenDestroyed,InWorld=true,Station;public Lot LotCurrent;public Sims3.Gameplay.ObjectComponents.CleanableComponent Cleanable;public Sims3.Gameplay.ObjectComponents.RepairableComponent Repairable;}}
namespace Sims3.Gameplay.Actors{public class Occupation{public bool IsAtWork;}public class Mood{public int MoodValue=0;}public class Sim:GameObject{public SimDescription SimDescription;public bool IsSelectable,IsSleeping,Queued,Urgent,FutureUrgent;public Occupation Occupation;public Mood MoodManager=new Mood();public object CurrentInteraction;}}
namespace Sims3.Gameplay.CAS{
 public class Household{public int FamilyFunds=100000;public Lot LotHome;public List<SimDescription> SimDescriptions=new List<SimDescription>();}
 public class SimDescription{public static Dictionary<ulong,SimDescription> All=new Dictionary<ulong,SimDescription>();public ulong SimDescriptionId;public string FullName="Employee";public bool IsDead,TeenOrAbove=true,YoungAdultOrAbove=true;public Household Household;public object AssignedRole;public Sim CreatedSim;public static SimDescription Find(ulong id){SimDescription d;All.TryGetValue(id,out d);return d;}}
}
namespace Sims3.Gameplay.Core{public class Lot{public bool IsResidentialLot;public bool IsCommunityLot{get{return !IsResidentialLot;}}public List<GameObject> Objects=new List<GameObject>();public List<Sim> Sims=new List<Sim>();public IEnumerable<T> GetObjects<T>(){foreach(GameObject obj in Objects)if(obj is T)yield return (T)(object)obj;}public List<Sim> GetSims(){return Sims;}}}
namespace Sims3.Gameplay.Objects.ElanvrBusiness{
 public class BusinessRegister:GameObject{}
 public class SalonChair:GameObject{public object Cycle;}
 public class RestaurantStove:GameObject{}
 public class CustomerBag:GameObject{public bool Abandoned;public BusinessData Business;}
 public static class OpenClosedSign{public static void RefreshLot(Lot lot,bool value){}}
}
namespace Elanvr.OpenForBusiness{
 public sealed class BoundarySave{public List<BusinessData> Businesses=new List<BusinessData>();}
 public static class Registry{
  public static BoundarySave Data=new BoundarySave();public static Dictionary<BusinessData,Lot> Lots=new Dictionary<BusinessData,Lot>();public static Dictionary<BusinessData,Household> Owners=new Dictionary<BusinessData,Household>();public static Dictionary<ulong,TalentData> Talent=new Dictionary<ulong,TalentData>();public static Dictionary<BusinessData,List<StockData>> Stock=new Dictionary<BusinessData,List<StockData>>();
  public static Lot Lot(BusinessData b){Lot l;return b!=null&&Lots.TryGetValue(b,out l)?l:null;}public static Household Household(BusinessData b){Household h;return b!=null&&Owners.TryGetValue(b,out h)?h:null;}public static Sim Owner(BusinessData b){var d=SimDescription.Find(b.OwnerSimId);return d==null?null:d.CreatedSim;}
  public static bool Owns(Sim a,BusinessData b){return a!=null&&a.SimDescription!=null&&a.SimDescription.Household==Household(b);}
  public static TalentData Talents(ulong id){TalentData t;if(!Talent.TryGetValue(id,out t)){t=new TalentData{SimId=id,BadgeSchema=1};Talent.Add(id,t);}return t;}
  public static HashSet<GameObject> Merchandise=new HashSet<GameObject>();public static StockData StockFor(GameObject obj){return Merchandise.Contains(obj)?new StockData():null;}
  public static List<StockData> StockAt(BusinessData b){List<StockData>s;return Stock.TryGetValue(b,out s)?s:new List<StockData>();}
 }
 public static class OFBDebug{public static bool Enabled;}
 public static class BusinessUI{public static string[] JobNames={"Ventas","Caja","Reposicion","Limpieza","Fabricacion","Chef","Estilismo","Gerente","Camarero","Recepcion"};}
 public static class Bootstrap{public static bool Ready=true;public static double Now;public static List<string> Logs=new List<string>();public static void Trace(string message){Logs.Add(message);}public static void Notify(Sim actor,string message,bool error){Logs.Add(message);}}
 public class StockData{public bool Pets;public bool Removed,SoldOut,Manufactured,NeedRestock;public int Cost=10;}
 public class CustomerBrain{public bool NeedsHelp;}
 public class VisitData{public VisitPhase Phase=VisitPhase.Browsing;public Sim Sim;public StockData Stock;public CustomerBrain Brain=new CustomerBrain();}
 public enum RestaurantStage{WaitingHost,Reception,WaitingOrder,WaitingFood,Paid}
 public class RestaurantDiner{public bool Prepared,Served,Removed;}
 public class RestaurantParty{public bool ReservationReleased,BatchReady,BatchDelivered;public RestaurantStage Stage;public List<RestaurantDiner> Diners=new List<RestaurantDiner>();}
 public class SalonRequest{public bool WaitingForService;}
 public class BusinessSocial{}public class WorkRegister{}public class SalonWork{}public class RestaurantHostDuty{}public class RestaurantChefDuty{}public class RestaurantWaiterDuty{}
 public static class CustomerBehaviour{public static CustomerBrain Brain(VisitData v){return v.Brain;}}
 public static class EmployeeNeeds{public static bool MustStop(Sim sim,BusinessData b,StaffData e,double now){return sim.Urgent;}public static bool MustStopForJob(Sim sim,BusinessData b,StaffData e,double now,StaffJob job){return sim.Urgent||sim.FutureUrgent&&job==StaffJob.Restock;}}
 public static class RestaurantFlow{public static HashSet<ulong> Reserved=new HashSet<ulong>();public static bool ReservedWorker(ulong id){return Reserved.Contains(id);}public static object Podium(BusinessData b){return b.Menu.Contains("podium")?new object():null;}}
 public static class SalonService{public static HashSet<ulong> Reserved=new HashSet<ulong>();public static bool ReservedWorker(ulong id){return Reserved.Contains(id);}}
 public static class ClothingRetail{public static bool NeedsRestock(StockData s){return s.NeedRestock;}}
 public static class Crafting{public static bool IsStation(GameObject obj){return obj.Station;}}
 public static class CustomerLoyalty{public static void Tick(BusinessData b,Lot l,double now){}}
 public static class CustomerAward{public static void Deliver(BusinessData b){}}
 public static class ClothingCommunity{public static int Calls;public static void Tick(BusinessData b,double now,double elapsed){Calls++;}}
 public class BusinessSession{
  public BusinessData Business;public Lot Lot;public int PendingCheckouts,Ticks,Releases,Restocks;public bool SituationExited;public List<VisitData> Customers=new List<VisitData>();public List<RestaurantParty> DiningParties=new List<RestaurantParty>();public HashSet<ulong> CashReserved=new HashSet<ulong>();public List<ulong> Released=new List<ulong>();
  public bool CheckoutReserved(ulong id){return CashReserved.Contains(id);}public static bool HasPendingInteraction(Sim sim){return sim.Queued||sim.CurrentInteraction!=null;}
  public void ReleaseEmployee(ulong id){Releases++;Released.Add(id);var d=SimDescription.Find(id);if(d!=null&&d.CreatedSim!=null){d.CreatedSim.CurrentInteraction=null;d.CreatedSim.Queued=false;}}
  public void Tick(double now,double elapsed){Ticks++;}public bool HasWorker(StaffJob job){return true;}public void RequestRestock(StockData s){Restocks++;}
 }
 public static partial class Market{
  public static readonly Sims3.Gameplay.Skills.SkillNames[] StaffSkills={Sims3.Gameplay.Skills.SkillNames.Cooking,Sims3.Gameplay.Skills.SkillNames.Charisma,Sims3.Gameplay.Skills.SkillNames.Handiness,Sims3.Gameplay.Skills.SkillNames.Athletic,Sims3.Gameplay.Skills.SkillNames.Logic,Sims3.Gameplay.Skills.SkillNames.Painting,Sims3.Gameplay.Skills.SkillNames.Guitar};public static int DescriptionSkill(SimDescription d,Sims3.Gameplay.Skills.SkillNames k){return 2;}public static bool PropertyValid=true;public static int Closed,Dismissed,Unregistered,Called;public static List<BusinessSession> Sessions=new List<BusinessSession>();
  public static bool IsHomeBusiness(BusinessData b){return Registry.Lot(b)==Registry.Household(b).LotHome;}public static bool OwnsBusinessProperty(BusinessData b){return PropertyValid;}public static void ProcessReturns(){}public static int CostToRestock(StockData s){return s.Cost;}
  public static BusinessSession Session(BusinessData b,bool create){foreach(var s in Sessions)if(s.Business==b)return s;if(!create)return null;var result=new BusinessSession{Business=b,Lot=Registry.Lot(b)};Sessions.Add(result);return result;}
  public static bool SetOpen(BusinessData b,bool value){if(!value)Closed++;b.Open=value;return true;}public static void DismissStaff(BusinessData b){Dismissed++;b.StaffOnDuty=false;foreach(var e in b.Employees)e.SentHome=true;}
  public static void Unregister(BusinessData b){Unregistered++;Registry.Data.Businesses.Remove(b);}public static int CallStaff(BusinessData b){Called++;b.StaffOnDuty=true;return b.Employees.Count;}
 }
}

// 0.38.2 manager parity: explicit doubles for the Assign Job social and the stand.
namespace Elanvr.OpenForBusiness{
 public class WorkbenchInteraction{}
 public sealed class FakeOrder{public Sim Manager,Worker;public StaffJob Job;public bool Lemonade,Running;public object Stand;}
 public static class ManagerOrders{
  public static List<FakeOrder> Queued=new List<FakeOrder>();public static bool Refuse;public static int Cancelled;
  public static void Reset(){Queued.Clear();Refuse=false;Cancelled=0;}
  public static object Queue(Sim m,Sim w,StaffJob j){if(Refuse||m==null||w==null)return null;var o=new FakeOrder{Manager=m,Worker=w,Job=j};Queued.Add(o);return o;}
  public static object QueueLemonade(Sim m,Sim w,object s){if(Refuse||m==null||w==null)return null;var o=new FakeOrder{Manager=m,Worker=w,Lemonade=true,Stand=s};Queued.Add(o);return o;}
  public static bool Waiting(Sim m,object o){return Queued.Contains(o as FakeOrder);}
  public static bool Running(Sim m,object o){var f=o as FakeOrder;return f!=null&&f.Running&&Queued.Contains(f);}
  public static void Cancel(Sim m,object o){Cancelled++;Queued.Remove(o as FakeOrder);}
  // The scene ran to completion: EmployeeOrder applies the duty / sends to the stand.
  public static void Complete(FakeOrder o,BusinessData b){Queued.Remove(o);if(o.Lemonade){ManagerLemonade.Send(o.Worker,o.Stand);return;}var e=b.Employee(o.Worker.SimDescription.SimDescriptionId);e.Job=o.Job;e.Unassigned=false;}
 }
 public static class ManagerLemonade{
  public static int Stands,Hunger=100,Sent;public static HashSet<Sim> Operators=new HashSet<Sim>();public static readonly object Stand=new object();
  public static void Reset(){Stands=0;Hunger=100;Sent=0;Operators.Clear();}
  public static int Severity(BusinessSession s){return ManagerRules.LemonadeSeverity(Stands,Hunger);}
  public static bool Operating(Sim sim){return sim!=null&&Operators.Contains(sim);}
  public static object FreeStand(Lot lot){return Stands>Operators.Count?Stand:null;}
  public static bool Send(Sim sim,object stand){if(sim==null||stand==null)return false;Operators.Add(sim);Sent++;return true;}
 }
}
