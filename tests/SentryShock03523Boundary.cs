using System;using System.Collections.Generic;using Elanvr.OpenForBusiness;using Sims3.Gameplay.Actors;using Sims3.Gameplay.Abstracts;using Sims3.Gameplay.Objects.ElanvrBusiness;using Sims3.SimIFace;using Sims3.Gameplay.Interactions;
namespace Sims3.SimIFace{
 public struct Vector3{public float x,y,z;public Vector3(float a,float b,float c){x=a;y=b;z=c;}public static Vector3 operator-(Vector3 a,Vector3 b){return new Vector3(a.x-b.x,a.y-b.y,a.z-b.z);}public float LengthSqr(){return x*x+y*y+z*z;}}
 public struct ObjectGuid{public int Value;}
 public enum Slot{ContainmentSlot_0,RightHand,LeftHand}
 public class ResetException:Exception{}
 public static class Simulator{public static ObjectGuid CurrentTask;public static void Sleep(uint ticks){Bootstrap.Now++;if(Native.AutoRun&&Native.Pending!=null){var job=Native.Pending;Native.Pending=null;Native.Sim.CurrentInteraction=job;job.Invoke();}}}
 public sealed class VisualEffect{public bool Stopped;public string Name;public static VisualEffect Create(string n){var fx=new VisualEffect{Name=n};Native.Effects.Add(fx);return fx;}public void ParentTo(GameObject o,Slot s){Native.Parents++;}public void Start(){if(Native.EffectFailure)throw new Exception("effect start");}public void Stop(){if(!Stopped){Stopped=true;Native.Stops++;}}}
 public class StateMachineClient{
  public Dictionary<string,GameObject> Actors=new Dictionary<string,GameObject>();public bool Disposed;
  public void SetActor(string n,GameObject a){Actors[n]=a;}public void EnterState(string a,string s){Native.Enters++;}
  public void RequestState(bool wait,string actor,string phase,Sims3.SimIFace.SACS.DriverRequestFlags flags,int timeout){if(!wait||actor!=null)throw new Exception("not a shared phase");Native.Phases.Add(phase);if(Native.PhaseHook!=null)Native.PhaseHook(phase);if(Native.ThrowPhase==phase)throw new Exception("native phase failure");}
  public void FlushEventQueue(){}public void RemoveActor(string actor){Actors.Remove(actor);Native.Removes++;}public void Dispose(){Disposed=true;Actors.Clear();Native.Disposals++;}
 }
}
namespace Sims3.SimIFace.SACS{public enum DriverRequestFlags{kRequestEmulateEdith}}
namespace Sims3.Gameplay{public static class GameStates{public static bool IsLiveState=true;}}
namespace Sims3.Gameplay.Abstracts{public class GameObject{public bool HasBeenDestroyed;public object LotCurrent;public int Level;public Vector3 Position;public virtual string GetLocalizedName(){return "Localized sentinel";}}}
namespace Sims3.Gameplay.Autonomy{public class InteractionObjectPair{}public delegate string GreyedOutTooltipCallback();public enum InteractionPriorityLevel{CriticalNPCBehavior}public struct InteractionPriority{public InteractionPriority(InteractionPriorityLevel p){}}}
namespace Sims3.Gameplay.ActorSystems{public enum BuffNames{Dazed}public enum Origin{FromElectrocution}public class BuffManager{public int Effects;public void AddElement(BuffNames b,Origin o){Effects++;}}}
namespace Sims3.Gameplay.Actors{
 public class Sim:GameObject{
  public static class FXJoints{public static Slot RightHand=Slot.RightHand,LeftHand=Slot.LeftHand;}
  public InteractionInstance CurrentInteraction;public Queue InteractionQueue=new Queue();public Sims3.Gameplay.ActorSystems.BuffManager BuffManager=new Sims3.Gameplay.ActorSystems.BuffManager();public bool HasExitReason(ExitReason r){return Native.ExitReason;}
  public bool RouteTurnToFace(Vector3 p){if(Native.TurnHook!=null)Native.TurnHook();return Native.TurnOK;}
 }
 public class Queue{
  public int PriorCancellations,OwnCancellations;public bool AddNext(InteractionInstance i){if(!Native.Accept||!i.Test())return false;Native.Pending=i;return true;}
  public void CancelInteraction(InteractionInstance i,bool user){if(i is WorkbenchSentryShock){OwnCancellations++;if(Native.Pending==i)Native.Pending=null;}else PriorCancellations++;}
 }
}
namespace Sims3.Gameplay.Objects.ElanvrBusiness{public class WorkbenchRobotBody:GameObject{public WorkbenchRobotDock Home;}public class WorkbenchRobotDock:GameObject{public int RecipeId=16;public WorkbenchRobotBody Robot;}}
namespace Sims3.Gameplay.Interactions{
 [AttributeUsage(AttributeTargets.Class)]public class DoesntRequireTuningAttribute:Attribute{}
 public enum ExitReason{Default}
 public struct InteractionInstanceParameters{public GameObject Target;public Sim Actor;}
 public class InteractionInstance{public virtual bool Test(){return false;}protected virtual bool Run(){return true;}public bool Invoke(){return Run();}public virtual void Init(ref InteractionInstanceParameters p){}public object PosturePreconditions;}
 public class Interaction<A,T>:InteractionInstance where A:Sim where T:GameObject{public A Actor;public T Target;public override void Init(ref InteractionInstanceParameters p){Actor=(A)p.Actor;Target=(T)p.Target;}protected void StandardEntry(){Native.Entries++;}protected void StandardExit(){Native.Exits++;}}
 public class InteractionDefinition<A,T,R>where A:Sim where T:GameObject where R:Interaction<A,T>,new(){protected virtual string GetInteractionName(A a,T t,Sims3.Gameplay.Autonomy.InteractionObjectPair p){return "";}protected virtual bool Test(A a,T t,bool autonomous,ref Sims3.Gameplay.Autonomy.GreyedOutTooltipCallback tip){return false;}public InteractionInstance CreateInstance(T target,A actor,Sims3.Gameplay.Autonomy.InteractionPriority p,bool autonomous,bool cancellable){var r=new R();var args=new InteractionInstanceParameters{Target=target,Actor=actor};r.Init(ref args);return r;}}
}
namespace Elanvr.OpenForBusiness{
 public static class Bootstrap{public static int Generation=1;public static bool Ready=true;public static double Now;public static void Error(string n,Exception e){Native.Errors++;}}
 public static class ModRemoval{public static bool InProgress;}
 public static class BusinessAnimationHandoff{public static bool Idle(Sim a,int g){Native.Idles++;return Bootstrap.Ready&&g==Bootstrap.Generation;}}
 public static class WorkbenchServoCommand{public static object Standing(){return new object();}}
 public static class WorkbenchRobotDiagnostics{public static List<string> Events=new List<string>();public static void Event(WorkbenchRobotDock d,string n,string v,GameObject t){Events.Add(n);}}
 public static partial class WorkbenchRobots{
  private sealed class Lease{public WorkbenchRobotDock Dock;public WorkbenchRobotBody Body;public StateMachineClient Driver;public bool Ready=true,Pending,Cancelled;public ObjectGuid Task;public int Generation=Bootstrap.Generation;public string Phase="LoopIdle";public Sim StunTarget;public object StunOwner;}
  private static Dictionary<WorkbenchRobotDock,Lease> Poses=new Dictionary<WorkbenchRobotDock,Lease>();
  private static bool Live(Lease l){return !l.Cancelled&&Bootstrap.Ready&&l.Generation==Bootstrap.Generation&&!ModRemoval.InProgress&&!l.Dock.HasBeenDestroyed;}
  private static void CancelOwned(Lease l){l.Cancelled=true;Poses.Remove(l.Dock);}
  private static void Dispose(Lease l){if(l.Driver!=null)l.Driver.Dispose();l.Driver=null;}
  public static bool Phase(WorkbenchRobotDock d,string p,bool wait){Native.IdlePhases++;return true;}
  public static StateMachineClient Seed(WorkbenchRobotDock dock){Poses.Clear();var driver=new StateMachineClient();Poses.Add(dock,new Lease{Dock=dock,Body=dock.Robot,Driver=driver});return driver;}
 }
}
public static class Native{
 public static Sim Sim;public static WorkbenchRobotDock Dock;public static InteractionInstance Pending;public static StateMachineClient Driver;public static bool AutoRun,Accept,Valid,TurnOK,ExitReason,EffectFailure;public static Action TurnHook;public static Action<string> PhaseHook;public static string ThrowPhase;public static int Parents,Stops,Removes,Disposals,Errors,Enters,Entries,Exits,Idles,IdlePhases;public static List<string> Phases=new List<string>();public static List<VisualEffect> Effects=new List<VisualEffect>();
 public static void Seed(){Bootstrap.Generation++;Bootstrap.Ready=true;Bootstrap.Now=0;ModRemoval.InProgress=false;Sims3.Gameplay.GameStates.IsLiveState=true;AutoRun=Accept=Valid=TurnOK=true;ExitReason=EffectFailure=false;ThrowPhase=null;PhaseHook=null;TurnHook=null;Pending=null;Parents=Stops=Removes=Disposals=Errors=Enters=Entries=Exits=Idles=IdlePhases=0;Effects.Clear();Phases.Clear();WorkbenchRobotDiagnostics.Events.Clear();var lot=new object();Dock=new WorkbenchRobotDock{LotCurrent=lot};Dock.Robot=new WorkbenchRobotBody{Home=Dock,LotCurrent=lot};Sim=new Sim{LotCurrent=lot,CurrentInteraction=new InteractionInstance()};Driver=WorkbenchRobots.Seed(Dock);}
}
