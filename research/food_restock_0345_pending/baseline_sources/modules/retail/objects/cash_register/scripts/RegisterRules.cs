using System;
using System.Collections.Generic;
namespace Elanvr.OpenForBusiness
{
 public interface ICheckoutTicket
 {ulong CustomerId{get;}double Joined{get;}bool Waiting{get;}bool Dispatched{get;}bool Done{get;}ulong CashierId{get;}ulong TillId{get;}}
 public static class RegisterRules
 {
  // Original EP3 register semiglobal 7FDE81DC, BCON 2004. TS2's animation
  // ticks are mapped to simulator minutes; this preserves the speed ratios.
  public static readonly int[] OriginalBadgeTicks={500,350,200,100};
  public static double CheckoutMinutes(int badge,int items){return OriginalBadgeTicks[Math.Max(0,Math.Min(3,badge))]/100.0*Math.Max(1,items);}
  public static bool Before(double time,ulong id,double otherTime,ulong otherId){return time<otherTime||(time==otherTime&&id<otherId);}
  public static bool CanDispatch<T>(T current,IEnumerable<T> queue,ulong cashier,ulong register)where T:class,ICheckoutTicket
  {
   if(current==null||!current.Waiting||current.Dispatched||current.Done||cashier==0||register==0)return false;
   foreach(T other in queue){if(other==null||other==current||other.Done||!other.Waiting)continue;
    if(other.Dispatched){if(other.CashierId==cashier||other.TillId==register)return false;}
    else if((other.TillId==0||other.TillId==register)&&Before(other.Joined,other.CustomerId,current.Joined,current.CustomerId))return false;
   }return true;
  }
 }
}
