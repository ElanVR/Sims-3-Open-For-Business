using System;
using Elanvr.OpenForBusiness;
using Sims3.Gameplay;
using Sims3.Gameplay.Abstracts;
using Sims3.Gameplay.Objects.ElanvrBusiness;
using Sims3.SimIFace;

namespace Sims3.Gameplay.Core
{
 // Native ProgressMeter owns the Sim binding and interaction cleanup. Its
 // Dispose also removes our glyph when TS3 ends/cancels that interaction.
 public sealed class ElanvrBusinessDecisionMeter:ProgressMeter
 {
  private PurchaseInterestGlyph mGlyph;private bool mGlyphAttempted;
  public void EnsureGlyph()
  {
   if(HasBeenDestroyed||mGlyphAttempted)return;mGlyphAttempted=true;
   try{
    GameObject created=GlobalFunctions.CreateObjectOutOfWorld("ElanvrOFBPurchaseGlyph",ProductVersion.BaseGame) as GameObject;mGlyph=created as PurchaseInterestGlyph;
    if(mGlyph==null){string actual=created==null?"null":created.GetType().FullName;if(created!=null&&!created.HasBeenDestroyed)created.Destroy();throw new InvalidOperationException("No se pudo crear el simoleón de interés de compra; factory="+actual);}
    PurchaseInterestDiagnostics.GlyphCreated++;
    mGlyph.SetHiddenFlags(HiddenFlags.Everything);mGlyph.AddToWorld();
    // FXJoint_0 is an effect slot, not a containment slot. ParentToSlot
    // occupies slots and forces the bind pose; use the live nonoccupying API.
    TransformParentingReturnCode result=Slots.AttachToSlot(mGlyph.ObjectId,ObjectId,(uint)Slot.FXJoint_0,false,false);
    PurchaseInterestDiagnostics.Anchor(result.ToString());
    if(!Slots.IsSuccess(result))throw new InvalidOperationException("No se pudo anclar el simoleón a la barra de interés; result="+result);
    PurchaseInterestDiagnostics.GlyphAnchored++;mGlyph.SetHiddenFlags(HiddenFlags.Nothing);
   }catch(ResetException){RemoveGlyph();throw;}catch(Exception ex){PurchaseInterestDiagnostics.Failure(ex.Message);RemoveGlyph();Bootstrap.Error("PurchaseInterest.Glyph",ex);}
  }
  private void RemoveGlyph()
  {
   PurchaseInterestGlyph glyph=mGlyph;mGlyph=null;if(glyph==null||glyph.HasBeenDestroyed)return;
   try{if(glyph.Parent!=null)glyph.UnParent();}finally{glyph.Destroy();}
  }
  public override void Dispose(){try{RemoveGlyph();}finally{base.Dispose();}}
 }
}
namespace Sims3.Gameplay.Objects.ElanvrBusiness
{
 public sealed class PurchaseInterestGlyph:GameObject
 {
  public override void OnStartup()
  {
   base.OnStartup();foreach(uint footprint in GetFootprintNameHashes())DisableFootprint(footprint);Sims3.SimIFace.Objects.EnableDropShadow(ObjectId,false);
   // Transform controller preserves live FX attachment. Rotation is performed
   // by the native Plumbob material, independently of the meter's SACS.
   Animation.CreateTransformController(ObjectId);
  }
  public override string GetLocalizedName(){return global::Elanvr.OpenForBusiness.OFBLocalization.Text("Interés de compra");}
 }
}
