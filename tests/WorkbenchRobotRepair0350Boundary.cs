using System;
using System.Collections.Generic;
using System.IO;
namespace Sims3.SimIFace
{
 public sealed class Persistable:Attribute{public Persistable(bool value){}}
 public enum HiddenFlags{Everything,Nothing}public enum ProductVersion{BaseGame}public enum TimeUnit{Minutes}
 public struct AlarmHandle{public int Id;public static AlarmHandle kInvalidHandle=new AlarmHandle{Id=-1};public static bool operator==(AlarmHandle a,AlarmHandle b){return a.Id==b.Id;}public static bool operator!=(AlarmHandle a,AlarmHandle b){return a.Id!=b.Id;}public override bool Equals(object b){return b is AlarmHandle&&this==(AlarmHandle)b;}public override int GetHashCode(){return Id;}}
 public sealed class BridgeOrigin{public Sims3.SimIFace.SACS.StateMachineClient Owner;}
}
namespace Sims3.Gameplay.Interactions
{
 public enum ExitReason{Default}public sealed class InteractionInstanceParameters{}
 public class DoesntRequireTuning:Attribute{}public delegate string GreyedOutTooltipCallback();
 public class InteractionInstance{public object PosturePreconditions,InteractionDefinition;public virtual void Init(ref InteractionInstanceParameters p){} }
 public abstract class Interaction<A,T>:InteractionInstance where A:Sims3.Gameplay.Actors.Sim where T:Sims3.Gameplay.Objects.ElanvrBusiness.WorkbenchRobotDock
 {public A Actor;public T Target;protected abstract bool Run();public bool Execute(){return Run();}public void StandardEntry(){Target.UseCount++;Elanvr.OpenForBusiness.RepairNative.Entries++;}public void StandardExit(){Target.UseCount--;Elanvr.OpenForBusiness.RepairNative.Exits++;}}
 public abstract class InteractionDefinition<A,T,I>{protected abstract string GetInteractionName(A a,T t,Sims3.Gameplay.Autonomy.InteractionObjectPair p);protected abstract bool Test(A a,T t,bool auto,ref GreyedOutTooltipCallback tip);public bool IsAllowed(A a,T t,bool auto){GreyedOutTooltipCallback tip=null;return Test(a,t,auto,ref tip);}}
}
namespace Sims3.Gameplay.Autonomy{public sealed class InteractionObjectPair{public object InteractionDefinition;}}
namespace Sims3.Gameplay.Abstracts{public class GameObject{}}
namespace Sims3.Gameplay.Skills
{
 public enum SkillNames{Handiness}public class Skill
 {public int SkillLevel;public float Progress,Points,Modifier=1;public virtual bool AddPoints(float points){if(Elanvr.OpenForBusiness.RepairNative.LearningFail)throw new InvalidOperationException("learning");Points+=points*Modifier;return true;}}
 public sealed class Handiness:Skill{public int Repairs;public bool ObjectRepaired(object target,Sims3.Gameplay.ObjectComponents.RepairableComponent.RepairableType type){Repairs++;return false;}}
 public sealed class Manager{public Handiness Skill=new Handiness();public Skill AddElement(SkillNames skill){return Skill;}}
}
namespace Sims3.Gameplay.ObjectComponents{public class RepairableComponent{public enum RepairableType{Miscellaneous}}}
namespace Sims3.Gameplay.EventSystem{public enum EventTypeId{kRepairedObject}public static class EventTracker{public static void SendEvent(EventTypeId type,object actor,object target){Elanvr.OpenForBusiness.RepairNative.Events++;}}}
namespace Sims3.Gameplay.Actors
{
 public sealed class Description{public bool TeenOrAbove=true,ChildOrAbove=true,Child;}public class Sim
 {
  public enum ContainmentSlots{RightHand,LeftHand}public bool HasBeenDestroyed,InWorld=true,Cancelled;public Description SimDescription=new Description();public int Level;public object LotCurrent,Held,HeldLeft;public Sims3.Gameplay.Interactions.InteractionInstance CurrentInteraction;public Sims3.Gameplay.Skills.Manager SkillManager=new Sims3.Gameplay.Skills.Manager();public Sims3.SimIFace.BridgeOrigin BridgeOrigin;
  public object GetContainedObject(ContainmentSlots slot){return slot==ContainmentSlots.LeftHand?HeldLeft:Held;}public bool HasExitReason(Sims3.Gameplay.Interactions.ExitReason reason){return Cancelled;}
  public bool RouteToObjectRadialRange(object target,float min,float max){Elanvr.OpenForBusiness.RepairNative.Min=min;Elanvr.OpenForBusiness.RepairNative.Max=max;Elanvr.OpenForBusiness.RepairNative.Call("route");return Elanvr.OpenForBusiness.RepairNative.RouteOK;}
  public bool RouteTurnToFace(object point){Elanvr.OpenForBusiness.RepairNative.Call("face");return true;}
 }
}
namespace Sims3.Gameplay.Objects.ElanvrBusiness
{
 public class WorkbenchRobotBody:Sims3.Gameplay.Abstracts.GameObject{public bool HasBeenDestroyed;public object Parent,Position=new object();}
 public class WorkbenchRobotDock:Sims3.Gameplay.Abstracts.GameObject
 {
  public bool HasBeenDestroyed,InWorld=true,InInventory,IsOnHandTool,InProgress,Powered,RobotBusy,Defective=true;public int Wear=700,RepairRemaining,BreakProtection,Level,UseCount,RecipeId=14,ObjectId=1;public object Parent,LotCurrent=new object(),Position=new object();public Sims3.Gameplay.Actors.Sim User;public WorkbenchRobotBody Robot;public bool Broken{get{return Defective||RepairRemaining>0;}}
  public List<Sims3.Gameplay.Autonomy.InteractionObjectPair> Interactions=new List<Sims3.Gameplay.Autonomy.InteractionObjectPair>();
  // Match EA: a call removes ONE matching type, not every definition.
  public void RemoveInteractionByType(object def){for(int i=0;i<Interactions.Count;i++)if(Interactions[i].InteractionDefinition.GetType()==def.GetType()){Interactions.RemoveAt(i);return;}}
  public void AddInteraction(object def){Interactions.Add(new Sims3.Gameplay.Autonomy.InteractionObjectPair{InteractionDefinition=def});}
 }
 public sealed class BusinessAnimationProp
 {
  public bool HasBeenDestroyed;public object Parent;public int Destroyed;public Sims3.SimIFace.HiddenFlags Hidden;
  public void AddToWorld(){Elanvr.OpenForBusiness.RepairNative.Call("add");}
  public bool ParentToSlot(Sims3.Gameplay.Actors.Sim actor,Sims3.Gameplay.Actors.Sim.ContainmentSlots slot){Elanvr.OpenForBusiness.RepairNative.Call("parent");if(!Elanvr.OpenForBusiness.RepairNative.ParentOK)return false;Parent=actor;if(slot==Sims3.Gameplay.Actors.Sim.ContainmentSlots.LeftHand)actor.HeldLeft=this;else actor.Held=this;return true;}
  public void SetHiddenFlags(Sims3.SimIFace.HiddenFlags flags){Hidden=flags;}
  public void UnParent(){if(Elanvr.OpenForBusiness.RepairNative.UnparentFail)throw new InvalidOperationException("unparent");var s=Parent as Sims3.Gameplay.Actors.Sim;if(s!=null){if(s.Held==this)s.Held=null;if(s.HeldLeft==this)s.HeldLeft=null;}Parent=null;}
  public void Destroy(){HasBeenDestroyed=true;Destroyed++;var s=Parent as Sims3.Gameplay.Actors.Sim;if(s!=null){if(s.Held==this)s.Held=null;if(s.HeldLeft==this)s.HeldLeft=null;}Parent=null;}
 }
}
namespace Sims3.Gameplay.Utilities
{
 public enum AlarmType{NeverPersisted}public class AlarmManager
 {
  public static AlarmManager Global=new AlarmManager();public readonly Dictionary<int,Action> Alarms=new Dictionary<int,Action>();private int Serial;
  public Sims3.SimIFace.AlarmHandle AddAlarmRepeating(float first,Sims3.SimIFace.TimeUnit unit,Action call,float period,Sims3.SimIFace.TimeUnit repeat,string name,AlarmType type,object owner){Elanvr.OpenForBusiness.RepairNative.Interval=period;int id=++Serial;Alarms.Add(id,call);return new Sims3.SimIFace.AlarmHandle{Id=id};}
  public void RemoveAlarm(Sims3.SimIFace.AlarmHandle handle){Alarms.Remove(handle.Id);}
  public void Fire(){foreach(Action action in new List<Action>(Alarms.Values)){action();Elanvr.OpenForBusiness.RepairNative.Ticks++;}}
 }
}
namespace Sims3.SimIFace.SACS
{
 public enum DriverRequestFlags{kRequestEmulateEdith}public interface IEvent{}public delegate void ScriptEvent(StateMachineClient driver,IEvent e);
 public class StateMachineClient
 {
  public string Graph,State;public bool UseActorBridgeOrigins;public int Resets,Disposals,Requests;public Sims3.Gameplay.Actors.Sim Actor;
  private Dictionary<uint,ScriptEvent> Handlers=new Dictionary<uint,ScriptEvent>();
  public static StateMachineClient Acquire(Sims3.Gameplay.Actors.Sim actor,string name){var d=new StateMachineClient{Graph=name,Actor=actor};Elanvr.OpenForBusiness.RepairNative.Drivers.Add(d);Elanvr.OpenForBusiness.RepairNative.Call("acquire");return d;}
  public void SetActor(string name,object actor){}public void EnterState(string actor,string state){State=state;Elanvr.OpenForBusiness.RepairNative.Call("enter");}
  public void AddPersistentSynchronousScriptEventHandler(uint id,ScriptEvent handler){Handlers.Add(id,handler);}
  public void RequestState(bool sync,string actor,string state,DriverRequestFlags flags,int timeout)
  {
   string key=Graph+":"+State+":"+state;if(!Elanvr.OpenForBusiness.RepairNative.Edges.Contains(key))throw new InvalidOperationException("FAIL: no packed-graph edge "+key);
   State=state;Requests++;Elanvr.OpenForBusiness.RepairNative.Phases.Add(state);Actor.BridgeOrigin=new Sims3.SimIFace.BridgeOrigin{Owner=this};
   if(Graph.StartsWith("ElanvrOFB0350RemotePound")){
    uint id=state=="Start"?101u:state=="Stop"?102u:200u;ScriptEvent handler;
    if((state=="Start"||state=="Stop"||state=="Loop"||state=="Loop2")&&!(state=="Start"&&Elanvr.OpenForBusiness.RepairNative.MissingShow)&&Handlers.TryGetValue(id,out handler)){handler(this,null);if(id==200&&Elanvr.OpenForBusiness.RepairNative.DoubleAttempt)handler(this,null);}
   }else if(state=="Start"||state=="Stop"){uint id=state=="Start"?121u:122u;ScriptEvent handler;if(Handlers.TryGetValue(id,out handler))handler(this,null);}
   Elanvr.OpenForBusiness.RepairNative.Call(state);
   if(state!="Stop"&&Elanvr.OpenForBusiness.RepairNative.Pulse)Sims3.Gameplay.Utilities.AlarmManager.Global.Fire();
   if(Requests>30)throw new InvalidOperationException("FAIL: repair loop never completes");
  }
  public void FlushEventQueue(){}public void Reset(){Resets++;if(Elanvr.OpenForBusiness.RepairNative.ResetFail)throw new InvalidOperationException("reset");}public void Dispose(){Disposals++;if(Elanvr.OpenForBusiness.RepairNative.DisposeFail)throw new InvalidOperationException("dispose");}
 }
}
namespace Sims3.Gameplay
{
 public class ResetException:Exception{}public static class GlobalFunctions
 {public static Sims3.Gameplay.Objects.ElanvrBusiness.BusinessAnimationProp CreateObjectOutOfWorld(string name,Sims3.SimIFace.ProductVersion version){var p=new Sims3.Gameplay.Objects.ElanvrBusiness.BusinessAnimationProp();Elanvr.OpenForBusiness.RepairNative.Props.Add(p);Elanvr.OpenForBusiness.RepairNative.Call("factory");return p;}}
}
namespace Sims3.Gameplay.Core{public static class RandomUtil{public static int GetInt(int min,int max){if(min!=0||max!=99)throw new Exception("FAIL: wrong original pounding draw range");Elanvr.OpenForBusiness.RepairNative.Draws++;return Elanvr.OpenForBusiness.RepairNative.Samples.Count==0?99:Elanvr.OpenForBusiness.RepairNative.Samples.Dequeue();}}}
namespace Elanvr.OpenForBusiness
{
 public static class Bootstrap{public static bool Ready=true;public static int Generation=1;public static void Error(string name,Exception e){}public static void Trace(string text){}}
 public static class ModRemoval{public static bool InProgress;}
 public static class WorkbenchUseCatalog{public const ulong Repair=1,RobotOn=2,RobotOff=3;public static string Text(ulong key){return "Repair";}}
 public static class WorkbenchServoCommand{public static object Standing(){return new object();}}
 public static class WorkbenchRobotWorker{public static bool Available(Sims3.Gameplay.Objects.ElanvrBusiness.WorkbenchRobotDock t){return t!=null&&!t.HasBeenDestroyed&&t.InWorld&&!t.InInventory&&!t.IsOnHandTool&&!t.InProgress&&t.Parent==null&&!RepairNative.Stock;}public static bool Request(Sims3.Gameplay.Objects.ElanvrBusiness.WorkbenchRobotDock t,bool on){RepairNative.SwitchRequests++;RepairNative.Call("switch");t.Powered=on;return true;}public static void Pulse(){RepairNative.Pulses++;RepairNative.Call("workerPulse");}}
 public static class WorkbenchRemoteScene{public static bool Play(Sims3.Gameplay.Interactions.InteractionInstance owner,Sims3.Gameplay.Actors.Sim actor){RepairNative.NormalCalls++;RepairNative.Call("remote");return RepairNative.NormalOK;}}
 public static class WorkbenchRobots{public static bool EnsureBody(Sims3.Gameplay.Objects.ElanvrBusiness.WorkbenchRobotDock t){if(t.Robot==null)t.Robot=new Sims3.Gameplay.Objects.ElanvrBusiness.WorkbenchRobotBody{Parent=t};RepairNative.Call("body");return true;}}
 public static class WorkbenchRobotWear{public static void Protect(Sims3.Gameplay.Objects.ElanvrBusiness.WorkbenchRobotDock t){t.BreakProtection=1;}}
 public static class BusinessAnimationHandoff
 {public static bool Idle(Sims3.Gameplay.Actors.Sim a,int g){RepairNative.Call("idle");return true;}public static bool Exit(Sims3.Gameplay.Actors.Sim a,Sims3.SimIFace.SACS.StateMachineClient d,int g){d.RequestState(true,"x","Exit",Sims3.SimIFace.SACS.DriverRequestFlags.kRequestEmulateEdith,15);RepairNative.Call("exit");return true;}}
 public static class ClothingAnimationHandoff{public static void Forget(Sims3.Gameplay.Actors.Sim a,Sims3.SimIFace.SACS.StateMachineClient d){if(a.BridgeOrigin!=null&&a.BridgeOrigin.Owner==d)a.BridgeOrigin=null;}}
 public static class RepairNative
 {
  public static bool Stock,RouteOK=true,ParentOK=true,Pulse=true,ResetFail,DisposeFail,UnparentFail,LearningFail,DoubleAttempt,MissingShow,NormalOK=true;public static int Entries,Exits,Events,Ticks,Draws,SwitchRequests,Pulses,NormalCalls;public static float Min,Max,Interval;public static Queue<int> Samples=new Queue<int>();
  public static List<Sims3.SimIFace.SACS.StateMachineClient> Drivers=new List<Sims3.SimIFace.SACS.StateMachineClient>();public static List<Sims3.Gameplay.Objects.ElanvrBusiness.BusinessAnimationProp> Props=new List<Sims3.Gameplay.Objects.ElanvrBusiness.BusinessAnimationProp>();public static List<string> Phases=new List<string>();public static List<string> Edges=new List<string>();public static Action<string> Hook;
  public static void Call(string stage){if(Hook!=null)Hook(stage);}
 }
}
