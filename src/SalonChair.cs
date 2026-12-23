using System;
using Elanvr.OpenForBusiness;
using Sims3.Gameplay.Abstracts;
using Sims3.Gameplay.Actors;
using Sims3.SimIFace;

namespace Sims3.Gameplay.Objects.ElanvrBusiness
{
 [Persistable]public sealed class SalonChair:GameObject
 {
  public int ServicePrice=58;
  public bool OfferFreeMakeovers;
  public ulong AssignedStylist;
  [Persistable(false)]internal SalonCycle Cycle;
  public bool Available{get{return !HasBeenDestroyed&&InWorld&&!IsOnHandTool&&Cycle==null&&!InUse;}}
  public override void OnStartup(){base.OnStartup();if(Cycle==null)ClearUseList();Sims3.SimIFace.Objects.EnableDropShadow(ObjectId,false);SalonService.Bind(this);}
  public override bool HandToolAllowUserPickup(){return Cycle==null&&base.HandToolAllowUserPickup();}
  public override bool CanBeSold(){return Cycle==null&&base.CanBeSold();}
  public override string GetLocalizedName(){return global::Elanvr.OpenForBusiness.OFBLocalization.Text("Centro de maquillaje \"Patito feo\"");}
  public override void Dispose(){SalonCycle cycle=Cycle;if(cycle!=null)cycle.Release();base.Dispose();}
 }
}
