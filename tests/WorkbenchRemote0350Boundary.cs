using System;
using System.Collections.Generic;
namespace Sims3.SimIFace{public enum HiddenFlags{Everything,Nothing}public enum ProductVersion{BaseGame}public sealed class BridgeOrigin{public Sims3.SimIFace.SACS.StateMachineClient Owner;public bool IsOnStateMachine(Sims3.SimIFace.SACS.StateMachineClient driver){return Owner==driver;}}}
namespace Sims3.Gameplay.Interactions{public class InteractionInstance{}public enum ExitReason{Default}}
namespace Sims3.Gameplay.Actors
{
 public sealed class Description{public bool Child,ChildOrAbove=true;}
 public sealed class Sim
 {public enum ContainmentSlots{RightHand}public bool HasBeenDestroyed,InWorld=true,Cancelled;public Description SimDescription=new Description();public Sims3.SimIFace.BridgeOrigin BridgeOrigin;public Sims3.Gameplay.Interactions.InteractionInstance CurrentInteraction;public object Held;public object GetContainedObject(ContainmentSlots slot){return Held;}public bool HasExitReason(Sims3.Gameplay.Interactions.ExitReason exit){return Cancelled;}}
}
namespace Sims3.Gameplay.Objects.ElanvrBusiness
{
 public sealed class BusinessAnimationProp
 {public bool HasBeenDestroyed;public object Parent;public int Destroyed;public bool ParentToSlot(Sims3.Gameplay.Actors.Sim actor,Sims3.Gameplay.Actors.Sim.ContainmentSlots slot){if(Elanvr.OpenForBusiness.RemoteNative.ParentHook!=null)Elanvr.OpenForBusiness.RemoteNative.ParentHook();if(!Elanvr.OpenForBusiness.RemoteNative.ParentOK)return false;Parent=actor;return true;}public void SetHiddenFlags(Sims3.SimIFace.HiddenFlags flags){}public void UnParent(){if(Elanvr.OpenForBusiness.RemoteNative.UnparentFail)throw new InvalidOperationException("unparent fault");Parent=null;}public void Destroy(){HasBeenDestroyed=true;Destroyed++;Parent=null;}}
}
namespace Sims3.SimIFace.SACS
{
 public enum DriverRequestFlags{kRequestEmulateEdith}
 public sealed class StateMachineClient
 {
  public bool UseActorBridgeOrigins;public int Requests,Resets,Disposals;public string Graph;public Sims3.Gameplay.Actors.Sim Sim;
  public static StateMachineClient Acquire(object sim,string graph){var d=new StateMachineClient{Graph=graph,Sim=sim as Sims3.Gameplay.Actors.Sim};Elanvr.OpenForBusiness.RemoteNative.Drivers.Add(d);if(Elanvr.OpenForBusiness.RemoteNative.AcquireHook!=null)Elanvr.OpenForBusiness.RemoteNative.AcquireHook();return d;}
  public void SetActor(string name,object actor){}public void EnterState(string actor,string state){if(Elanvr.OpenForBusiness.RemoteNative.EnterHook!=null)Elanvr.OpenForBusiness.RemoteNative.EnterHook();}
  public void RequestState(bool sync,string actor,string phase,DriverRequestFlags flags,int timeout){Requests++;if(Elanvr.OpenForBusiness.RemoteNative.BindBridge)Sim.BridgeOrigin=new Sims3.SimIFace.BridgeOrigin{Owner=this};if(Elanvr.OpenForBusiness.RemoteNative.RequestHook!=null)Elanvr.OpenForBusiness.RemoteNative.RequestHook();}
  public void FlushEventQueue(){}public void Reset(){Resets++;if(Elanvr.OpenForBusiness.RemoteNative.ResetFail)throw new InvalidOperationException("reset fault");}public void Dispose(){Disposals++;if(Elanvr.OpenForBusiness.RemoteNative.DisposeFail)throw new InvalidOperationException("dispose fault");}
 }
}
namespace Sims3.Gameplay
{
 public static class GlobalFunctions{public static Sims3.Gameplay.Objects.ElanvrBusiness.BusinessAnimationProp CreateObjectOutOfWorld(string name,Sims3.SimIFace.ProductVersion version){var p=new Sims3.Gameplay.Objects.ElanvrBusiness.BusinessAnimationProp();Elanvr.OpenForBusiness.RemoteNative.Props.Add(p);if(Elanvr.OpenForBusiness.RemoteNative.FactoryHook!=null)Elanvr.OpenForBusiness.RemoteNative.FactoryHook();return p;}}
}
namespace Elanvr.OpenForBusiness
{
 public static class Bootstrap{public static bool Ready=true;public static int Generation=1;}
 public static class ModRemoval{public static bool InProgress;}
 public static class BusinessAnimationHandoff{public static bool Idle(Sims3.Gameplay.Actors.Sim actor,int generation){if(RemoteNative.IdleHook!=null)RemoteNative.IdleHook();return true;}public static bool Exit(Sims3.Gameplay.Actors.Sim actor,Sims3.SimIFace.SACS.StateMachineClient d,int generation){if(RemoteNative.ExitHook!=null)RemoteNative.ExitHook();return true;}}
 public static class ClothingAnimationHandoff{public static void Forget(Sims3.Gameplay.Actors.Sim actor,Sims3.SimIFace.SACS.StateMachineClient driver){if(actor!=null&&!actor.HasBeenDestroyed&&actor.BridgeOrigin!=null&&actor.BridgeOrigin.IsOnStateMachine(driver))actor.BridgeOrigin=null;}}
 public static class RemoteNative{public static Action FactoryHook,ParentHook,AcquireHook,EnterHook,RequestHook,IdleHook,ExitHook;public static bool ParentOK=true,ResetFail,DisposeFail,UnparentFail,BindBridge;public static List<Sims3.SimIFace.SACS.StateMachineClient> Drivers=new List<Sims3.SimIFace.SACS.StateMachineClient>();public static List<Sims3.Gameplay.Objects.ElanvrBusiness.BusinessAnimationProp> Props=new List<Sims3.Gameplay.Objects.ElanvrBusiness.BusinessAnimationProp>();}
}
