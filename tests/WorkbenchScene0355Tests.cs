// Production scene code; native capacity, events and SACS boundaries simulated.
using System;using System.Collections.Generic;
using Elanvr.OpenForBusiness;using Sims3.Gameplay.Actors;using Sims3.Gameplay.Objects.ElanvrBusiness;using Sims3.SimIFace;
namespace Sims3.Gameplay.Interfaces{public interface IGameObject{}}
namespace Sims3.SimIFace{
 public enum ProductVersion{BaseGame}public enum HiddenFlags{Everything,Nothing}public enum Slot{Zero}public enum ExitReason{Default}public enum AnimationPriority{kAPNormalPlus}
 public interface IEvent{}
 public static class ResourceUtils{public static uint HashString32(string s){return uint.Parse(s.Substring("ContainmentSlot_".Length));}}
 public sealed class Bridge{public bool IsOnStateMachine(StateMachineClient d){return true;}}
 public sealed class StateMachineClient:IDisposable{
  public bool UseActorBridgeOrigins,Entered;public static int Requests,Disposals;public Dictionary<uint,Action<StateMachineClient,IEvent>> Events=new Dictionary<uint,Action<StateMachineClient,IEvent>>();
  public void SetActor(string r,object o){}public void AddPersistentSynchronousScriptEventHandler(uint n,Action<StateMachineClient,IEvent> d){Events[n]=d;}
  public void EnterState(string a,string s){Entered=true;}public void RequestState(bool b,string a,string s,SACS.DriverRequestFlags f,int n){if(!Entered||TestScene.NoYield)throw new Exception("invalid/yielding state request");Requests++;}
  public void FlushEventQueue(){}public void RemoveAllEventHandlers(){Events.Clear();}public void Reset(){}public void Dispose(){Disposals++;}
 }
}
namespace Sims3.SimIFace.SACS{public enum DriverRequestFlags{kRequestEmulateEdith}}
namespace Sims3.Gameplay.Abstracts{}
namespace Sims3.Gameplay{
 public static class GlobalFunctions{public static object CreateObjectOutOfWorld(string n,ProductVersion p){return new BusinessAnimationProp();}}
}
namespace Sims3.Gameplay.Interactions{
 public class InteractionInstance{public StateMachineClient mCurrentStateMachine;public void AcquireStateMachine(string s,AnimationPriority p){mCurrentStateMachine=new StateMachineClient();}}
}
namespace Sims3.Gameplay.Actors{
 public class Sim:Sims3.Gameplay.Interfaces.IGameObject{
  public bool HasBeenDestroyed,Exit;public Bridge BridgeOrigin;public int SimDescriptionId;public SimDescription SimDescription=new SimDescription();
  public Sims3.Gameplay.Interfaces.IGameObject GetContainedObject(Slot s){return null;}public bool HasExitReason(ExitReason r){return Exit;}
  public static class ContainmentSlots{public const Slot LeftHand=(Slot)100,RightHand=(Slot)101;}
 }
 public class SimDescription{public int SimDescriptionId;}
}
namespace Sims3.Gameplay.Objects.ElanvrBusiness{
 public class OFBWorkbench:Sims3.Gameplay.Interfaces.IGameObject{public bool HasBeenDestroyed;public Sim Worker;public WorkbenchKind Kind;public Order Order=new Order();public string Graph="test";public int ObjectId;public Dictionary<Slot,BusinessAnimationProp> Slots=new Dictionary<Slot,BusinessAnimationProp>();}
 public class BusinessAnimationProp:Sims3.Gameplay.Interfaces.IGameObject{
  public bool HasBeenDestroyed;public object Parent;public Slot Slot;public HiddenFlags Hidden;
  public bool ParentToSlot(object p,Slot s){var station=p as OFBWorkbench;if(station!=null){if(TestScene.FailParent||station.Slots.ContainsKey(s))return false;station.Slots.Add(s,this);}Parent=p;Slot=s;return true;}
  public void SetHiddenFlags(HiddenFlags f){Hidden=f;}public void AddToWorld(){}public void UnParent(){var s=Parent as OFBWorkbench;if(s!=null)s.Slots.Remove(Slot);Parent=null;}public void Destroy(){HasBeenDestroyed=true;}
 }
}
namespace Elanvr.OpenForBusiness{
 public enum WorkbenchKind{Toys,Flowers,Robotics}public class Order{public int RecipeId=1;public double Progress;}
 public static class Bootstrap{public static bool Ready=true;public static int Generation=1;public static void Trace(string s){}}
 public static class BusinessAnimationHandoff{public static int Exits;public static bool Idle(Sim a,int g){return true;}public static bool Exit(Sim a,StateMachineClient d,int g){if(TestScene.NoYield)throw new Exception("yielding handoff");Exits++;return true;}}
}
public static class TestScene{
 public static bool NoYield,FailParent;static int Checks;static void Check(bool b,string s){Checks++;if(!b)throw new Exception("FAIL: "+s);}
 static void Main(){
  foreach(WorkbenchKind kind in Enum.GetValues(typeof(WorkbenchKind))){
   var sim=new Sim();var station=new OFBWorkbench{Worker=sim,Kind=kind};var owner=new Sims3.Gameplay.Interactions.InteractionInstance();var scene=new WorkbenchAnimation(owner,sim,station);
   scene.Start(false);Check(station.Slots.Count==(kind==WorkbenchKind.Flowers?1:2),"raw/work have separate capacity");Check(scene.Phase("Supply"),"supply usable");
   foreach(var e in new List<Action<StateMachineClient,IEvent>>(owner.mCurrentStateMachine.Events.Values))e(owner.mCurrentStateMachine,null);
   station.Order.Progress=80;scene.CompleteProduct();scene.Stop();int n=StateMachineClient.Requests;scene.Stop();Check(StateMachineClient.Requests==n,"stop idempotent");
   NoYield=true;scene.Dispose();scene.Dispose();NoYield=false;Check(station.Slots.Count==0,"non-yielding cleanup releases all owned materials");
  }
  var a=new Sim();var t=new OFBWorkbench{Worker=a,Kind=WorkbenchKind.Toys};var o=new Sims3.Gameplay.Interactions.InteractionInstance();var bad=new WorkbenchAnimation(o,a,t);FailParent=true;bool failed=false;try{bad.Start(false);}catch(InvalidOperationException){failed=true;}FailParent=false;
  Check(failed,"native parent failure propagated");int before=StateMachineClient.Requests;bad.Stop();Check(before==StateMachineClient.Requests,"failed preparation never requests an unentered graph");NoYield=true;bad.Dispose();NoYield=false;Check(t.Slots.Count==0,"failed preparation owned resources cleaned");
  Console.WriteLine(Checks+" production workbench scene assertions passed");
 }
}
