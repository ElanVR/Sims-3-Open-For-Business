using System;using Elanvr.OpenForBusiness;using Sims3.UI;using Sims3.SimIFace.CAS;
class ClothingPreviewDialogTests
{
 static int checks;static void Check(bool b,string s){if(!b)throw new Exception(s);checks++;}
 static void Click(ModalDialog d,uint id){d.PointerPress(id);}
 static void Main(){
  var actor=ClothingUiFlowTests.Setup();ModalDialog.Script=delegate(ModalDialog d){Check(ClothingSimPreview.LastOutfit!=null,"style initializes native viewer with complete outfit");Click(d,0x200);Check(ClothingSimPreview.LastOutfit!=null&&ClothingSimPreview.LastOutfit.Uncached==0,"style viewer receives selected complete outfit");Click(d,1);};
  var line=ClothingCollectionDialog.Choose(actor,actor.SimDescription,ClothingCategory.Everyday,false);Check(line!=null&&line.Outfit==ClothingSimPreview.LastOutfit&&line.Outfit.Uncached==0,"accepted style preserves the same exact composed outfit");ClothingOutfits.Release(line);
  actor=ClothingUiFlowTests.Setup();int funds=actor.Household.FamilyFunds,previous=ClothingSimPreview.Catalogs;ModalDialog.Script=delegate(ModalDialog d){Check(ClothingSimPreview.Catalogs>previous,"buy initializes catalog 3D viewer");Click(d,0x41);Click(d,0x43);Check((ClothingSimPreview.LastFlags&CASAgeGenderFlags.Child)!=0&&(ClothingSimPreview.LastFlags&CASAgeGenderFlags.Male)!=0,"foreign age and gender reach mannequin controller");Click(d,0x200);Click(d,0x32);Click(d,0x31);Click(d,0x100);Check((ClothingSimPreview.LastFlags&CASAgeGenderFlags.Child)!=0,"cart item selection updates its own preview category");Click(d,1);};
  var parcel=new Sims3.Gameplay.Objects.ElanvrBusiness.ClothingParcel{Outfits=new System.Collections.Generic.List<ClothingOutfitLine>()};Check(ClothingCollectionDialog.ChoosePurchase(actor,actor.SimDescription,parcel,3,1000,200,false)&&parcel.Quantity==1,"3D preview preserves purchase result");Check(actor.Household.FamilyFunds==funds,"preview cannot charge customer");
  Console.WriteLine(checks+" clothing dialog/3D-controller integration assertions PASS; native viewer isolated by boundary");
 }
}
