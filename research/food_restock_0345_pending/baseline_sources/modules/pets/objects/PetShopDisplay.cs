using System;
using Sims3.Gameplay.Abstracts;
using Sims3.Gameplay.Actors;
using Sims3.SimIFace;
using Sims3.SimIFace.CAS;
using OFB=Elanvr.OpenForBusiness;
namespace Sims3.Gameplay.Objects.ElanvrBusiness
{
 [Persistable]public class PetShopDisplay:GameObject
 {
  public OFB.PetOwnershipData Animal;
  public ulong AnimalDisplayOwner;
  public string BreedOutfitName,BreedName;
  public CASAgeGenderFlags PreferredSpecies;
  public CASAgeGenderFlags DisplayGender=CASAgeGenderFlags.Male;
  public bool Stocked;
  public bool NotForSale=true;
  public int SaleStateVersion;
  [Persistable(false)]public ulong ReservedBy;
  public virtual CASAgeGenderFlags Species{get{return CASAgeGenderFlags.Cat;}}
  public bool Ready{get{return Stocked&&OFB.PetOwnership.IsHeld(Animal)&&!HasBeenDestroyed&&InWorld;}}
  public override void OnStartup(){base.OnStartup();ReservedBy=0;Sims3.SimIFace.Objects.EnableDropShadow(ObjectId,false);OFB.Bootstrap.Defer(delegate{if(!HasBeenDestroyed)OFB.PetShop.Bind(this);});}
  public override void Dispose(){try{if(AnimalDisplayOwner==ObjectId.Value)OFB.PetOwnership.Discard(Animal);Animal=null;}finally{base.Dispose();}}
 }
 [Persistable]public sealed class PetShopCatDisplay:PetShopDisplay{}
 [Persistable]public sealed class PetShopDogDisplay:PetShopDisplay{public override CASAgeGenderFlags Species{get{return CASAgeGenderFlags.Dog;}}}
 [Persistable]public sealed class PetSaleToken:GameObject
 {
  public OFB.PetPurchaseData Purchase;
  public bool Paid;
  public bool ReturnRestored,ReturnCredited,ReturnRecorded;
  public override string GetLocalizedName(){return OFB.OFBLocalization.Text("Compra de mascota");}
  public override void OnStartup(){base.OnStartup();Sims3.SimIFace.Objects.EnableDropShadow(ObjectId,false);}
 }
}
