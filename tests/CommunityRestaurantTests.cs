using System;
using System.Collections.Generic;
using Elanvr.OpenForBusiness;
using Sims3.Gameplay.Abstracts;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.CAS;
using Sims3.Gameplay.Core;
using Sims3.Gameplay.Objects.ElanvrBusiness;

class CommunityRestaurantTests
{
 static int checks;
 static void Check(bool value,string label){checks++;if(!value)throw new Exception(label);}
 static BusinessData Restaurant(){W.Restaurant();ClothingCommunity.Refresh();return Registry.At(W.Lot);}
 static int Count(BusinessData b,StaffJob job){int n=0;foreach(StaffData s in b.Employees)if(!s.Quit&&s.Job==job)n++;return n;}
 static void Tick(BusinessData b){ClothingCommunity.Tick(b,10,2);}
 static void Main(){
  W.Reset();BusinessData b=Restaurant();
  Check(b!=null&&b.PublicRestaurant&&b.PublicCommunity&&!b.PublicClothing,"restaurant discovered without rack");
  Check(b.Open&&b.StaffOnDuty&&b.OwnerHouseholdId==Household.NpcHousehold.HouseholdId,"unowned public owner and open");
  Check(W.Binds==1&&W.Menus==1,"new podium rebound and menu initialized");
  Tick(b);Check(W.Tasks.Count==0&&b.Employees.Count==0,"empty restaurant does not generate town-wide workers");
  W.Visit();Tick(b);Tick(b);Check(W.Tasks.Count==1&&W.Made==0,"one deferred task per business; no immediate native creation");
  W.Drain();Check(b.Employees.Count==4&&Count(b,StaffJob.Host)==1&&Count(b,StaffJob.Waiter)==1&&Count(b,StaffJob.Chef)==1&&Count(b,StaffJob.Clean)==1,"all three distinct roles plus one cleaner (0.39.2)");
  Check(Count(b,StaffJob.Cashier)==0,"restaurant needs no register or cashier");
  foreach(StaffData staff in b.Employees){SimDescription d=SimDescription.Find(staff.SimId);Check(staff.HourlyWage==0&&staff.Satisfaction==100&&d.Household==Household.NpcHousehold&&!d.AgingEnabled,"public employee identity and wage");Check(d.CreatedSim.LotCurrent==W.Lot,"worker instantiated at workplace");if(staff.Job==StaffJob.Chef)Check(d.CreatedSim.SkillManager.Cooking.SkillLevel==8,"chef cooking competency");}
  Check(W.Session(b).Wakes==4&&W.Session(b).Ticks==3,"existing duty and service session used");
  ClothingCommunity.Refresh();Tick(b);W.Drain();Check(b.Employees.Count==4&&W.Made==4,"refresh and subsequent ticks do not duplicate staff");
  foreach(StaffData staff in b.Employees)SimDescription.Find(staff.SimId).CreatedSim=null;
  Tick(b);W.Drain();Check(W.Made==4,"saved uninstantiated staff reused rather than replaced");
  b.Employees[1].Quit=true;Tick(b);W.Drain();Check(W.Made==5&&Count(b,StaffJob.Chef)==1,"missing chef replaced only once");
  W.Lot.Add(new RestaurantStove());Tick(b);W.Drain();Check(Count(b,StaffJob.Chef)==2&&Count(b,StaffJob.Host)==1&&Count(b,StaffJob.Waiter)==1,"extra kitchen gets chef only");

  // TS2 podium: one server plus one per 7 tables, at most 3 more (7FDFFE55:2061, Tuning - General [7, 3]).
  Check(ClothingCommunity.CommunityWaiters(0)==1&&ClothingCommunity.CommunityWaiters(6)==1&&ClothingCommunity.CommunityWaiters(7)==2&&ClothingCommunity.CommunityWaiters(13)==2&&ClothingCommunity.CommunityWaiters(14)==3&&ClothingCommunity.CommunityWaiters(21)==4&&ClothingCommunity.CommunityWaiters(40)==4,"TS2 server count by tables");
  W.Reset();W.Tables=14;b=Restaurant();W.Visit();Tick(b);W.Drain();Check(Count(b,StaffJob.Waiter)==3&&Count(b,StaffJob.Host)==1&&Count(b,StaffJob.Chef)==1,"14 tables get three servers and one host");
  W.Tables=21;Tick(b);W.Drain();Check(Count(b,StaffJob.Waiter)==4,"added tables raise servers to the TS2 cap");

  W.Reset();W.Rack();ClothingCommunity.Refresh();b=Registry.At(W.Lot);W.Visit();Tick(b);W.Drain();Check(b.Employees.Count==2&&Count(b,StaffJob.Cashier)==1&&Count(b,StaffJob.Clean)==1&&!b.PublicRestaurant,"existing clothes-only staffing");
  W.Restaurant();ClothingCommunity.Refresh();Check(Registry.Data.Businesses.Count==1&&b.PublicRestaurant&&b.PublicClothing,"restaurant added to same clothing business");Tick(b);W.Drain();Check(b.Employees.Count==5&&Count(b,StaffJob.Cashier)==1&&Count(b,StaffJob.Clean)==1,"mixed role counts independent");
  W.Lot.Add(new BusinessRegister{Parent=new GameObject()});Tick(b);W.Drain();Check(Count(b,StaffJob.Cashier)==2&&Count(b,StaffJob.Chef)==1,"restaurant employees never count as cashiers");
  W.Reset();b=Restaurant();W.Rack();ClothingCommunity.Refresh();Check(Registry.Data.Businesses.Count==1&&b.PublicClothing&&Registry.Stock.Count==1,"rack added after restaurant shares public stock");

  W.Reset();W.Lot.IsResidentialLot=true;W.Restaurant();W.Rack();ClothingCommunity.Refresh();Check(Registry.Data.Businesses.Count==0,"no auto business at home");
  W.Reset();W.Lot.IsWorldLot=true;W.Restaurant();ClothingCommunity.Refresh();Check(Registry.Data.Businesses.Count==0,"no auto business on world lot");
  W.Reset();W.Own();W.Restaurant();W.Rack();ClothingCommunity.Refresh();Check(Registry.Data.Businesses.Count==0,"owner from any household excludes automation");
  W.Reset();b=new BusinessData{LotId=W.Lot.LotId};Registry.Data.Businesses.Add(b);W.Restaurant();W.Rack();ClothingCommunity.Refresh();Check(!b.PublicCommunity&&b.Employees.Count==0&&Registry.Stock.Count==0,"registered player business never converted");
  W.Reset();W.Lot.Add(new RestaurantHostStand());ClothingCommunity.Refresh();Check(Registry.Data.Businesses.Count==0,"podium alone is incomplete");
  W.Reset();W.Lot.Add(new RestaurantStove());ClothingCommunity.Refresh();Check(Registry.Data.Businesses.Count==0,"stove alone is incomplete");
  W.Reset();b=Restaurant();W.Setup=false;W.Visit();Tick(b);W.Drain();Check(W.Made==0,"missing tables/menu does not spawn unusable workers");W.Setup=true;Tick(b);W.Drain();Check(b.Employees.Count==4,"finishing setup enables staff");

  W.Reset();b=Restaurant();W.Visit();Tick(b);W.Own();W.Drain();Check(W.Made==0,"ownership changed before deferred task");Tick(b);Check(!Registry.Data.Businesses.Contains(b)&&W.Unregistered==1,"public business released after lot purchase");
  W.Reset();b=Restaurant();W.Visit();Tick(b);Bootstrap.Generation++;W.Drain();Check(W.Made==0,"world generation invalidates task");Tick(b);W.Drain();Check(W.Made==4,"new generation can reschedule staff");
  W.Reset();b=Restaurant();W.Visit();Tick(b);Registry.Data.Businesses.Remove(b);W.Drain();Check(W.Made==0,"removed business never creates worker");
  W.Reset();b=Restaurant();W.Visit();Tick(b);ModRemoval.InProgress=true;W.Drain();Check(W.Made==0,"uninstall invalidates creation");
  W.Reset();b=Restaurant();W.Visit();Tick(b);W.OnMake=delegate{W.Own();};W.Drain();Check(b.Employees.Count==0&&W.Disposed==1,"ownership changed inside yielding MakeSim cleans description");
  W.Reset();b=Restaurant();W.Visit();Tick(b);W.OnInstantiate=delegate{Bootstrap.Generation++;};W.Drain();Check(b.Employees.Count==0&&W.Disposed==1&&W.Destroyed==1,"world exit during Instantiate releases transient sim");
  W.Reset();b=Restaurant();W.Visit();Tick(b);W.FailMake=true;W.Drain();Check(b.Employees.Count==0,"native generation failure does not invent employee");W.FailMake=false;Tick(b);W.Drain();Check(b.Employees.Count==4,"generation failure retries next tick");
  W.Reset();b=Restaurant();Sim passer=W.Visit();Sim.ActiveActor=null;Check(ClothingCommunity.Occupied(W.Session(b)),"non-active household visitor activates restaurant");Tick(b);W.Drain();W.Lot.Sims.Remove(passer);Check(!ClothingCommunity.Occupied(W.Session(b)),"employees alone do not recruit customers forever");
  W.Reset();W.Lot.Add(new SalonChair());ClothingCommunity.Refresh();b=Registry.At(W.Lot);Check(b!=null&&b.PublicSalon&&b.PublicCommunity&&!b.PublicClothing&&!b.PublicRestaurant,"salon discovered independently of stores and kitchens");W.Visit();Tick(b);W.Drain();Check(Count(b,StaffJob.Stylist)==1&&b.Employees.Count==2&&Count(b,StaffJob.Clean)==1,"one stylist, no register or kitchen required");
  ClothingCommunity.Refresh();Tick(b);W.Drain();Check(Count(b,StaffJob.Stylist)==1&&W.Made==2,"salon staff idempotent on refresh");
  W.Lot.Add(new SalonChair());Tick(b);W.Drain();Check(Count(b,StaffJob.Stylist)==2,"one stylist per usable chair");
  W.Restaurant();W.Rack();ClothingCommunity.Refresh();Tick(b);W.Drain();Check(Count(b,StaffJob.Stylist)==2&&Count(b,StaffJob.Cashier)==1&&Count(b,StaffJob.Chef)==1&&Count(b,StaffJob.Host)==1&&Count(b,StaffJob.Waiter)==1,"all five jobs coexist on one unowned mixed business");
  W.Reset();W.Lot.IsResidentialLot=true;W.Lot.Add(new SalonChair());ClothingCommunity.Refresh();Check(Registry.Data.Businesses.Count==0,"residential salon is never auto-registered");
  W.Reset();W.Own();W.Lot.Add(new SalonChair());ClothingCommunity.Refresh();Check(Registry.Data.Businesses.Count==0,"owned salon is never converted to NPC business");
  W.Reset();b=new BusinessData{World=0,LotId=W.Lot.LotId,PublicRetail=true,Open=true,StaffOnDuty=true};Household.CreateNpcHousehold();b.OwnerHouseholdId=Household.NpcHousehold.HouseholdId;Registry.Data.Businesses.Add(b);W.Lot.Add(new BusinessRegister{Parent=new GameObject()});W.Visit();Tick(b);W.Drain();Check(Count(b,StaffJob.Cashier)==1&&b.Employees.Count==2&&Count(b,StaffJob.Clean)==1,"public retail receives a cashier without requiring a clothing rack");
  Console.WriteLine("Community restaurant production PASS; checks="+checks);
 }
}

