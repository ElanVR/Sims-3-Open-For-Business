using Sims3.Gameplay.Actors;
using Sims3.SimIFace;
namespace Elanvr.OpenForBusiness
{
 // Native SimCarryingObjectPosture.Idle delegates to Standing.Idle. Keep that
 // full-body idle alive beneath our isolated scenes and the right carry mask.
 // Seated and other unrelated postures retain their own controllers.
 public static class BusinessAnimationHandoff
 {
  public static bool Idle(Sim actor,int generation)
  {
   if(!Bootstrap.Ready||generation!=Bootstrap.Generation||actor==null||actor.HasBeenDestroyed)return false;
   // Keep the accepted garment/standing handoff unchanged; only the shopping
   // bag posture needs the additional native idle path introduced here.
   if(actor.Posture==actor.Standing)return ClothingAnimationHandoff.Idle(actor,generation);
   if(!(actor.Posture is ShoppingBagPosture))return true;
   var posture=actor.Posture;Sim.StandingPosture standing=actor.Standing as Sim.StandingPosture;if(standing==null)return false;
   if(standing.CurrentStateMachine==null)standing.StartHighLODIdle();
   if(!Bootstrap.Ready||generation!=Bootstrap.Generation||actor.Posture!=posture||standing.CurrentStateMachine==null)return false;
   BridgeOrigin origin=posture.Idle();
   if(!Bootstrap.Ready||generation!=Bootstrap.Generation||actor.HasBeenDestroyed||actor.Posture!=posture)return false;
   actor.SetPostureIdleBridgeOrigin(origin);
   Bootstrap.Trace("BUSINESS_BODY_IDLE; actor="+actor.ObjectId+"; bag="+(posture is ShoppingBagPosture));return true;
  }
  public static bool Exit(Sim actor,StateMachineClient driver,int generation)
  {
   // Prepare the underlying pose BEFORE stopping the isolated body layer.
   // Reset/Dispose remains non-yielding and only releases that layer.
   if(driver==null||!Idle(actor,generation))return false;
   driver.RequestState(true,"x","Exit");driver.FlushEventQueue();return Bootstrap.Ready&&generation==Bootstrap.Generation;
  }
 }
}
