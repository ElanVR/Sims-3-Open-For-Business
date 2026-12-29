using System;
using System.Collections.Generic;
using Sims3.Gameplay.Abstracts;
using Sims3.Gameplay.Core;
using Sims3.Gameplay.Objects.ElanvrBusiness;
using Sims3.SimIFace;
namespace Elanvr.OpenForBusiness
{
 // Public shops have no household stock budget or restocking employee.
 // Their merchandise still uses the ordinary escrow, payment and placement
 // paths. Replenishment starts after payment, never while an item is in a bag.
 public static class PublicRetail
 {
  private static bool Listening;
  private static readonly List<ulong> Reloads=new List<ulong>();
  private static readonly Dictionary<StockData,double> Retry=new Dictionary<StockData,double>();
  public static void Start()
  {
   if(Listening)return;Listening=true;
   World.OnAddLotPostLoadCallback+=Loaded;LotManager.ActiveLotChanged+=ActiveChanged;
   foreach(BusinessData business in Registry.Data.Businesses)if(business.World==(int)GameUtils.GetCurrentWorld()&&business.PublicCommunity)if(!Reloads.Contains(business.LotId))Reloads.Add(business.LotId);
  }
  private static void Loaded(object sender,EventArgs args){World.AddLotPostLoadEventArgs loaded=args as World.AddLotPostLoadEventArgs;if(loaded!=null&&!Reloads.Contains(loaded.LotId))Reloads.Add(loaded.LotId);}
  private static void ActiveChanged(object sender,LotManager.ActiveLotChangedArgs args){if(args!=null&&args.NewActiveLot!=null&&args.NewActiveLot!=args.OldActiveLot&&!Reloads.Contains(args.NewActiveLot.LotId))Reloads.Add(args.NewActiveLot.LotId);}
  public static bool Eligible(BusinessData business)
  {return Bootstrap.Ready&&!ModRemoval.InProgress&&business!=null&&business.World==(int)GameUtils.GetCurrentWorld()&&business.PublicCommunity&&Registry.Data.Businesses.Contains(business)&&ClothingCommunity.Unowned(Registry.Lot(business));}
  public static void Refresh()
  {
   if(!Bootstrap.Ready||ModRemoval.InProgress)return;Start();
#if GAME
   // One bin per pass: a lot full of stands fills up over a few passes instead of in a single hitch.
   foreach(ShopDisplay display in Sims3.Gameplay.Queries.GetObjects<ShopDisplay>())if(ShopFixtures.SupplyPublic(display))break;
#endif
   foreach(ShopDisplay display in Sims3.Gameplay.Queries.GetObjects<ShopDisplay>())Discover(display);
   foreach(ShopCounter counter in Sims3.Gameplay.Queries.GetObjects<ShopCounter>())Discover(counter);
   foreach(CarDisplay platform in Sims3.Gameplay.Queries.GetObjects<CarDisplay>())Discover(platform);
  }
  public static void Discover(GameObject container)
  {
   if(container==null||!(container is ShopDisplay||container is ShopCounter||container is CarDisplay)||container.HasBeenDestroyed||!container.InWorld||!ClothingCommunity.Unowned(container.LotCurrent))return;
   Scan(container,container.LotCurrent,new List<GameObject>(),0);
  }
  private static void Scan(GameObject container,Lot lot,List<GameObject> seen,int depth)
  {
   if(depth>=16||seen.Contains(container))return;seen.Add(container);
   foreach(GameObject item in container.GetContainedObjectList<GameObject>(container.GetContainmentSlots())){
    if(item==null||item.HasBeenDestroyed||!item.InWorld||item.LotCurrent!=lot)continue;
    if(ShopFixtures.Fixture(item)){Scan(item,lot,seen,depth+1);continue;}
    if(!Market.CanMark(item))continue;
    BusinessData business=ClothingCommunity.EnsureRetail(lot);if(!Eligible(business))continue;
    StockData stock=Registry.StockFor(item);
    if(stock==null){stock=Market.Mark(business,item);if(stock!=null)Bootstrap.Trace("PUBLIC_RETAIL_MARK; lot="+business.LotId+"; object="+item.ObjectId+"; container="+container.ObjectId);}
    if(stock!=null&&!stock.BulkProduce&&Registry.ForStock(stock)==business)Market.EnsurePublicTemplate(stock);
   }
  }
  public static bool Pending(StockData stock)
  {
   foreach(BusinessSession session in Market.Sessions)if(!session.SituationExited)foreach(VisitData visit in session.Customers)if(visit.BasketItems!=null)foreach(BasketItem item in visit.BasketItems)if(item!=null&&item.Stock==stock&&!item.Paid&&!item.Returned&&item.Object!=null)return true;
   if(Registry.Data.PendingReturns!=null)foreach(BasketItem item in Registry.Data.PendingReturns)if(item!=null&&item.Stock==stock&&!item.Paid&&!item.Returned)return true;
   return false;
  }
  public static void Purchased(BusinessData business,StockData stock)
  {
   if(!Eligible(business)||stock==null||stock.Clothing||stock.Pets||stock.BulkProduce||stock.Removed||!stock.SoldOut||Registry.ForStock(stock)!=business)return;
   stock.PublicRestockAt=Bootstrap.Now+(stock.TownStock?1:60);Retry.Remove(stock);
   Bootstrap.Trace("PUBLIC_RETAIL_RESTOCK_SCHEDULED; lot="+business.LotId+"; product="+stock.Name+"; due="+stock.PublicRestockAt);
  }
  public static void Tick(BusinessData business,double now)
  {
   if(!Eligible(business))return;bool reload=Reloads.Remove(business.LotId);
   foreach(StockData stock in Registry.StockAt(business)){
    if(stock.Removed||stock.Clothing||stock.Pets||stock.BulkProduce)continue;
    if(stock.Available){Market.EnsurePublicTemplate(stock);continue;}
    if(!stock.SoldOut||Pending(stock))continue;
    if(stock.PublicRestockAt<=0)stock.PublicRestockAt=now+60;
    if(!reload&&now<stock.PublicRestockAt)continue;
    double retry;if(!reload&&Retry.TryGetValue(stock,out retry)&&now<retry)continue;
    if(Market.RestockPublic(stock)){Retry.Remove(stock);Bootstrap.Trace("PUBLIC_RETAIL_RESTOCKED; lot="+business.LotId+"; product="+stock.Name+"; reason="+(reload?"lot_reload":"one_sim_hour"));}
    else{Retry[stock]=now+10;Bootstrap.Trace("PUBLIC_RETAIL_RESTOCK_DEFERRED; lot="+business.LotId+"; product="+stock.Name);}
   }
  }
  public static void Stop(){if(Listening){World.OnAddLotPostLoadCallback-=Loaded;LotManager.ActiveLotChanged-=ActiveChanged;}Listening=false;Reloads.Clear();Retry.Clear();}
 }
}
