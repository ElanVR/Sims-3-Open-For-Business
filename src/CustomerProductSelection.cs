using System;
using System.Collections.Generic;
using Sims3.Gameplay;
using Sims3.Gameplay.Abstracts;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.Core;
using Sims3.Gameplay.Utilities;
using Sims3.SimIFace;
using Sims3.SimIFace.RouteDestinations;
namespace Elanvr.OpenForBusiness
{
 public static class CustomerProductSelection
 {
#if GAME
  private static Sim sSim;private static GameObject sProduct;private static double sAt;private static bool sReached;
#endif
  public static bool Accessible(Sim sim,GameObject product)
  {
#if GAME
   // The units of one stand share their place: a single route plan answers for all of them.
   Sims3.Gameplay.Objects.ElanvrBusiness.ShopDisplay stand=product as Sims3.Gameplay.Objects.ElanvrBusiness.ShopDisplay;if(stand!=null&&sSim==sim&&sProduct==stand&&sAt==Bootstrap.Now)return sReached;
   bool reached=Plan(sim,product);if(stand!=null){sSim=sim;sProduct=stand;sAt=Bootstrap.Now;sReached=reached;}return reached;
  }
  private static bool Plan(Sim sim,GameObject product)
  {
#endif
   if(sim==null||product==null||product.HasBeenDestroyed||!product.InWorld||product.LotCurrent!=sim.LotCurrent)return false;
   if(DisplayRouting.Platform(product)!=null)return DisplayRouting.Accessible(sim,product);
   // Original Lua queries accessible rooms; native plans preserve TS3 door and collision checks.
   RadialRangeDestination destination=new RadialRangeDestination();destination.mTargetObject=product;
   destination.mCenterPoint=product.PositionOnFloor;
   float radius=CommercialBusiness.BrowseRadius(product);destination.mfMinRadius=radius>2?radius-.5f:.5f;destination.mfMaxRadius=radius;destination.mFacingPreference=RouteOrientationPreference.TowardsObject;
   Route route=sim.CreateRoute();route.AddDestination(destination);return route.Plan().Succeeded();
  }
  private static string Category(GameObject obj)
  {
   if(obj==null)return null;string type=obj.GetType().FullName;
   if(type.Contains("Toy"))return "Toys";
   if(type.Contains("Wildflower")||type.Contains("Flower"))return "Flowers";
   if(type.Contains("Invention")||type.Contains("Inventing")||type.Contains("TraitChip"))return "Robots";
   if(type.Contains("Television")||type.Contains("Stereo")||type.Contains("Electronics"))return "Electronics";
   return null;
  }
  public static StockData Better(VisitData visit,List<StockData> available)
  {
   CustomerData customer=visit.Business.Customer(visit.SimId);if(customer.ConsideredProducts==null||customer.ConsideredProducts.Count==0)return null;
   // TS2 uses four ordered GUID lists. TS3 counterparts use persisted shop catalog
   // IDs and catalog value as their tier order; home furnishings are not history.
   Dictionary<string,List<StockData>> groups=new Dictionary<string,List<StockData>>();
   foreach(StockData stock in Registry.StockAt(visit.Business)){Describe(stock);string category=stock.UpgradeCategory;if(category==null)continue;
    if(!groups.ContainsKey(category))groups.Add(category,new List<StockData>());groups[category].Add(stock);}
   List<IList<ulong>> tiers=new List<IList<ulong>>();
   foreach(List<StockData> group in groups.Values){group.Sort(delegate(StockData a,StockData b){int result=a.Value.CompareTo(b.Value);return result!=0?result:Key(a).CompareTo(Key(b));});List<ulong> ids=new List<ulong>();foreach(StockData stock in group){ulong key=Key(stock);if(key!=0&&!ids.Contains(key))ids.Add(key);}tiers.Add(ids);}
   List<ulong> candidates=CustomerProductRules.UpgradeCandidates(customer.ConsideredProducts,tiers);if(candidates.Count==0)return null;
   ulong selected=RandomUtil.GetRandomObjectFromList(candidates);
   foreach(StockData stock in available)if(Key(stock)==selected)return stock;return null;
  }
  public static void Describe(StockData stock){GameObject product=stock.Display??stock.Template;if(product==null)return;if(stock.CatalogKey==0)stock.CatalogKey=product.GetResourceKey().InstanceId;if(stock.UpgradeCategory==null)stock.UpgradeCategory=Category(product);}
  private static ulong Key(StockData stock){Describe(stock);return stock.CatalogKey;}
 }
}