static class W
{
 public static Lot Lot;public static List<Action> Tasks=new List<Action>();public static int Binds,Menus,Made,Disposed,Destroyed,Unregistered;public static bool Setup=true,FailMake;public static int Tables=1;public static Action OnMake,OnInstantiate;static Dictionary<BusinessData,BusinessSession> sessions=new Dictionary<BusinessData,BusinessSession>();
 public static void Reset(){ClothingCommunity.Stop();Tables=1;Tasks.Clear();Registry.Data.Businesses.Clear();Registry.Stock.Clear();sessions.Clear();Household.sHouseholdList.Clear();Household.NpcHousehold=null;SimDescription.All.Clear();Sim.ActiveActor=null;Lot=new Lot{LotId=1};Bootstrap.Ready=true;Bootstrap.Generation++;ModRemoval.InProgress=false;Binds=Menus=Made=Disposed=Destroyed=Unregistered=0;Setup=true;FailMake=false;OnMake=OnInstantiate=null;}
 public static void Restaurant(){Lot.Add(new RestaurantHostStand());Lot.Add(new RestaurantStove());}
 public static void Rack(){Lot.Add(new ClothingRack{Quantity=10,Maximum=10});Lot.Add(new BusinessRegister{Parent=new GameObject()});}
 public static Sim Visit(){Sim sim=new Sim{SimDescription=new SimDescription{SimDescriptionId=999},LotCurrent=Lot};Lot.Sims.Add(sim);Sim.ActiveActor=sim;return sim;}
 public static void Own(){Household.sHouseholdList.Add(new Household{RealEstateManager=new Sims3.Gameplay.RealEstate.Manager{Owned=Lot}});}
 public static BusinessSession Session(BusinessData b){BusinessSession s;if(!sessions.TryGetValue(b,out s)){s=new BusinessSession{Business=b,Lot=Lot};sessions.Add(b,s);}return s;}
 public static void Drain(){while(Tasks.Count>0){Action a=Tasks[0];Tasks.RemoveAt(0);a();}}
}
namespace Sims3.SimIFace{public class ResetException:Exception{}}
namespace Sims3.SimIFace.CAS{public enum CASAgeGenderFlags{YoungAdult}}
namespace Sims3.UI{}
namespace Sims3.Gameplay.Utilities{public static class GameUtils{public static int GetCurrentWorld(){return 0;}}}
namespace Sims3.Gameplay{public static class Queries{public static T[] GetObjects<T>()where T:class{return W.Lot.GetObjects<T>().ToArray();}}}
namespace Sims3.Gameplay.Abstracts{public class GameObject{public bool HasBeenDestroyed,InWorld=true;public int UseCount;public ulong ObjectId;public Lot LotCurrent;public GameObject Parent;public void Destroy(){HasBeenDestroyed=true;W.Destroyed++;}}}
namespace Sims3.Gameplay.Core{public class Lot:GameObject{public bool IsResidentialLot,IsWorldLot;public ulong LotId;public string Name="Public lot";public List<GameObject> Objects=new List<GameObject>();public List<Sim> Sims=new List<Sim>();public void Add(GameObject obj){obj.LotCurrent=this;Objects.Add(obj);}public List<T> GetObjects<T>()where T:class{List<T> result=new List<T>();foreach(GameObject obj in Objects)if(obj is T)result.Add(obj as T);return result;}public List<Sim> GetSims(){return Sims;}}}
namespace Sims3.Gameplay.RealEstate{public class PropertyData{public bool IsFullOwner=true;public int World;}public class Manager{public Lot Owned;public PropertyData FindProperty(Lot lot){return Owned==lot?new PropertyData():null;}}}
namespace Sims3.Gameplay.Skills{public enum SkillNames{Cooking}public class Skill{public int SkillLevel;public void ForceSkillLevelUp(int n){SkillLevel=n;}}public class SkillManager{public Skill Cooking=new Skill();public Skill AddElement(SkillNames n){return Cooking;}}}
namespace Sims3.Gameplay.CAS
{
 public class Household{public ulong HouseholdId=7;public Sims3.Gameplay.RealEstate.Manager RealEstateManager;public static List<Household> sHouseholdList=new List<Household>();public static Household NpcHousehold;public static void CreateNpcHousehold(){if(NpcHousehold==null){NpcHousehold=new Household();sHouseholdList.Add(NpcHousehold);}}public void Add(SimDescription d){d.Household=this;}public void Remove(SimDescription d){d.Household=null;}}
 public class SimDescription{public static List<SimDescription> All=new List<SimDescription>();public ulong SimDescriptionId;public bool IsDead,AgingEnabled=true;public object AssignedRole;public Household Household;public Sim CreatedSim;public static SimDescription Find(ulong id){foreach(SimDescription d in All)if(d.SimDescriptionId==id)return d;return null;}public Sim Instantiate(Lot lot){CreatedSim=new Sim{SimDescription=this,LotCurrent=lot};lot.Sims.Add(CreatedSim);if(W.OnInstantiate!=null)W.OnInstantiate();return CreatedSim;}public void Dispose(){W.Disposed++;All.Remove(this);}}
 public static class Genetics{public static SimDescription MakeSim(Sims3.SimIFace.CAS.CASAgeGenderFlags flags){W.Made++;if(W.FailMake)return null;SimDescription d=new SimDescription{SimDescriptionId=(ulong)W.Made};SimDescription.All.Add(d);if(W.OnMake!=null)W.OnMake();return d;}}
}
namespace Sims3.Gameplay.Actors{public class Sim:GameObject{public static Sim ActiveActor;public bool IsSelectable;public SimDescription SimDescription;public Sims3.Gameplay.Skills.SkillManager SkillManager=new Sims3.Gameplay.Skills.SkillManager();}}
namespace Sims3.Gameplay.Objects.ElanvrBusiness{public class SalonChair:GameObject{}public class ClothingRack:GameObject{public int Quantity,Maximum;}public class RestaurantHostStand:GameObject{}public class RestaurantStove:GameObject{}public class BusinessRegister:GameObject{}}
namespace Elanvr.OpenForBusiness
{
 public static class Bootstrap{public static bool Ready;public static int Generation;public static double Now;public static void Defer(Sims3.Gameplay.Function f){W.Tasks.Add(delegate{f();});}public static void Bind(GameObject o){}public static void Trace(string s){}public static void Error(string s,Exception ex){throw new Exception(s,ex);}}
 public static class CommunityStaff{public static void Name(SimDescription d){}public static void Schedule(BusinessData b,StaffData e){}public static void Prepare(BusinessData b,Sim sim,StaffData e){sim.SkillManager.Cooking.ForceSkillLevelUp(8);}}
 public static class ModRemoval{public static bool InProgress;}
 public class StockData{public bool Pets;public GameObject Display;public bool Clothing;public string Name;public int Value,CustomPrice,PricePercent;}
 public class SaveData{public List<BusinessData> Businesses=new List<BusinessData>();}
 public static class Registry{public static SaveData Data=new SaveData();public static List<StockData> Stock=new List<StockData>();public static BusinessData At(Lot lot){foreach(BusinessData b in Data.Businesses)if(b.LotId==lot.LotId)return b;return null;}public static Lot Lot(BusinessData b){return b.World==0?W.Lot:null;}public static StockData StockFor(GameObject obj){foreach(StockData stock in Stock)if(stock.Display==obj)return stock;return null;}public static List<StockData> StockAt(BusinessData b){return Stock;}}
 // 0.38.36: hours are CommunityHours (production, its own test); here a community business is always open (24-hour default).
 public static class CommunityHours{public static bool Apply(BusinessData b,Lot lot,double now,double elapsed){b.Open=true;b.StaffOnDuty=true;return true;}}
 public class BusinessSession{public BusinessData Business;public Lot Lot;public int Wakes,Ticks;public List<object> Customers=new List<object>();public void WakeStaff(){Wakes++;}public void Tick(double n,double e){Ticks++;}}
 public static class Market{public static void BindLot(BusinessData b){W.Binds++;}public static BusinessSession Session(BusinessData b,bool create){return W.Session(b);}public static bool IsEmployeeAnywhere(ulong id){foreach(BusinessData b in Registry.Data.Businesses)if(b.Employee(id)!=null)return true;return false;}public static void Unregister(BusinessData b){W.Unregistered++;Registry.Data.Businesses.Remove(b);}}
 public static class RestaurantMenu{public static void Initialize(BusinessData b){W.Menus++;}}
 public static class RestaurantNative{public static List<object> FindTables(Lot l,bool includeUnavailable){List<object> r=new List<object>();for(int i=0;i<W.Tables;i++)r.Add(new object());return r;}}
 public static class RestaurantFlow{public static bool Setup(BusinessData b,out string missing){missing="";return W.Setup&&W.Lot.GetObjects<RestaurantStove>().Exists(delegate(RestaurantStove s){return s.InWorld&&!s.HasBeenDestroyed;})&&W.Lot.GetObjects<RestaurantHostStand>().Exists(delegate(RestaurantHostStand s){return s.InWorld&&!s.HasBeenDestroyed;});}}
 public static class ClothingRules{public const int BaseStockUnitValue=200;}
 public static class ClothingRetail{public static void Mark(BusinessData b,ClothingRack rack){Registry.Stock.Add(new StockData{Display=rack,Clothing=true});}public static void RecoverStock(StockData s){}}
}
namespace Sims3.Gameplay{public delegate void Function();}
