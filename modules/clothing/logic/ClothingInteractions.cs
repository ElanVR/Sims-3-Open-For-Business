using System;using System.Collections.Generic;

using Sims3.Gameplay.Core;

using Sims3.Gameplay;using Sims3.Gameplay.Abstracts;using Sims3.Gameplay.Actors;using Sims3.Gameplay.ActorSystems;using Sims3.Gameplay.Autonomy;using Sims3.Gameplay.CAS;using Sims3.Gameplay.Interactions;using Sims3.Gameplay.Objects.ElanvrBusiness;using Sims3.Gameplay.Utilities;using Sims3.SimIFace;using Sims3.UI;

namespace Elanvr.OpenForBusiness

{

 public sealed class ClothingBrowse:Interaction<Sim,GameObject>

 {

  [DoesntRequireTuning]public sealed class Definition:InteractionDefinition<Sim,GameObject,ClothingBrowse>

  {

   public StockData Stock;public Definition(){}public Definition(StockData stock){Stock=stock;}

   protected override string GetInteractionName(Sim actor,GameObject target,InteractionObjectPair pair){StockData stock=Stock??Registry.StockFor(target);return global::Elanvr.OpenForBusiness.OFBLocalization.Text("Mirar ropa{0}",(stock==null?"":" · §"+stock.Price));}

   protected override bool Test(Sim actor,GameObject target,bool auto,ref GreyedOutTooltipCallback tip){using(BusinessTravel.Assume(actor,target,auto))return ClothingActions.TestShop(actor,target,Stock??Registry.StockFor(target),auto,ref tip);}

  }

  public static readonly InteractionDefinition Singleton=new Definition();

  protected override bool Run()

