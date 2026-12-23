using System;
using System.Collections.Generic;
namespace Elanvr.OpenForBusiness
{
 public sealed class CustomerQueueCandidate
 {
  public ulong Id;public bool Staffed;public int Waiting;
 }
 public static class CustomerQueueRules
 {
  public static ulong Select(IList<CustomerQueueCandidate> registers,ulong current,ulong failed,double retryAfter,double now)
  {
   CustomerQueueCandidate best=null,keep=null;
   foreach(CustomerQueueCandidate candidate in registers){
    if(candidate.Id==failed&&now<retryAfter)continue;
    if(candidate.Id==current)keep=candidate;
    if(best==null||candidate.Staffed&&!best.Staffed||candidate.Staffed==best.Staffed&&(candidate.Waiting<best.Waiting||candidate.Waiting==best.Waiting&&candidate.Id<best.Id))best=candidate;
   }
   // Preserve FIFO instead of repeatedly changing to a shorter line.
   if(keep!=null&&(keep.Staffed||best==null||!best.Staffed))return keep.Id;
   return best==null?0:best.Id;
  }
 }
}
