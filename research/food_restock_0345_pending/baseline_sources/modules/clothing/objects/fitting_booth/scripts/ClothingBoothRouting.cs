using System;
using Sims3.Gameplay.Actors;using Sims3.Gameplay.Objects.ElanvrBusiness;using Sims3.SimIFace;using Sims3.SimIFace.RouteDestinations;
namespace Elanvr.OpenForBusiness
{
 public static class ClothingBoothRouting
 {
  // Both original TS2 approach slots are the SAME point. A second visitor
  // waits beside the entrance until the first is hidden inside the booth.
  public static Vector3 StagingPoint(Vector3 entrance,Vector3 forward)
  {float length=(float)Math.Sqrt(forward.x*forward.x+forward.z*forward.z);if(length<.01f)forward=new Vector3(0,0,1);else forward=new Vector3(forward.x/length,0,forward.z/length);return entrance+new Vector3(forward.z*.8f,0,-forward.x*.8f);}
  public static Vector3 EntryFacing(FittingBooth booth)
  {
   Vector3 forward=booth.GetForwardOfSlot(Slot.RoutingSlot_0),inward=booth.Position-booth.GetSlotPosition(Slot.RoutingSlot_0);forward.y=0;inward.y=0;
   float length=forward.Length();if(length<.01f){length=inward.Length();return length<.01f?booth.ForwardVector:new Vector3(inward.x/length,0,inward.z/length);}
   forward=new Vector3(forward.x/length,0,forward.z/length);
   // The corrected model, RIG alias and RSLT share the native front.
   // Respect their heading instead of reversing a completed native route.
   return forward;
  }
  public static bool Front(Sim actor,FittingBooth booth,Sim ignore)
  {
   if(actor==null||booth==null||booth.HasBeenDestroyed||actor.LotCurrent!=booth.LotCurrent)return false;
   Route route=actor.CreateRoute();if(ignore!=null)route.AddObjectToIgnoreForRoute(ignore.ObjectId);route.PlanToSlot(booth,Slot.RoutingSlot_0);
   RoutePlanResult plan=route.PlanResult;ClothingDiagnostics.Record("route","front plan="+plan+"; blocker="+plan.mBlockerObjectId+"; slot="+booth.GetSlotPosition(Slot.RoutingSlot_0),actor,booth);
   if(!plan.Succeeded())return false;bool success=actor.DoRoute(route);Vector3 before=actor.ForwardVector;ClothingDiagnostics.Record("route","front result="+success+"; facingBefore="+before+"; entryFacing="+actor.ForwardVector,actor,booth);return success;
  }
  public static bool Stage(Sim actor,FittingBooth booth,Sim ignore)
  {
   if(actor==null||booth==null||booth.HasBeenDestroyed||actor.LotCurrent!=booth.LotCurrent)return false;
   Vector3 front=booth.GetSlotPosition(Slot.RoutingSlot_0),forward=EntryFacing(booth);
   Route route=actor.CreateRoute();if(ignore!=null)route.AddObjectToIgnoreForRoute(ignore.ObjectId);
   PointDestination destination=new PointDestination();destination.mPoint=StagingPoint(front,forward);destination.mFacingDirection=forward;route.AddDestination(destination);RoutePlanResult plan=route.Plan();
   ClothingDiagnostics.Record("route","stage plan="+plan+"; blocker="+plan.mBlockerObjectId,actor,booth);if(!plan.Succeeded())return false;return actor.DoRoute(route);
  }
 }
}