  {

   if(!BusinessTravel.Arrive(Actor,Target,Autonomous))return false;
   VisitData visit=null;ClothingParcel parcel=null;ClothingRackUse rackUse=null;bool taken=false;bool tryClothes=false;int generation=Bootstrap.Generation;

   try{

    StockData stock=((Definition)InteractionDefinition).Stock??Registry.StockFor(Target);if(!ClothingActions.CanShop(Actor,Target,stock))return false;

    BusinessSession session=Market.Session(Registry.ForStock(stock),true);visit=Actor.IsSelectable?session.AdmitPlayer(Actor):session.Admit(Actor);if(visit==null||session.IsReserved(stock,visit)||visit.Phase!=VisitPhase.Browsing)return false;

    ClothingRack rack=Target as ClothingRack;rackUse=ClothingRackUse.Claim(Actor,rack);if(rackUse==null||!ClothingActions.RouteRack(Actor,rack))return false;

    CustomerBrain brain=CustomerBehaviour.Brain(visit);if(visit.Stock!=stock||brain.DecisionRecorded)brain.NewProduct(CustomerBehaviour.OfferedPrice(visit,stock),stock.Value);visit.Stock=stock;

    if(visit.BasketCount>0)CustomerBasket.RemoveCarry(visit);

    if(Actor.GetObjectInLeftHand()!=null||Actor.GetObjectInRightHand()!=null)return false;

    parcel=ClothingActions.Parcel();StandardEntry(false);BeginCommodityUpdates();bool complete=false;

    try{

     // Browsing roots use only x/rack. The purchase scene will prepare the

     // hidden parcel later; preparenting it here occupies the shopper's hand

     // and makes GetAndTake reject the purchase after successful browsing.

     using(ClothingChildStool stool=Actor.SimDescription.Child?ClothingChildStool.Entrance(Actor,rack):null){if(Actor.SimDescription.Child&&stool==null)return false;using(ClothingAnimationSession motion=ClothingAnimationSession.Rack(Actor,rack,null)){

      if(!motion.Phase("Start",true)||!RetailConsideration.Begin(visit,stock,this))return false;

      string[] phases=Actor.SimDescription.Child?new string[]{"Look","Breathe","MoveLeft","MoveRight"}:new string[]{"Look","Breathe","MoveLeft","MoveRight","Compare"};int cycle=0;

      while(Bootstrap.Ready&&generation==Bootstrap.Generation&&visit.Business.Open&&stock.Available&&visit.Stock==stock&&!brain.NeedsHelp&&brain.Interest<99&&!CustomerRules.BrowseFailed(brain)){

       if(!motion.Phase(phases[RandomUtil.GetInt(0,phases.Length-1)],true)||!motion.IdleBetweenPhases()||!DoTimedLoop(1,ExitReason.Default))return false;cycle++;

       if(!RetailConsideration.Considering(visit))return false;RetailConsideration.Advance(visit,stock,this);

       if(cycle>=2&&brain.Interest<99&&ClothingShoppingFlow.ShouldTry(visit,stock)){tryClothes=true;break;}

       if(Actor.IsSelectable)break;

      }

      if(!tryClothes&&!motion.Phase(brain.Interest>=99?"Approve":"Reject",true))return false;if(!motion.Phase("End",true))return false;motion.Stop();

     }if(stool!=null&&!stool.Finish())return false;}

     complete=Bootstrap.Ready&&generation==Bootstrap.Generation&&stock.Available&&visit.Stock==stock&&!brain.NeedsHelp;

    }finally{EndCommodityUpdates(complete);StandardExit(false,true);}

    if(!complete)return false;

    if(tryClothes){rackUse.Dispose();rackUse=null;if(ClothingShoppingFlow.QueueTry(visit,stock)){RetailConsideration.SuspendForFitting(visit,this);return true;}return false;}

    bool buy=brain.Interest>=99;

    if(Actor.IsSelectable)buy=TwoButtonDialog.Show(global::Elanvr.OpenForBusiness.OFBLocalization.Text("¿Elegir prendas para comprar por §{0} cada una?",stock.Price),global::Elanvr.OpenForBusiness.OFBLocalization.Text("Elegir ropa"),global::Elanvr.OpenForBusiness.OFBLocalization.Text("Seguir mirando"));

    if(buy){if(!visit.Business.PublicClothing&&!CustomerBehaviour.Afford(visit,stock))buy=false;else{if(visit.HasClothingSuggestion&&visit.SuggestedClothingStock==stock){if(!ClothingShoppingFlow.SelectSuggested(visit,stock,parcel)){CustomerBehaviour.Decision(visit,stock,false);return false;}}else if(Actor.IsSelectable){if(!ClothingActions.SelectPurchase(Actor,Actor.SimDescription,parcel,rack.Quantity,CustomerBehaviour.Budget(visit),CustomerBehaviour.OfferedPrice(visit,stock)))return false;parcel.Fake=false;}else parcel.Fake=true;

      if(!ClothingActions.GetAndTake(Actor,rack,stock,visit,parcel))return false;taken=true;}}

    CustomerBehaviour.Decision(visit,stock,buy);if(taken)CustomerBasket.EnsureCarry(visit);

    if(taken&&Actor.IsSelectable){rackUse.Dispose();rackUse=null;ClothingCommunity.QueuePlayerCheckout(visit);}else if(!Actor.IsSelectable&&CustomerBehaviour.WantsToLeave(visit)&&visit.BasketCount>0)session.BeginCheckout(visit);return true;

   }catch(ResetException){throw;}catch(Exception ex){Bootstrap.Error("Clothing browse",ex);return false;}

   finally{RetailConsideration.End(visit,this);if(rackUse!=null)rackUse.Dispose();if(visit!=null){if(!taken&&generation==Bootstrap.Generation&&visit.BasketCount>0)CustomerBasket.DeferCarryRecovery(visit);}if(!taken&&parcel!=null&&!parcel.HasBeenDestroyed){ClothingActions.Release(parcel);parcel.Destroy();}}

  }

 }

 public sealed class ClothingBuy:Interaction<Sim,GameObject>

 {

  [DoesntRequireTuning]public sealed class Definition:InteractionDefinition<Sim,GameObject,ClothingBuy>

  {

   public bool ForOther;public ClothingCategory? Category;public Definition(){}public Definition(bool forOther){ForOther=forOther;}public Definition(bool forOther,ClothingCategory category){ForOther=forOther;Category=category;}
   public override string[] GetPath(bool female){return Category.HasValue?new[]{ForOther?global::Elanvr.OpenForBusiness.OFBLocalization.Text("Comprar ropa para..."):global::Elanvr.OpenForBusiness.OFBLocalization.Text("Comprar ropa...")}:new string[0];}

   protected override string GetInteractionName(Sim actor,GameObject target,InteractionObjectPair pair){StockData stock=Registry.StockFor(target);return (Category.HasValue?ClothingCategoryMenu.Label(Category.Value):ForOther?global::Elanvr.OpenForBusiness.OFBLocalization.Text("Comprar ropa para..."):global::Elanvr.OpenForBusiness.OFBLocalization.Text("Comprar ropa"))+(stock==null?"":" · §"+stock.Price);}

   protected override bool Test(Sim actor,GameObject target,bool auto,ref GreyedOutTooltipCallback tip){using(BusinessTravel.Assume(actor,target,auto))return !auto&&actor.IsSelectable&&ClothingActions.TestShop(actor,target,Registry.StockFor(target),auto,ref tip);}

   protected override void AddInteractions(InteractionObjectPair pair,Sim actor,GameObject target,List<InteractionObjectPair> results){if(Category.HasValue){results.Add(pair);return;}foreach(ClothingCategory category in ClothingCategoryMenu.Categories(null)){if(ClothingCategoryMenu.Allowed(actor.SimDescription,category))results.Add(new InteractionObjectPair(new Definition(false,category),target));results.Add(new InteractionObjectPair(new Definition(true,category),target));}}

  }

