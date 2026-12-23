using Sims3.Gameplay.Actors;
using Sims3.SimIFace;
using Sims3.SimIFace.SACS;

namespace Elanvr.OpenForBusiness
{
 // Native StandingPosture.Idle consumes BridgeOrigin and bridges the outgoing
 // scene to standing_idle. Do this while the scene driver is still alive,
 // on its normal yielding path, never from Dispose/a shutdown callback.
 // 0.36.15: seated diners take the same native path into the chair's own
 // sitting idle (SittingPosture.Idle, exactly what Sim.LoopIdle calls).
 // Before, the seated scene ended in its empty Exit state and Dispose reset
 // the driver, so nothing animated the diner until the next scene: in game
 // 5-6 s of bind pose (T-pose) after the menu and after the water glass.
 public static class RestaurantAnimationBridge
 {
  public static bool Exit(Sim actor,StateMachineClient driver,int generation)
  {
   if(driver==null||!Bootstrap.Ready||generation!=Bootstrap.Generation||actor==null||actor.HasBeenDestroyed)return false;
   Bootstrap.Trace("ANIM_HANDOFF_BEGIN; graph="+driver.Name+"; actor="+actor.ObjectId);
   global::Sims3.Gameplay.ActorSystems.SittingPosture seat=actor.Posture as global::Sims3.Gameplay.ActorSystems.SittingPosture;
   bool standing=actor.Standing!=null&&actor.Standing==actor.Posture&&actor.Standing!=null&&actor.Standing.CurrentStateMachine!=null;
   bool sitting=seat!=null&&seat.CurrentStateMachine!=null&&seat.Container is Sims3.Gameplay.Abstracts.GameObject&&!seat.Container.HasBeenDestroyed;
   if(!(standing||sitting)||actor.HasExitReason(ExitReason.UserCanceled|ExitReason.CanceledByScript|ExitReason.RouteFailed|ExitReason.InterruptionRequested)){
    // Carrying or cancelled actors keep their own posture: never stop all
    // animation, and never wait on a posture idle while being cancelled.
    driver.RequestState(true,"x","Exit");bool current=Bootstrap.Ready&&generation==Bootstrap.Generation;
    Bootstrap.Trace("ANIM_HANDOFF_END; mode=posture_preserved; graph="+driver.Name+"; actor="+actor.ObjectId+"; current="+current);return current;
   }
   var posture=actor.Posture;
   BridgeOrigin origin=new BridgeOrigin(driver,"x",DriverRequestFlags.kRequestEmulateEdith,"Exit");
   actor.BridgeOrigin=origin;
   try{
    BridgeOrigin idle=posture.Idle();
    if(!Bootstrap.Ready||generation!=Bootstrap.Generation||actor.HasBeenDestroyed||actor.Posture!=posture)return false;
    actor.SetPostureIdleBridgeOrigin(idle);
    Bootstrap.Trace("ANIM_HANDOFF_END; mode="+(sitting?"seated_idle":"standing")+"; graph="+driver.Name+"; actor="+actor.ObjectId);return true;
   }finally{
    // A failed native request must not leave an origin pointing at the
    // driver which the owning scene is about to dispose.
    if(actor.BridgeOrigin==origin)actor.BridgeOrigin=null;
   }
  }
 }
}
