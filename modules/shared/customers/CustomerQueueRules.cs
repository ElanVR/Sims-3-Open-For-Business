using System;
using System.Collections.Generic;
namespace Elanvr.OpenForBusiness
{
 public sealed class CustomerQueueCandidate
 {
  public ulong Id;public bool Staffed;public int Waiting;public double Distance;
 }
 public static class CustomerQueueRules
 {
  public static ulong Select(IList<CustomerQueueCandidate> registers,ulong current,ulong failed,double retryAfter,double now)
  {return Select(registers,current,failed,retryAfter,now,0);}
  // Attended first, then the least walking plus waiting: every customer ahead counts as eight tiles of way (0.40.18).
  // The register the player clicked always wins.
  public const double TilesPerCustomer=8;
  public static double Cost(CustomerQueueCandidate c){return c.Distance+TilesPerCustomer*c.Waiting;}
  public static ulong Select(IList<CustomerQueueCandidate> registers,ulong current,ulong failed,double retryAfter,double now,ulong wanted)
  {
   CustomerQueueCandidate best=null,keep=null;
   foreach(CustomerQueueCandidate candidate in registers){
    if(candidate.Id==failed&&now<retryAfter)continue;
    if(wanted!=0&&candidate.Id==wanted)return wanted;
    if(candidate.Id==current)keep=candidate;
    if(best==null||Better(candidate,best))best=candidate;
   }
   // Preserve FIFO instead of repeatedly changing to a shorter line.
   if(keep!=null&&(keep.Staffed||best==null||!best.Staffed))return keep.Id;
   return best==null?0:best.Id;
  }
  private static bool Better(CustomerQueueCandidate a,CustomerQueueCandidate b)
  {
   if(a.Staffed!=b.Staffed)return a.Staffed;
   double first=Cost(a),second=Cost(b);if(first!=second)return first<second;
   if(a.Waiting!=b.Waiting)return a.Waiting<b.Waiting;
   return a.Id<b.Id;
  }
 }
}