  public static readonly InteractionDefinition Singleton=new Definition();

  protected override bool Run()

  {

   if(!BusinessTravel.Arrive(Actor,Target,Autonomous))return false;
   VisitData visit=null;ClothingParcel parcel=null;ClothingRackUse rackUse=null;bool taken=false;int generation=Bootstrap.Generation;

   try{

    ClothingDiagnostics.Begin("buy",Actor,Target);StockData stock=Registry.StockFor(Target);ClothingRack rack=Target as ClothingRack;if(!ClothingActions.CanShop(Actor,Target,stock)){ClothingDiagnostics.Record("buy","unavailable before route",Actor,Target);return false;}ClothingDiagnostics.Record("buy","route rack",Actor,Target);rackUse=ClothingRackUse.Claim(Actor,rack);if(rackUse==null||!ClothingActions.RouteRack(Actor,rack))return false;

    BusinessSession session=Market.Session(Registry.ForStock(stock),true);if(!TicketAdmission.Gate(Actor,Registry.ForStock(stock)))return false;visit=session.AdmitPlayer(Actor);if(visit==null||visit.Phase!=VisitPhase.Browsing||session.IsReserved(stock,visit)){ClothingDiagnostics.Record("buy","admission or reservation rejected",Actor,Target);return false;}

    SimDescription recipient=((Definition)InteractionDefinition).ForOther?ClothingOutfits.ChooseRecipient(Actor):Actor.SimDescription;if(recipient==null)return false;

    ClothingCategory category=ClothingCategoryMenu.Resolve(((Definition)InteractionDefinition).Category,recipient);if(!ClothingCategoryMenu.Allowed(recipient,category)){ClothingDiagnostics.Record("buy","category unavailable for recipient; category="+category,Actor,Target);return false;}
    ClothingDiagnostics.Record("buy","choose garments; public="+visit.Business.PublicClothing+"; recipient="+recipient.SimDescriptionId+"; category="+category,Actor,Target);parcel=ClothingActions.Parcel();if(!(visit.Business.PublicClothing?ClothingCommunity.SelectPurchase(Actor,recipient,parcel,CustomerBehaviour.Budget(visit),category):ClothingActions.SelectPurchase(Actor,recipient,parcel,rack.Quantity,CustomerBehaviour.Budget(visit),CustomerBehaviour.OfferedPrice(visit,stock),category)))return false;parcel.BuyerId=visit.SimId;

    if(!Bootstrap.Ready||generation!=Bootstrap.Generation||!ClothingActions.CanShop(Actor,Target,stock)||!ClothingActions.Affordable(visit,stock,parcel)){ClothingDiagnostics.Record("buy","selection no longer available or affordable",Actor,Target);return false;}

    visit.Stock=stock;CustomerBrain brain=CustomerBehaviour.Brain(visit);brain.NewProduct(CustomerBehaviour.OfferedPrice(visit,stock),stock.Value);brain.Interest=99;CustomerBehaviour.Interest(visit,stock,false);

    if(visit.BasketCount>0)CustomerBasket.RemoveCarry(visit);

    StandardEntry(false);BeginCommodityUpdates();try{taken=ClothingActions.GetAndTake(Actor,rack,stock,visit,parcel);}finally{EndCommodityUpdates(taken);StandardExit(false,true);}

    if(!taken)return false;CustomerBehaviour.Decision(visit,stock,true);CustomerBasket.EnsureCarry(visit);rackUse.Dispose();rackUse=null;ClothingCommunity.QueuePlayerCheckout(visit);return true;

   }catch(ResetException){throw;}catch(Exception ex){Bootstrap.Error("Clothing buy",ex);return false;}

   finally{if(rackUse!=null)rackUse.Dispose();if(!taken&&parcel!=null&&!parcel.HasBeenDestroyed){ClothingActions.Release(parcel);parcel.Destroy();}if(visit!=null&&!taken&&generation==Bootstrap.Generation&&visit.BasketCount>0)CustomerBasket.DeferCarryRecovery(visit);}

  }

 }

