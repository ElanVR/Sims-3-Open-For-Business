using Sims3.Gameplay.Actors;
using Sims3.SimIFace;
using Sims3.SimIFace.SACS;

namespace Elanvr.OpenForBusiness
{
 // Native StandingPosture.Idle consumes BridgeOrigin and bridges the outgoing
 // scene to standing_idle. Do this while the scene driver is still alive,
 // on its normal yielding path, never from Dispose/a shutdown callback.
 public static class RestaurantAnimationBridge
 {
  public static bool Exit(Sim actor,StateMachineClient driver,int generation)
  {
   if(driver==null||!Bootstrap.Ready||generation!=Bootstrap.Generation||actor==null||actor.HasBeenDestroyed)return false;
   Bootstrap.Trace("ANIM_HANDOFF_BEGIN; graph="+driver.Name+"; actor="+actor.ObjectId);
   if(actor.Posture!=actor.Standing||actor.Standing==null||actor.Standing.CurrentStateMachine==null||actor.HasExitReason(ExitReason.UserCanceled|ExitReason.CanceledByScript|ExitReason.RouteFailed|ExitReason.InterruptionRequested)){
    // Seated/carrying actors keep their own posture. In particular, never
    // call SittingPosture.Idle (unbounded native wait) or stop all animation.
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
    Bootstrap.Trace("ANIM_HANDOFF_END; mode=standing; graph="+driver.Name+"; actor="+actor.ObjectId);return true;
   }finally{
    // A failed native request must not leave an origin pointing at the
    // driver which the owning scene is about to dispose.
    if(actor.BridgeOrigin==origin)actor.BridgeOrigin=null;
   }
  }
 }
}
