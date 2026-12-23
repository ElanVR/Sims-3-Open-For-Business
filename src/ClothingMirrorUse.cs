using System;
using Sims3.Gameplay.Abstracts;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.Interfaces;
using Sims3.SimIFace;

namespace Elanvr.OpenForBusiness
{
 [Persistable(false)]public sealed class ClothingMirrorUse:IDisposable
 {
  private readonly Sim mActor;private readonly GameObject mMirror;private bool mOwned;
  private ClothingMirrorUse(Sim actor,GameObject mirror){mActor=actor;mMirror=mirror;}
  public static ClothingMirrorUse Claim(Sim actor,GameObject mirror)
  {
   if(actor==null||mirror==null||!(mirror is IMirror)||mirror.HasBeenDestroyed||mirror.UseCount!=0)return null;
   ClothingMirrorUse lease=new ClothingMirrorUse(actor,mirror);mirror.AddToUseList(actor);lease.mOwned=true;
   ClothingDiagnostics.Record("mirror","reserved before route",actor,mirror);return lease;
  }
  public bool Route()
  {
   if(!mOwned||mMirror.HasBeenDestroyed)return false;
   // Mirror.Route enters Mirror.Line with the supplied interaction. A fitting
   // journey targets a rack/booth, so its native cleanup cannot leave that
   // mirror queue. Reserve the mirror directly and use its native front slot.
   bool reached=mActor.RouteToSlot(mMirror,Slots.Hash("RoutingSlot_0"));
   ClothingDiagnostics.Record("mirror","front result="+reached,mActor,mMirror);return reached;
  }
  public void Dispose()
  {if(!mOwned)return;mOwned=false;if(!mMirror.HasBeenDestroyed)mMirror.RemoveFromUseList(mActor);ClothingDiagnostics.Record("mirror","released",mActor,mMirror);}
 }
}
