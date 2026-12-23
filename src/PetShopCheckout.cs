using System.Collections.Generic;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.CAS;
using Sims3.Gameplay.Objects.ElanvrBusiness;
namespace Elanvr.OpenForBusiness
{
 // Capacity reservations include every unpaid cart and every resident's
 // already-paid pending adoption, not only the currently dispatched basket.
 public static class PetShopCheckout
 {
  public static int Pending(Household household)
  {
   if(household==null)return 0;int count=0;
   if(Registry.Data.PetPurchases!=null)foreach(PetPurchaseData p in Registry.Data.PetPurchases)if(!p.Done&&!p.Refunded&&p.NeedsConfirmation&&p.BuyerHouseholdId==household.HouseholdId&&(p.Animal==null||!p.Animal.Committed))count++;
   List<PetSaleToken> seen=new List<PetSaleToken>();
   foreach(BusinessSession session in Market.Sessions)foreach(VisitData visit in session.Customers)if(!visit.Completed&&visit.BasketItems!=null)foreach(BasketItem item in visit.BasketItems){PetSaleToken token=item==null?null:item.Object as PetSaleToken;if(item!=null&&!item.Paid&&!item.Returned&&token!=null&&!token.HasBeenDestroyed&&!token.Paid&&token.Purchase!=null&&token.Purchase.NeedsConfirmation&&token.Purchase.BuyerHouseholdId==household.HouseholdId&&!seen.Contains(token)){seen.Add(token);count++;}}
   return count;
  }
  public static bool Validate(List<BasketItem> items,Sim buyer)
  {
   foreach(BasketItem item in items){PetSaleToken token=item==null?null:item.Object as PetSaleToken;if(token==null)continue;
    PetPurchaseData p=token.Purchase;
    if(buyer==null||buyer.Household==null||p==null||token.Paid||p.Price!=item.Price||p.BuyerId!=buyer.SimDescription.SimDescriptionId||p.BuyerHouseholdId!=buyer.Household.HouseholdId)return false;
    if(p.NeedsConfirmation&&!PetOwnership.CanAccept(buyer.Household,p.Species,System.Math.Max(0,Pending(buyer.Household)-1)))return false;
   }
   return true;
  }
 }
}
