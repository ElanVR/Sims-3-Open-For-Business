using System;using Elanvr.OpenForBusiness;using Sims3.UI;using Sims3.SimIFace.CAS;using Sims3.Gameplay.CAS;
class PreviewRecoveryTests0261
{
 static int checks;static void Check(bool b,string s){if(!b)throw new Exception(s);checks++;}
 static UIImage Preview(ModalDialog d){return ((ImageDrawable)((Window)d.Control(0x50)).Drawable).Image;}
 static void Main(){
  var actor=ClothingUiFlowTests.Setup();ulong selected=0;SimOutfit accepted=null;
  ModalDialog.Script=delegate(ModalDialog d){Check(Preview(d)!=null,"style opens with a preview");ulong initial=Preview(d).Key.Id;d.PointerPress(0x200);selected=Preview(d).Key.Id;Check(selected!=initial,"selection changes preview outfit");d.PointerPress(1);};
  var line=ClothingCollectionDialog.Choose(actor,actor.SimDescription,ClothingCategory.Everyday,false);accepted=line.Outfit;
  Check(accepted!=null&&accepted.Key.InstanceId==selected&&accepted.Uncached==0,"accept retains the exact outfit shown");Check(UIImage.Live==0,"closed style releases all images");ClothingOutfits.Release(line);
  actor=ClothingUiFlowTests.Setup();int funds=actor.Household.FamilyFunds;
  ModalDialog.Script=delegate(ModalDialog d){Check(Preview(d)!=null,"buy opens with recipient preview");d.PointerPress(0x41);d.PointerPress(0x43);d.PointerPress(0x200);Check(Preview(d)!=null&&(Preview(d).Key.Flags&(uint)CASAgeGenderFlags.Child)!=0,"foreign age filter displays garment without creating a Sim");d.PointerPress(0x32);Check(d.Control(6).Caption.StartsWith("1 "),"adding updates cart");d.PointerPress(0x31);d.PointerPress(0x100);d.PointerPress(1);};
  var parcel=new Sims3.Gameplay.Objects.ElanvrBusiness.ClothingParcel{Outfits=new System.Collections.Generic.List<ClothingOutfitLine>()};
  Check(ClothingCollectionDialog.ChoosePurchase(actor,actor.SimDescription,parcel,3,1000,200,false)&&parcel.Quantity==1,"purchase returns selected garment");Check(actor.Household.FamilyFunds==funds,"preview does not charge funds");Check(UIImage.Live==0,"purchase releases all images");
  actor=ClothingUiFlowTests.Setup();ModalDialog.Script=delegate(ModalDialog d){for(int n=0;n<12;n++)d.PointerPress(0x200);d.OnTriggerCancel();};
  Check(ClothingCollectionDialog.Choose(actor,actor.SimDescription,ClothingCategory.Everyday,false)==null,"rapid changes then cancel discard preview");Check(UIImage.Live==0,"rapid selection and cancel release images");
  Console.WriteLine(checks+" recovery assertions PASS; actual clothing dialogs with UI/CAS boundaries; native_game_executed=false");
 }
}
