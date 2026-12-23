using Sims3.Gameplay.Actors;
using Sims3.Gameplay.Objects.ElanvrBusiness;
using Sims3.SimIFace;
namespace Elanvr.OpenForBusiness
{
 internal static class WorkbenchAccess
 {
  internal static bool Route(Sim actor,OFBWorkbench station,bool collecting)
  {
   if(actor==null||station==null||station.HasBeenDestroyed)return false;
   // Only manufacturing/resuming needs the exact work slot. A finished item
   // can be collected from a reachable point beside its containing station.
   if(!collecting)return actor.RouteToSlotAndCheckInUse(station,Slot.RoutingSlot_0);
   if(station.InUse||!actor.RouteToObjectRadialRange(station,1,2)||station.InUse)return false;
   return actor.RouteTurnToFace(station.Position);
  }
 }
}
