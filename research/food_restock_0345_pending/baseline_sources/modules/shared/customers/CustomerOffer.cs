using System.Collections.Generic;
using Sims3.Gameplay;
using Sims3.Gameplay.Core;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.Utilities;
using Sims3.UI;
using Sims3.SimIFace;
namespace Elanvr.OpenForBusiness
{
 public static class CustomerOffer
 {
  public static bool SelectForCustomer(VisitData visit,StockData stock,bool accepted)
  {
   if(!accepted||visit==null||visit.Completed||!visit.Business.Open||visit.Phase!=VisitPhase.Browsing||stock==null||!stock.Available)return false;
   if(visit.Stock!=stock){visit.Stock=stock;CustomerBehaviour.Brain(visit).NewProduct(CustomerBehaviour.OfferedPrice(visit,stock),stock.Value);}return true;
  }
  public static List<StockData> Available(VisitData visit)
  {
   List<StockData> goods=new List<StockData>();BusinessSession session=Market.Session(visit.Business,false);
   foreach(StockData stock in Registry.StockAt(visit.Business))if(stock.Available&&stock.Display.UseCount==0&&(session==null||!session.IsReserved(stock,visit))&&CustomerProductSelection.Accessible(visit.Sim,stock.Display))goods.Add(stock);return goods;
  }
  public static StockData Desired(VisitData visit,ulong wanted)
  {if(wanted==0)return null;foreach(StockData stock in Available(visit)){CustomerProductSelection.Describe(stock);if(stock.CatalogKey==wanted)return stock;}return null;}
  public static StockData Select(Sim seller,VisitData visit)
  {
   List<StockData> goods=Available(visit);if(goods.Count==0)return null;
   if(!seller.IsSelectable)return CustomerProductSelection.Better(visit,goods)??RandomUtil.GetRandomObjectFromList(goods);
   List<ObjectPicker.RowInfo> rows=new List<ObjectPicker.RowInfo>();foreach(StockData stock in goods)rows.Add(BusinessUI.Row(stock,stock.Name,"§"+CustomerBehaviour.OfferedPrice(visit,stock)));
   return BusinessUI.Pick(global::Elanvr.OpenForBusiness.OFBLocalization.Text("Mostrar un producto al cliente"),rows)as StockData;
  }
 }
}