 public static class ClothingActions

 {

  public static string PriceLabel(StockData stock){BusinessData b=Registry.ForStock(stock);return stock==null?"":b!=null&&b.PublicClothing?global::Elanvr.OpenForBusiness.OFBLocalization.Text(" · precio por categoría"):" · §"+stock.Price;}



  public static bool RouteRack(Sim actor,ClothingRack rack)

  {return ClothingRackUse.Route(actor,rack);}

  // 0.40.5: shown greyed (with the reason) when another service of the mixed visit blocks.
  public static bool TestShop(Sim actor,GameObject target,StockData stock,bool auto,ref GreyedOutTooltipCallback tip)
  {if(CanShop(actor,target,stock))return true;BusinessData business=Registry.ForStock(stock);if(!auto&&actor!=null&&stock!=null&&stock.Clothing&&stock.Available&&business!=null&&business.Open&&!Registry.Owns(actor,business))MixedBusiness.Busy(actor,business,true,ref tip);return false;}

  public static bool CanShop(Sim actor,GameObject target,StockData stock)

  {BusinessData business=Registry.ForStock(stock);return Bootstrap.Ready&&actor!=null&&!actor.HasBeenDestroyed&&actor.SimDescription.ChildOrAbove&&actor.SimDescription.IsHuman&&actor.GetObjectInLeftHand()==null&&(actor.GetObjectInRightHand()==null||actor.GetObjectInRightHand()is CustomerBag)&&ClothingRackUse.Available(actor,target as ClothingRack)&&stock!=null&&stock.Clothing&&stock.Available&&business!=null&&business.Open&&(!business.PublicClothing||Market.Register(business)!=null)&&MixedBusiness.CanShop(actor,business)&&!Registry.Owns(actor,business);}

  public static bool Affordable(VisitData visit,StockData stock,ClothingParcel parcel){if(visit==null||visit.Business==null||stock==null||parcel==null||parcel.Quantity<1)return false;long price=visit.Business.PublicClothing?ClothingCommunity.Price(parcel):(long)CustomerBehaviour.OfferedPrice(visit,stock)*parcel.Quantity;return price>0&&price<=int.MaxValue&&price<=CustomerBehaviour.Budget(visit);}
  public static ClothingParcel Parcel(){ClothingParcel parcel=GlobalFunctions.CreateObjectOutOfWorld("ElanvrOFBClothingParcel",ProductVersion.BaseGame)as ClothingParcel;if(parcel==null)throw new InvalidOperationException("No se pudo crear el paquete de ropa.");parcel.SetHiddenFlags(HiddenFlags.Everything);parcel.AddToWorld();return parcel;}

  public static ClothingOutfitLine Select(Sim actor,SimDescription recipient)

  {return Select(actor,recipient,ClothingCategory.Everyday,true);}

  public static ClothingOutfitLine Select(Sim actor,SimDescription recipient,ClothingCategory category,bool purchase)

  {ClothingOutfitLine line=ClothingOutfits.Select(actor,recipient,category);if(line!=null&&purchase&&!line.CollectionOnly&&recipient==actor.SimDescription)line.Wear=TwoButtonDialog.Show(global::Elanvr.OpenForBusiness.OFBLocalization.Text("Al pagar, ¿quieres ponerte estas prendas?"),global::Elanvr.OpenForBusiness.OFBLocalization.Text("Sí"),global::Elanvr.OpenForBusiness.OFBLocalization.Text("Guardarlas"));return line;}

  public static bool SelectPurchase(Sim actor,SimDescription recipient,ClothingParcel parcel,int stock,int budget,int unitPrice){return SelectPurchase(actor,recipient,parcel,stock,budget,unitPrice,ClothingCategory.Everyday);}
  public static bool SelectPurchase(Sim actor,SimDescription recipient,ClothingParcel parcel,int stock,int budget,int unitPrice,ClothingCategory category)
  {

   BusinessData business=Registry.At(actor.LotCurrent);if(business!=null&&business.PublicClothing)return ClothingCommunity.SelectPurchase(actor,recipient,parcel,budget,category);

   if(ClothingCollection.Enabled)return ClothingCollectionDialog.ChoosePurchase(actor,recipient,parcel,stock,budget,unitPrice,false,category);
   int maximum=unitPrice>0?Math.Min(stock,budget/unitPrice):0;if(maximum<1)return false;

   parcel.Quantity=0;

   do{ClothingOutfitLine line=Select(actor,recipient,category,true);if(line==null)return false;if(line.Units<1||line.Units>maximum-parcel.Quantity){ClothingOutfits.Release(line);Bootstrap.Notify(actor,global::Elanvr.OpenForBusiness.OFBLocalization.Text("La selección supera las existencias o el presupuesto disponible."),true);return false;}if(line.Wear)foreach(ClothingOutfitLine previous in parcel.Outfits)previous.Wear=false;parcel.Outfits.Add(line);parcel.Quantity+=line.Units;if(parcel.Quantity>=maximum)break;}while(TwoButtonDialog.Show(global::Elanvr.OpenForBusiness.OFBLocalization.Text("Llevas {0} prendas · §{1}. ¿Quieres elegir otra prenda?",parcel.Quantity,(parcel.Quantity*unitPrice)),global::Elanvr.OpenForBusiness.OFBLocalization.Text("Elegir otra"),global::Elanvr.OpenForBusiness.OFBLocalization.Text("Añadir a la cesta")));return parcel.Quantity>0;

  }

