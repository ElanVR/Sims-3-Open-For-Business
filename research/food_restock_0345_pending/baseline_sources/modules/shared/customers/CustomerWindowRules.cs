using System.Collections.Generic;
namespace Elanvr.OpenForBusiness
{
 public sealed class WindowProduct
 {public ulong Id;public int Room,SaleFlags;public double Distance;public bool Valid;}
 public static class CustomerWindowRules
 {
  // EP9 Shopping - Find Obj For Window Shopping: same room, sale flags exactly
  // one, within three tiles. This is not a visibility/raycast heuristic.
  public static List<ulong> Candidates(int insideRoom,IEnumerable<WindowProduct> products)
  {List<ulong> result=new List<ulong>();if(insideRoom<=0)return result;foreach(WindowProduct p in products)if(p.Valid&&p.Room==insideRoom&&p.SaleFlags==1&&p.Distance<=3)result.Add(p.Id);return result;}
  public static bool Look(bool homeBusiness,bool hasBusiness,int roll){return !homeBusiness&&hasBusiness&&roll<75;}
  public static bool Enter(int roll){return roll<65;}
 }
}
