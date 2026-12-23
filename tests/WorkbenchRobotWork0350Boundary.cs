using System;
using System.Collections.Generic;
namespace Sims3.SimIFace
{
 [Flags]public enum TestObjectPlacementBooleans{Routable=16}public enum Slot{ContainmentSlot_0,RoutingSlot_0}public enum HiddenFlags{Model,Nothing,Everything}public enum CommercialLotSubType{Undefined,kEP9_Dormitory}
 [Flags]public enum FindGoodLocationBooleans{PreferEmptyTiles=4,Routable=16,AllowOnSlopes=0x200000}
 public struct Vector3{public float x,y,z;public Vector3(float x,float z){this.x=x;this.y=0;this.z=z;}public static Vector3 UnitZ{get{return new Vector3(0,1);}}public static Vector3 operator-(Vector3 a,Vector3 b){return new Vector3(a.x-b.x,a.z-b.z){y=a.y-b.y};}public float LengthSqr(){return x*x+y*y+z*z;}}
 public struct LotLocation{public int mX,mZ,mLevel;public static LotLocation Invalid=new LotLocation{mX=-999};public static bool operator==(LotLocation a,LotLocation b){return a.mX==b.mX&&a.mZ==b.mZ&&a.mLevel==b.mLevel;}public static bool operator!=(LotLocation a,LotLocation b){return !(a==b);}public override bool Equals(object obj){return obj is LotLocation&&this==(LotLocation)obj;}public override int GetHashCode(){return mX^mZ^mLevel;}}
 public static class World
 {
 public static bool PlacementOK=true;public static int PlacementChecks,FindCalls;
 public static bool TestObjectPlacement(int id,TestObjectPlacementBooleans flags,Vector3 point,Vector3 forward){PlacementChecks++;return PlacementOK;}

 public sealed class FindGoodLocationParams{public Vector3 Position;public FindGoodLocationBooleans BooleanConstraints;public float MaximumSearchRadius;public int RequiredRoomID;public FindGoodLocationParams(Vector3 point){Position=point;}}
  public static ulong GetLotLocation(Vector3 point,ref LotLocation location){location=new LotLocation{mX=(int)point.x,mZ=(int)point.z,mLevel=Elanvr.OpenForBusiness.RobotWorkNative.PointLevel};return Elanvr.OpenForBusiness.RobotWorkNative.PointLot;}
  public static int GetRoomId(Vector3 point){return Elanvr.OpenForBusiness.RobotWorkNative.PointRoom;}
 }
 public static class Simulator{public static int CurrentTask;public static void Sleep(uint ticks){Elanvr.OpenForBusiness.Bootstrap.Now+=1;var hook=Elanvr.OpenForBusiness.RobotWorkNative.SleepHook;if(hook!=null)hook();}}
}
namespace Sims3.SimIFace.Enums{public enum SoilDampness{Dry,Damp,Wet}}
namespace Sims3.Gameplay
 {public sealed class ResetException:Exception{}public delegate void Function();public static class GameUtils{public static int GetCurrentWorld(){return Elanvr.OpenForBusiness.RobotWorkNative.World;}}
 public static class GlobalFunctions
 {
  public static Interfaces.IGameObject CreateObjectOutOfWorld(string name){if(name!="TrashPileIndoor"&&name!="FoodPizza")throw new Exception("FAIL: nonnative factory");var created=Elanvr.OpenForBusiness.RobotWorkNative.WrongFactory?new Abstracts.GameObject():name=="FoodPizza"?(Abstracts.GameObject)new Objects.CookingObjects.PizzaBox():new Objects.Miscellaneous.TrashPile();created.InWorld=false;Elanvr.OpenForBusiness.RobotWorkNative.Created.Add(created);if(Elanvr.OpenForBusiness.RobotWorkNative.FactoryHook!=null)Elanvr.OpenForBusiness.RobotWorkNative.FactoryHook();return created;}
  public static bool FindGoodLocation(Abstracts.GameObject obj,Sims3.SimIFace.World.FindGoodLocationParams search,out Sims3.SimIFace.Vector3 point,out Sims3.SimIFace.Vector3 forward){Sims3.SimIFace.World.FindCalls++;Elanvr.OpenForBusiness.RobotWorkNative.SearchFlags=search.BooleanConstraints;if(Elanvr.OpenForBusiness.RobotWorkNative.FindHook!=null)Elanvr.OpenForBusiness.RobotWorkNative.FindHook();point=Elanvr.OpenForBusiness.RobotWorkNative.Point;forward=Sims3.SimIFace.Vector3.UnitZ;return Elanvr.OpenForBusiness.RobotWorkNative.FindOK;}
 }}
