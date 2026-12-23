using System;
using System.Collections.Generic;
using Sims3.Gameplay;
using Sims3.Gameplay.Abstracts;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.Autonomy;
using Sims3.Gameplay.CAS;
using Sims3.Gameplay.Core;
using Sims3.Gameplay.Interactions;
using Sims3.Gameplay.Objects.ElanvrBusiness;
using Sims3.Gameplay.Utilities;
using Sims3.SimIFace;
using Sims3.SimIFace.CAS;
using Sims3.UI;
namespace Elanvr.OpenForBusiness
{
 public static class PetShop
 {
  [Persistable(false)]private static readonly Dictionary<PetShopDisplay,int> Creating=new Dictionary<PetShopDisplay,int>();
  [Persistable(false)]private static bool Prompting;
  public static bool Installed{get{return GameUtils.IsInstalled(ProductVersion.EP5);}}
  public static bool Fixture(GameObject obj){return obj is PetShopDisplay||obj is PetSaleToken;}
  public static bool IsDisplayPet(Sim sim)
  {if(sim==null)return false;foreach(PetShopDisplay d in Sims3.Gameplay.Queries.GetObjects<PetShopDisplay>())if(d.AnimalDisplayOwner==d.ObjectId.Value&&d.Animal!=null&&d.Animal.Pet!=null&&d.Animal.Pet.CreatedSim==sim)return true;return false;}
  public static void Bind(PetShopDisplay display)
  {
   if(display==null||display.HasBeenDestroyed)return;
   if(display.AnimalDisplayOwner!=display.ObjectId.Value){display.Animal=null;display.AnimalDisplayOwner=display.ObjectId.Value;display.ReservedBy=0;display.SaleStateVersion=0;}
   if(!Installed||!display.InWorld||display.IsOnHandTool){PetShopInteraction.Bind(display);return;}
   BusinessData business=Registry.At(display.LotCurrent);
   if(business==null&&ClothingCommunity.Unowned(display.LotCurrent))business=ClothingCommunity.EnsureRetail(display.LotCurrent);
   // 0.32.0 populated every owned case implicitly. Migrate that state once;
    // a subsequent explicit Mark is persisted and never cleared on load.
   if(display.SaleStateVersion==0){display.SaleStateVersion=1;if(business!=null&&business.PublicCommunity){display.NotForSale=false;display.Stocked=true;}else{StockData automatic=Registry.StockFor(display);if(automatic!=null)Unmark(automatic);display.NotForSale=true;display.Stocked=false;PetOwnership.Discard(display.Animal);display.Animal=null;}Bootstrap.Trace("PET_SALE_POLICY; object="+display.ObjectId+"; automatic="+(business!=null&&business.PublicCommunity));}
   StockData prior=Registry.StockFor(display);if(prior!=null&&Registry.ForStock(prior)!=business){foreach(BusinessSession session in Market.Sessions)session.ReleaseStock(prior);prior.Removed=true;prior.Sign=null;}
   if(business!=null&&!display.NotForSale&&Registry.StockFor(display)==null){StockData stock=new StockData{World=business.World,LotId=business.LotId,Display=display,Pets=true,Value=business.PublicCommunity?PetShopRules.PublicPrice:PetShopRules.WholesaleValue,PricePercent=business.PublicCommunity?100:(business.PricePercent==100?PetShopRules.DefaultPricePercent:business.PricePercent),Name=display.CatalogName,Position=display.Position,Forward=display.ForwardVector};Registry.Data.Stock.Add(stock);Sync(display,stock);}
   PetShopInteraction.Bind(display);EnsureAnimal(display);
  }
  public static StockData Mark(BusinessData business,PetShopDisplay display)
  {if(business==null||display==null||display.HasBeenDestroyed||!Installed||!display.InWorld||display.IsOnHandTool||Registry.At(display.LotCurrent)!=business)return null;StockData existing=Registry.StockFor(display);if(existing!=null)return existing;display.SaleStateVersion=1;display.AnimalDisplayOwner=display.ObjectId.Value;display.NotForSale=false;display.Stocked=true;Bind(display);return Registry.StockFor(display);}
  public static void Unmark(StockData stock)
  {if(stock==null||stock.Removed)return;foreach(BusinessSession session in Market.Sessions)session.ReleaseStock(stock);PetShopDisplay display=stock.Display as PetShopDisplay;stock.Removed=true;stock.Sign=null;stock.Template=null;if(display!=null&&!display.HasBeenDestroyed){display.NotForSale=true;display.Stocked=false;PetOwnership.Discard(display.Animal);display.Animal=null;Bootstrap.Bind(display);}}
  public static void Sync(PetShopDisplay display,StockData stock)
  {if(stock==null)return;stock.Pets=true;stock.Template=null;stock.Display=display;stock.SoldOut=!display.Stocked;stock.Sign=stock.SoldOut?display:null;stock.Position=display.Position;stock.Forward=display.ForwardVector;}
  private static void EnsureAnimal(PetShopDisplay display)
  {
   if(!Bootstrap.Ready||!Installed||ModRemoval.InProgress||display.HasBeenDestroyed||!display.InWorld||display.IsOnHandTool||display.NotForSale||Registry.StockFor(display)==null||!display.Stocked)return;
   if(PetOwnership.IsHeld(display.Animal)){PlaceAnimal(display);return;}
   if(Creating.ContainsKey(display))return;int generation=Bootstrap.Generation;Creating.Add(display,generation);
   Bootstrap.Defer(delegate{
    PetOwnershipData created=null;
    try{
     if(!Bootstrap.Ready||generation!=Bootstrap.Generation||display.HasBeenDestroyed||!display.Stocked||!display.InWorld||display.IsOnHandTool)return;
     CASAgeGenderFlags species=PetOwnership.SpeciesAllowed(display.PreferredSpecies)?display.PreferredSpecies:display.Species;PetBreed breed=null;foreach(PetBreed candidate in PetOwnership.Breeds(species))if(candidate.OutfitName==display.BreedOutfitName){breed=candidate;break;}
     created=PetOwnership.Create(species,CASAgeGenderFlags.Adult,display.DisplayGender,breed);
     if(created==null||!Bootstrap.Ready||generation!=Bootstrap.Generation||display.HasBeenDestroyed||!display.Stocked||!display.InWorld||display.IsOnHandTool)return;
     if(PetOwnership.IsHeld(display.Animal))return;
     display.Animal=created;display.AnimalDisplayOwner=display.ObjectId.Value;created=null;PlaceAnimal(display);
    }catch(ResetException){throw;}catch(Exception ex){Bootstrap.Error("PetDisplay.Create",ex);}finally{PetOwnership.Discard(created);int pending;if(Creating.TryGetValue(display,out pending)&&pending==generation)Creating.Remove(display);}
   });
  }
  private static void PlaceAnimal(PetShopDisplay display)
  {
   if(display.AnimalDisplayOwner!=display.ObjectId.Value||!PetOwnership.IsHeld(display.Animal)||display.IsOnHandTool)return;
   int generation=Bootstrap.Generation;PetOwnershipData animal=display.Animal;Sim sim=animal.Pet.CreatedSim;
   if(sim==null){sim=display.Animal.Pet.Instantiate(display.GetSlotPosition(Slot.ContainmentSlot_0));if(sim==null)return;}
   if(!Bootstrap.Ready||generation!=Bootstrap.Generation||display.HasBeenDestroyed||display.Animal!=animal||!PetOwnership.IsHeld(animal)||!display.Stocked||display.IsOnHandTool||sim.HasBeenDestroyed)return;
   if(sim.Parent!=display){if(sim.Parent!=null)return;sim.SetForward(display.ForwardVector);if(!sim.ParentToSlot(display,Slot.ContainmentSlot_0))return;}
   foreach(uint footprint in sim.GetFootprintNameHashes())sim.DisableFootprint(footprint);
   PetDisplayWait.CancelAutonomous(sim,display);
   if(sim.Motives!=null)foreach(CommodityKind kind in new[]{CommodityKind.Hunger,CommodityKind.Energy,CommodityKind.Bladder,CommodityKind.Hygiene,CommodityKind.Social,CommodityKind.Fun})if(sim.Motives.GetValue(kind)<50)sim.Motives.SetValue(kind,100);
   bool waiting=sim.CurrentInteraction is PetDisplayWait;
   if(!waiting&&sim.InteractionQueue!=null){foreach(InteractionInstance action in sim.InteractionQueue.InteractionList)if(action is PetDisplayWait)waiting=true;if(!waiting)sim.InteractionQueue.Add(new PetDisplayWait.Definition().CreateInstance(display,sim,new InteractionPriority(InteractionPriorityLevel.CriticalNPCBehavior),false,false));}
  }
  public static void Refresh()
  {
   if(!Bootstrap.Ready||!Installed||ModRemoval.InProgress)return;
   foreach(PetShopDisplay display in Sims3.Gameplay.Queries.GetObjects<PetShopDisplay>())if(!display.HasBeenDestroyed&&display.InWorld&&!display.IsOnHandTool){
    BusinessData business=Registry.At(display.LotCurrent);if(business==null){Bind(display);continue;}
    if(business.PublicCommunity&&!display.NotForSale&&!display.Stocked)display.Stocked=true;
    StockData stock=Registry.StockFor(display);if(stock==null)Bind(display);else{Sync(display,stock);EnsureAnimal(display);}
   }
   ProcessPurchases();
#if GAME
   SmallPetRetail.Tick();
#endif

  }
  public static void RecoverStock(StockData stock)
  {PetShopDisplay display=stock.Display as PetShopDisplay??stock.Sign as PetShopDisplay;if(display==null||display.HasBeenDestroyed||!display.InWorld){stock.Removed=true;return;}Sync(display,stock);}
  public static bool Restock(StockData stock,Sim worker)
  {
   PetShopDisplay display=stock==null?null:stock.Display as PetShopDisplay;BusinessData business=Registry.ForStock(stock);Household owner=Registry.Household(business);
   if(display==null||display.HasBeenDestroyed||display.Stocked||worker==null||worker.LotCurrent!=display.LotCurrent||business==null||owner==null||!Market.OwnsBusinessProperty(business)||!Registry.Owns(worker,business)&&business.Employee(worker.SimDescription.SimDescriptionId)==null)return false;
   int cost=business.PublicCommunity?0:Market.CostToRestock(stock);if(owner.FamilyFunds<cost)return false;
   owner.ModifyFamilyFunds(-cost);display.Stocked=true;business.StockExpenses+=cost;business.Record(Bootstrap.Now,new LedgerText("Reponer mascotas"),-cost);Sync(display,stock);EnsureAnimal(display);TalentBadges.Completed(worker,BadgeKind.Restock);return true;
  }
  public static bool CanNpcBuy(VisitData visit,PetShopDisplay display)
  {
   if(visit==null||visit.Sim==null||display==null||!display.Ready)return false;
   Household household=visit.Sim.Household;if(household==null)return false;
   if(household.LotHome==null||household==Household.NpcHousehold)return true;
   return PetOwnership.CanAccept(household,display.Animal.Pet.Species,Pending(household));
  }
  public static int Pending(Household household){return PetShopCheckout.Pending(household);}
  public static bool TakeNpc(VisitData visit,StockData stock)
  {
   PetShopDisplay display=stock==null?null:stock.Display as PetShopDisplay;
   if(!Bootstrap.Ready||!Installed||visit==null||visit.Sim==null||visit.Sim.IsSelectable||visit.Phase!=VisitPhase.Browsing||visit.Completed||stock==null||!stock.Available||!CanNpcBuy(visit,display)||visit.Business!=Registry.ForStock(stock))return false;
   int price=CustomerBehaviour.OfferedPrice(visit,stock);if(price<1||price>CustomerBehaviour.Budget(visit))return false;
   // The receipt OBJD is group 0; EP5 is required for the animals, not
   // for this hidden merchandise token. The native factory uses the group
   // derived from ProductVersion and does not search other groups.
   PetSaleToken token=GlobalFunctions.CreateObjectOutOfWorld("ElanvrOFBPetSaleToken",ProductVersion.BaseGame)as PetSaleToken;
   if(token==null){Bootstrap.Trace("PET_TOKEN_FACTORY_FAILED; buyer="+visit.SimId+"; display="+display.ObjectId+"; product=ElanvrOFBPetSaleToken; group=0");return false;}
   Household buyer=visit.Sim.Household;
   token.Purchase=new PetPurchaseData{World=stock.World,BuyerId=visit.SimId,BuyerHouseholdId=buyer.HouseholdId,SellerHouseholdId=visit.Business.OwnerHouseholdId,PublicSeller=visit.Business.PublicCommunity,Price=price,Species=display.Animal.Pet.Species,Gender=display.Animal.Pet.Gender,OutfitName=display.BreedOutfitName,BreedName=display.BreedName,NeedsConfirmation=buyer!=Household.NpcHousehold&&buyer.LotHome!=null};
   Household.GetPersistGroup().AttachObject(token);BasketItem item=new BasketItem{Stock=stock,Object=token,Price=price,OwnerHouseholdId=visit.Business.OwnerHouseholdId,Refund=visit.Business.PublicCommunity?0:Market.CostToRestock(stock)};
   if(visit.BasketItems==null)visit.BasketItems=new List<BasketItem>();visit.BasketItems.Add(item);if(!visit.Basket.Contains(stock))visit.Basket.Add(stock);
   display.Stocked=false;PetOwnership.Discard(display.Animal);display.Animal=null;Sync(display,stock);
   visit.Stock=null;Bootstrap.Trace("PET_NPC_BASKET; buyer="+visit.SimId+"; price="+price+"; confirmation="+token.Purchase.NeedsConfirmation);return true;
  }
  public static bool Return(BasketItem item)
  {
   PetSaleToken token=item==null?null:item.Object as PetSaleToken;if(token==null||token.Paid||item.Paid||item.Returned)return false;
   // Cleanup can be retried after Destroy has already taken effect. Never
   // convert a restored pet into a later wholesale refund on that retry.
   if(token.HasBeenDestroyed){if(!token.ReturnRestored&&!token.ReturnCredited)return false;item.Returned=true;item.Object=null;return true;}
   PetPurchaseData purchase=token.Purchase;if(purchase==null||purchase.World!=(int)GameUtils.GetCurrentWorld())return false;
   StockData stock=item.Stock;BusinessData business=Registry.ForStock(stock);PetShopDisplay display=stock==null?null:stock.Display as PetShopDisplay;
   bool originalBusiness=business!=null&&Registry.Data.Businesses.Contains(business)&&business.World==purchase.World&&business.OwnerHouseholdId==purchase.SellerHouseholdId&&item.OwnerHouseholdId==purchase.SellerHouseholdId&&business.PublicCommunity==purchase.PublicSeller;
   if(!token.ReturnRestored&&!token.ReturnCredited){
    bool restore=originalBusiness&&stock!=null&&stock.Pets&&!stock.Removed&&stock.World==purchase.World&&Registry.Data.Stock.Contains(stock)&&display!=null&&!display.HasBeenDestroyed&&display.InWorld&&!display.IsOnHandTool&&!display.NotForSale&&!display.Stocked&&Registry.StockFor(display)==stock&&Registry.At(display.LotCurrent)==business&&Market.OwnsBusinessProperty(business);
    if(restore){display.Stocked=true;Sync(display,stock);token.ReturnRestored=true;EnsureAnimal(display);}
    else{
     // A clerk may already have paid to refill the case. Its existing animal
     // stays in place; refund only the original captured wholesale value.
     int amount=purchase.PublicSeller?0:Math.Max(0,item.Refund);Household seller=Household.Find(purchase.SellerHouseholdId);
     if(amount==0||seller==null)token.ReturnCredited=true;
     else{int before=seller.FamilyFunds;try{seller.ModifyFamilyFunds(amount);token.ReturnCredited=true;}catch(ResetException){if(seller.FamilyFunds==before+amount)token.ReturnCredited=true;throw;}catch{if(seller.FamilyFunds==before+amount)token.ReturnCredited=true;else throw;}}
    }
   }
   if(token.ReturnCredited&&!token.ReturnRecorded){token.ReturnRecorded=true;if(originalBusiness&&!purchase.PublicSeller){int amount=Math.Max(0,item.Refund);business.StockExpenses-=amount;business.Record(Bootstrap.Now,new LedgerText("Devolución de compra abandonada"),amount);}}
   if(token.Parent!=null)token.UnParent();token.Destroy();item.Returned=true;item.Object=null;return true;
  }
  public static void CommitNpc(List<BasketItem> items)
  {
   foreach(BasketItem item in items){PetSaleToken token=item==null?null:item.Object as PetSaleToken;if(token==null||token.HasBeenDestroyed||token.Paid)continue;token.Paid=true;PetPurchaseData purchase=token.Purchase;
    if(purchase!=null&&purchase.NeedsConfirmation){purchase.Receipt.Completed=true;if(Registry.Data.PetPurchases==null)Registry.Data.PetPurchases=new List<PetPurchaseData>();if(!Registry.Data.PetPurchases.Contains(purchase))Registry.Data.PetPurchases.Add(purchase);}
    token.Destroy();
   }
  }
  public static void Add(PetPurchaseData purchase){if(Registry.Data.PetPurchases==null)Registry.Data.PetPurchases=new List<PetPurchaseData>();if(!Registry.Data.PetPurchases.Contains(purchase))Registry.Data.PetPurchases.Add(purchase);}
  private static void ProcessPurchases()
  {
   if(Registry.Data.PetPurchases==null)return;
   foreach(PetPurchaseData saved in new List<PetPurchaseData>(Registry.Data.PetPurchases)){
    // C# 3 captures the foreach variable itself. Each queued job needs its
    // own local purchase, otherwise several confirmations target the last one.
    PetPurchaseData purchase=saved;
    if(purchase.World!=(int)GameUtils.GetCurrentWorld()||purchase.Busy||Bootstrap.Now<purchase.RetryAt)continue;
    if(purchase.Done||purchase.Refunded){Registry.Data.PetPurchases.Remove(purchase);continue;}
    if(purchase.Receipt==null||!purchase.Receipt.Completed){try{if(purchase.Animal!=null&&!purchase.Animal.Committed){PetOwnership.Undo(purchase.Animal);PetOwnership.Discard(purchase.Animal);}purchase.Done=true;}catch(ResetException){throw;}catch(Exception ex){Bootstrap.Error("PetPurchase.UnpaidRecovery",ex);purchase.RetryAt=Bootstrap.Now+10;}continue;}
    Household buyer=Household.Find(purchase.BuyerHouseholdId);if(buyer==null)continue;
    if(purchase.BuyerRefunded||purchase.SellerRefunded){try{Refund(purchase,buyer);}catch(ResetException){throw;}catch(Exception ex){Bootstrap.Error("PetPurchase.Refund",ex);purchase.RetryAt=Bootstrap.Now+10;}continue;}
    if(purchase.NeedsConfirmation&&!purchase.Confirmed){
     if(Prompting||buyer!=Household.ActiveHousehold)continue;Prompting=true;purchase.Busy=true;int generation=Bootstrap.Generation;
     Bootstrap.Defer(delegate{try{
      if(!Bootstrap.Ready||generation!=Bootstrap.Generation||buyer!=Household.ActiveHousehold)return;
      bool accept=TwoButtonDialog.Show(OFBLocalization.Text("¿Quieres incorporar esta mascota a tu unidad doméstica?"),OFBLocalization.Text("Aceptar"),OFBLocalization.Text("Cancelar"));
      if(!Bootstrap.Ready||generation!=Bootstrap.Generation||buyer!=Household.ActiveHousehold)return;
      if(!accept||!PetOwnership.CanAccept(buyer,purchase.Species,0)){Refund(purchase,buyer);return;}
      // Remember the answer before a yielding native outfit build. A retry
      // resumes delivery and must not ask again or overwrite an existing pet.
      purchase.Confirmed=true;
     }catch(ResetException){throw;}catch(Exception ex){Bootstrap.Error("PetPurchase.Confirmation",ex);purchase.RetryAt=Bootstrap.Now+10;}finally{purchase.Busy=false;Prompting=false;}});continue;
    }
    purchase.Busy=true;int deliveryGeneration=Bootstrap.Generation;
    Bootstrap.Defer(delegate{bool attemptedMove=false;PetOwnershipData fresh=null;try{
     if(!Bootstrap.Ready||deliveryGeneration!=Bootstrap.Generation||purchase.World!=(int)GameUtils.GetCurrentWorld()||Household.Find(purchase.BuyerHouseholdId)!=buyer)return;
     PetOwnershipData animal=purchase.Animal;
     if(animal!=null&&animal.Committed){Finish(purchase);return;}
     if(animal!=null&&animal.Generated&&animal.Pet!=null&&animal.PetId==animal.Pet.SimDescriptionId&&animal.BuyerHouseholdId==buyer.HouseholdId&&(animal.Pet.Household==null||animal.Pet.Household==Household.NpcHousehold))PetOwnership.Undo(animal);
     if(animal!=null&&animal.Generated&&animal.Pet!=null&&animal.PetId==animal.Pet.SimDescriptionId&&animal.BuyerHouseholdId==buyer.HouseholdId&&animal.Pet.Household==buyer){
      // Household.Add can invoke a callback after installing the new owner.
      // A saved paid transfer at that exact point belongs to this same buyer.
      animal.Moved=true;if(!PetOwnership.Commit(animal,buyer))throw new InvalidOperationException("Could not recover paid pet ownership.");Finish(purchase);return;
     }
     if(animal!=null&&!animal.Generated&&animal.Pet==null){purchase.Animal=null;animal=null;}
     if(animal==null){
      if(!PetOwnership.CanAccept(buyer,purchase.Species,0)){Refund(purchase,buyer);return;}
      fresh=PetOwnership.Create(purchase.Species,CASAgeGenderFlags.Adult,purchase.Gender,Breed(purchase.Species,purchase.OutfitName));
      if(!Bootstrap.Ready||deliveryGeneration!=Bootstrap.Generation||purchase.World!=(int)GameUtils.GetCurrentWorld()||Household.Find(purchase.BuyerHouseholdId)!=buyer)return;
      if(fresh==null){purchase.RetryAt=Bootstrap.Now+10;return;}
      purchase.Animal=animal=fresh;fresh=null;
     }
     // Never replace an unexpected or foreign animal with another candidate.
     if(!PetOwnership.IsHeld(animal))throw new InvalidOperationException("Pet delivery no longer owns its generated candidate.");
     if(!PetOwnership.CanTransfer(animal,buyer)){PetOwnership.Discard(animal);purchase.Animal=null;Refund(purchase,buyer);return;}
     attemptedMove=true;if(!PetOwnership.Move(animal,buyer)){PetOwnership.Undo(animal);attemptedMove=false;PetOwnership.Discard(animal);purchase.Animal=null;Refund(purchase,buyer);return;}
     if(!PetOwnership.Commit(animal,buyer))throw new InvalidOperationException("Could not commit paid pet ownership.");
     Finish(purchase);
    }catch(ResetException){throw;}catch(Exception ex){Bootstrap.Error("PetPurchase.Delivery",ex);purchase.RetryAt=Bootstrap.Now+10;}
    finally{
     PetOwnership.Discard(fresh);
     if(purchase.Animal!=null&&!purchase.Animal.Committed){
      if(attemptedMove)try{PetOwnership.Undo(purchase.Animal);}catch(ResetException){throw;}catch(Exception ex){Bootstrap.Error("PetPurchase.Rollback",ex);purchase.RetryAt=Bootstrap.Now+10;}
      PetOwnership.Discard(purchase.Animal);if(purchase.Animal.Pet==null&&!purchase.Animal.Generated)purchase.Animal=null;
     }
     purchase.Busy=false;
    }});
   }
  }
  public static PetBreed Breed(CASAgeGenderFlags species,string outfit){foreach(PetBreed breed in PetOwnership.Breeds(species))if(breed.OutfitName==outfit)return breed;return null;}
  private static void Refund(PetPurchaseData p,Household buyer)
  {
   if(p.Refunded||p.Done||buyer==null)return;
   if(!p.BuyerRefunded){int before=buyer.FamilyFunds;try{buyer.ModifyFamilyFunds(p.Price);p.BuyerRefunded=true;}catch(ResetException){if(buyer.FamilyFunds==before+p.Price)p.BuyerRefunded=true;throw;}catch{if(buyer.FamilyFunds==before+p.Price)p.BuyerRefunded=true;else throw;}}
   if(!p.SellerRefunded){Household seller=Household.Find(p.SellerHouseholdId);if(p.PublicSeller||seller==null)p.SellerRefunded=true;else{int before=seller.FamilyFunds;try{seller.ModifyFamilyFunds(-p.Price);p.SellerRefunded=true;}catch(ResetException){if(seller.FamilyFunds==before-p.Price)p.SellerRefunded=true;throw;}catch{if(seller.FamilyFunds==before-p.Price)p.SellerRefunded=true;else throw;}}}
   p.Refunded=p.BuyerRefunded&&p.SellerRefunded;if(p.Refunded)Bootstrap.Notify(Sim.ActiveActor,OFBLocalization.Text("Se devolverá el importe de la compra."),false);
  }
  public static void Finish(PetPurchaseData p)
  {
   if(p==null||!Bootstrap.Ready||p.World!=(int)GameUtils.GetCurrentWorld())return;
   Household buyer=Household.Find(p.BuyerHouseholdId);PetOwnershipData animal=p.Animal;if(animal==null||buyer==null||animal.Pet==null)return;
   if(!animal.Committed&&!PetOwnership.Commit(animal,buyer))return;
   if(animal.Pet.Household!=buyer)return;
   SimDescription adopter=SimDescription.Find(p.BuyerId);Sim actor=adopter==null?null:adopter.CreatedSim;
   if(actor==null||actor.HasBeenDestroyed||actor.Household!=buyer||!actor.SimDescription.IsHuman){actor=null;foreach(SimDescription human in buyer.AllSimDescriptions)if(human.IsHuman&&human.CreatedSim!=null&&!human.CreatedSim.HasBeenDestroyed&&human.CreatedSim.Household==buyer){actor=human.CreatedSim;break;}}
   int generation=Bootstrap.Generation;
   if(animal.Pet.CreatedSim==null){
    if(actor==null&&buyer.LotHome==null){p.RetryAt=Bootstrap.Now+10;return;}
    try{if(!InstantiatePurchaseBeside(p,animal,buyer,actor)){if(Bootstrap.Ready&&generation==Bootstrap.Generation)p.RetryAt=Bootstrap.Now+10;return;}}catch(ResetException){throw;}catch(Exception ex){Bootstrap.Error("PetPurchase.Instantiate",ex);p.RetryAt=Bootstrap.Now+10;return;}
    if(!Bootstrap.Ready||generation!=Bootstrap.Generation||p.World!=(int)GameUtils.GetCurrentWorld()||p.Animal!=animal||animal.Pet.Household!=buyer)return;
    if(animal.Pet.CreatedSim==null){p.RetryAt=Bootstrap.Now+10;return;}
   }
   // A buyer may have moved since the sale. Adoption belongs to a human in
   // the recipient household; wait until one is instantiated if necessary.
   if(!animal.AdoptionNotified){if(actor==null){p.RetryAt=Bootstrap.Now+10;return;}try{if(!PetOwnership.NotifyAdoption(animal,actor)&&!animal.AdoptionNotified){p.RetryAt=Bootstrap.Now+10;return;}}catch(ResetException){throw;}catch(Exception ex){Bootstrap.Error("PetPurchase.AdoptionEvent",ex);}}
   p.Done=true;Bootstrap.Trace("PET_PURCHASE_DELIVERED; pet="+animal.PetId+"; household="+buyer.HouseholdId);
  }
  private sealed class PetArrival{public Vector3 Position;public int Generation;}
  [Persistable(false)]private static readonly List<PetArrival> PetArrivals=new List<PetArrival>();
  private static bool ArrivalPoint(Vector3 point)
  {return point!=Vector3.Invalid&&!float.IsNaN(point.x)&&!float.IsNaN(point.y)&&!float.IsNaN(point.z)&&!float.IsInfinity(point.x)&&!float.IsInfinity(point.y)&&!float.IsInfinity(point.z);}
  private static bool ArrivalNear(Vector3 a,Vector3 b)
  {float x=a.x-b.x,z=a.z-b.z;return Math.Abs(a.y-b.y)<1&&x*x+z*z<1.5625f;}
  private static bool ArrivalClear(Vector3 point)
  {
   foreach(PetArrival pending in PetArrivals)if(pending.Generation==Bootstrap.Generation&&ArrivalNear(point,pending.Position))return false;
   foreach(Sim sim in Sims3.Gameplay.Queries.GetObjects<Sim>())if(sim!=null&&!sim.HasBeenDestroyed&&sim.InWorld&&ArrivalNear(point,sim.Position))return false;
   return true;
  }
  private static bool ArrivalCurrent(PetPurchaseData purchase,PetOwnershipData animal,Household buyer,int generation)
  {return Bootstrap.Ready&&!ModRemoval.InProgress&&generation==Bootstrap.Generation&&purchase.World==(int)GameUtils.GetCurrentWorld()&&purchase.Animal==animal&&animal.Pet!=null&&animal.Committed&&animal.Pet.Household==buyer&&Household.Find(purchase.BuyerHouseholdId)==buyer;}
  private static bool InstantiatePurchaseBeside(PetPurchaseData purchase,PetOwnershipData animal,Household buyer,Sim actor)
  {
   // Instantiate(Vector3) creates the native pet directly at that point. It
   // does not run a placement search before exposing the new actor.
   if(animal.Pet.CreatedSim!=null)return true;
   Sim proxy=actor??Sim.ActiveActor;Lot lot=actor==null?buyer.LotHome:actor.LotCurrent;
   if(proxy==null||proxy.HasBeenDestroyed||!proxy.InWorld||lot==null)return false;
   int generation=Bootstrap.Generation;Vector3 anchor=actor==null?lot.EntryPoint():actor.Position;
   if(!ArrivalPoint(anchor))return false;
   Vector3 facing=actor==null?Vector3.UnitZ:actor.ForwardVector;float length=(float)Math.Sqrt(facing.x*facing.x+facing.z*facing.z);
   if(float.IsNaN(length)||float.IsInfinity(length)||length<.001f)facing=Vector3.UnitZ;else facing=new Vector3(facing.x/length,0,facing.z/length);
   Vector3 side=new Vector3(facing.z,0,-facing.x);
   // Try beside the customer first, then diagonals and the front/back. A
   // bounded native search checks walls/furniture using a conservative adult
   // footprint; our extra separation also covers the buyer and queued arrivals.
   Vector3[] directions={side,side*-1,(side+facing)*.7071068f,(side*-1+facing)*.7071068f,(side+facing*-1)*.7071068f,(side*-1+facing*-1)*.7071068f,facing,facing*-1};
   int room=World.GetRoomId(anchor);
   foreach(float radius in new[]{1.8f,2.6f})foreach(Vector3 direction in directions){
    if(!ArrivalCurrent(purchase,animal,buyer,generation))return false;
    if(animal.Pet.CreatedSim!=null)return true;
    if(actor!=null&&(actor.HasBeenDestroyed||actor.Household!=buyer||actor.LotCurrent!=lot||(actor.Position-anchor).Length()>.25f))return false;
    Vector3 wanted=anchor+direction*radius,position,forward;
    World.FindGoodLocationParams search=new World.FindGoodLocationParams(wanted);search.MaximumSearchRadius=.35f;search.RequiredRoomID=room;
    search.BooleanConstraints|=FindGoodLocationBooleans.PreferEmptyTiles|FindGoodLocationBooleans.Routable;
    if(!GlobalFunctions.FindGoodLocation(proxy,search,out position,out forward))continue;
    if(!ArrivalCurrent(purchase,animal,buyer,generation))return false;
    if(animal.Pet.CreatedSim!=null)return true;
    if(actor!=null&&(actor.HasBeenDestroyed||actor.Household!=buyer||actor.LotCurrent!=lot||(actor.Position-anchor).Length()>.25f))return false;
    if(!ArrivalPoint(position)||(position-wanted).Length()>.75f||Math.Abs(position.y-anchor.y)>.75f||(position-anchor).Length()>3.25f||ArrivalNear(position,anchor)||LotManager.GetLotAtPoint(position)!=lot||World.GetRoomId(position)!=room||!World.IsSimRoutable(position.x,position.z)||!ArrivalClear(position))continue;
    PetArrival reservation=new PetArrival{Position=position,Generation=generation};PetArrivals.Add(reservation);
    try{
     animal.Pet.Instantiate(position);
     if(!ArrivalCurrent(purchase,animal,buyer,generation))return false;
     if(animal.Pet.CreatedSim==null)return false;
     Bootstrap.Trace("PET_PURCHASE_SPAWN; pet="+animal.PetId+"; buyer="+purchase.BuyerId+"; position="+position+"; anchor="+anchor);return true;
    }finally{PetArrivals.Remove(reservation);}
   }
   Bootstrap.Trace("PET_PURCHASE_SPAWN_WAIT; pet="+animal.PetId+"; buyer="+purchase.BuyerId+"; reason=no_clear_routable_position");return false;
  }
  public static void PrepareRemoval()
  {if(Registry.Data.PetPurchases!=null)foreach(PetPurchaseData p in Registry.Data.PetPurchases)if(p.World==(int)GameUtils.GetCurrentWorld()&&!p.Done&&!p.Refunded){Household buyer=Household.Find(p.BuyerHouseholdId);if(p.Animal!=null&&p.Animal.Committed)Finish(p);else{PetOwnership.Discard(p.Animal);if(buyer!=null&&p.Receipt.Completed)Refund(p,buyer);}}}
  public static void RemoveReferences(){if(Registry.Data.PetPurchases!=null)Registry.Data.PetPurchases.RemoveAll(delegate(PetPurchaseData p){return p.World==(int)GameUtils.GetCurrentWorld()&&(p.Done||p.Refunded||p.Animal!=null&&p.Animal.Committed);});}
  public static void Stop(){Creating.Clear();PetArrivals.Clear();Prompting=false;}
 }
 [Persistable]public sealed class PetDisplayWait:Interaction<Sim,PetShopDisplay>
 {
  [DoesntRequireTuning]public sealed class Definition:InteractionDefinition<Sim,PetShopDisplay,PetDisplayWait>
  {protected override string GetInteractionName(Sim a,PetShopDisplay t,InteractionObjectPair p){return t.CatalogName;}protected override bool Test(Sim a,PetShopDisplay t,bool auto,ref GreyedOutTooltipCallback tip){return t!=null&&t.Animal!=null&&t.Animal.Pet!=null&&t.Animal.Pet.CreatedSim==a;}}
  // This lock belongs only to the technical animal held by this display.
  // Persist its ownership with the interaction, as the native counter persists.
  private bool OwnAutonomyLock,PreviousMetaAutonomy;
  private static bool Held(Sim actor,PetShopDisplay target)
  {return actor!=null&&target!=null&&!target.HasBeenDestroyed&&target.Stocked&&target.AnimalDisplayOwner==target.ObjectId.Value&&PetOwnership.IsHeld(target.Animal)&&target.Animal.Pet.CreatedSim==actor&&actor.Parent==target;}
  public static void CancelAutonomous(Sim actor,PetShopDisplay target)
  {if(!Held(actor,target)||actor.InteractionQueue==null)return;foreach(InteractionInstance action in new List<InteractionInstance>(actor.InteractionQueue.InteractionList))if(action!=null&&action.Autonomous&&!(action is PetDisplayWait))actor.InteractionQueue.CancelInteraction(action,false);}
  protected override bool Run()
  {
   try{
    if(!Held(Actor,Target))return false;
    if(!OwnAutonomyLock){PreviousMetaAutonomy=Actor.Autonomy.AllowedToRunMetaAutonomy;Actor.Autonomy.IncrementAutonomyDisabled();OwnAutonomyLock=true;}
    else if(!Actor.Autonomy.AutonomyDisabled)Actor.Autonomy.IncrementAutonomyDisabled();
    Actor.Autonomy.AllowedToRunMetaAutonomy=false;CancelAutonomous(Actor,Target);Actor.LoopIdle();
    while(Bootstrap.Ready&&Held(Actor,Target)){CancelAutonomous(Actor,Target);if(Actor.WaitForExitReason(2,ExitReason.Default))break;}
    return true;
   }finally{if(OwnAutonomyLock){Actor.Autonomy.DecrementAutonomyDisabled();Actor.Autonomy.AllowedToRunMetaAutonomy=PreviousMetaAutonomy;OwnAutonomyLock=false;}}
  }
 }
}
