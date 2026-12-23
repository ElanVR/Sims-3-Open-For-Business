using System;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.Objects.ElanvrBusiness;
using Sims3.SimIFace;
namespace Elanvr.OpenForBusiness
{
 // Native use-list ownership is acquired before any route/selector can yield.
 // Dispose only releases the entry created by this lease; it never yields.
 [Persistable(false)]public sealed class ClothingRackUse:IDisposable
 {
  private readonly Sim mActor;private readonly ClothingRack mRack;private bool mAdded,mDisposed;
  private ClothingRackUse(Sim actor,ClothingRack rack){mActor=actor;mRack=rack;}
  public static bool Available(Sim actor,ClothingRack rack)
  {
   if(!Bootstrap.Ready||actor==null||actor.HasBeenDestroyed||rack==null||rack.HasBeenDestroyed||BusinessTravel.LotOf(actor)==null||rack.LotCurrent!=BusinessTravel.LotOf(actor))return false;
   foreach(Sim user in rack.ActorsUsingMe)if(user!=actor)return false;return true;
  }
  public static ClothingRackUse Claim(Sim actor,ClothingRack rack)
  {
   if(!Available(actor,rack))return null;ClothingRackUse lease=new ClothingRackUse(actor,rack);
   if(!rack.ActorsUsingMe.Contains(actor)){rack.AddToUseList(actor);lease.mAdded=true;}
   ClothingDiagnostics.Record("rack","claimed before route",actor,rack);return lease;
  }
  public static ClothingRack Find(Sim actor,ClothingRack preferred,bool stocked)
  {
   if(actor==null||BusinessTravel.LotOf(actor)==null)return null;
   if(Available(actor,preferred)&&(!stocked||preferred.Quantity>0))return preferred;
   ClothingRack nearest=null;float distance=float.MaxValue;
   foreach(ClothingRack rack in BusinessTravel.LotOf(actor).GetObjects<ClothingRack>())if(Available(actor,rack)&&(!stocked||rack.Quantity>0)){float d=(rack.Position-actor.Position).Length();if(d<distance){nearest=rack;distance=d;}}
   return nearest;
  }
  public static bool Route(Sim actor,ClothingRack rack)
  {
   if(!Available(actor,rack))return false;
   // Original object clips pull the shirt towards route_*_s. The north slot
   // puts the body on the opposite side of its animated garment.
   Slot slot=actor.SimDescription.Child?Slot.RoutingSlot_3:Slot.RoutingSlot_1;
   if(!actor.RouteToSlot(rack,slot))return false;
   // The RSLT and its rig bone already face the animated garment. Native
   // routing must finish with that heading; do not snap the Sim afterwards.
   ClothingDiagnostics.Record("rack","routed to original south contact; slot="+slot+"; facing="+actor.ForwardVector+"; slotFacing="+rack.GetForwardOfSlot(slot),actor,rack);return true;
  }
  public void Dispose(){if(mDisposed)return;mDisposed=true;if(mAdded&&mRack!=null&&!mRack.HasBeenDestroyed){mAdded=false;mRack.RemoveFromUseList(mActor);}}
 }
}
