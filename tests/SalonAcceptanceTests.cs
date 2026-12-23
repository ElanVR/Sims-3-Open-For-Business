using System;
using Elanvr.OpenForBusiness;
using Sims3.UI;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.CAS;
using Sims3.SimIFace;
using Sims3.SimIFace.CAS;

class SalonAcceptanceTests
{
 static int Checks;
 static void Check(bool value,string message){Checks++;if(!value)throw new Exception(message);}
 static Sim Setup()
 {
  Store.Items.Clear();Store.CacheNames.Clear();Bootstrap.Errors=0;Bootstrap.Ready=true;Bootstrap.Generation=1;Registry.Data=new SalonLedger();
  Sim sim=new Sim{SimDescription=new SimDescription{SimDescriptionId=42},CurrentOutfitCategory=OutfitCategories.Everyday};
  sim.SimDescription.Household=new Sims3.Gameplay.Core.Household();
  Data data=new Data();data.Parts.Add(new CASPart(new ResourceKey(1),BodyTypes.Hair));data.Presets[new ResourceKey(1)]="original hair";
  data.Parts.Add(new CASPart(new ResourceKey(4),BodyTypes.FullBody));data.Presets[new ResourceKey(4)]="original clothing";
  sim.SimDescription.AddOutfit(Store.Create(data),OutfitCategories.Everyday,0);return sim;
 }
 static void Main()
 {
  Sim sim=Setup();ResourceKey original=sim.CurrentOutfit.Key;
  ModalDialog.Script=delegate(ModalDialog dialog){dialog.PointerPress(0x100);dialog.PointerPress(0x82);dialog.PointerPress(1);Check(dialog.RootGone,"Pointer accept disposes native root before returning");};
  using(SalonAppearance.Selection selection=SalonAppearanceDialog.Show(sim))
  {
   Check(selection!=null&&selection.Outfit.IsValid,"Pointer accept returns the selected outfit with the real cache-name helper");
   Check(selection.Outfit.GetPartPreset(new ResourceKey(4))=="original clothing","Snapshot preserves clothing");
   Check(selection.Outfit.GetPartPreset(new ResourceKey(201))=="catalog0","Snapshot preserves selected hair preset");
   SimDescription selectedColors=new SimDescription();selection.Hair.Apply(selectedColors);
   Check(selectedColors.HairColors[0].UseDye&&selectedColors.HairColors[0].Dye.ARGB==0xffd5b367,"Snapshot preserves selected hair dye after native disposal");
   Check(sim.CurrentOutfit.Key==original&&!sim.SimDescription.HairColors[0].UseDye,"Accepting selection does not prematurely mutate the customer");
  }
  Check(Bootstrap.Errors==0,"Pointer accept does not enter the editor-error branch");
  bool selectedCache=false;foreach(string name in Store.CacheNames)if(name.StartsWith("ElanvrOFB.Collection.SalonModalSelected.42."))selectedCache=true;
  Check(selectedCache,"Selected cache belongs to the real customer and has a unique serial");
  Check(Store.Items.Count==1&&UIImage.Live==0,"Selection disposal releases every temporary cache and thumbnail");

  sim=Setup();original=sim.CurrentOutfit.Key;
  ModalDialog.Script=delegate(ModalDialog dialog){dialog.PointerPress(0x100);dialog.PointerPress(0x82);dialog.PointerPress(1);};
  using(SalonAppearance.AppearanceChange change=SalonAppearance.Begin(sim,true,false))
  {Check(change.Accepted&&change.Changed,"Pointer-accepted UI reaches the complete appearance transaction");change.Commit();}
  Check(sim.CurrentOutfit.Key!=original,"Committed customer keeps the selected look");
  Check(sim.SimDescription.HairColors[0].UseDye&&sim.SimDescription.HairColors[0].Dye.ARGB==0xffd5b367,"Committed customer keeps the selected dye");
  Check(Store.Items.Count==1&&Bootstrap.Errors==0,"Committed selection leaves no temporary caches or errors");

  sim=Setup();original=sim.CurrentOutfit.Key;
  ModalDialog.Script=delegate(ModalDialog dialog){dialog.PointerPress(0x100);dialog.PointerPress(1);};
  using(SalonAppearance.AppearanceChange change=SalonAppearance.Begin(sim,true,false))
  {Check(change.Accepted&&change.Changed,"Accepted transaction is available before commit");}
  Check(sim.CurrentOutfit.Key==original&&Store.Items.Count==1,"Service failure after accept rolls back appearance and resources");

  sim=Setup();original=sim.CurrentOutfit.Key;
  ModalDialog.Script=delegate(ModalDialog dialog){dialog.PointerPress(0x100);dialog.PointerPress(2);};
  using(SalonAppearance.AppearanceChange change=SalonAppearance.Begin(sim,true,false))
  {Check(change.Accepted&&!change.Changed,"Pointer cancel completes with the original appearance");change.Commit();}
  Check(sim.CurrentOutfit.Key==original&&Store.Items.Count==1,"Pointer cancel preserves customer and releases previews");

  sim=Setup();ModalDialog.Script=delegate(ModalDialog dialog){Bootstrap.Generation++;dialog.OnTriggerOk();};
  bool cancelled;Check(SalonAppearanceDialog.Show(sim,out cancelled)==null&&!cancelled,"Stale world cannot accept or complete as a cancel");
  sim=Setup();ModalDialog.EnableModalDialogs=false;
  Check(SalonAppearanceDialog.Show(sim,out cancelled)==null&&!cancelled,"Unavailable modal remains an actual failure");ModalDialog.EnableModalDialogs=true;
  Console.WriteLine(Checks+" salon acceptance checks PASS; real cache naming and production modal/transaction; native renderer doubled");
 }
}