  public static void Release(ClothingParcel parcel){if(parcel.Outfits!=null)foreach(ClothingOutfitLine line in parcel.Outfits)ClothingOutfits.Release(line);}

  public static bool GetAndTake(Sim actor,ClothingRack rack,StockData stock,VisitData visit,ClothingParcel parcel)

  {

   if(actor.GetObjectInLeftHand()!=null||actor.GetObjectInRightHand()!=null)return false;using(ClothingRackUse rackUse=ClothingRackUse.Claim(actor,rack)){if(rackUse==null)return false;

   using(ClothingChildStool stool=actor.SimDescription.Child?ClothingChildStool.Entrance(actor,rack):null){if(actor.SimDescription.Child&&stool==null)return false;using(ClothingAnimationSession motion=ClothingAnimationSession.Rack(actor,rack,parcel)){

    if(!motion.Phase("GetClothes",true)||!motion.ParcelAttached)return false;motion.Stop();

   }if(stool!=null&&!stool.Finish())return false;}return ClothingRetail.Take(visit,stock,parcel);}

  }

 }

 public sealed class ClothingRestock:Interaction<Sim,GameObject>

 {

  [DoesntRequireTuning]public sealed class Definition:InteractionDefinition<Sim,GameObject,ClothingRestock>

  {

   protected override string GetInteractionName(Sim actor,GameObject target,InteractionObjectPair pair){return global::Elanvr.OpenForBusiness.OFBLocalization.Text("Reponer prendas");}

   protected override bool Test(Sim actor,GameObject target,bool auto,ref GreyedOutTooltipCallback tip){using(BusinessTravel.Assume(actor,target,auto)){StockData stock=Registry.StockFor(target);BusinessData business=Registry.ForStock(stock);ClothingRack rack=target as ClothingRack;return Bootstrap.Ready&&ClothingRackUse.Available(actor,rack)&&stock!=null&&stock.Clothing&&!stock.Removed&&rack.Quantity<rack.Maximum&&business!=null&&(Registry.Owns(actor,business)||business.Employee(actor.SimDescription.SimDescriptionId)!=null);}}

  }

  public static readonly InteractionDefinition Singleton=new Definition();

  protected override bool Run()

  {

   if(!BusinessTravel.Arrive(Actor,Target,Autonomous))return false;
   StockData stock=Registry.StockFor(Target);if(stock==null||!stock.Clothing)return false;using(ClothingRackUse rackUse=ClothingRackUse.Claim(Actor,Target as ClothingRack)){if(rackUse==null||!ClothingActions.RouteRack(Actor,Target as ClothingRack))return false;

   StandardEntry(false);BeginCommodityUpdates();bool done=false;try{

    int badge=Registry.Talents(Actor.SimDescription.SimDescriptionId).Badge(BadgeKind.Restock);

    using(BadgePractice badgePractice=TalentBadges.Begin(Actor,BadgeKind.Restock,640,false))using(TradeAnimationSession motion=TradeAnimationSession.Restock(Actor)){if(!motion.Phase("Start",true))return false;int amount=0;ClothingRetail.RestockQuote(stock,Actor,out amount);bool ran=motion.RestockWork(BadgeServiceRules.ClothingRestockLoops(amount,ClothingRules.RestockUnitsPerLoop,badge));if(!ran||!motion.Phase("End",true)||!motion.RestockEventsComplete)return false;motion.Stop();}

    done=ClothingRetail.Restock(stock,Actor);return done;

   }finally{EndCommodityUpdates(done);StandardExit(false,true);}}

  }

 }

}

