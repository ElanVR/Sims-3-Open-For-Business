using System;
using Sims3.Gameplay;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.Interactions;
using Sims3.Gameplay.Abstracts;
using Sims3.SimIFace;
namespace Elanvr.OpenForBusiness
{
 public static class BusinessSoloScene
 {
  public static string Height(Sim actor,GameObject obj){float height=obj==null?1:obj.Position.y-actor.Position.y;return height<.45f?"low":height>1.2f?"high":"med";}
  public static bool Play(InteractionInstance owner,Sim actor,string label)
  {
   int generation=Bootstrap.Generation;StateMachineClient driver=null;
   try{
    if(actor==null||actor.CurrentInteraction!=owner||!Bootstrap.Ready||!BusinessAnimationHandoff.Idle(actor,generation))return false;
    // Carry-aware clips preserve the original body while keeping the bag wrist
    // upright even when a full-body browse would otherwise animate that hand.
    driver=StateMachineClient.Acquire(actor,"ElanvrOFB0340"+label+(label.StartsWith("Browse",StringComparison.Ordinal)&&actor.Posture is ShoppingBagPosture?"Bag":"")+(actor.SimDescription.Child?"Child":"Adult"));if(driver==null)return false;
    driver.UseActorBridgeOrigins=false;
    driver.SetActor("x",actor);driver.EnterState("x","Enter");driver.RequestState(true,"x","Start");driver.FlushEventQueue();
    if(!Bootstrap.Ready||generation!=Bootstrap.Generation||actor.CurrentInteraction!=owner||actor.HasExitReason(ExitReason.Default))return false;
    return BusinessAnimationHandoff.Exit(actor,driver,generation);
   }finally{if(driver!=null){ClothingAnimationHandoff.Forget(actor,driver);try{driver.Reset();}catch(SacsErrorException ex){Bootstrap.Error("BusinessSoloScene.Reset",ex);}finally{driver.Dispose();}}}
  }
 }
}