namespace Sims3.Gameplay.Utilities{}
namespace Sims3.Gameplay.Core
{
 public static class GameStates{public static bool IsLiveState=true;}
 public static class RandomUtil{public static int GetInt(int min,int max){if(max==999)return Elanvr.OpenForBusiness.RobotWorkNative.FoodSample;if(min==0&&max<99)return max;if(min==0){Elanvr.OpenForBusiness.RobotWorkNative.BadDraws++;return Elanvr.OpenForBusiness.RobotWorkNative.BadSample;}Elanvr.OpenForBusiness.RobotWorkNative.Draws++;return Elanvr.OpenForBusiness.RobotWorkNative.Sample;}}
 public sealed class Lot{private static ulong Serial;public ulong LotId=++Serial;public Sims3.SimIFace.CommercialLotSubType CommercialLotSubType;public List<Sims3.Gameplay.Abstracts.GameObject> Objects=new List<Sims3.Gameplay.Abstracts.GameObject>();public Sims3.SimIFace.Vector3[] LotEntryPnts={new Sims3.SimIFace.Vector3(0,0)};public Sims3.SimIFace.Vector3 EntryPoint(){return new Sims3.SimIFace.Vector3(0,0);}public Sims3.Gameplay.Actors.Sim[] GetSims(){return GetObjects<Sims3.Gameplay.Actors.Sim>();}public T[] GetObjects<T>()where T:class{var result=new List<T>();foreach(object obj in Objects){T value=obj as T;if(value!=null)result.Add(value);}return result.ToArray();}}
}
namespace Sims3.Gameplay.Interfaces{public interface IBuffetTable{}public interface ISurface{Sims3.Gameplay.ObjectComponents.SurfacePair Surface{get;}}public interface IGameObject{bool HasBeenDestroyed{get;}void Destroy();}}
namespace Sims3.Gameplay.Abstracts
{
 public class GameObject:Sims3.Gameplay.Interfaces.IGameObject
 {
  private static int Serial;public int ObjectId=++Serial;public bool HasBeenDestroyed,InInventory,IsOnHandTool;public bool InWorld=true;public int Level,UseCount,Destroyed,RoomId;public object Parent;public Sims3.Gameplay.Core.Lot LotCurrent;public Sims3.SimIFace.Vector3 Position;public object RoutingComponent;public Sims3.SimIFace.HiddenFlags Hidden;
  public virtual void Destroy(){Destroyed++;HasBeenDestroyed=true;}
  bool Sims3.Gameplay.Interfaces.IGameObject.HasBeenDestroyed{get{return HasBeenDestroyed;}}
  public void SetPosition(Sims3.SimIFace.Vector3 point){Position=point;}public void SetForward(Sims3.SimIFace.Vector3 forward){}
  public Sims3.SimIFace.Vector3 GetSlotPosition(Sims3.SimIFace.Slot slot){return Position;}
  public void AddToWorld(){InWorld=true;if(Elanvr.OpenForBusiness.RobotWorkNative.PlacementLot!=null){LotCurrent=Elanvr.OpenForBusiness.RobotWorkNative.PlacementLot;LotCurrent.Objects.Add(this);}if(Elanvr.OpenForBusiness.RobotWorkNative.AddHook!=null)Elanvr.OpenForBusiness.RobotWorkNative.AddHook();}
  public void SetHiddenFlags(Sims3.SimIFace.HiddenFlags flags){Hidden=flags;}
  public bool ParentToSlot(GameObject parent,Sims3.SimIFace.Slot slot){if(Elanvr.OpenForBusiness.RobotWorkNative.ParentHook!=null)Elanvr.OpenForBusiness.RobotWorkNative.ParentHook();if(!Elanvr.OpenForBusiness.RobotWorkNative.ParentOK)return false;Parent=parent;return true;}
 }
}
namespace Sims3.Gameplay.Objects.ElanvrBusiness
{
 public class WorkbenchRobotDock:Sims3.Gameplay.Abstracts.GameObject{public WorkbenchRobotBody Robot;public bool Powered,RobotBusy,InProgress,Defective,BrokenWasPowered;public object User;public int RecipeId=14,Wear,RepairRemaining,BreakProtection,BreakProtectionWorld,BrokenIdleCycles;public double BreakProtectionClock,BreakProtectionUntil,NextBrokenWorkAt,BrokenIdleMinute;public bool Broken{get{return Defective||RepairRemaining>0;}}}
 public class WorkbenchRobotBody:Sims3.Gameplay.Abstracts.GameObject{public WorkbenchRobotDock Home;public bool Returning;public int Born=Elanvr.OpenForBusiness.Bootstrap.Generation;}
 public class WorkbenchTakeoutTray:Sims3.Gameplay.Objects.CookingObjects.ServingContainerGroup{}
}
namespace Sims3.Gameplay.Autonomy{public enum CommodityKind{Hunger}public class Motives{public float Hunger;public float GetValue(CommodityKind kind){return Hunger;}}}
namespace Sims3.Gameplay.Actors{public class Sim:Sims3.Gameplay.Abstracts.GameObject{public bool IsSelectable,IsHuman=true;public int Reactions,Departures;public enum WalkStyle{Run}public object RabbitHoleCurrent;public Sims3.Gameplay.Core.Lot LotHome;public Sims3.Gameplay.CAS.SimDescription SimDescription=new Sims3.Gameplay.CAS.SimDescription();public Sims3.Gameplay.Autonomy.Motives Motives;public Sims3.Gameplay.Interactions.InteractionInstance CurrentInteraction;public Sims3.Gameplay.Interactions.InteractionQueue InteractionQueue=new Sims3.Gameplay.Interactions.InteractionQueue();public Sims3.Gameplay.ActorSystems.BuffManager BuffManager=new Sims3.Gameplay.ActorSystems.BuffManager();public Sims3.Gameplay.Services.ServiceSituation Situation;public void PlayReaction(Sims3.Gameplay.ActorSystems.ReactionTypes type,Sims3.Gameplay.ActorSystems.ReactionSpeed speed){Reactions++;}public static bool MakeSimGoHome(Sim sim,bool includeFollowers,Sims3.Gameplay.Autonomy.InteractionPriority priority,WalkStyle style,object started,object finished,object failed){sim.Departures++;return true;}}}
namespace Sims3.Gameplay.Autonomy{public enum InteractionPriorityLevel{High}public struct InteractionPriority{public InteractionPriority(InteractionPriorityLevel level){}}}
namespace Sims3.Gameplay.Interactions{public class InteractionInstance{public object Target;public bool Cancelled;}public class InteractionQueue{public int Cancellations;public void CancelInteraction(InteractionInstance action,bool player){action.Cancelled=true;Cancellations++;}}}
namespace Sims3.Gameplay.ActorSystems{
 public enum ReactionTypes{Shocked}public enum ReactionSpeed{ImmediateWithoutOverlay}public enum BuffNames{Dazed}public enum Origin{FromElectrocution}
 public class BuffManager{public int Effects;public void AddElement(BuffNames buff,Origin origin){Effects++;}}
 public class TraitFunctions{public class SwipeSomething:Sims3.Gameplay.Interactions.InteractionInstance{private Sims3.Gameplay.Abstracts.GameObject mObjectToSteal;public SwipeSomething(Sims3.Gameplay.Abstracts.GameObject item){mObjectToSteal=item;}public object Chosen{get{return mObjectToSteal;}}}}
}
namespace Sims3.Gameplay.Services{
 public class ServiceSituation{public static ServiceSituation FindServiceSituationInvolving(Sims3.Gameplay.Actors.Sim sim){return sim.Situation;}}
 public class BurglarSituation:ServiceSituation{public class Stealing{}public class RouteToLot{}public class LeaveUnsuccessful{}public object Child;public Sims3.Gameplay.Actors.Sim Worker;public Sims3.Gameplay.Core.Lot Lot;public static void SetToLeavingUnsuccessfulState(Sims3.Gameplay.Actors.Sim sim){((BurglarSituation)sim.Situation).Child=new LeaveUnsuccessful();}}
}
namespace Sims3.Gameplay.Objects.Decorations{public class Flamingo:Sims3.Gameplay.Abstracts.GameObject{private class KickOver:Sims3.Gameplay.Interactions.InteractionInstance{}public Sims3.Gameplay.Interactions.InteractionInstance Kick(){return new KickOver{Target=this};}}}
namespace Sims3.Gameplay.Objects.Environment{public class GardenGnome:Sims3.Gameplay.Abstracts.GameObject{private class KickGnome:Sims3.Gameplay.Interactions.InteractionInstance{}public Sims3.Gameplay.Interactions.InteractionInstance Kick(){return new KickGnome{Target=this};}}}
namespace Sims3.Gameplay.CAS{public class SimDescription{public bool TeenOrAbove=true;}}
namespace Sims3.Gameplay.CAS{public class Household{public static Household ActiveHousehold;public int FamilyFunds,Charges;public Action BeforeCharge,AfterCharge;public void ModifyFamilyFunds(int delta){if(BeforeCharge!=null)BeforeCharge();FamilyFunds+=delta;Charges++;if(AfterCharge!=null)AfterCharge();}}}
namespace Sims3.Gameplay.Objects
{public class AshPile:Abstracts.GameObject{}public class Fire:Abstracts.GameObject{public int Extinguished;public bool CanExtinguish(){return Extinguished==0&&UseCount==0;}public void ExtinguishFire(){Extinguished++;}}
 public class TableDining:Abstracts.GameObject,Interfaces.ISurface{public ObjectComponents.SurfacePair Surface{get{return new ObjectComponents.SurfacePair(this);}}public bool SlotOccupied;}}
