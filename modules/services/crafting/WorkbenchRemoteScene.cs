using System;
using Sims3.Gameplay;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.Interactions;
using Sims3.Gameplay.Objects.ElanvrBusiness;
using Sims3.SimIFace;
using Sims3.SimIFace.SACS;
namespace Elanvr.OpenForBusiness
{
 internal static class WorkbenchRemoteScene
 {
  private static bool Live(InteractionInstance action,Sim actor,int generation)
  {return Bootstrap.Ready&&!ModRemoval.InProgress&&generation==Bootstrap.Generation&&actor!=null&&!actor.HasBeenDestroyed&&actor.InWorld&&actor.CurrentInteraction==action&&!actor.HasExitReason(ExitReason.Default);}
  public static bool Play(InteractionInstance action,Sim actor)
  {
   BusinessAnimationProp remote=null;StateMachineClient driver=null;int generation=Bootstrap.Generation;
   try{
    if(!Live(action,actor,generation)||!actor.SimDescription.ChildOrAbove||actor.GetContainedObject(Sim.ContainmentSlots.LeftHand)!=null||!BusinessAnimationHandoff.Idle(actor,generation)||!Live(action,actor,generation))return false;
    remote=GlobalFunctions.CreateObjectOutOfWorld("OFB_WorkbenchRemote",ProductVersion.BaseGame)as BusinessAnimationProp;if(remote==null)return false;remote.SetHiddenFlags(HiddenFlags.Everything);
    if(!Live(action,actor,generation)||!remote.ParentToSlot(actor,Sim.ContainmentSlots.LeftHand)||!Live(action,actor,generation))return false;
    driver=StateMachineClient.Acquire(actor,actor.SimDescription.Child?"ElanvrOFB0350RemoteChild":"ElanvrOFB0350Remote");if(driver==null||!Live(action,actor,generation)||remote.HasBeenDestroyed||remote.Parent!=actor)return false;driver.UseActorBridgeOrigins=false;driver.SetActor("x",actor);driver.SetActor("remote",remote);driver.EnterState("x","Enter");if(!Live(action,actor,generation))return false;remote.SetHiddenFlags(HiddenFlags.Nothing);driver.RequestState(true,"x","Start",DriverRequestFlags.kRequestEmulateEdith,10);
    if(!Live(action,actor,generation)||remote.HasBeenDestroyed||remote.Parent!=actor)return false;driver.FlushEventQueue();
    remote.SetHiddenFlags(HiddenFlags.Everything);return BusinessAnimationHandoff.Exit(actor,driver,generation)&&Live(action,actor,generation);
   }finally{
    try{if(driver!=null){try{ClothingAnimationHandoff.Forget(actor,driver);}finally{try{driver.Reset();}finally{driver.Dispose();}}}}
    finally{if(remote!=null&&!remote.HasBeenDestroyed){try{if(remote.Parent!=null)remote.UnParent();}finally{if(!remote.HasBeenDestroyed)remote.Destroy();}}}
   }
  }
 }
}
