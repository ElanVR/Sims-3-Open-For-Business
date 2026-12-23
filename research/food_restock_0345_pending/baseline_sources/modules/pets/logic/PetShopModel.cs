using System;
using Sims3.SimIFace;
using Sims3.SimIFace.CAS;
namespace Elanvr.OpenForBusiness
{
 [Persistable]public sealed class PetPurchaseData
 {
  public int World,Price;
  public ulong BuyerId,BuyerHouseholdId,SellerHouseholdId;
  public CASAgeGenderFlags Species,Gender=CASAgeGenderFlags.Male;
  public string OutfitName,BreedName,Name;
  public PetOwnershipData Animal;
  public Receipt Receipt=new Receipt();
  public bool NeedsConfirmation,Confirmed,Refunded,BuyerRefunded,SellerRefunded,Done,PublicSeller;
  [Persistable(false)]public bool Busy;
  [Persistable(false)]public double RetryAt;
 }
 public static class PetShopRules
 {
  // EP9 PetDisplay globals: public CAP value017A=399; private1001:2=200,
  // InitPrice2016 applies the existing business markup (normally15%).
  public const int PublicPrice=399,WholesaleValue=200,CatalogPrice=222,DefaultPricePercent=115;
  public static bool CanDirect(bool ready,bool open,bool available,bool selectable,bool owner,bool pending)
  {return ready&&open&&available&&selectable&&!owner&&!pending;}
 }
}