namespace Sims3.Gameplay.Objects.Tables{public class TableCoffee:Sims3.Gameplay.Objects.TableDining{}}
namespace Sims3.Gameplay.Objects.Counters{public class Counter:Sims3.Gameplay.Objects.TableDining{}}
namespace Sims3.Gameplay.ObjectComponents{
 public enum SurfaceType{Normal}public sealed class SurfaceSlot{public Sims3.SimIFace.Slot ContainmentSlot;}
 public sealed class SurfaceAddOn{public SurfaceSlot[] SurfaceSlots={new SurfaceSlot()};}
 public struct SurfacePair{public SurfaceAddOn AddOn;private readonly Sims3.Gameplay.Objects.TableDining Owner;public SurfacePair(Sims3.Gameplay.Objects.TableDining owner){Owner=owner;AddOn=new SurfaceAddOn();}public bool IsSlotAvailableForPutDown(SurfaceSlot slot,SurfaceType type,Sims3.Gameplay.Interfaces.IGameObject obj){return !Owner.SlotOccupied;}}
}
namespace Sims3.Gameplay.Objects.Gardening
{
 public class Soil{public Sims3.SimIFace.Enums.SoilDampness Dampness;}
 public class Plant:Sims3.Gameplay.Abstracts.GameObject{public bool Alive=true;public Soil Soil=new Soil();private float Water;public Soil GetSoil(){return Soil;}public float WaterLevel{get{return Water;}set{Water=value;Soil.Dampness=value>=80?Sims3.SimIFace.Enums.SoilDampness.Wet:Sims3.SimIFace.Enums.SoilDampness.Dry;}}}
}
namespace Sims3.Gameplay.Objects.Miscellaneous{public class Newspaper:Sims3.Gameplay.Abstracts.GameObject{public bool IsOld;}public class TrashcanOutside:Sims3.Gameplay.Abstracts.GameObject{public class KnockOver:Sims3.Gameplay.Interactions.InteractionInstance{}public class PickUp:Sims3.Gameplay.Interactions.InteractionInstance{}}public class TrashPile:Sims3.Gameplay.Abstracts.GameObject{public bool OverrideHidden;public int TrashUnits;public static int kTrashUnitsMedium=10;public void UpdateVisualState(){}}}
namespace Sims3.Gameplay.Controllers{public static class PuddleManager{public static Sims3.SimIFace.LotLocation AddPuddle(Sims3.SimIFace.Vector3 point){Elanvr.OpenForBusiness.RobotWorkNative.Puddles++;var location=Sims3.SimIFace.LotLocation.Invalid;Sims3.SimIFace.World.GetLotLocation(point,ref location);return location;}}}
namespace Sims3.Gameplay.Objects.CookingObjects{
 public enum FoodCookState{Done,Burnt}
 public class CookingProcess{public bool IsSpoiled;public int FoodPoints=20;public FoodCookState FoodState;public Sims3.Gameplay.Objects.FoodObjects.Recipe Recipe;}
 public class ServingContainer:Sims3.Gameplay.Abstracts.GameObject{public bool Washable=true,HasFood=true;public bool IsSpoiled{get{return CookingProcess.IsSpoiled;}set{CookingProcess.IsSpoiled=value;}}public CookingProcess CookingProcess=new CookingProcess();public virtual int GetNumServingsLeft(){return HasFood?1:0;}}
 public class ServingContainerGroup:ServingContainer,Sims3.Gameplay.Objects.FoodObjects.IFoodContainer{public override int GetNumServingsLeft(){return HasFood?8:0;}}
 public class PizzaBox:ServingContainerGroup{public PizzaBox(){Washable=false;}public bool IsServed;public void CreateFoodOrSetMaterial(){}public bool HasFoodLeft(){return HasFood;}}
}
namespace Sims3.Gameplay.Objects.FoodObjects{
 public enum Quality{Neutral}public interface IFoodContainer{}
 public class Recipe{public enum MealQuantity{Group}public string Key;public static Dictionary<string,Recipe> NameToRecipeHash=new Dictionary<string,Recipe>();public IFoodContainer CreateFinishedFood(MealQuantity quantity,Quality quality){var meal=new Sims3.Gameplay.Objects.CookingObjects.ServingContainerGroup{InWorld=false};meal.CookingProcess.Recipe=this;Elanvr.OpenForBusiness.RobotWorkNative.Created.Add(meal);return meal;}}
}
namespace Elanvr.OpenForBusiness
{
 public static class Bootstrap
 {public static bool Ready=true;public static int Generation=1,Errors;public static double Now;public static Queue<Sims3.Gameplay.Function> Tasks=new Queue<Sims3.Gameplay.Function>();public static List<string> Traces=new List<string>();public static void Defer(Sims3.Gameplay.Function f){Tasks.Enqueue(delegate{f();if(!RobotWorkNative.AutoPump)return;foreach(var body in new List<Sims3.Gameplay.Objects.ElanvrBusiness.WorkbenchRobotBody>(RobotWorkNative.Bodies)){if(body.Born!=Generation)continue;int old=Sims3.SimIFace.Simulator.CurrentTask;Sims3.SimIFace.Simulator.CurrentTask=body.ObjectId;try{WorkbenchRobotWorker.BodyTick(body);}finally{Sims3.SimIFace.Simulator.CurrentTask=old;}}});}public static void Trace(string s){Traces.Add(s);}public static void Error(string s,Exception ex){Errors++;Traces.Add(s+ex.GetType().Name);}}
 public static class ModRemoval{public static bool InProgress;}
 public sealed class StockData{public bool Removed;}
 public static class Registry{public static Dictionary<Sims3.Gameplay.Abstracts.GameObject,StockData> Stock=new Dictionary<Sims3.Gameplay.Abstracts.GameObject,StockData>();public static Sims3.Gameplay.Core.Lot BusinessLot;public static object At(Sims3.Gameplay.Core.Lot lot){return lot!=null&&lot==BusinessLot?lot:null;}public static StockData StockFor(Sims3.Gameplay.Abstracts.GameObject obj){StockData s;return Stock.TryGetValue(obj,out s)?s:null;}}
 public static class SaleUse{public static bool Blocked(Sims3.Gameplay.Abstracts.GameObject obj){StockData s=Registry.StockFor(obj);return s!=null&&!s.Removed;}}
 public sealed class RestaurantDiner{public Sims3.Gameplay.Objects.CookingObjects.ServingContainer Plate;}
 public sealed class RestaurantParty{public List<RestaurantDiner> Diners=new List<RestaurantDiner>();}
 public sealed class BusinessSession{public List<RestaurantParty> DiningParties=new List<RestaurantParty>();}
 public static class Market{public static List<BusinessSession> Sessions=new List<BusinessSession>();}
 public static class WorkbenchRobotCommand{public static void Bind(Sims3.Gameplay.Objects.ElanvrBusiness.WorkbenchRobotDock dock){}}
 public static class WorkbenchRobotPuddles{public delegate bool Context();public static void Clean(Sims3.Gameplay.Objects.ElanvrBusiness.WorkbenchRobotDock dock,Context live,Context launch){}public static void Forget(Sims3.Gameplay.Objects.ElanvrBusiness.WorkbenchRobotDock dock){}public static void Stop(){}}
 public static class WorkbenchMunchieTrip{public delegate bool Check();public static bool Available(Sims3.Gameplay.Objects.ElanvrBusiness.WorkbenchRobotDock d){return RobotWorkNative.RestaurantOpen;}public static bool Visit(Sims3.Gameplay.Objects.ElanvrBusiness.WorkbenchRobotDock d,Check live,Check obtain){Sims3.SimIFace.Simulator.Sleep(30u);return live()&&obtain();}}
 public static class RobotWorkNative
 {public static bool RestaurantOpen=true;public static bool AutoPump=true;public static List<Sims3.Gameplay.Objects.ElanvrBusiness.WorkbenchRobotBody> Bodies=new List<Sims3.Gameplay.Objects.ElanvrBusiness.WorkbenchRobotBody>();
  public static Action SleepHook;public static int FoodSample=500;
  public static Action RouteHook,AcquireHook,HomeHook,ParentHook,FactoryHook,FindHook,AddHook;public static Action<string> PhaseHook;public static bool RouteOK=true,HomeOK=true,PhaseOK=true,ParentOK=true,FindOK=true,WrongFactory;public static List<string> Phases=new List<string>();public static int Routes,Homes,Cancelled,Draws,Sample=199,World=1,BadSample=99,BadDraws,Puddles,PointLevel,PointRoom=7,RoutedRoom;public static ulong PointLot;public static Sims3.Gameplay.Core.Lot PlacementLot;public static Sims3.SimIFace.Vector3 Point=new Sims3.SimIFace.Vector3(2,0);public static Sims3.SimIFace.FindGoodLocationBooleans SearchFlags;public static List<Sims3.Gameplay.Abstracts.GameObject> Created=new List<Sims3.Gameplay.Abstracts.GameObject>();
 }
 public sealed class WorkbenchRobotRouting
 {
  public Sims3.Gameplay.Objects.ElanvrBusiness.WorkbenchRobotBody Body;
  public bool To(Sims3.Gameplay.Abstracts.GameObject obj,float distance){if(++RobotWorkNative.Routes>50)throw new Exception("FAIL: runaway route retry");if(RobotWorkNative.RouteHook!=null)RobotWorkNative.RouteHook();return RobotWorkNative.RouteOK;}
  public bool ToPoint(Sims3.SimIFace.Vector3 point,Sims3.Gameplay.Core.Lot lot,int level,int room,float distance){RobotWorkNative.Routes++;RobotWorkNative.RoutedRoom=room;if(RobotWorkNative.RouteHook!=null)RobotWorkNative.RouteHook();if(RobotWorkNative.RouteOK)Body.Position=point;return RobotWorkNative.RouteOK;}
  public bool ToDock(Sims3.Gameplay.Objects.ElanvrBusiness.WorkbenchRobotDock dock){if(!Body.Returning)throw new Exception("Missing return authorization");RobotWorkNative.Homes++;if(RobotWorkNative.HomeHook!=null)RobotWorkNative.HomeHook();return RobotWorkNative.HomeOK;}
  public void Cancel(){RobotWorkNative.Cancelled++;}
 }
 public static class WorkbenchRobots
 {
  public static void Visibility(Sims3.Gameplay.Objects.ElanvrBusiness.WorkbenchRobotDock dock,Sims3.SimIFace.HiddenFlags flags){dock.Robot.SetHiddenFlags(flags);}
  public static bool EnsureBody(Sims3.Gameplay.Objects.ElanvrBusiness.WorkbenchRobotDock dock){if(RobotWorkNative.AcquireHook!=null)RobotWorkNative.AcquireHook();if(dock.Robot==null){dock.Robot=new Sims3.Gameplay.Objects.ElanvrBusiness.WorkbenchRobotBody{Home=dock,Parent=dock,LotCurrent=dock.LotCurrent};dock.Robot.RoutingComponent=new WorkbenchRobotRouting{Body=dock.Robot};RobotWorkNative.Bodies.Add(dock.Robot);}return true;}
  public static bool Phase(Sims3.Gameplay.Objects.ElanvrBusiness.WorkbenchRobotDock dock,string phase,bool wait){RobotWorkNative.Phases.Add(phase);if(RobotWorkNative.PhaseHook!=null)RobotWorkNative.PhaseHook(phase);return RobotWorkNative.PhaseOK;}
  public static bool Reframe(Sims3.Gameplay.Objects.ElanvrBusiness.WorkbenchRobotDock dock,string phase,Sims3.SimIFace.Slot slot,bool opposite){dock.Robot.Parent=null;RobotWorkNative.Phases.Add(phase+":"+slot+":"+opposite);if(RobotWorkNative.PhaseHook!=null)RobotWorkNative.PhaseHook(phase);return RobotWorkNative.PhaseOK;}
 }
}
