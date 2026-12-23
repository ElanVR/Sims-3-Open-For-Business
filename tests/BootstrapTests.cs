// Executes the production Bootstrap.cs against controllable simulator doubles.
// This tests startup/control flow, not the native TS3 runtime.
using System;
using System.Collections.Generic;
using Elanvr.OpenForBusiness;
using Sims3.Gameplay.Interactions;
using Sims3.Gameplay.Abstracts;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.Core;
using Sims3.SimIFace;
using Sims3.Gameplay.Utilities;
class BootstrapTests
{
    static int checks;
    static void Check(bool ok,string label){if(!ok)throw new Exception(label);checks++;}
    static void Main(){
        // Force tuning's constructor but deliberately retain the false field default.
        int generation=Bootstrap.Generation;OFBDebug.Enabled=true;
        Sim actor=new Sim();Sim.ActiveActor=actor;
        Sims3.Gameplay.Queries.Objects.Add(actor);
        var debugMailbox=new Sims3.Gameplay.Core.Mailbox();Sims3.Gameplay.Queries.Objects.Add(debugMailbox);
        var bad=new Sims3.Gameplay.Objects.Electronics.Computer();bad.FailAdd=true;
        var good=new Sims3.Gameplay.Objects.Electronics.Computer();
        Sims3.Gameplay.Queries.Objects.Add(bad);Sims3.Gameplay.Queries.Objects.Add(good);
        var vanilla=new Sims3.Gameplay.Objects.Register.ShoppingRegister();vanilla.AddInteraction(Manage.Singleton);vanilla.AddInteraction(WorkRegister.Singleton);vanilla.AddInteraction(new VanillaDefinition());
        var register=new Sims3.Gameplay.Objects.ElanvrBusiness.BusinessRegister();
        Sims3.Gameplay.Queries.Objects.Add(vanilla);Sims3.Gameplay.Queries.Objects.Add(register);
        World.Load();Check(Simulator.Tasks.Count==1,"false tuning still queues startup");
        Simulator.Step();Check(!Bootstrap.Ready&&Simulator.Tasks.Count==1,"startup waits for Live mode without blocking");
        Sims3.Gameplay.GameStates.IsLiveState=true;Simulator.Step();
        Check(DebugMailboxInteractions.Binds==1,"existing mailboxes receive debug definitions at startup");Check(Bootstrap.Ready,"one broken computer does not block initialization");Check(AwningBuilder.Recovered==1&&AwningToolUI.Starts==1,"private build tool initialized after preview recovery");
        Check(good.Interactions.Count==7,"six phone commands (with business hours) plus owned community computer action installed");
        Check(actor.Interactions.Count==8,"six self-phone commands, business social and direct hiring installed");Check(DebugSimInteractions.Binds==1,"startup binds debug definitions to existing Sims");Check(OFBDebug.RegisterCalls==1,"startup registers unified console once");
        Check(actor.Notifications==1,"startup notification once");
        Check(vanilla.Interactions.Count==1&&vanilla.Interactions[0].InteractionDefinition is VanillaDefinition,"legacy business actions removed; native shopping preserved");
        Check(register.Interactions.Count==5,"exclusive register actions bound before business creation");
        Bootstrap.Bind(register);Bootstrap.Bind(register);Check(register.Interactions.Count==5,"exclusive register rebinding has no duplicates");
        Check(Simulator.Logs.Exists(delegate(string s){return s.Contains("Bind ");}),"failed binding logged");
        Check(Simulator.Logs.Exists(delegate(string s){return s.Contains("Live startup: ready");}),"completion logged");
        string diagnostic=new string('x',20000)+" final & <marker> Connor Mae-Frío · diagnóstico";Bootstrap.RuntimeReport(diagnostic);
        Check(OFBDebug.LastSource=="REPORT"&&OFBDebug.LastMessage==diagnostic,"runtime report delegates the complete original text to unified writer");
        Bootstrap.Trace("TRACE sentinel");Check(OFBDebug.LastSource=="TRACE"&&OFBDebug.LastMessage=="TRACE sentinel","trace delegates without creating an independent report");
        Bootstrap.Error("error sentinel",new Exception("injected"));Check(OFBDebug.LastSource=="ERROR"&&OFBDebug.LastMessage.Contains("error sentinel: ")&&OFBDebug.LastMessage.Contains("injected"),"error delegates phase and full exception to unified writer");
        int enabledLogs=Simulator.Logs.Count;OFBDebug.Enabled=false;Bootstrap.Trace("OFF trace");Bootstrap.Error("OFF error",new Exception("off"));Bootstrap.RuntimeReport("OFF report");Check(Simulator.Logs.Count==enabledLogs,"all bootstrap diagnostic producers respect central off state");OFBDebug.Enabled=true;
        AlarmManager.Global.Tick();Check(OFBDebug.RegisterCalls==2&&OFBDebug.ProcessCalls==1&&OFBDebug.CheckpointCalls==1&&OFBDebug.LastCheckpoint=="MAINTENANCE_END","maintenance processes the unified command and captures a checkpoint");
        Check(Simulator.ScriptErrorRequests==0,"bootstrap never creates separate ScriptError files");
        Bootstrap.Bind(good);Bootstrap.Bind(good);Check(good.Interactions.Count==7,"rebinding removes own duplicates");
        var mobile=new Sims3.Gameplay.Objects.Electronics.PhoneCell();mobile.ItemComp.InteractionsInventory.Add(new InteractionObjectPair{InteractionDefinition=new VanillaDefinition()});actor.Inventory.Cell=mobile;Bootstrap.Bind(actor);Bootstrap.Bind(actor);Check(actor.Interactions.Count==2,"Sim retains social and direct hiring while native self-phone has its business commands");Check(mobile.ItemComp.InteractionsInventory.Count==7,"inventory phone has six business commands and preserves native actions");Bootstrap.Bind(mobile);Check(mobile.ItemComp.InteractionsInventory.Count==7,"HUD inventory menu rebinding does not duplicate commands");Check(DebugSimInteractions.Binds==3,"rebinding an existing Sim also binds its debug definitions");
        var placedMod=new Sims3.Gameplay.Objects.ElanvrBusiness.BusinessRegister{ObjectId=new ObjectGuid{Value=991}};var placedNative=new Sims3.Gameplay.Objects.Electronics.Computer{ObjectId=new ObjectGuid{Value=992}};Sims3.Gameplay.Queries.Objects.Add(placedMod);Sims3.Gameplay.Queries.Objects.Add(placedNative);Sims3.Gameplay.GameStates.IsLiveState=false;World.Place(placedMod.ObjectId);World.Place(placedNative.ObjectId);BusinessBuildTools.Flush();Check(Sims3.SimIFace.Objects.Disabled.Contains(placedMod.ObjectId),"mod flat shadow clears during Build/Buy before live binding");Check(!Sims3.SimIFace.Objects.Disabled.Contains(placedNative.ObjectId),"native objects keep their normal shadow policy");Sims3.Gameplay.GameStates.IsLiveState=true;Simulator.Step();
        Bootstrap.Defer(delegate{throw new Exception("stale task executed");});
        BusinessHud.FailStop=true;
        World.Quit();Check(AwningToolUI.Stops>=2,"awning UI cleanup runs on unload and initial recovery");Check(!Bootstrap.Ready,"world exit clears ready state");Simulator.Step();Check(Simulator.Tasks.Count==0,"old-generation tasks cancelled");
        Check(CheckoutDiagnostics.SawStopped&&Market.SawStopped,"all shutdown animation gates invalidated before diagnostics and session cleanup");
        Check(Market.StopCalls==1,"a UI cleanup error cannot prevent session cleanup");Check(OFBDebug.WorldQuitCalls==1&&OFBDebug.SawStopped&&OFBDebug.SawCleanupComplete&&!OFBDebug.Enabled&&Registry.ClosedBeforeClear,"world quit flushes debug after cleanup and before registry data is cleared");
        Check(Simulator.Logs.Exists(delegate(string s){return s.Contains("Cleanup BusinessHud");})&&Simulator.Logs.Exists(delegate(string s){return s.Contains("World cleanup: complete");}),"shutdown failure recorded and remaining cleanup completed");
        BusinessHud.FailStop=false;
        BusinessHud.Fail=true;EmployeeMarkers.Fail=true;OFBDebug.Enabled=true;World.Load();Simulator.Step();
        Check(Bootstrap.Ready,"optional UI failures leave business interactions available");
        Check(good.Interactions.Count==7,"reload does not duplicate commands");
        Check(Simulator.Logs.Exists(delegate(string s){return s.Contains("HudStart");}),"UI failure logged");
        Check(Simulator.Logs.Exists(delegate(string s){return s.Contains("MarkersStart");}),"marker failure logged");
        Bootstrap.Trace("SALON_EXIT_BEGIN sentinel");for(int i=0;i<100;i++)Bootstrap.Trace("RESTAURANT other activity");Bootstrap.RuntimeReport("diagnostic checkpoint");Check(Simulator.Logs.Exists(delegate(string s){return s.Contains("SALON_EXIT_BEGIN sentinel");})&&OFBDebug.LastSource=="REPORT","bootstrap sends salon and restaurant activity to the same ordered writer");
        Console.WriteLine(checks+" startup assertions passed (production bootstrap; simulator doubles only)");
    }
}
class VanillaDefinition:Sims3.Gameplay.Interactions.InteractionDefinition{}
namespace Sims3.SimIFace {
 [AttributeUsage(AttributeTargets.Assembly|AttributeTargets.Field)] public class TunableAttribute:Attribute{}
 [AttributeUsage(AttributeTargets.Assembly|AttributeTargets.Field)] public class PersistableStaticAttribute:Attribute{}
 public class PersistableAttribute:Attribute{public PersistableAttribute(bool b){}}
 public class ResetException:Exception{}
 public struct ObjectGuid {public ulong Value;public static ObjectGuid InvalidObjectGuid;public override string ToString(){return Value.ToString();}}
 public abstract class Task {public ObjectGuid ObjectId;public abstract void Simulate();}
 public static class Simulator {
  public static List<Task> Tasks=new List<Task>();public static List<string> Logs=new List<string>();public static Dictionary<uint,System.Text.StringBuilder> Files=new Dictionary<uint,System.Text.StringBuilder>();public static uint LastFile;static ulong next;
  public static void AddObject(Task t){t.ObjectId=new ObjectGuid{Value=++next};Tasks.Add(t);}
  public static void DestroyObject(ObjectGuid id){Tasks.RemoveAll(delegate(Task t){return t.ObjectId.Value==id.Value;});}
  public static void Step(){foreach(Task t in new List<Task>(Tasks))t.Simulate();}
  public static int ScriptErrorRequests;public static void CreateScriptErrorFile(ref uint h){ScriptErrorRequests++;throw new Exception("Bootstrap must use the unified writer");}
 }
 public static class World {
  public static event EventHandler OnWorldLoadFinishedEventHandler,OnWorldQuitEventHandler,OnObjectPlacedInLotEventHandler;
  public class OnObjectPlacedInLotEventArgs:EventArgs{public ObjectGuid ObjectId;}
  public static void Place(ObjectGuid id){OnObjectPlacedInLotEventHandler(null,new OnObjectPlacedInLotEventArgs{ObjectId=id});}public static void Load(){OnWorldLoadFinishedEventHandler(null,EventArgs.Empty);}public static void Quit(){OnWorldQuitEventHandler(null,EventArgs.Empty);}
 }
}
namespace Sims3.Gameplay {
 public delegate void Function();public static class GameStates{public static bool IsLiveState;}
 public static class Queries{public static List<GameObject> Objects=new List<GameObject>();public static T[] GetObjects<T>() where T:GameObject {List<T> found=new List<T>();foreach(GameObject o in Objects)if(o is T)found.Add((T)o);return found.ToArray();}}
}
namespace Sims3.Gameplay.Interactions {public class InteractionDefinition{} public class InteractionObjectPair{public InteractionDefinition InteractionDefinition;}}
namespace Sims3.Gameplay.Abstracts {
 using Sims3.Gameplay.Interactions;
 public class GameObject {
  public bool HasBeenDestroyed,FailAdd;public ObjectGuid ObjectId;public Lot LotCurrent;
  public ItemComponent ItemComp=new ItemComponent();
  public void AddInventoryInteraction(InteractionDefinition d){ItemComp.InteractionsInventory.Add(new InteractionObjectPair{InteractionDefinition=d});}
  public List<InteractionObjectPair> Interactions=new List<InteractionObjectPair>();
  public void AddInteraction(InteractionDefinition d){if(FailAdd)throw new Exception("test injection failure");Interactions.Add(new InteractionObjectPair{InteractionDefinition=d});}
  public void RemoveInteractionByType(InteractionDefinition d){for(int i=0;i<Interactions.Count;i++)if(Interactions[i].InteractionDefinition.GetType()==d.GetType()){Interactions.RemoveAt(i);break;}}
  public static GameObject GetObject(ObjectGuid id){foreach(GameObject o in Sims3.Gameplay.Queries.Objects)if(o.ObjectId.Value==id.Value)return o;return null;}
 }
 public class ItemComponent{public List<InteractionObjectPair> InteractionsInventory=new List<InteractionObjectPair>();}
}
namespace Sims3.Gameplay.Actors {public class Sim:GameObject {public Description SimDescription=new Description();public Inventory Inventory=new Inventory();public static Sim ActiveActor;public bool IsSelectable=true;public int Notifications;public void ShowTNSIfSelectable(string s,Sims3.UI.StyledNotification.NotificationStyle style,ObjectGuid a,ObjectGuid b){Notifications++;}}public class Inventory{public GameObject Cell;public T Find<T>()where T:GameObject{return Cell as T;}}}
namespace Sims3.Gameplay.Core {public class Lot:GameObject{} public static class LotManager{public static List<Lot> AllLots=new List<Lot>();} public static class GameUtils{public static int GetCurrentWorld(){return 0;}}}
namespace Sims3.Gameplay.Autonomy{}
namespace Sims3.Gameplay.CAS{}
namespace Sims3.Gameplay.Objects.Electronics {public class Computer:GameObject{} public class Phone:GameObject{}public class PhoneCell:Phone{}}
namespace Sims3.Gameplay.Objects.Register{public class ShoppingRegister:GameObject{}public class ConsignmentRegister:ShoppingRegister{}}
namespace Sims3.Gameplay.Objects.ElanvrBusiness{public class BusinessRegister:Sims3.Gameplay.Objects.Register.ShoppingRegister{}public class RestockSign:GameObject{}public class OpenClosedSign:GameObject{public void RefreshState(bool force){}}}
namespace Sims3.Gameplay.Utilities {
 public enum TimeUnit{Minutes}public enum AlarmType{NeverPersisted}public struct AlarmHandle{public static AlarmHandle kInvalidHandle;public static bool operator==(AlarmHandle a,AlarmHandle b){return true;}public static bool operator!=(AlarmHandle a,AlarmHandle b){return false;}public override bool Equals(object o){return true;}public override int GetHashCode(){return 0;}}
 public class AlarmManager{public static AlarmManager Global=new AlarmManager();private Sims3.Gameplay.Function Callback;public AlarmHandle AddAlarmRepeating(float a,TimeUnit b,Sims3.Gameplay.Function c,float d,TimeUnit e,string f,AlarmType g,object h){Callback=c;return new AlarmHandle();}public void Tick(){if(Callback!=null)Callback();}public void RemoveAlarm(AlarmHandle h){Callback=null;}}
 public static class SimClock{public static long CurrentTicks;public static double ConvertFromTicks(long t,TimeUnit u){return t;}}
}
namespace Sims3.Gameplay.EventSystem {
 public enum EventTypeId{kSimInstantiated,kGaveMakeover,kCreatedInvention,kSculptureMade,kCookedMeal,kCollectedWildFlower,kCreatedBot}
 public enum ListenerAction{Keep}public class Event{public GameObject TargetObject;public Sim Actor;}public class EventListener{}
 public static class EventTracker{public static EventListener AddListener(EventTypeId id,Func<Event,ListenerAction> fn){return new EventListener();}public static void RemoveListener(EventListener e){}}
}
namespace Sims3.UI {public class StyledNotification{public enum NotificationStyle{kGameMessageNegative,kGameMessagePositive}}}
namespace Elanvr.OpenForBusiness {
 using Sims3.Gameplay.Interactions;using Sims3.Gameplay.EventSystem;
 public static class OFBDebug{
  public static bool Enabled,SawStopped,SawCleanupComplete;public static int RegisterCalls,ProcessCalls,CheckpointCalls,WorldQuitCalls;public static string LastSource,LastMessage,LastCheckpoint;
  public static void Register(){RegisterCalls++;}public static void Process(){ProcessCalls++;}
  public static void Checkpoint(string label,bool full){CheckpointCalls++;LastCheckpoint=label;}
  public static void Write(string source,string message){if(!Enabled)return;LastSource=source;LastMessage=message;Simulator.Logs.Add(source+"; "+message);}
  public static void WorldQuit(){WorldQuitCalls++;SawStopped=!Bootstrap.Ready;SawCleanupComplete=Simulator.Logs.Count>0&&Simulator.Logs[Simulator.Logs.Count-1].Contains("World cleanup: complete");Enabled=false;}
 }
 public static class DebugSimInteractions{public static int Binds;public static void Bind(Sim sim){Binds++;}}
 public class BusinessData{public int World;}public class SaveData{public List<BusinessData> Businesses=new List<BusinessData>();}
 public static class Registry{public static SaveData Data=new SaveData();public static bool ClosedBeforeClear;public static void Clear(){ClosedBeforeClear=!OFBDebug.Enabled&&OFBDebug.WorldQuitCalls>0;}public static BusinessData At(Lot l){return null;}public static object StockFor(GameObject o){return null;}}
 public static class CheckoutDiagnostics{public static bool SawStopped;public static void Register(){}public static void Shutdown(){SawStopped=!Bootstrap.Ready;}}
 public static class Market{public static bool SawStopped;public static int StopCalls;public static void Recover(){}public static void Stop(){SawStopped=!Bootstrap.Ready;StopCalls++;}public static void Tick(){}public static void BindLot(BusinessData b){}public static bool IsBusinessSign(GameObject o){return false;}public static bool IsTerminal(GameObject o){return false;}public static bool CanMark(GameObject o){return false;}}
 public static class BusinessHud{public static bool Fail,FailStop;public static void Start(){if(Fail)throw new Exception("test UI failure");}public static void Stop(){if(FailStop)throw new Exception("test shutdown UI failure");}}
 public static class EmployeeMarkers{public static bool Fail;public static void Start(){if(Fail)throw new Exception("test marker failure");}public static void Stop(){}}
 public static class BusinessBuildTools{static List<Sims3.Gameplay.Function> Work=new List<Sims3.Gameplay.Function>();public static void Defer(Sims3.Gameplay.Function f){Work.Add(f);}public static void Flush(){foreach(var f in new List<Sims3.Gameplay.Function>(Work))f();Work.Clear();}public static void Shutdown(){Work.Clear();}}public static class SaleTool{public static void Stop(){}}
 public static class CustomerIndicators{public static void Recover(){}public static void Stop(){}}
 public static class CustomerWindowShopping{public static void Stop(){}}
 public static class CatalogDiagnostics{public static void Trace(){}}
 public static class Crafting{public static void Bind(GameObject o){}public static ListenerAction NativeEvent(Event e){return ListenerAction.Keep;}}
 public static class BusinessPhone{public class Definition:InteractionDefinition{public int Command;public Definition(int c,bool m){Command=c;}}public static InteractionDefinition Start=new Definition(0,false);}
 public static class Manage{public class Definition:InteractionDefinition{}public static InteractionDefinition Singleton=new Definition();}
 public static class VenueEntry{public class Definition:InteractionDefinition{}public static InteractionDefinition Singleton=new Definition();}
 public static class EmployeeManagement{public static void Bind(Sim sim){}}
 public static class BusinessPerkSelf{public static void ClearHighlight(){}}
 public static class BusinessPerkRallyScene{public static void Shutdown(){}}
 public static class BusinessSocial{public class Definition:InteractionDefinition{}public static InteractionDefinition Singleton=new Definition();}
 public static class WorkRegister{public class Definition:InteractionDefinition{}public static InteractionDefinition Singleton=new Definition(),TheseCustomersSingleton=new Definition();}
 public static class RegisterPrice{public class Definition:InteractionDefinition{}public static InteractionDefinition Singleton=new Definition();}
 public static class AssignRegister{public class Definition:InteractionDefinition{}public static InteractionDefinition Singleton=new Definition();}
 public static class PayAtRegister{public class Definition:InteractionDefinition{}public static InteractionDefinition Singleton=new Definition();}
 public static class StockControl{public class Definition:InteractionDefinition{}public static InteractionDefinition Singleton=new Definition();public static void Bind(GameObject obj){obj.RemoveInteractionByType(Singleton);if(Market.CanMark(obj)||obj is Sims3.Gameplay.Objects.ElanvrBusiness.RestockSign||obj is Sims3.Gameplay.Objects.ElanvrBusiness.PetShopDisplay)obj.AddInteraction(Singleton);}}
 public static class EmployeeHire{public class Definition:InteractionDefinition{}public static InteractionDefinition Singleton=new Definition();}
 public static class RestockItem{public class Definition:InteractionDefinition{public Definition(object stock){}}}
 public static class Browse{public class Definition:InteractionDefinition{}public static InteractionDefinition Singleton=new Definition();}
 public static class BusinessSign{public class Definition:InteractionDefinition{}public static InteractionDefinition Open=new Definition(),Call=new Definition(),Dismiss=new Definition();}
}

