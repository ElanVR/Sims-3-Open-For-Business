using System;using System.Collections.Generic;
using Sims3.Gameplay.Abstracts;using Sims3.Gameplay.Actors;using Sims3.Gameplay.Autonomy;using Sims3.Gameplay.Core;using Sims3.Gameplay.Interactions;using Sims3.Gameplay.Interfaces;using Sims3.Gameplay.ObjectComponents;
using Sims3.Gameplay.Objects;using Sims3.Gameplay.Objects.Appliances;using Sims3.Gameplay.Objects.CookingObjects;using Sims3.Gameplay.Objects.ElanvrBusiness;using Sims3.Gameplay.Objects.Plumbing;using Sims3.SimIFace;
using Elanvr.OpenForBusiness;
class CleanDef:InteractionDefinition,CleanableComponent.ICleaningInteractionDefinition{}
class RepairDef:InteractionDefinition,RepairableComponent.IRepairingInteractionDefinition{}
class UpgradeSelfCleaningDef:InteractionDefinition{}
static class UpkeepTests
{
 static int checks;static Lot lot;static Sim sim;static BusinessData b;static BusinessSession s;
 static void Check(bool ok,string what){checks++;if(!ok){Console.WriteLine("FAIL "+what);Environment.Exit(1);}}
 static void Reset(){Bootstrap.Generation++;Bootstrap.Now=1000;lot=new Lot();b=new BusinessData{Open=true};s=new BusinessSession();Market.S=s;sim=Worker();MixedBusiness.Dining=true;World.Puddles.Clear();}
 static Sim Worker(){var w=new Sim{LotCurrent=lot};lot.Sims.Add(w);return w;}
 static T Put<T>(T o,float x)where T:GameObject{o.Position=new Vector3(x,0,0);lot.All.Add(o);return o;}
 static T Dirty<T>(T o,float x)where T:GameObject{o.Cleanable=new CleanableComponent{NeedsToBeCleaned=true};o.Pairs.Add(new InteractionObjectPair(new UpgradeSelfCleaningDef(),o){Tradeoff=new Tradeoff()});o.Pairs.Add(new InteractionObjectPair(new CleanDef(),o));return Put(o,x);}
 static T Broken<T>(T o,float x)where T:GameObject{o.Repairable=new RepairableComponent{Broken=true};o.Pairs.Add(new InteractionObjectPair(new RepairDef(),o));return Put(o,x);}
 static InteractionInstance Ask(){sim.InteractionQueue.InteractionList.Clear();Upkeep.Request(sim,b);return sim.InteractionQueue.InteractionList.Count==0?null:sim.InteractionQueue.InteractionList[0];}
 static InteractionInstance Table(){sim.InteractionQueue.InteractionList.Clear();return Upkeep.ClearTable(sim,b)?sim.InteractionQueue.InteractionList[0]:null;}
 static RestaurantParty Party(){var p=new RestaurantParty{SeatingReserved=true};p.Diners.Add(new RestaurantDiner());s.DiningParties.Add(p);return p;}
 static void Main()
 {
  Reset();var sink=Dirty(new Sink(),5);InteractionInstance t=Ask();Check(t!=null&&t.Target==sink&&t.InteractionDefinition is CleanDef,"cleans the sink, never installs an upgrade");
  Reset();sink=Put(new Sink(),5);sink.Pairs.Add(new InteractionObjectPair(new UpgradeSelfCleaningDef(),sink){Tradeoff=new Tradeoff()});Check(Ask()==null,"clean sink offers no work");
  Reset();sink=Broken(new Sink(),9);var plate=Put(new ServingContainer(),2);t=Ask();Check(t.Target==sink&&t.InteractionDefinition is RepairDef,"repairs come first");
  sink.Repairable.Broken=false;t=Ask();Check(t.Target==plate&&t is UpkeepDish,"then the dirty dish");
  plate.HasFood=true;Check(Ask()==null,"food still good is left alone");Bootstrap.Now+=3;plate.IsSpoiled=true;Check(Ask().Target==plate,"spoiled food is cleared");
  Reset();plate=Put(new ServingContainer(),2);var p=Party();p.Diners[0].Plate=plate;Check(Ask()==null,"a live party's dish is left to the waiters");Bootstrap.Now+=3;p.ReservationReleased=true;Check(Ask()!=null,"and cleared once the party is gone");
  Reset();plate=Put(new ServingContainer(),2);var table=Put(new TableObject(),2);plate.Parent=table;p=Party();p.Diners[0].Table=table;Check(Ask()==null,"nothing taken from a reserved table");
  Reset();plate=Put(new ServingContainer(),2);table=Put(new TableObject(),2);plate.Parent=table;var chair=Put(new GameObject(),2);table.Items[1]=chair;table.FoodSlotPairs=new[]{null,new SlotPair{ChairSlot=1}};chair.InUse=true;Check(Ask()==null,"nor from a table with someone sitting");Bootstrap.Now+=3;chair.InUse=false;Check(Ask()!=null,"but from an empty one");
  Reset();sink=Dirty(new Sink(),2);plate=Put(new ServingContainer(),3);p=Party();p.Diners[0].Eaten=true;p.Diners[0].Plate=new ServingContainer();var toilet=Dirty(new GameObject(),20);t=Ask();Check(t.Target==toilet,"waiters' dishes come first at the only sink; other work goes on");
  Put(new Dishwasher(),30);Check(Ask().Target==plate,"with two free washers both can work");
  Reset();sink=Broken(new Sink(),2);p=Party();p.Diners[0].Eaten=true;p.Diners[0].Plate=new ServingContainer();Check(Ask().Target==sink,"a broken sink is repaired even with dishes waiting");
  Reset();var stove=Broken(new RestaurantStove(),2);sim.Position=new Vector3(9,0,0);Check(Ask()==null,"kitchen untouched while open");Bootstrap.Now+=3;b.Open=false;Check(Ask().Target==stove,"repaired after closing");stove.Cooking=true;Check(Ask()==null,"not while cooking");
  Reset();Dirty(new RestaurantTray(),2);Check(Ask()==null,"restaurant props are never cleaned");
  Reset();toilet=Dirty(new GameObject(),2);toilet.InUse=true;Check(Ask()==null,"objects in use");Bootstrap.Now+=3;toilet.InUse=false;var other=Worker();other.InteractionQueue.InteractionList.Add(new InteractionInstance{Target=toilet});Check(Ask()==null,"another Sim is going there");
  Reset();var tv=Broken(new GameObject(),2);tv.Repairable.ObjectRepairableType=RepairableComponent.RepairableType.Electrical;sim.BuffManager.Singed=true;Check(Ask()==null,"a singed worker never touches wiring");Bootstrap.Now+=3;sim.BuffManager.Singed=false;Check(Ask()!=null,"repairs it afterwards");
  Reset();toilet=Dirty(new GameObject(),2);var far=Dirty(new GameObject(),20);Ask();Ask();Ask();Check(Ask().Target==far,"after three attempts goes on with something else");
  Reset();toilet=Dirty(new GameObject(),2);Ask();Ask();Ask();Check(Ask()==null,"unreachable target rests");Bootstrap.Now+=16;Check(Ask()!=null,"and is tried again later");
  Reset();World.Puddles.Add(new LotLocation{x=50});Check(Ask()==null,"a puddle on the grass cannot be mopped natively: left to dry");
  Reset();World.Puddles.Add(new LotLocation{x=4});t=Ask();Check(t is Terrain.Mopping&&((Terrain.Mopping)t).Hit.mPoint.x==4,"mops the puddle at its own tile");
  Reset();sink=Put(new Sink(),.5f);t=Ask();Check(t is UpkeepAside&&t.Target==sink,"idle worker leaves the front of the sink");Bootstrap.Now+=3;Check(Ask()==null,"without pacing");
  Reset();sim.Position=new Vector3(5,0,0);chair=Put(new GameObject(),5);p=Party();p.Diners[0].Chair=chair;Check(Ask() is UpkeepAside,"and the reserved chairs");
  // A free waiter and the plates of guests who left.
  Reset();b.Job=StaffJob.Waiter;Put(new Sink(),9);table=Put(new TableObject(),2);plate=Put(new ServingContainer(),2);plate.Parent=table;Check(Table()!=null&&Table()==null,"waiter clears an abandoned table, not in a loop");
  Bootstrap.Now+=6;p=Party();p.Stage=RestaurantStage.WaitingOrder;Check(Table()==null,"live tables come first");Bootstrap.Now+=6;p.Stage=RestaurantStage.WaitingFood;Check(Table()!=null,"nobody waiting for the waiter");
  Bootstrap.Now+=6;p.Diners[0].Plate=plate;Check(Table()==null,"a live party's plate keeps its own clean-up");
  Reset();Put(new Sink(),9);plate=Put(new ServingContainer(),2);Check(Table()==null,"only dishes on tables");Reset();table=Put(new TableObject(),2);plate=Put(new ServingContainer(),2);plate.Parent=table;Check(Table()==null,"nothing without a usable washer");
  // Food left by a guest who had to go in the middle of the meal.
  Reset();b.Job=StaffJob.Waiter;Put(new Sink(),9);table=Put(new TableObject(),2);plate=Put(new ServingContainer(),2);plate.Parent=table;plate.HasFood=true;Check(Table()==null,"food somebody may still want stays");Bootstrap.Now+=6;Upkeep.Abandon(plate);Check(Table()!=null,"abandoned food frees the table at once");Check(Ask()!=null,"for the cleaner too");
  Bootstrap.Now+=6;chair=Put(new GameObject(),2);table.Items[1]=chair;table.FoodSlotPairs=new[]{new SlotPair{ChairSlot=1}};chair.InUse=true;Check(Table()==null,"not while someone still sits there");
  Reset();b.Job=StaffJob.Waiter;Put(new Sink(),9);plate=Put(new ServingContainer(),2);plate.HasFood=true;Upkeep.Abandon(plate);Upkeep.Abandon(null);table=Put(new TableObject(),2);plate.Parent=table;Check(Table()==null,"a plate that was not on a table is not marked");Upkeep.Abandon(plate);Bootstrap.Generation++;Check(Table()==null,"marks do not cross into another world");
  // Washer choice.
  Reset();sink=Put(new Sink(),1);var second=Put(new Sink(),8);Check(NativeProbe.FindWasher(sim)==sink,"nearest");sink.Reach=false;Check(NativeProbe.FindWasher(sim)==second,"skips one nobody can reach");second.Repairable.Broken=true;Check(NativeProbe.FindWasher(sim)==null,"none usable");sink.Reach=true;sink.InUse=true;Check(NativeProbe.FindWasher(sim)==sink,"queues at the only one");second.Repairable.Broken=false;Check(NativeProbe.FindWasher(sim)==second,"prefers the free one");
  // Player orders while seated.
  Reset();p=Party();p.Stage=RestaurantStage.WaitingBill;sim.IsSelectable=true;sim.InteractionQueue.InteractionList.Add(new RestaurantDiningWait());Check(!NativeProbe.PlayerOrder(sim,p),"only the wait");var go=new InteractionInstance();go.Priority=new InteractionPriority(InteractionPriorityLevel.UserDirected);sim.InteractionQueue.InteractionList.Add(go);Check(NativeProbe.PlayerOrder(sim,p),"Go here gets the Sim up");
  p.Stage=RestaurantStage.WaitingFood;Check(!NativeProbe.PlayerOrder(sim,p),"not while food is coming");p.Stage=RestaurantStage.WaitingBill;go.Autonomous=true;Check(!NativeProbe.PlayerOrder(sim,p),"nor for autonomous whims");go.Autonomous=false;sim.IsSelectable=false;Check(!NativeProbe.PlayerOrder(sim,p),"nor for an NPC");
  Console.WriteLine("Upkeep production PASS; checks="+checks+"; native_game_executed=false");
 }
}
namespace Sims3.SimIFace
{
 public struct Vector3{public float x,y,z;public Vector3(float a,float b,float c){x=a;y=b;z=c;}public static Vector3 Invalid=new Vector3(-1,-1,-1),Empty=new Vector3();public static Vector3 operator-(Vector3 a,Vector3 b){return new Vector3(a.x-b.x,a.y-b.y,a.z-b.z);}public float LengthSqr(){return x*x+y*y+z*z;}}
 public struct LotLocation{public int x;public static LotLocation Invalid;}
 public enum TerrainType{WorldTerrain,LotFloor}
 public static class World{public static TerrainType GetTerrainType(Vector3 p){return p.x>=50?TerrainType.WorldTerrain:TerrainType.LotFloor;}public static List<LotLocation> Puddles=new List<LotLocation>();public static LotLocation[] GetPuddles(ulong id,LotLocation l){return Puddles.ToArray();}public static LotLocation[] GetBurntTiles(ulong id,LotLocation l){return new LotLocation[0];}public static bool GetWorldPosition(ulong id,LotLocation l,ref Vector3 p){p=new Vector3(l.x,0,0);return true;}}
}
namespace Sims3.Gameplay.Autonomy{public enum CommodityKind{TraitNeat}public class Tradeoff{public bool SatisfiesCommodity(CommodityKind k){return true;}}}
namespace Sims3.Gameplay.Interactions
{
 public enum InteractionPriorityLevel{Autonomous,UserDirected}public struct InteractionPriority{public InteractionPriorityLevel Level;public InteractionPriority(InteractionPriorityLevel l){Level=l;}}
 public class InteractionInstance{public GameObject Target;public InteractionDefinition InteractionDefinition;public bool Cancelled,Autonomous;public InteractionPriority Priority;public InteractionPriority GetPriority(){return Priority;}}
 public class InteractionDefinition{public Func<InteractionInstance> Make=delegate{return new InteractionInstance();};public InteractionInstance CreateInstance(GameObject t,Sim a,InteractionPriority p,bool auto,bool cancel){var i=Make();i.Target=t;i.InteractionDefinition=this;i.Priority=p;i.Autonomous=auto;return i;}}
 public class InteractionObjectPair{public InteractionDefinition InteractionDefinition;public GameObject Target;public Tradeoff Tradeoff;public InteractionObjectPair(InteractionDefinition d,GameObject t){InteractionDefinition=d;Target=t;}}
 public class InteractionQueue{public List<InteractionInstance> InteractionList=new List<InteractionInstance>();public bool Add(InteractionInstance i){InteractionList.Add(i);return true;}}
}
namespace Sims3.Gameplay.ObjectComponents
{
 public class RepairableComponent{public enum RepairableType{Plumbing,Electrical}public interface IRepairingInteractionDefinition{}public bool Broken;public RepairableType ObjectRepairableType;}
 public class CleanableComponent{public interface ICleaningInteractionDefinition{}public bool NeedsToBeCleaned;}
}
namespace Sims3.Gameplay.Abstracts{public class GameObject{static int id;public int ObjectId=++id;public int RoomId;public GameObject Parent;public bool HasBeenDestroyed,InUse,InWorld=true,Charred;public Vector3 Position;public RepairableComponent Repairable=new RepairableComponent();public CleanableComponent Cleanable;public List<InteractionObjectPair> Pairs=new List<InteractionObjectPair>();public Dictionary<int,GameObject> Items=new Dictionary<int,GameObject>();public List<InteractionObjectPair> GetAllInteractionsForActor(Sim s){return Pairs;}public GameObject GetContainedObject(int s){GameObject v;Items.TryGetValue(s,out v);return v;}public bool IsActorUsingMe(Sim s){return false;}}}
namespace Sims3.Gameplay.Actors{public class SimDescription{public ulong SimDescriptionId;}public enum BuffNames{SingedElectricity}public class BuffManager{public bool Singed;public bool HasElement(BuffNames n){return Singed;}}public class Sim:GameObject{public Lot LotCurrent;public bool IsSelectable;public BuffManager BuffManager=new BuffManager();public SimDescription SimDescription=new SimDescription();public InteractionQueue InteractionQueue=new InteractionQueue();public Sim(){SimDescription.SimDescriptionId=(ulong)ObjectId;}}}
namespace Sims3.Gameplay.Core
{
 public class Lot{public ulong LotId=1;public List<GameObject> All=new List<GameObject>();public List<Sim> Sims=new List<Sim>();public List<Sim> GetSims(){return Sims;}public List<T> GetObjects<T>()where T:GameObject{var r=new List<T>();foreach(var o in All)if(o is T)r.Add((T)o);return r;}public static bool DoesObjectNeedCleaning(GameObject o){return o.Cleanable!=null&&o.Cleanable.NeedsToBeCleaned;}}
 public enum GameObjectHitType{LotTerrain}public struct GameObjectHit{public Vector3 mPoint;public GameObjectHit(GameObjectHitType t){mPoint=new Vector3();}}
 public class Terrain:GameObject{public static Terrain Singleton=new Terrain();public class Mopping:InteractionInstance{public GameObjectHit Hit;}public static class MopPuddle{public static InteractionDefinition Singleton=new InteractionDefinition{Make=delegate{return new Mopping();}};}public static class MopBurnt{public static InteractionDefinition Singleton=MopPuddle.Singleton;}}
}
namespace Sims3.Gameplay.Interfaces{public interface IUnused{}}
namespace Sims3.Gameplay.Objects{public class Book:GameObject{}public class TableObject:GameObject,IEatingSurface{public SlotPair[] FoodSlotPairs{get;set;}}}
namespace Sims3.Gameplay.Objects.Appliances{public class Dishwasher:GameObject{public bool CanRouteToDishwasher(Sim s){return true;}}}
namespace Sims3.Gameplay.Objects.Plumbing{public class Sink:GameObject{public bool Reach=true;public bool CanRouteToSink(Sim s){return Reach;}}}
namespace Sims3.Gameplay.Objects.CookingObjects{public class ServingContainer:GameObject{public bool Washable=true,HasFood,IsSpoiled;}public class SlotPair{public int ChairSlot,FoodSlot;}public interface IEatingSurface{SlotPair[] FoodSlotPairs{get;}}}
namespace Sims3.Gameplay.Objects.ElanvrBusiness{public class RestaurantStove:GameObject{public static int PassSlot=5;public bool Cooking;public bool IsCookingSomething(){return Cooking;}}public class RestaurantHostStand:GameObject{}public class RestaurantTray:GameObject{}}
namespace Elanvr.OpenForBusiness
{
 public enum StaffJob{Clean,Waiter}public class StaffData{public bool Quit;public StaffJob Job;}
 public class BusinessData{public StaffJob Job;public bool Open;public StaffData Employee(ulong id){return new StaffData();}}public static class Registry{public static BusinessData At(Lot l){return new BusinessData();}}
 public enum RestaurantStage{WaitingFood,WaitingBill,Paid,ClearingCourse,WaitingOrder,ReadyToServe}
 public class RestaurantDiner{public GameObject Table,Chair,Plate;public bool Removed,Eaten;}
 public class RestaurantParty{public bool ReservationReleased,SeatingReserved;public GameObject Kitchen,Tray;public List<GameObject> SceneHelpers;public List<RestaurantDiner> Diners=new List<RestaurantDiner>();public RestaurantStage Stage;}
 public class BusinessSession{public List<RestaurantParty> DiningParties=new List<RestaurantParty>();}
 public static class Market{public static BusinessSession S;public static BusinessSession Session(BusinessData b,bool c){return S;}}
 public static class Bootstrap{public static int Generation;public static double Now;public static bool Ready=true;public static void Trace(string s){}}
 public static class MixedBusiness{public static bool Dining;public static bool HasDining(BusinessData b){return Dining;}}
 public static class WorkbenchRobotJobs{public static bool Protected(GameObject o){return o.Parent is Sim;}}
 public static class Crafting{public static bool ValidNative(InteractionInstance i){return i!=null;}}
 public class RestaurantDiningWait:InteractionInstance{}public class RestaurantPeerAction:InteractionInstance{}
 public class UpkeepDish:InteractionInstance{public static InteractionDefinition Singleton=new InteractionDefinition{Make=delegate{return new UpkeepDish();}};}
 public class UpkeepAside:InteractionInstance{public static InteractionDefinition Singleton=new InteractionDefinition{Make=delegate{return new UpkeepAside();}};}
}
