using System;
using Sims3.Gameplay.Abstracts;
using Sims3.Gameplay.Core;
using Sims3.SimIFace;
using OFB=global::Elanvr.OpenForBusiness;
namespace Sims3.Gameplay.Objects.ElanvrBusiness
{
 [Persistable]
 public sealed class OpenClosedSign:GameObject
 {
  [Persistable(false)]private bool mStateApplied;
  [Persistable(false)]private bool mAppliedOpen;
  public override void OnStartup(){base.OnStartup();Sims3.SimIFace.Objects.EnableDropShadow(ObjectId,false);OFB.Bootstrap.Defer(delegate{if(!HasBeenDestroyed){OFB.Bootstrap.Bind(this);RefreshState(true);}});}
  public override string GetLocalizedName(){OFB.BusinessData b=OFB.Registry.At(LotCurrent);return global::Elanvr.OpenForBusiness.OFBLocalization.Text("Letrero \"Abierto/Cerrado\" de Guerra y Comercio{0}",(b==null?"":b.Open?global::Elanvr.OpenForBusiness.OFBLocalization.Text(" — Abierto"):global::Elanvr.OpenForBusiness.OFBLocalization.Text(" — Cerrado")));}
  public void RefreshState(bool force)
  {
   if(HasBeenDestroyed||!InWorld)return;
   OFB.BusinessData b=OFB.Registry.At(LotCurrent);bool open=b!=null&&b.Open;
   if(!force&&mStateApplied&&mAppliedOpen==open)return;
   // OBJK instantiation uses VPXY; ObjectSetModel expects the render MODL key.
   try{SetModel(new ResourceKey(open?5405248922074170353UL:872664978597528769UL,0x01661233,0x18000001));Sims3.SimIFace.Objects.EnableDropShadow(ObjectId,false);mAppliedOpen=open;mStateApplied=true;}
   catch(ResetException){throw;}catch(Exception ex){OFB.Bootstrap.Error("OpenClosedSignState",ex);}
  }
  public static void RefreshLot(Lot lot,bool force){if(lot==null)return;foreach(OpenClosedSign sign in lot.GetObjects<OpenClosedSign>())sign.RefreshState(force);}
 }
}
