using System;
using System.Collections.Generic;
using Sims3.Gameplay;
using Sims3.Gameplay.Abstracts;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.Autonomy;
using Sims3.Gameplay.CAS;
using Sims3.Gameplay.Interactions;
using Sims3.Gameplay.Objects.ElanvrBusiness;
using Sims3.SimIFace;
using Sims3.SimIFace.CAS;
using Sims3.UI;
namespace Elanvr.OpenForBusiness
{
 public sealed class PetShopInteraction:Interaction<Sim,PetShopDisplay>
 {
  public enum Command{Buy,ChangeBreed,Restock,Browse}
  [DoesntRequireTuning]public sealed class Definition:InteractionDefinition<Sim,PetShopDisplay,PetShopInteraction>
  {
   public Command Action;public Definition(){}public Definition(Command action){Action=action;}
   public override string[] GetPath(bool female){return new string[0];}
   protected override string GetInteractionName(Sim a,PetShopDisplay t,InteractionObjectPair p){return Action==Command.Browse?OFBLocalization.Text("Examinar"):Action==Command.Buy?OFBLocalization.Text("Comprar"):Action==Command.ChangeBreed?OFBLocalization.Text("Cambiar raza para vender"):OFBLocalization.Text("Reponer");}
   protected override bool Test(Sim a,PetShopDisplay t,bool auto,ref GreyedOutTooltipCallback tip){using(BusinessTravel.Assume(a,t,auto))return TestHere(a,t,auto,ref tip);}private bool TestHere(Sim a,PetShopDisplay t,bool auto,ref GreyedOutTooltipCallback tip)
   {
    if(auto||!Bootstrap.Ready||ModRemoval.InProgress||a==null||t==null||t.HasBeenDestroyed||!t.InWorld||BusinessTravel.LotOf(a)!=t.LotCurrent||a.SimDescription==null||!a.SimDescription.ChildOrAbove||!a.SimDescription.IsHuman)return false;
    if(!PetShop.Installed){tip=delegate{return OFBLocalization.Text("Necesitas Los Sims 3 ¡Vaya fauna! para usar este objeto.");};return false;}
    BusinessData b=Registry.At(t.LotCurrent);
    if(Action==Command.Buy||Action==Command.Browse){if(b==null||!b.Open||Registry.StockFor(t)==null||t.NotForSale||!t.Ready||!a.IsSelectable||Registry.Owns(a,b)||t.ReservedBy!=0)return false;if(!MixedBusiness.CanStartService(Market.Visit(a,b))){MixedBusiness.Busy(a,b,false,ref tip);return false;}
     if(!PetOwnership.CanAccept(a.Household,t.Species,0)){tip=delegate{return OFBLocalization.Text("Lo siento, pero en casa no nos queda sitio para otra mascota.");};return false;}return true;}
    bool allowed=b!=null&&(Registry.Owns(a,b)||b.Employee(a.SimDescription.SimDescriptionId)!=null);
    return allowed&&t.ReservedBy==0&&(Action==Command.Restock?!t.Stocked:Registry.Owns(a,b)&&t.Stocked&&!t.NotForSale&&Registry.StockFor(t)!=null);
   }
  }
  public static void Bind(PetShopDisplay display)
  {RemoveAll(display,new Definition());foreach(Command action in new[]{Command.Buy,Command.ChangeBreed,Command.Browse})display.AddInteraction(new Definition(action));PetDisplayManagement.Bind(display);RemoveAll(display,new RestockItem.Definition());StockData stock=Registry.StockFor(display);if(stock!=null){RemoveAll(display,new RestockItem.Definition(stock));display.AddInteraction(new RestockItem.Definition(stock));}}
  public static void RemoveAll(GameObject display,InteractionDefinition definition)
  {if(display.Interactions==null)return;foreach(InteractionObjectPair pair in new List<InteractionObjectPair>(display.Interactions))if(pair!=null&&pair.InteractionDefinition!=null&&pair.InteractionDefinition.GetType()==definition.GetType())display.RemoveInteractionByType(definition);}
   protected override bool Run()
  {if(!BusinessTravel.Arrive(Actor,Target,Autonomous))return false;
   Definition d=InteractionDefinition as Definition;BusinessData b=Registry.At(Target.LotCurrent);if(d==null||b==null||!PetShop.Installed||Target.ReservedBy!=0)return false;
   int generation=Bootstrap.Generation;ulong id=Actor.SimDescription.SimDescriptionId;PetOwnershipData candidate=null;Target.ReservedBy=id;bool success=false;
   try{
    if(!Actor.RouteToSlotAndCheckInUse(Target,Slot.RoutingSlot_0))return false;
    if(!Bootstrap.Ready||generation!=Bootstrap.Generation||Target.HasBeenDestroyed||Actor.LotCurrent!=Target.LotCurrent||Registry.At(Target.LotCurrent)!=b)return false;
    if(d.Action==Command.Restock){if(!Registry.Owns(Actor,b)&&b.Employee(id)==null)return false;return PetShop.Restock(Registry.StockFor(Target),Actor);}
    if(d.Action==Command.ChangeBreed){if(!Registry.Owns(Actor,b)||!Target.Stocked)return false;candidate=PetSelectionDialog.Choose(Actor,Target,0,true);if(candidate==null)return false;
     if(!Bootstrap.Ready||generation!=Bootstrap.Generation||!Registry.Owns(Actor,b)||Target.HasBeenDestroyed)return false;
     PetOwnership.Discard(Target.Animal);Target.Animal=candidate;Target.AnimalDisplayOwner=Target.ObjectId.Value;Target.BreedOutfitName=PetSelectionDialog.LastBreedOutfit;Target.BreedName=PetSelectionDialog.LastBreedName;Target.DisplayGender=candidate.Pet.Gender;Target.PreferredSpecies=candidate.Pet.Species;candidate=null;PetShop.Bind(Target);return true;}
    if(d.Action==Command.Browse){if(!b.Open||!Target.Ready||Registry.StockFor(Target)==null||Registry.Owns(Actor,b))return false;StandardEntry();BeginCommodityUpdates();bool viewed=false;try{Actor.LoopIdle();viewed=DoTimedLoop(10,ExitReason.Default);return viewed;}finally{EndCommodityUpdates(viewed);StandardExit();}}
    if(!PetShopRules.CanDirect(Bootstrap.Ready,b.Open,Target.Ready,Actor.IsSelectable,Registry.Owns(Actor,b),!MixedBusiness.CanStartService(Market.Visit(Actor,b))))return false;
    StockData stock=Registry.StockFor(Target);if(stock==null||stock.Removed||Target.NotForSale)return false;int price=stock.Price;if(Actor.FamilyFunds<price){Bootstrap.Notify(Actor,OFBLocalization.Text("Lástima, no tienes suficiente dinero para comprar esta mascota."),true);return false;}
    candidate=PetSelectionDialog.Choose(Actor,Target,price,false);if(candidate==null)return false;
    if(!Bootstrap.Ready||generation!=Bootstrap.Generation||Target.HasBeenDestroyed||Registry.At(Target.LotCurrent)!=b||!b.Open||!Target.Stocked||Actor.LotCurrent!=Target.LotCurrent)return false;
    if(!PetShopAnimation.Play(Actor,Target)||!Bootstrap.Ready||generation!=Bootstrap.Generation)return false;
    PetPurchaseData purchase=new PetPurchaseData{World=b.World,Price=price,BuyerId=id,BuyerHouseholdId=Actor.Household.HouseholdId,SellerHouseholdId=b.OwnerHouseholdId,PublicSeller=b.PublicCommunity,Animal=candidate,Confirmed=true,Species=candidate.Pet.Species,Gender=candidate.Pet.Gender,Name=candidate.Pet.FirstName};
    PetShop.Add(purchase);PetDirectTrade trade=new PetDirectTrade(purchase,Actor,b,Target);
    if(!Transaction.Execute(purchase.Receipt,trade)){purchase.Done=true;return false;}
    PetOwnership.Commit(candidate,Actor.Household);candidate=null;success=true;Target.Stocked=false;PetOwnership.Discard(Target.Animal);Target.Animal=null;PetShop.Sync(Target,stock);
    if(!b.PublicCommunity){b.Revenue+=price;b.Sales++;b.Record(Bootstrap.Now,new LedgerText("Compra de mascota"),price);b.Customer(id).Purchases++;}
    Bootstrap.Trace("PET_DIRECT_PAID; buyer="+id+"; price="+price+"; pet="+purchase.Animal.PetId);PetShop.Finish(purchase);return true;
   }catch(ResetException){throw;}catch(Exception ex){Bootstrap.Error("PetShop.Interaction",ex);return success;}
   finally{PetOwnership.Discard(candidate);if(!Target.HasBeenDestroyed&&Target.ReservedBy==id)Target.ReservedBy=0;}
  }
 }
 public sealed class PetDisplayManagement:ImmediateInteraction<Sim,PetShopDisplay>
 {
  public enum Command{Price,PriceType,ShowObject}
  [DoesntRequireTuning]public sealed class Definition:ImmediateInteractionDefinition<Sim,PetShopDisplay,PetDisplayManagement>
  {
   public Command Action;public Definition(){}public Definition(Command action){Action=action;}
   public override string[] GetPath(bool female){return new string[0];}
   protected override string GetInteractionName(Sim a,PetShopDisplay t,InteractionObjectPair p){return Action==Command.Price?OFBLocalization.Text("Cambiar precio"):Action==Command.PriceType?OFBLocalization.Text("Ajustar precio para este tipo de artículo"):OFBLocalization.Text("Mostrar objeto");}
   protected override bool Test(Sim a,PetShopDisplay t,bool auto,ref GreyedOutTooltipCallback tip){using(BusinessTravel.Assume(a,t,auto))return TestHere(a,t,auto,ref tip);}private bool TestHere(Sim a,PetShopDisplay t,bool auto,ref GreyedOutTooltipCallback tip){if(auto||!Bootstrap.Ready||ModRemoval.InProgress||!PetShop.Installed||a==null||a.SimDescription==null||!a.SimDescription.IsHuman||!a.SimDescription.ChildOrAbove||t==null||t.HasBeenDestroyed||!t.InWorld||BusinessTravel.LotOf(a)!=t.LotCurrent)return false;BusinessData b=Registry.At(t.LotCurrent);StockData stock=Registry.StockFor(t);return Registry.Owns(a,b)&&stock!=null&&stock.Pets&&!stock.Removed&&(Action!=Command.ShowObject||b.Open&&t.Ready);}
  }
  public static void Bind(PetShopDisplay display){PetShopInteraction.RemoveAll(display,new Definition());foreach(Command action in new[]{Command.Price,Command.PriceType,Command.ShowObject})display.AddInteraction(new Definition(action));}
  protected override bool Run()
  {if(BusinessTravel.Defer(Actor,Target,InteractionDefinition,Autonomous))return true;
   try{Definition definition=InteractionDefinition as Definition;BusinessData b=Registry.At(Target.LotCurrent);StockData stock=Registry.StockFor(Target);int generation=Bootstrap.Generation;
    if(definition==null||!Bootstrap.Ready||ModRemoval.InProgress||!Registry.Owns(Actor,b)||stock==null||stock.Removed)return false;
    if(definition.Action!=Command.ShowObject)return PetPriceDialog.Show(Actor,b,Target,definition.Action==Command.PriceType);
    BusinessSession session=Market.Session(b,false);if(session==null||!stock.Available)return false;List<ObjectPicker.RowInfo> rows=new List<ObjectPicker.RowInfo>();foreach(VisitData visit in session.Customers)if(visit.Sim!=null&&!visit.Completed&&visit.Phase==VisitPhase.Browsing)rows.Add(BusinessUI.Row(visit,visit.Sim.SimDescription.FullName,""));
    VisitData selected=BusinessUI.Pick(OFBLocalization.Text("Mostrar un producto al cliente"),rows)as VisitData;
    if(!Bootstrap.Ready||generation!=Bootstrap.Generation||Target.HasBeenDestroyed||Registry.StockFor(Target)!=stock||!Registry.Owns(Actor,b)||!stock.Available||selected==null||selected.Business!=b||!session.Customers.Contains(selected))return false;
    return CustomerOffer.SelectForCustomer(selected,stock,true);
   }catch(ResetException){throw;}catch(Exception ex){Bootstrap.Error("PetShop.Manage",ex);return false;}
  }
 }
 public sealed class PetDirectTrade:ITrade
 {
  private readonly PetPurchaseData Purchase;private readonly Sim Buyer;private readonly BusinessData Business;private readonly PetShopDisplay Display;
  public PetDirectTrade(PetPurchaseData p,Sim buyer,BusinessData b,PetShopDisplay display){Purchase=p;Buyer=buyer;Business=b;Display=display;}
  public int Price{get{return Purchase.Price;}}
  public bool Validate(){return Bootstrap.Ready&&!ModRemoval.InProgress&&Purchase.World==(int)GameUtils.GetCurrentWorld()&&Registry.Data.Businesses.Contains(Business)&&Business.Open&&Market.OwnsBusinessProperty(Business)&&Registry.ForStock(Registry.StockFor(Display))==Business&&Registry.StockFor(Display).Price==Price&&!Display.HasBeenDestroyed&&Display.Ready&&Buyer!=null&&!Buyer.HasBeenDestroyed&&Buyer.IsSelectable&&!Registry.Owns(Buyer,Business)&&Buyer.Household!=null&&Buyer.Household.HouseholdId==Purchase.BuyerHouseholdId&&Buyer.LotCurrent==Display.LotCurrent&&Buyer.FamilyFunds>=Price&&Price>0&&PetOwnership.CanAccept(Buyer.Household,Purchase.Species,PetShop.Pending(Buyer.Household))&&PetOwnership.CanTransfer(Purchase.Animal,Buyer.Household);}
  public bool MoveItem(){return PetOwnership.Move(Purchase.Animal,Buyer.Household);}
  public void UndoItemMove(){PetOwnership.Undo(Purchase.Animal);}
  public void ChangeBuyerFunds(int amount){Buyer.Household.ModifyFamilyFunds(amount);}
  public void ChangeSellerFunds(int amount){if(!Purchase.PublicSeller){Household seller=Household.Find(Purchase.SellerHouseholdId);if(seller==null)throw new InvalidOperationException("Pet seller household no longer exists.");seller.ModifyFamilyFunds(amount);}}
 }
 public sealed class PetShopBrowse:Interaction<Sim,PetShopDisplay>
 {
  [DoesntRequireTuning]public sealed class Definition:InteractionDefinition<Sim,PetShopDisplay,PetShopBrowse>
  {public StockData Stock;public Definition(){}public Definition(StockData s){Stock=s;}protected override string GetInteractionName(Sim a,PetShopDisplay t,InteractionObjectPair p){return OFBLocalization.Text("Comprar");}protected override bool Test(Sim a,PetShopDisplay t,bool auto,ref GreyedOutTooltipCallback tip){return Bootstrap.Ready&&a!=null&&!a.IsSelectable&&Stock!=null&&Stock.Available&&t!=null&&t.Ready;}}
  protected override bool Run()
  {
   Definition d=InteractionDefinition as Definition;StockData stock=d==null?null:d.Stock;BusinessData b=Registry.ForStock(stock);VisitData visit=b==null?null:Market.Visit(Actor,b);CustomerBrain brain=null;
   bool bought=false,entered=false,reserved=false;string result="unavailable";int generation=Bootstrap.Generation;
   try{
    if(stock==null||b==null||!b.Open||Actor.IsSelectable||Target==null||!Target.Ready||Target.ReservedBy!=0)return false;
    BusinessSession session=Market.Session(b,true);visit=session.Find(Actor.SimDescription.SimDescriptionId)??session.Admit(Actor);
    if(visit==null||!MixedBusiness.CanBrowsePets(visit)||!PetShop.CanNpcBuy(visit,Target)){result="capacity_or_visit";return false;}
    Target.ReservedBy=visit.SimId;reserved=true;result="route_failed";
    if(!Actor.RouteToSlotAndCheckInUse(Target,Slot.RoutingSlot_0))return false;
    result="stock_changed";if(!Bootstrap.Ready||generation!=Bootstrap.Generation||!stock.Available||!b.Open)return false;
    visit.Stock=stock;visit.Activity=CustomerActivity.Shopping;brain=CustomerBehaviour.Brain(visit);if(brain.DecisionRecorded||brain.ProductKey!=Target.ObjectId.Value)brain.NewProduct(CustomerBehaviour.OfferedPrice(visit,stock),stock.Value);brain.ProductKey=Target.ObjectId.Value;
    StandardEntry();entered=true;BeginCommodityUpdates();
    result="owner_changed";if(!RetailConsideration.Begin(visit,stock,this))return false;
    while(Bootstrap.Ready&&generation==Bootstrap.Generation&&b.Open&&stock.Available&&visit.Stock==stock&&visit.Phase==VisitPhase.Browsing&&!brain.NeedsHelp&&brain.Interest<99&&!CustomerRules.BrowseFailed(brain)){
     result="cancelled";if(!DoTimedLoop(1,ExitReason.Default))return false;
     result="owner_changed";if(!Bootstrap.Ready||generation!=Bootstrap.Generation||!RetailConsideration.Considering(visit))return false;RetailConsideration.Advance(visit,stock,this);
    }
    result="stock_changed";if(!Bootstrap.Ready||generation!=Bootstrap.Generation||!stock.Available||visit.Stock!=stock||!b.Open)return false;
    bool buy=brain.Interest>=99&&CustomerBehaviour.Afford(visit,stock)&&PetShop.CanNpcBuy(visit,Target);
    result=brain.NeedsHelp?"needs_help":brain.Interest<99?"rejected":!CustomerBehaviour.Afford(visit,stock)?"funds":"capacity";
    if(buy){result="animation_cancelled";if(!PetShopAnimation.Play(Actor,Target)||!Bootstrap.Ready||generation!=Bootstrap.Generation)return false;buy=PetShop.TakeNpc(visit,stock);bought=buy;result=bought?"basket_added":"basket_failed";}
    CustomerBehaviour.Decision(visit,stock,buy);if(bought){CustomerBasket.EnsureCarry(visit);if(Bootstrap.Ready&&generation==Bootstrap.Generation&&CustomerBehaviour.WantsToLeave(visit))session.BeginCheckout(visit);}return true;
   }catch(ResetException){result="reset";throw;}catch(Exception ex){result="exception";Bootstrap.Error("PetShop.Browse",ex);return false;}
   finally{
    Bootstrap.Trace("PET_BROWSE_RESULT; buyer="+(visit==null?0:visit.SimId)+"; display="+(Target==null?"none":Target.ObjectId.ToString())+"; result="+result+"; interest="+(brain==null?-1:brain.Interest)+"; cycles="+(brain==null?0:brain.BrowseCycles)+"; minutes="+(brain==null?0:brain.BrowseMinutes));
    RetailConsideration.End(visit,this);if(entered){EndCommodityUpdates(bought);StandardExit();}if(reserved&&!Target.HasBeenDestroyed&&Target.ReservedBy==visit.SimId)Target.ReservedBy=0;
   }
  }
 }
 public static class PetShopAnimation
 {
  public static bool Play(Sim actor,PetShopDisplay display)
  {StateMachineClient driver=null;try{driver=StateMachineClient.Acquire(actor,actor.SimDescription.Child?"ElanvrOFBPetDisplayBuyChild":"ElanvrOFBPetDisplayBuy");if(driver==null)return false;driver.SetActor("x",actor);driver.EnterState("x","Enter");driver.RequestState("x","Start");driver.RequestState("x","Exit");return !actor.HasExitReason(ExitReason.Default);}finally{if(driver!=null){driver.Reset();driver.Dispose();}}}
 }
}
