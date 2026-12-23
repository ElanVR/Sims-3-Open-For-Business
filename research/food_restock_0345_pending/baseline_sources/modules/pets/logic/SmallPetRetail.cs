#if GAME
using System;
using System.Collections.Generic;
using System.Reflection;
using Sims3.Gameplay;
using Sims3.Gameplay.Abstracts;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.Core;
using Sims3.Gameplay.CAS;
using Sims3.Gameplay.Utilities;
using Sims3.Gameplay.Interfaces;
using Sims3.Gameplay.Objects.Decorations;
using Sims3.Gameplay.Objects.MinorPets;
using Sims3.SimIFace;
namespace Elanvr.OpenForBusiness
{
 [Persistable]public sealed class SmallPetSale
 {
  public MinorPetSpecies Species;
  public SmallPetLife Life;
  public bool WasOpen;
 }
 [Persistable]public sealed class SmallPetLife
 {
  public MinorPet Pet;
  public int[] Counters;
  public float Hunger;
  public bool BirdWasSuspended;
 }
 public static class SmallPetRetail
 {
  // Native death runs from Simulate, not a removable mortality alarm. Preserve
  // the four private counters per animal; do not modify shared species tuning.
  private static readonly string[] CounterNames={"mBaseLifespan","mExtendedLifespan","mAnimalExpertLifeSpan","mDaysHungry"};
  private static readonly FieldInfo[] Counters=Fields();
  private static FieldInfo[] Fields(){var fields=new FieldInfo[CounterNames.Length];for(int i=0;i<fields.Length;i++){fields[i]=typeof(MinorPet).GetField(CounterNames[i],BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public);if(fields[i]==null)throw new MissingFieldException(typeof(MinorPet).FullName,CounterNames[i]);}return fields;}
  public static bool Habitat(GameObject obj){return obj!=null&&!(obj is AntFarm)&&obj is MinorPetTerrarium;}
  private static MinorPetTerrarium Case(StockData stock){return stock==null||stock.SmallPet==null?null:stock.Display as MinorPetTerrarium;}
  public static bool CanMark(GameObject obj){MinorPetTerrarium habitat=Habitat(obj)?obj as MinorPetTerrarium:null;return habitat!=null&&!habitat.HasBeenDestroyed&&habitat.HasLivingPet&&habitat.Pet.UseCount==0;}
  public static bool Protected(GameObject obj)
  {
   if(obj==null)return false;StockData stock=Registry.StockFor(obj);
   if(stock!=null&&stock.SmallPet!=null&&!stock.Removed)return true;
   MinorPet pet=obj as MinorPet;if(pet==null)return false;
   foreach(StockData s in Registry.Data.Stock)if(!s.Removed&&s.SmallPet!=null&&s.SmallPet.Life!=null&&s.SmallPet.Life.Pet==pet)return true;
   return false;
  }
  private static void Protect(StockData stock,MinorPet pet)
  {
   if(pet==null||pet.HasBeenDestroyed||pet.IsDead)return;
   SmallPetSale sale=stock.SmallPet;
   Bird bird=pet as Bird;
   if(sale.Life==null||sale.Life.Pet!=pet){sale.Life=new SmallPetLife{Pet=pet,Hunger=pet.Hunger,Counters=new int[4],BirdWasSuspended=bird!=null&&bird.IsSuspended};for(int i=0;i<4;i++)sale.Life.Counters[i]=(int)Counters[i].GetValue(pet);}
   for(int i=0;i<4;i++)Counters[i].SetValue(pet,i==3?int.MinValue/2:int.MaxValue);
   // BirdTree.DoorIsOpen is permanently true. Native cage suspension also
   // prevents its bird from flying off to another habitat while it is stock.
   if(bird!=null)bird.SuspendCageBehavior();
   pet.ChangeHunger(100);SaleUse.Bind(pet);
  }
  private static void Release(SmallPetSale sale)
  {
   if(sale==null||sale.Life==null)return;SmallPetLife life=sale.Life;sale.Life=null;ReleaseLife(life);
  }
  private static void ReleaseLife(SmallPetLife life)
  {
   if(life==null)return;MinorPet pet=life.Pet;
   if(pet==null||pet.HasBeenDestroyed)return;
   for(int i=0;i<4;i++)Counters[i].SetValue(pet,life.Counters[i]);pet.ChangeHunger(life.Hunger-pet.Hunger);Bird bird=pet as Bird;if(bird!=null&&!life.BirdWasSuspended)bird.UnsuspendCageBehavior(false);SaleUse.Restore(pet);
  }
  private static SmallPetLife HeldLife(BasketItem item)
  {
   if(item==null)return null;
   if(item.SmallPetLife==null&&item.Stock!=null&&item.Stock.SmallPet!=null&&item.Stock.SmallPet.Life!=null&&item.Stock.SmallPet.Life.Pet==item.Object){item.SmallPetLife=item.Stock.SmallPet.Life;item.Stock.SmallPet.Life=null;}
   return item.SmallPetLife;
  }
  private static void MigrateHeld(StockData stock)
  {
   foreach(BusinessSession session in Market.Sessions)foreach(VisitData visit in session.Customers)if(visit.BasketItems!=null)foreach(BasketItem item in visit.BasketItems)if(item.Stock==stock)HeldLife(item);
   if(Registry.Data.PendingReturns!=null)foreach(BasketItem item in Registry.Data.PendingReturns)if(item.Stock==stock)HeldLife(item);
   foreach(Sims3.Gameplay.Objects.ElanvrBusiness.CustomerBag bag in Sims3.Gameplay.Queries.GetObjects<Sims3.Gameplay.Objects.ElanvrBusiness.CustomerBag>())if(bag.Items!=null)foreach(BasketItem item in bag.Items)if(item.Stock==stock)HeldLife(item);
  }
  private static void Activate(MinorPet pet)
  {pet.SetOpacity(1f,0f);pet.SetBehaviorSMCStateActive();pet.StartBehaviorSMC(false);}
  public static StockData Mark(BusinessData business,GameObject obj)
  {
   MinorPetTerrarium habitat=obj as MinorPetTerrarium;
   if(business==null||!CanMark(obj)||!obj.InWorld||obj.IsOnHandTool||obj.LotCurrent!=Registry.Lot(business)||obj.UseCount!=0||Registry.StockFor(obj)!=null)return null;
   MinorPet pet=habitat.Pet;
   StockData stock=new StockData{World=business.World,LotId=business.LotId,Display=obj,Position=obj.Position,Forward=obj.ForwardVector,Value=Math.Max(1,pet.Value),Name=pet.GetLocalizedSpecies(true),PricePercent=business.PricePercent,SmallPet=new SmallPetSale{Species=pet.Species,WasOpen=habitat.IsOpen}};
   Registry.Data.Stock.Add(stock);habitat.IsOpen=false;habitat.UpdateFoodState(0);Protect(stock,pet);Bootstrap.Bind(obj);
   Bootstrap.Trace("SMALL_PET_MARK; habitat="+obj.ObjectId+"; pet="+pet.ObjectId+"; species="+pet.Species);return stock;
  }
  public static void Recover(StockData stock)
  {
   MinorPetTerrarium habitat=Case(stock);
   if(habitat==null||habitat.HasBeenDestroyed){if(!PublicRetail.Pending(stock)){Release(stock.SmallPet);stock.Removed=true;}return;}
   if(!stock.SoldOut){if(!habitat.HasLivingPet){Release(stock.SmallPet);stock.SoldOut=true;stock.Sign=habitat;}else{stock.Sign=null;Protect(stock,habitat.Pet);}}
   if(stock.SoldOut)stock.Sign=habitat;
   Bootstrap.Bind(habitat);
  }
  public static void Tick()
  {
   if(!Bootstrap.Ready||ModRemoval.InProgress)return;
   foreach(MinorPetTerrarium habitat in Sims3.Gameplay.Queries.GetObjects<MinorPetTerrarium>())if(habitat.InWorld&&!habitat.HasBeenDestroyed&&!habitat.IsOnHandTool&&Registry.StockFor(habitat)==null&&PublicRetail.Eligible(Registry.At(habitat.LotCurrent))&&CanMark(habitat))Mark(Registry.At(habitat.LotCurrent),habitat);
   foreach(StockData s in new List<StockData>(Registry.Data.Stock))if(!s.Removed&&s.SmallPet!=null&&s.World==(int)GameUtils.GetCurrentWorld())Recover(s);
  }
  public static GameObject Preview(GameObject obj){MinorPetTerrarium habitat=Habitat(obj)?obj as MinorPetTerrarium:null;return habitat!=null&&habitat.HasLivingPet?(GameObject)habitat.Pet:obj;}
  public static void Unmark(StockData stock)
  {
   if(stock==null||stock.SmallPet==null||PublicRetail.Pending(stock))return;
   foreach(BusinessSession session in Market.Sessions)session.ReleaseStock(stock);
   MinorPetTerrarium habitat=Case(stock);SmallPetSale sale=stock.SmallPet;stock.Removed=true;stock.Sign=null;Release(sale);
   if(habitat!=null&&!habitat.HasBeenDestroyed){habitat.IsOpen=sale.WasOpen;habitat.UpdateFoodState(0);SaleUse.Restore(habitat);Bootstrap.Bind(habitat);}
  }
  public static bool Take(VisitData visit,StockData stock)
  {
   MinorPetTerrarium habitat=Case(stock);BusinessSession session=visit==null?null:Market.Session(visit.Business,false);
   if(habitat==null||visit==null||visit.Completed||!stock.Available||Registry.ForStock(stock)!=visit.Business||session==null||session.IsReserved(stock,visit)||!habitat.HasLivingPet||habitat.UseCount!=0||habitat.Pet.UseCount!=0)return false;
   MinorPet pet=habitat.Pet;Protect(stock,pet);pet.StopBehaviorSMC(false);if(!pet.UnParent())return false;pet.MyTerrarium=null;pet.RemoveFromWorld();pet.SetBehaviorSMCStateStopped();Household.GetPersistGroup().AttachObject(pet);
   BasketItem item=new BasketItem{Stock=stock,Object=pet,Price=CustomerBehaviour.OfferedPrice(visit,stock),OwnerHouseholdId=visit.Business.OwnerHouseholdId,Refund=0,SmallPetLife=stock.SmallPet.Life};stock.SmallPet.Life=null;
   if(visit.BasketItems==null)visit.BasketItems=new List<BasketItem>();visit.BasketItems.Add(item);if(!visit.Basket.Contains(stock))visit.Basket.Add(stock);
   stock.SoldOut=true;stock.Sign=habitat;visit.Stock=null;habitat.UpdateFoodState(0);Bootstrap.Bind(habitat);
   Bootstrap.Trace("SMALL_PET_BASKET; habitat="+habitat.ObjectId+"; pet="+pet.ObjectId+"; buyer="+visit.SimId);return true;
  }
  public static bool Return(BasketItem item)
  {
   if(item==null||item.Stock==null||item.Stock.SmallPet==null)return false;
   if(item.Paid||item.Returned)return true;
   StockData stock=item.Stock;MinorPet pet=item.Object as MinorPet;if(pet==null||pet.HasBeenDestroyed)return false;SmallPetLife life=HeldLife(item);
   Inventory prior=Inventory.ParentInventory(pet);if(prior!=null&&!prior.TryToRemove(pet))return false;
   MinorPetTerrarium habitat=Case(stock);bool placed=false;
   if(habitat!=null&&!habitat.HasBeenDestroyed&&habitat.Pet==null&&stock.World==(int)GameUtils.GetCurrentWorld()&&habitat.LotCurrent==Registry.Lot(Registry.ForStock(stock))){
    if(!pet.ParentToSlot(habitat,habitat.PetContainmentSlot))return false;pet.AddToWorld();pet.MyTerrarium=habitat;Activate(pet);stock.SoldOut=false;stock.Sign=null;stock.SmallPet.Life=life;habitat.UpdateFoodState(0);placed=true;
   }
   if(!placed){Sim sim=Registry.Owner(Registry.ForStock(stock));if(sim==null||sim.Inventory==null||!sim.Inventory.TryToAddTemporary(pet))return false;ReleaseLife(life);Activate(pet);}
   else if(!stock.Removed)Protect(stock,pet);else Release(stock.SmallPet);
   item.SmallPetLife=null;item.Returned=true;item.Object=null;if(Registry.Data.PendingReturns!=null)Registry.Data.PendingReturns.Remove(item);if(placed)Bootstrap.Bind(habitat);
   Bootstrap.Trace("SMALL_PET_RETURN; habitat="+(habitat==null?"null":habitat.ObjectId.ToString())+"; pet="+pet.ObjectId);return true;
  }
  public static void Delivered(List<BasketItem> items)
  {foreach(BasketItem item in items)if(item.Stock!=null&&item.Stock.SmallPet!=null&&item.Object is MinorPet){ReleaseLife(HeldLife(item));item.SmallPetLife=null;MinorPet pet=(MinorPet)item.Object;pet.MyTerrarium=null;pet.TimeAddedToInventory=SimClock.CurrentTime();Activate(pet);Bootstrap.Trace("SMALL_PET_DELIVERED; pet="+pet.ObjectId);}}
  public static bool Restock(StockData stock,Sim worker,bool publicShop)
  {
   MinorPetTerrarium habitat=Case(stock);BusinessData business=Registry.ForStock(stock);
   if(habitat==null||habitat.HasBeenDestroyed||stock.Removed||!stock.SoldOut||habitat.Pet!=null||business==null||habitat.IsOnHandTool||!habitat.InWorld)return false;
   MigrateHeld(stock);if(stock.SmallPet.Life!=null){Bootstrap.Trace("SMALL_PET_RESTOCK_BLOCKED; reason=legacy_snapshot_unresolved; habitat="+habitat.ObjectId);return false;}
   Household owner=Registry.Household(business);int cost=publicShop?0:Market.CostToRestock(stock);
   if(publicShop?!PublicRetail.Eligible(business):worker==null||owner==null||worker.LotCurrent!=habitat.LotCurrent||!Market.OwnsBusinessProperty(business)||!Registry.Owns(worker,business)&&business.Employee(worker.SimDescription.SimDescriptionId)==null||owner.FamilyFunds<cost)return false;
   MinorPet pet=MinorPet.Make(stock.SmallPet.Species,true,false)as MinorPet;if(pet==null){Bootstrap.Trace("SMALL_PET_RESTOCK_BLOCKED; reason=native_factory; habitat="+habitat.ObjectId+"; species="+stock.SmallPet.Species);return false;}
   if(!pet.ParentToSlot(habitat,habitat.PetContainmentSlot)){pet.Destroy();Bootstrap.Trace("SMALL_PET_RESTOCK_BLOCKED; reason=slot; habitat="+habitat.ObjectId);return false;}
   pet.AddToWorld();pet.MyTerrarium=habitat;Activate(pet);stock.SoldOut=false;stock.Sign=null;stock.PublicRestockAt=0;Protect(stock,pet);habitat.UpdateFoodState(0);
   if(cost>0){owner.ModifyFamilyFunds(-cost);business.StockExpenses+=cost;business.Record(Bootstrap.Now,new LedgerText("Reponer mascotas"),-cost);}
   if(worker!=null)TalentBadges.Completed(worker,BadgeKind.Restock);Bootstrap.Bind(habitat);Bootstrap.Trace("SMALL_PET_RESTOCK; habitat="+habitat.ObjectId+"; pet="+pet.ObjectId);return true;
  }
  public static void Bind(GameObject obj)
  {
   StockData stock=Registry.StockFor(obj);if(stock==null||stock.SmallPet==null||stock.Removed)return;
   SaleUse.Bind(obj);var restock=new RestockItem.Definition(stock);if(obj.Interactions!=null)foreach(Sims3.Gameplay.Autonomy.InteractionObjectPair pair in new List<Sims3.Gameplay.Autonomy.InteractionObjectPair>(obj.Interactions))if(pair!=null&&pair.InteractionDefinition is RestockItem.Definition)obj.RemoveInteractionByType(pair.InteractionDefinition);if(stock.SoldOut){obj.RemoveInteractionByType(Browse.Singleton);obj.AddInteraction(restock);}
  }
 }
}
#endif
