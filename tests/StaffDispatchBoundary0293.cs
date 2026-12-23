using System;
using System.Collections.Generic;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.CAS;
using Sims3.Gameplay.Core;
using Sims3.Gameplay.Interactions;
using Sims3.Gameplay.Objects.ElanvrBusiness;
namespace Sims3.Gameplay.Autonomy { public enum CommodityKind { Hunger,Energy,Bladder,Hygiene,Social,Fun } }
namespace Sims3.Gameplay.Interactions {
 public class InteractionInstance { public object Target; public Sim Actor; }
 public enum InteractionPriorityLevel { UserDirected }
 public struct InteractionPriority { public InteractionPriority(InteractionPriorityLevel level){} }
 public class Queue { public List<InteractionInstance> InteractionList=new List<InteractionInstance>(); public bool Add(InteractionInstance i){InteractionList.Add(i);return true;} }
 public class Factory<T> where T:InteractionInstance,new() { public InteractionInstance CreateInstance(object target,Sim actor,InteractionPriority p,bool autonomous,bool cancellable){return new T{Target=target,Actor=actor};} }
}
namespace Sims3.Gameplay.Abstracts { public class GameObject { public bool HasBeenDestroyed;public Lot LotCurrent; } }
namespace Sims3.Gameplay.Actors {
 public class Occupation { public bool IsAtWork; }
 public class Motives { public float GetValue(Sims3.Gameplay.Autonomy.CommodityKind kind){return 100;}public void SetValue(Sims3.Gameplay.Autonomy.CommodityKind k,float v){} }
 public class Sim:Sims3.Gameplay.Abstracts.GameObject { public SimDescription SimDescription;public bool IsSleeping,IsSelectable,Urgent;public Occupation Occupation;public Queue InteractionQueue=new Queue();public Motives Motives=new Motives(); }
}
namespace Sims3.Gameplay.CAS {
 public class Household {}
 public class SimDescription { public static Dictionary<ulong,SimDescription> All=new Dictionary<ulong,SimDescription>();public ulong SimDescriptionId;public bool IsDead;public string FullName="Worker";public Household Household=new Household();public object AssignedRole;public Sim CreatedSim;public Lot LotHome;public static SimDescription Find(ulong id){SimDescription d;All.TryGetValue(id,out d);return d;}public Sim Instantiate(Lot lot){return CreatedSim;} }
}
namespace Sims3.Gameplay.Core { public class Lot { public List<object> Objects=new List<object>();public IEnumerable<T> GetObjects<T>(){foreach(object o in Objects)if(o is T)yield return (T)o;} }public static class RandomUtil {public static int GetInt(int a,int b){return a;}} }
namespace Sims3.Gameplay.Objects.ElanvrBusiness {public class BusinessRegister {}public class SalonChair {} }
namespace Elanvr.OpenForBusiness {
 public class StockData {public bool Pets; public bool SoldOut,Manufactured,Clothing,NeedRestock;public object Display,Sign; }
 public class VisitData { public Sim Sim;public CustomerBrain Brain=new CustomerBrain(); }
 public class CustomerBrain { public bool NeedsHelp; }
 public static class Bootstrap {public static double Now;public static void Bind(Sim s){}public static void Notify(Sim s,string m,bool e){} }
 public static class Registry {public static Sim OwnerSim;public static List<StockData> Stock=new List<StockData>();public static Sim Owner(BusinessData b){return OwnerSim;}public static List<StockData> StockAt(BusinessData b){return Stock;}public static TalentData Talents(ulong id){return new TalentData{BadgeSchema=1};} }
 public static class Market {public static BusinessRegister RegisterObject;public static BusinessRegister Register(BusinessData b,Sim s){return RegisterObject;}public static void SettleWage(BusinessData b,StaffData e){}public static void SendEmployeeHome(BusinessData b,StaffData e){e.SentHome=true;} }
 public static class EmployeeManagement {public static void RestoreUniform(Sim s,StaffData e){}public static void ApplyUniform(Sim s,StaffData e){} }
 public static class EmployeeNeeds {public static bool Review(Sim s,BusinessData b,StaffData e,double n){return false;}public static bool MustStop(Sim s,BusinessData b,StaffData e,double n){return s.Urgent;}public static void StartBreak(StaffData e,double n,bool a){e.OnBreak=true;e.BreakUntil=n+30;} }
 public static class EmployeeDuty {public static void CancelDistractions(Sim s){}public static void CancelIncomingSocials(Sim s){} }
 public static class RestaurantFlow {public static bool ReservedWorker(ulong id){return false;} }
 public static class SalonService {public static bool ReservedWorker(ulong id){return false;} }
 public static class SalonWork {public static bool Maintain(Sim s,SalonChair c,BusinessData b){return true;} }
 public static class CustomerBasket {public static bool RequestCleanup(Sim s,BusinessData b){return false;} }
 public static class Crafting {public static void RequestClean(Sim s,BusinessData b){}public static void RequestCraft(Sim s,BusinessData b){} }
 public static class ClothingRetail {public static bool NeedsRestock(StockData s){return s.NeedRestock;} }
 public static class CustomerBehaviour {public static CustomerBrain Brain(VisitData v){return v.Brain;} }
 public static class BusinessSocial {public enum Mode {Help,Dazzle,HardSell,Sell}public static void Push(Sim s,Sim t,Mode m){s.InteractionQueue.Add(new SalesAction());} }
 public enum SalesTechnique {Basic,Dazzle,HardSell}
 public static class CustomerSalesRules {public static SalesTechnique Automatic(int badge,int roll){return SalesTechnique.Basic;}}
 public class SalesAction:InteractionInstance {}
 public class WorkRegister:InteractionInstance {public static Factory<WorkRegister> Singleton=new Factory<WorkRegister>();}
 public class ClothingRestock:InteractionInstance {public static Factory<ClothingRestock> Singleton=new Factory<ClothingRestock>();}
 public class RestockItem:InteractionInstance {public class Definition:Factory<RestockItem>{public Definition(StockData s){}}}
 public partial class BusinessSession {
  public BusinessData Business;public Lot Lot;public int PendingCheckouts;public VisitData Customer;
  public bool CheckoutReserved(ulong id){return false;}private VisitData NextCustomer(){return Customer;}
  private void HoldWorker(Sim s){}private void ReleaseWorker(ulong id){}private void ReleaseWorker(ulong id,bool b){}
  private void QueueTravel(Sim s){}public void Dispatch(double now){TickWorkers(now,0);}
 }
}
