using System;
using System.Collections.Generic;
namespace Elanvr.OpenForBusiness
{
 public static class CustomerProductRules
 {
  // Shopping - Find Something Better. GUID lists are ordered from low to high
  // tier; history records consideration, including rejected merchandise.
  public static List<ulong> UpgradeCandidates(IEnumerable<ulong> considered,IEnumerable<IList<ulong>> categories)
  {
   List<ulong> used=new List<ulong>(considered);List<ulong> result=new List<ulong>();
   List<ulong> unique=new List<ulong>();foreach(ulong key in used)if(key!=0&&!unique.Contains(key))unique.Add(key);
   foreach(ulong previous in unique)foreach(IList<ulong> category in categories)if(category.Contains(previous))for(int n=0;n<category.Count;n++)if(used.Contains(category[n])){
    ulong candidate=0;for(int next=n+1;next<category.Count;next++){
     if(used.Contains(category[next])){if(next+1<category.Count)candidate=category[next+1];}
     else if(candidate==0)candidate=category[next];
    }
    if(candidate!=0&&!result.Contains(candidate))result.Add(candidate);
   }
   // Preserve the shipped Lua's forward traversal while removing array entries:
   // adjacent already-considered candidates can be skipped after an index shifts.
   for(int n=0;n<result.Count;n++)if(used.Contains(result[n]))result.RemoveAt(n);
   return result;
  }
 }
}
