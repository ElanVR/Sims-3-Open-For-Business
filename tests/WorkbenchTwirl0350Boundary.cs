// Native boundaries only; the actual production interaction is compiled unchanged.
using System;using System.Collections.Generic;
namespace Sims3.SimIFace{
 public sealed class Persistable:Attribute{public Persistable(bool value){}}
 public sealed class DoesntRequireTuningAttribute:Attribute{}public sealed class ResetException:Exception{}
 public sealed class Slot{public string Name;public Slot(string name){Name=name;}}
 public struct AlarmHandle{public int Id;public static AlarmHandle kInvalidHandle=new AlarmHandle{Id=-1};public static bool operator==(AlarmHandle a,AlarmHandle b){return a.Id==b.Id;}public static bool operator!=(AlarmHandle a,AlarmHandle b){return a.Id!=b.Id;}public override bool Equals(object o){return o is AlarmHandle&&((AlarmHandle)o).Id==Id;}public override int GetHashCode(){return Id;}}
 public static class TestNative{
  public static Action BeforeAcquire,DuringRequest;public static Action<string> OnPhase;public static readonly List<SACS.StateMachineClient> Drivers=new List<SACS.StateMachineClient>();public static readonly List<string> Phases=new List<string>();public static readonly List<string> Events=new List<string>();public static int Entries,Exits,RouteSide=0,PendingDepth;public static bool RouteSuccess=true,IdleSuccess=true;
  public static void Clear(){BeforeAcquire=null;DuringRequest=null;OnPhase=null;Drivers.Clear();Phases.Clear();Events.Clear();Entries=Exits=PendingDepth=0;RouteSide=0;RouteSuccess=IdleSuccess=true;}
 }
}
namespace Sims3.SimIFace.SACS{
 public enum DriverRequestFlags{kRequestEmulateEdith}
 public sealed class StateMachineClient{
  public string Graph;public bool UseActorBridgeOrigins;public int Resets,Disposals,Flushes;public bool Entered;
  public static StateMachineClient Acquire(object actor,string graph){if(Sims3.SimIFace.TestNative.BeforeAcquire!=null)Sims3.SimIFace.TestNative.BeforeAcquire();var d=new StateMachineClient{Graph=graph};Sims3.SimIFace.TestNative.Drivers.Add(d);return d;}
  public void SetActor(string name,object actor){}public void EnterState(string actor,string state){Entered=true;}
  public void RequestState(bool sync,string actor,string state,DriverRequestFlags flags,int timeout){if(Disposals!=0)throw new Exception("Use after disposal");Sims3.SimIFace.TestNative.PendingDepth++;try{Sims3.SimIFace.TestNative.Phases.Add(Graph+":"+state);if(Sims3.SimIFace.TestNative.OnPhase!=null)Sims3.SimIFace.TestNative.OnPhase(state);if(Sims3.SimIFace.TestNative.DuringRequest!=null)Sims3.SimIFace.TestNative.DuringRequest();if(Disposals!=0)throw new Exception("Disposed during native RequestState");}finally{Sims3.SimIFace.TestNative.PendingDepth--;}}
  public void FlushEventQueue(){if(Disposals!=0)throw new Exception("Flush after disposal");Flushes++;}
  public void Reset(){if(Sims3.SimIFace.TestNative.PendingDepth!=0)throw new Exception("Reset during a pending native request");Resets++;Sims3.SimIFace.TestNative.Events.Add("reset");}public void Dispose(){Disposals++;Sims3.SimIFace.TestNative.Events.Add("dispose");}
 }
}
namespace Sims3.Gameplay{}
namespace Sims3.Gameplay.Autonomy{
 public enum CommodityKind{Fun,Energy,Standing}public delegate string GreyedOutTooltipCallback();public class InteractionObjectPair{public Sims3.Gameplay.Interactions.InteractionDefinition InteractionDefinition;public InteractionObjectPair(Sims3.Gameplay.Interactions.InteractionDefinition d){InteractionDefinition=d;}}
 public sealed class Motive{public bool HasDecay=true;public float Value;}
 public sealed class Motives{public readonly Dictionary<CommodityKind,Motive> Values=new Dictionary<CommodityKind,Motive>{{CommodityKind.Fun,new Motive()},{CommodityKind.Energy,new Motive{Value=100}}};public Motive GetMotive(CommodityKind kind){return Values[kind];}public float GetValue(CommodityKind kind){return Values[kind].Value;}public void ChangeValue(CommodityKind kind,float delta){Values[kind].Value+=delta;}}
}
namespace Sims3.Gameplay.Actors{
 public sealed class Description{public ulong SimDescriptionId=1;public bool Child=true,Toddler;}
 public sealed class Bridge{public bool IsOnStateMachine(Sims3.SimIFace.SACS.StateMachineClient d){return true;}}
 public sealed class Sim{public bool HasBeenDestroyed,Exit;public object LotCurrent,CurrentInteraction;public Bridge BridgeOrigin;public Description SimDescription=new Description();public Sims3.Gameplay.Autonomy.Motives Motives=new Sims3.Gameplay.Autonomy.Motives();public bool HasExitReason(Sims3.Gameplay.Interactions.ExitReason reason){return Exit;}public bool RouteToSlot(object t,Sims3.SimIFace.Slot[] slots,out int side){side=Sims3.SimIFace.TestNative.RouteSide;return Sims3.SimIFace.TestNative.RouteSuccess;}}
}
namespace Sims3.Gameplay.ActorSystems.Children{public static class ChildUtils{public static void PrepareToddlerForPossibleWalkingRoute(object a){}public static bool FixToddlerPosture(object a,Sims3.Gameplay.Autonomy.CommodityKind kind,object t){return true;}}}
namespace Sims3.Gameplay.Core{public static class RandomUtil{public static int Roll;public static int GetInt(int min,int max){return Roll;}}}
namespace Sims3.Gameplay.Utilities{
 public enum TimeUnit{Minutes}public enum AlarmType{NeverPersisted}public sealed class AlarmManager{public static AlarmManager Global=new AlarmManager();public static int Active;public Sims3.SimIFace.AlarmHandle AddAlarmRepeating(float n,TimeUnit unit,Action a,float repeat,TimeUnit ru,string name,AlarmType type,object target){Active++;return new Sims3.SimIFace.AlarmHandle{Id=Active};}public void RemoveAlarm(Sims3.SimIFace.AlarmHandle handle){Active--;}}
}
namespace Sims3.Gameplay.Interactions{
 public enum ExitReason{Default}public class InteractionDefinition{}
 public class InteractionDefinition<A,T,I>:InteractionDefinition{public virtual string[] GetPath(bool female){return null;}protected virtual string GetInteractionName(A a,T t,Sims3.Gameplay.Autonomy.InteractionObjectPair p){return null;}protected virtual bool Test(A a,T t,bool auto,ref Sims3.Gameplay.Autonomy.GreyedOutTooltipCallback tip){return true;}public bool Evaluate(A a,T t,bool auto){Sims3.Gameplay.Autonomy.GreyedOutTooltipCallback tip=null;return Test(a,t,auto,ref tip);}}
 public class Interaction<A,T>{public A Actor;public T Target;public InteractionDefinition InteractionDefinition;protected virtual bool Run(){return true;}public bool Execute(){return Run();}public void StandardEntry(){Sims3.SimIFace.TestNative.Entries++;}public void StandardExit(){Sims3.SimIFace.TestNative.Exits++;}}
}
namespace Sims3.Gameplay.Objects.ElanvrBusiness{
 public sealed class CraftTwirl{public Sims3.Gameplay.Actors.Sim User;public bool HasBeenDestroyed,InWorld=true,InInventory,InProgress,ForSale;public object Parent,LotCurrent;public int UseCount,ObjectId=2;public List<Sims3.Gameplay.Autonomy.InteractionObjectPair> Interactions=new List<Sims3.Gameplay.Autonomy.InteractionObjectPair>();public void RemoveInteractionByType(Sims3.Gameplay.Interactions.InteractionDefinition d){int n=Interactions.FindIndex(p=>p.InteractionDefinition.GetType()==d.GetType());if(n>=0)Interactions.RemoveAt(n);}public void AddInteraction(Sims3.Gameplay.Interactions.InteractionDefinition d){Interactions.Add(new Sims3.Gameplay.Autonomy.InteractionObjectPair(d));}}
}
namespace Elanvr.OpenForBusiness{
 public static class Bootstrap{public static bool Ready=true;public static int Generation=1;public static double Now;public static readonly List<string> Errors=new List<string>();public static void Error(string label,Exception ex){Errors.Add(ex.Message);}public static void Trace(string text){}}
 public static class ModRemoval{public static bool InProgress;}public static class Slots{public static Sims3.SimIFace.Slot Hash(string n){return new Sims3.SimIFace.Slot(n);}}
 public static class SaleUse{public static bool Blocked(Sims3.Gameplay.Objects.ElanvrBusiness.CraftTwirl t){return t.ForSale;}}
 public static class WorkbenchUseCatalog{public const ulong SpinPath=1,SpinSlow=2,SpinMedium=3,SpinFast=4;public static string Text(ulong key){return key.ToString();}}
 public static class BusinessAnimationHandoff{public static bool Idle(object actor,int generation){return Sims3.SimIFace.TestNative.IdleSuccess;}public static bool Exit(object actor,Sims3.SimIFace.SACS.StateMachineClient driver,int generation){Sims3.SimIFace.TestNative.Events.Add("handoff");return true;}}
}
