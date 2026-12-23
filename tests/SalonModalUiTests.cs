using System;using Elanvr.OpenForBusiness;using Sims3.UI;using Sims3.Gameplay.Actors;using Sims3.Gameplay.CAS;using Sims3.SimIFace;using Sims3.SimIFace.CAS;
class SalonModalUiTests
{
 static int Checks;static void Check(bool v,string text){if(!v)throw new Exception(text);Checks++;}
 static Sim Setup(){Store.Items.Clear();Bootstrap.Ready=true;Bootstrap.Generation=1;CASChangeReporter.Instance.CasCancelled=false;Sims3.Gameplay.GameStates.NextInWorldStateId=Sims3.Gameplay.InWorldState.SubState.LiveMode;Data data=new Data();data.Parts.Add(new CASPart(new ResourceKey(1),BodyTypes.Hair));data.Parts.Add(new CASPart(new ResourceKey(4),BodyTypes.FullBody));data.Presets[new ResourceKey(1)]="original";data.Presets[new ResourceKey(4)]="clothes";Sim s=new Sim{SimDescription=new SimDescription(),CurrentOutfitCategory=OutfitCategories.Everyday};s.SimDescription.Household=new Sims3.Gameplay.Core.Household();s.SimDescription.AddOutfit(Store.Create(data),OutfitCategories.Everyday,0);return s;}
 static void Press(ModalDialog d,uint id){d.PointerPress(id);}
 static void Main(){
  Sim sim=Setup();ResourceKey original=sim.CurrentOutfit.Key;
  ModalDialog.Script=delegate(ModalDialog d){
   Check(ModalDialog.OpenedLayout=="Elanvr.OpenForBusiness.SalonAppearance","Ported layout loaded");
   Check(((Button)d.Control(0x40)).Selected,"Hair tab initially active");
   Press(d,0x100);Press(d,0x82);Check(((Button)d.Control(0x82)).Selected,"Hair color active");Check(!sim.SimDescription.HairColors[0].UseDye,"Preview dye never mutates customer colors");
   for(uint tab=1;tab<7;tab++){Press(d,0x40+tab);Check(((Button)d.Control(0x40+tab)).Selected,"Active tab persists");Check(!d.Control(0x90).Visible,"Hair color icon hidden in other categories");Press(d,0x100);if(tab==1||tab==5){Press(d,0x30);Press(d,0x100);}}
   Check(sim.CurrentOutfit.Key==original,"Selections edit temporary outfit only");
   d.OnTriggerOk();Check(d.RootGone,"Native close disposes root before returning from modal");
  };
  using(SalonAppearance.Selection selection=SalonAppearanceDialog.Show(sim)){
   Check(selection!=null&&selection.Outfit.IsValid,"Accepted outfit survives native disposal order");bool hair=false,glasses=false;foreach(CASPart p in selection.Outfit.Parts){hair|=p.BodyType==BodyTypes.Hair&&p.Key!=new ResourceKey(1);glasses|=p.BodyType==BodyTypes.Glasses;}Check(hair&&glasses,"Hair and glasses choices retained");Check(selection.Outfit.GetPartPreset(new ResourceKey(4))=="clothes","Clothing remains unchanged");}
  Check(Store.Items.Count==1&&UIImage.Live==0,"Modal temporary outfits and thumbnails fully released");
  Check(Sims3.Gameplay.GameStates.NextInWorldStateId==Sims3.Gameplay.InWorldState.SubState.LiveMode,"No CAS transition");
  sim=Setup();ModalDialog.Script=delegate(ModalDialog d){Press(d,0x100);d.OnTriggerCancel();};Check(SalonAppearanceDialog.Show(sim)==null&&Store.Items.Count==1,"Cancel releases temporary choices");
  sim=Setup();ModalDialog.Script=delegate(ModalDialog d){Press(d,0x100);Bootstrap.Generation++;d.OnTriggerOk();};Check(SalonAppearanceDialog.Show(sim)==null,"Stale world cannot accept appearance");
  sim=Setup();ModalDialog.Script=delegate(ModalDialog d){Press(d,0x100);Press(d,0x31);d.OnTriggerOk();};using(SalonAppearance.Selection selection=SalonAppearanceDialog.Show(sim)){bool hair=false;foreach(CASPart p in selection.Outfit.Parts)hair|=p.BodyType==BodyTypes.Hair;Check(!hair,"Remove applies to selected body category");}
  sim=Setup();original=sim.CurrentOutfit.Key;ModalDialog.Script=delegate(ModalDialog d){Press(d,0x100);d.OnTriggerOk();};using(SalonAppearance.AppearanceChange change=SalonAppearance.Begin(sim,true,false)){Check(change.Accepted&&change.Changed,"Real modal output enters production appearance transaction");change.Commit();}Check(sim.CurrentOutfit.Key!=original&&Store.Items.Count==1,"Committed modal change retained without temporary cache leak");
  sim=Setup();original=sim.CurrentOutfit.Key;ModalDialog.Script=delegate(ModalDialog d){Press(d,0x100);d.OnTriggerCancel();};using(SalonAppearance.AppearanceChange change=SalonAppearance.Begin(sim,true,false)){Check(change.Accepted&&!change.Changed,"Real modal cancel completes service without applying preview");change.Commit();}Check(sim.CurrentOutfit.Key==original&&Store.Items.Count==1,"Canceled modal preserves original appearance");
  sim=Setup();ModalDialog.EnableModalDialogs=false;bool cancelled=true;
  Check(SalonAppearanceDialog.Show(sim,out cancelled)==null&&!cancelled,"Unavailable native modal is not a user cancellation");ModalDialog.EnableModalDialogs=true;
  sim=Setup();ModalDialog.Script=delegate(ModalDialog d){d.OnTriggerCancel();};Check(SalonAppearanceDialog.Show(sim,out cancelled)==null&&cancelled,"Explicit native cancel is distinguished from unavailable UI");
  sim=Setup();ModalDialog.Script=delegate(ModalDialog d){Bootstrap.Generation++;d.OnTriggerCancel();};Check(SalonAppearanceDialog.Show(sim,out cancelled)==null&&!cancelled,"Stale world cancel cannot complete service");
  Console.WriteLine(Checks+" salon modal checks PASS; actual XML, selection and native close order; renderer doubled");
 }
}