namespace Elanvr.OpenForBusiness{public static class TradeAnimationSession{public static void RecoverProps(){}}}
namespace Elanvr.OpenForBusiness{public static class ClothingRetail{public static void Bind(GameObject o){}}public static class ClothingAnimationSession{public static void Shutdown(){}}public static class ClothingBoothSocials{public static void Shutdown(){}}public static class ClothingTrial{public static void Shutdown(){}}public static class ClothingChildStool{public static void Shutdown(){}}}
namespace Elanvr.OpenForBusiness{public static class ClothingDiagnostics{public static void Register(){}public static void ProcessCommands(){}public static void Shutdown(){}public static void Reset(){}public static string Recent{get{return "CLOTHING_RECENT";}}}}
namespace Sims3.Gameplay.Objects.ElanvrBusiness{public class FittingBooth:GameObject{public bool Busy;public List<ulong> HiddenActors=new List<ulong>();public ulong PreviewActor;public void Recover(){}}public class ClothingStepStool:GameObject{public void Recover(){}}}
namespace Sims3.Gameplay.Actors{public class Description{public ulong SimDescriptionId;}}

namespace Elanvr.OpenForBusiness{public static class RestaurantDiagnostics{public static void Register(){}public static void Tick(){}public static void ProcessCommands(){}}public static class RestaurantFlow{public static void Stop(){}}public static class RestaurantInteractions{public static void Bind(Sims3.Gameplay.Abstracts.GameObject obj){}}}

namespace Elanvr.OpenForBusiness{public static class TalentBadges{public static void Start(){}public static void Stop(){}}}

namespace Elanvr.OpenForBusiness{public static class AwningBuilder{public static int Recovered;public static void Recover(){Recovered++;}}public static class AwningToolUI{public static int Starts,Stops;public static void Start(){Starts++;}public static void Stop(){Stops++;}}}

namespace Elanvr.OpenForBusiness {public static class CustomerLoyaltyHeadlines {public static string Status{get{return "test";}}public static void Start(){}public static void Stop(){}}}

namespace Elanvr.OpenForBusiness{public static class AwningVisibility{public static int Starts,Stops;public static void Start(){Starts++;}public static void Stop(){Stops++;}}}
