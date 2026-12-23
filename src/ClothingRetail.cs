using Sims3.Gameplay.Autonomy;
using System;using System.Collections.Generic;
using Sims3.Gameplay;using Sims3.Gameplay.Abstracts;using Sims3.Gameplay.Actors;using Sims3.Gameplay.CAS;using Sims3.Gameplay.Core;using Sims3.Gameplay.Interactions;using Sims3.Gameplay.Objects.ElanvrBusiness;using Sims3.Gameplay.Skills;using Sims3.SimIFace;
namespace Elanvr.OpenForBusiness
{
 public static class ClothingRetail
 {
  public static bool IsFixture(GameObject obj){return obj is ClothingRack||obj is FittingBooth||obj is ClothingParcel||obj is ClothingStepStool;}
  public static bool IsRack(GameObject obj){return obj is ClothingRack;}
  public static bool NeedsRestock(StockData stock){ClothingRack rack=stock==null?null:stock.Display as ClothingRack;return stock!=null&&stock.Clothing&&!stock.Removed&&rack!=null&&!rack.HasBeenDestroyed&&rack.Quantity<rack.Maximum&&rack.UseCount==0;}
  public static void Bind(GameObject obj)
  {
   ClothingRack rack=obj as ClothingRack;if(rack!=null){if(obj.Interactions!=null)foreach(InteractionObjectPair pair in new List<InteractionObjectPair>(obj.Interactions))if(pair!=null&&pair.InteractionDefinition is Browse.Definition)obj.RemoveInteractionByType(Browse.Singleton);if(obj.Interactions!=null)foreach(InteractionObjectPair pair in new List<InteractionObjectPair>(obj.Interactions))if(pair!=null&&pair.InteractionDefinition is ClothingBrowse.Definition)obj.RemoveInteractionByType(ClothingBrowse.Singleton);if(obj.Interactions!=null)foreach(InteractionObjectPair pair in new List<InteractionObjectPair>(obj.Interactions))if(pair!=null&&pair.InteractionDefinition is ClothingBuy.Definition)obj.RemoveInteractionByType(ClothingBuy.Singleton);if(obj.Interactions!=null)foreach(InteractionObjectPair pair in new List<InteractionObjectPair>(obj.Interactions))if(pair!=null&&pair.InteractionDefinition is ClothingTryOn.Definition)obj.RemoveInteractionByType(ClothingTryOn.Singleton);if(obj.Interactions!=null)foreach(InteractionObjectPair pair in new List<InteractionObjectPair>(obj.Interactions))if(pair!=null&&pair.InteractionDefinition is ClothingRestock.Definition)obj.RemoveInteractionByType(ClothingRestock.Singleton);if(obj.Interactions!=null)foreach(InteractionObjectPair pair in new List<InteractionObjectPair>(obj.Interactions))if(pair!=null&&pair.InteractionDefinition is ClothingSuggest.Definition)obj.RemoveInteractionByType(ClothingSuggest.Singleton);obj.AddInteraction(ClothingBrowse.Singleton);obj.AddInteraction(ClothingBuy.Singleton);obj.AddInteraction(ClothingTryOn.Singleton);obj.AddInteraction(ClothingRestock.Singleton);obj.AddInteraction(ClothingSuggest.Singleton);ClothingBoothSocials.BindRack(rack);return;}
   FittingBooth booth=obj as FittingBooth;if(booth!=null)ClothingBoothInteractions.Bind(booth);
  }
  public static StockData Mark(BusinessData business,GameObject obj)
  {
   ClothingRack rack=obj as ClothingRack;if(rack==null||business==null||!rack.InWorld||rack.HasBeenDestroyed||rack.LotCurrent!=Registry.Lot(business)||rack.UseCount!=0||Registry.StockFor(rack)!=null)return null;
   StockData stock=new StockData{World=business.World,LotId=business.LotId,Display=rack,Position=rack.Position,Forward=rack.ForwardVector,Name=global::Elanvr.OpenForBusiness.OFBLocalization.Text("Prendas de ropa"),Value=ClothingRules.BaseStockUnitValue,PricePercent=business.PricePercent,Clothing=true};Registry.Data.Stock.Add(stock);Sync(stock,rack);Bootstrap.Bind(rack);return stock;
  }
  private static void Sync(StockData stock,ClothingRack rack)
  {stock.SoldOut=rack.Quantity<=0;stock.Sign=stock.SoldOut?rack:null;stock.Display=rack;stock.Position=rack.Position;stock.Forward=rack.ForwardVector;rack.RefreshModel();}
  public static void RecoverStock(StockData stock)
  {
   ClothingRack rack=stock.Display as ClothingRack??stock.Sign as ClothingRack;
   if(rack==null||rack.HasBeenDestroyed||!rack.InWorld){stock.Removed=true;return;}
   stock.Template=null;stock.Manufactured=false;Sync(stock,rack);Bootstrap.Bind(rack);
  }
  public static bool Restock(StockData stock,Sim worker)
  {
   ClothingRack rack=stock==null?null:stock.Display as ClothingRack;BusinessData business=Registry.ForStock(stock);Household owner=Registry.Household(business);
   if(rack==null||rack.HasBeenDestroyed||business==null||stock.Removed||owner==null||worker==null||worker.LotCurrent!=rack.LotCurrent||!Market.OwnsBusinessProperty(business)||!(Registry.Owns(worker,business)||business.Employee(worker.SimDescription.SimDescriptionId)!=null))return false;
   int wanted=ClothingRules.RestockQuantity(rack.Quantity,rack.Maximum,Registry.Talents(worker.SimDescription.SimDescriptionId).Badge(BadgeKind.Restock));int unit=Market.CostToRestock(stock);int amount=ClothingRules.AffordableRestockQuantity(wanted,unit,owner.FamilyFunds);if(amount<1)return false;
   int cost=amount*unit;owner.ModifyFamilyFunds(-cost);rack.Quantity+=amount;Sync(stock,rack);business.StockExpenses+=cost;business.Record(Bootstrap.Now,new global::Elanvr.OpenForBusiness.LedgerText("Reposición de ropa · {0} prendas",amount),-cost);Bootstrap.Trace("CLOTHING_RESTOCK; rack="+rack.ObjectId+"; units="+amount+"; stock="+rack.Quantity+"; cost="+cost);return true;
  }
  public static int RestockQuote(StockData stock,Sim worker,out int amount)
  {amount=0;ClothingRack rack=stock==null?null:stock.Display as ClothingRack;BusinessData business=Registry.ForStock(stock);Household owner=Registry.Household(business);if(rack==null||worker==null||owner==null)return 0;int wanted=ClothingRules.RestockQuantity(rack.Quantity,rack.Maximum,Registry.Talents(worker.SimDescription.SimDescriptionId).Badge(BadgeKind.Restock));int unit=Market.CostToRestock(stock);amount=ClothingRules.AffordableRestockQuantity(wanted,unit,owner.FamilyFunds);return amount*unit;}
  public static bool Take(VisitData visit,StockData stock,ClothingParcel parcel)
  {
   ClothingRack rack=stock==null?null:stock.Display as ClothingRack;BusinessSession session=visit==null?null:Market.Session(visit.Business,false);
   if(!Bootstrap.Ready||visit==null||visit.Sim==null||!visit.Business.Open||rack==null||rack.LotCurrent!=visit.Sim.LotCurrent||parcel==null||parcel.HasBeenDestroyed||session==null||session.Find(visit.SimId)!=visit||visit.Phase!=VisitPhase.Browsing||!stock.Available||Registry.ForStock(stock)!=visit.Business||session.IsReserved(stock,visit)||!Market.OwnsBusinessProperty(visit.Business))return false;
   int quantity=visit.Business.PublicClothing?Math.Max(0,parcel.Quantity):ClothingRules.ClampPurchaseQuantity(rack.Quantity,parcel.Quantity);if(quantity<1||quantity!=parcel.Quantity)return false;
   long price=visit.Business.PublicClothing?ClothingCommunity.Price(parcel):(long)CustomerBehaviour.OfferedPrice(visit,stock)*quantity;if(price<1||price>int.MaxValue||price>CustomerBehaviour.Budget(visit))return false;
   if(parcel.Parent!=null&&!parcel.UnParent())return false;parcel.RemoveFromWorld();Household.GetPersistGroup().AttachObject(parcel);parcel.BuyerId=visit.SimId;
   BasketItem item=new BasketItem{Stock=stock,Object=parcel,Price=(int)price,OwnerHouseholdId=visit.Business.OwnerHouseholdId,Refund=visit.Business.PublicClothing?0:Market.CostToRestock(stock)*quantity};
   if(visit.BasketItems==null)visit.BasketItems=new List<BasketItem>();visit.BasketItems.Add(item);if(!visit.Basket.Contains(stock))visit.Basket.Add(stock);if(!visit.Business.PublicClothing)rack.Quantity-=quantity;Sync(stock,rack);visit.Stock=null;Bootstrap.Trace("CLOTHING_BASKET; buyer="+visit.SimId+"; units="+quantity+"; price="+price+"; fake="+parcel.Fake+"; remaining="+rack.Quantity);return true;
  }
  public static FittingBooth Booth(Sim actor)
  {Lot lot=BusinessTravel.LotOf(actor);if(actor==null||lot==null)return null;FittingBooth chosen=null;float distance=float.MaxValue;foreach(FittingBooth booth in lot.GetObjects<FittingBooth>())if(!booth.HasBeenDestroyed&&!booth.Busy&&booth.UseCount==0){float d=(booth.Position-actor.Position).Length();if(d<distance){chosen=booth;distance=d;}}return chosen;}
 }
}
