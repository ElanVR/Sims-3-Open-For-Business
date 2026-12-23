using System;using System.Collections.Generic;using Elanvr.OpenForBusiness;
public static class PerkDesireTests0334
{
 static int checks;static void Check(bool v,string s){if(!v)throw new Exception(s);checks++;}
 public static void Main(){
  VisitData visit=new VisitData{Business=new BusinessData(),SimId=2};StockData stock=new StockData{CatalogKey=123};CustomerOffer.Goods.Add(stock);
  Check(CustomerBehaviour.DesiredProduct(visit)==123&&Sims3.Gameplay.Utilities.RandomUtil.Calls==1,"assessment creates original desired-product token");
  CustomerOffer.Goods.Clear();CustomerOffer.Goods.Add(new StockData{CatalogKey=456});
  Check(CustomerBehaviour.DesiredProduct(visit)==123&&Sims3.Gameplay.Utilities.RandomUtil.Calls==1,"repeated assessment does not invent new best product");
  CustomerBehaviour.ActiveWanted=789;Check(CustomerBehaviour.DesiredProduct(visit)==789&&visit.Shopping.DesiredProduct==789,"active help token is authoritative");CustomerBehaviour.ActiveWanted=0;
  Check(CustomerBehaviour.DesiredProduct(visit)==789,"desired product remains available after help action yields");
  visit.Completed=true;Check(CustomerBehaviour.DesiredProduct(visit)==0&&CustomerBehaviour.DesiredProduct(null)==0,"invalid visit cannot create desire");
  visit=new VisitData{Business=new BusinessData(),SimId=3};CustomerOffer.Goods.Clear();visit.Business.Customer(3).OwnedProducts.Add(new CustomerProduct{Key=77});Check(CustomerBehaviour.DesiredProduct(visit)==77,"original previous-purchase fallback");
  visit=new VisitData{Business=new BusinessData(),SimId=4};Check(CustomerBehaviour.DesiredProduct(visit)==0,"no wanted item stays unresolved");
  Console.WriteLine(checks+" production desired-token assertions; no routing or native dialogs executed.");
 }
}
namespace Elanvr.OpenForBusiness
{
 public static class OFBLocalization{public static string Text(string s,params object[] a){return a.Length==0?s:string.Format(s,a);}}
 public class CustomerBrain{public ulong DesiredProduct;}public class VisitData{public bool Completed;public CustomerBrain Shopping=new CustomerBrain();public BusinessData Business;public ulong SimId;}
 public static partial class CustomerBehaviour{public static ulong ActiveWanted;public static CustomerBrain Brain(VisitData v){return v.Shopping;}public static ulong HelpDesired(VisitData v){return ActiveWanted;}}
 public class StockData{public ulong CatalogKey;}public static class CustomerOffer{public static List<StockData>Goods=new List<StockData>();public static List<StockData>Available(VisitData v){return Goods;}}
 public static class CustomerProductSelection{public static void Describe(StockData s){}}
}
namespace Sims3.Gameplay.Utilities{public static class RandomUtil{public static int Calls;public static T GetRandomObjectFromList<T>(List<T> rows){Calls++;return rows[0];}}}
