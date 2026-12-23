using Sims3.Gameplay.Actors;
using Sims3.Gameplay.Objects.ElanvrBusiness;
using Sims3.SimIFace;

namespace Elanvr.OpenForBusiness
{
 public static class ClothingAnimationHandoff
 {
  public static bool Exit(Sim actor,StateMachineClient driver,int generation)
  {
   if(!PrepareStanding(actor,generation)||!RestaurantAnimationBridge.Exit(actor,driver,generation))return false;
   PreserveGarmentCarry(actor);return true;
  }
  public static void Forget(Sim actor,StateMachineClient driver)
  {if(actor!=null&&!actor.HasBeenDestroyed&&driver!=null&&actor.BridgeOrigin!=null&&actor.BridgeOrigin.IsOnStateMachine(driver))actor.BridgeOrigin=null;}
  private static bool Current(Sim actor,int generation)
  {return Bootstrap.Ready&&generation==Bootstrap.Generation&&actor!=null&&!actor.HasBeenDestroyed&&!actor.HasExitReason(ExitReason.Canceled|ExitReason.InterruptionRequested);}
  private static bool PrepareStanding(Sim actor,int generation)
  {
   if(!Current(actor,generation))return false;
   if(actor.Posture!=actor.Standing||actor.Standing==null)return true;
   var posture=actor.Posture;
   // A model/outfit replacement or LOD change can leave the native standing
   // controller absent. Its Idle() then stops animation and returns null.
   // Prepare it through the game's own initializer before offering a bridge.
   if(actor.Standing.CurrentStateMachine==null){Sim.StandingPosture standing=actor.Standing as Sim.StandingPosture;if(standing==null)return false;standing.StartHighLODIdle();if(!Current(actor,generation)||actor.Posture!=posture)return false;ClothingDiagnostics.Record("handoff","native standing controller prepared",actor,null);}
   return actor.Standing.CurrentStateMachine!=null;
  }
  private static BridgeOrigin GarmentSafeOrigin(Sim actor,BridgeOrigin origin)
  {
   ClothingParcel parcel=actor.GetObjectInRightHand() as ClothingParcel;
   if(origin==null||actor.Posture!=actor.Standing||actor.Standing==null||!origin.IsOnStateMachine(actor.Standing.CurrentStateMachine)||parcel==null||parcel.Parent!=actor||actor.CarryStateMachine==null||actor.CarryStateMachine.Name!=parcel.CustomCarryGraphName)return origin;
   // StandingPosture.Idle returns UseInterrupt=true. RequestState promotes
   // that to kInterrupt on the successor (including locomotion), which can
   // interrupt the independent right-arm layer. Retain the original outgoing
   // flags, including InterruptThisMachineOnly, without that promotion.
   // The game still exits its standing graph; the garment mask stays live.
   return new BridgeOrigin(origin.StateMachineClient,"x",origin.GetRequestFlags(),"standing");
  }
  private static void PreserveGarmentCarry(Sim actor)
  {
   BridgeOrigin before=actor.BridgeOrigin,after=GarmentSafeOrigin(actor,before);
   if(after!=before){actor.SetPostureIdleBridgeOrigin(after);ClothingDiagnostics.Record("handoff","standing bridge preserves garment arm during locomotion",actor,null);}
  }
  public static bool Idle(Sim actor,int generation)
  {
   if(!PrepareStanding(actor,generation))return false;
   if(actor.Posture==actor.Standing){var posture=actor.Posture;BridgeOrigin origin=posture.Idle();if(!Current(actor,generation)||actor.Posture!=posture)return false;actor.SetPostureIdleBridgeOrigin(GarmentSafeOrigin(actor,origin));}
   return true;
  }
 }
}
