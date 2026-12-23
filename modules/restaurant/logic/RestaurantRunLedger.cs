namespace Elanvr.OpenForBusiness
{
 // Pure classification: resolving a dining token is not evidence of payment.
 public static class RestaurantRunLedger
 {
  public static string Classify(bool receipt,bool served,bool eaten,bool cleared,bool released,bool nativePending,int cash,int deferred,bool dash,bool dropped)
  {
   if(nativePending)return "PENDING_CLEANUP";
   if(dash)return "DINE_AND_DASH";
   if(dropped)return "DROPPED_FOOD";
   if(deferred>0)return receipt&&released?"DEFERRED_INVOICE":"UNRESOLVED_INVOICE";
   if(!served||cash<=0)return "NO_CASH_PURCHASE";
   return receipt&&eaten&&cleared&&released?"PAID_AND_CLEAN":"INCOMPLETE";
  }
 }
}
