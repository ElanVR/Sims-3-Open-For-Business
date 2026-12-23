#if GAME
using System;
using System.Collections.Generic;
using Sims3.Gameplay;
using Sims3.Gameplay.Abstracts;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.CAS;
using Sims3.Gameplay.Core;
using Sims3.Gameplay.Objects.CookingObjects;
using Sims3.Gameplay.Objects.ElanvrBusiness;
using Sims3.UI;
namespace Elanvr.OpenForBusiness
{
 public static class FoodRestock
 {
  public static bool Applies(StockData stock){return stock!=null&&stock.Manufactured&&!stock.BulkProduce&&(!String.IsNullOrEmpty(stock.FoodRecipeKey)||stock.Display is ServingContainer||stock.Parent is RefrigeratedDisplay&&!ShopFixtures.IsIngredient(stock));}
  public static void Capture(StockData stock,GameObject obj)
  {
   ServingContainer food=obj as ServingContainer;if(stock==null||food==null||food.CookingProcess==null||food.CookingProcess.Recipe==null)return;
   if(!String.IsNullOrEmpty(stock.FoodRecipeKey))return;
   stock.FoodRecipeKey=food.CookingProcess.Recipe.Key;stock.FoodContainerType=food.GetType().FullName;
  }
  private static bool ReservedMeal(ServingContainer food)
  {foreach(BusinessSession session in Market.Sessions)foreach(RestaurantParty party in session.DiningParties)foreach(RestaurantDiner diner in party.Diners)if(diner.Plate==food)return true;return false;}
  public static bool Matches(StockData stock,Sim worker,GameObject obj)
  {
   ServingContainer food=obj as ServingContainer;BusinessData business=Registry.ForStock(stock);Household owner=Registry.Household(business);Lot lot=Registry.Lot(business);
   if(stock==null||business==null||stock.Removed||food==null||food.HasBeenDestroyed||food.IsOnHandTool||food.UseCount!=0||!food.IsEdible()||food.IsSpoiled||food.CookingProcess==null||food.CookingProcess.Recipe==null||Registry.StockFor(food)!=null||ReservedMeal(food))return false;
   bool known=!String.IsNullOrEmpty(stock.FoodRecipeKey);
   if(known?(food.CookingProcess.Recipe.Key!=stock.FoodRecipeKey||food.GetType().FullName!=stock.FoodContainerType):food.CatalogName!=stock.Name)return false;
   Inventory inv=Inventory.ParentInventory(food);
   return inv!=null?(worker!=null&&inv==worker.Inventory||owner!=null&&owner.SharedFamilyInventory!=null&&inv==owner.SharedFamilyInventory.Inventory):food.InWorld&&food.LotCurrent==lot;
  }
  private static List<ServingContainer> Supplies(StockData stock,Sim worker)
  {
   var result=new List<ServingContainer>();BusinessData business=Registry.ForStock(stock);Household owner=Registry.Household(business);Lot lot=Registry.Lot(business);
   if(worker!=null&&worker.Inventory!=null)foreach(ServingContainer food in worker.Inventory.FindAll<ServingContainer>(false))if(Matches(stock,worker,food)&&!result.Contains(food))result.Add(food);
   if(owner!=null&&owner.SharedFamilyInventory!=null)foreach(ServingContainer food in owner.SharedFamilyInventory.Inventory.FindAll<ServingContainer>(false))if(Matches(stock,worker,food)&&!result.Contains(food))result.Add(food);
   if(lot!=null)foreach(ServingContainer food in lot.GetObjects<ServingContainer>())if(Matches(stock,worker,food)&&!result.Contains(food))result.Add(food);
   return result;
  }
  public static GameObject Find(StockData stock,Sim worker)
  {if(!Applies(stock)||String.IsNullOrEmpty(stock.FoodRecipeKey))return null;var supplies=Supplies(stock,worker);return supplies.Count==0?null:supplies[0];}
  public static GameObject Resolve(StockData stock,Sim worker,bool playerDirected)
  {
   if(!Applies(stock))return null;
   if(!String.IsNullOrEmpty(stock.FoodRecipeKey))return Find(stock,worker);
   // Old saves recorded only the generic serving-dish catalog name. Never
   // silently guess a recipe; the player chooses once, then Capture persists it.
   if(!playerDirected)return null;int generation=Bootstrap.Generation;var rows=new List<ObjectPicker.RowInfo>();
   foreach(ServingContainer food in Supplies(stock,worker))rows.Add(BusinessUI.ObjectRow(food,food,food.GetLocalizedName(),""));
   if(rows.Count==0)return null;GameObject chosen=BusinessUI.Pick(OFBLocalization.Text("Reponer"),rows)as GameObject;
   return Bootstrap.Ready&&Bootstrap.Generation==generation&&Matches(stock,worker,chosen)?chosen:null;
  }
  public static bool AnySupply(StockData stock)
  {
   if(Find(stock,null)!=null)return true;BusinessData business=Registry.ForStock(stock);if(business==null)return false;Sim owner=Registry.Owner(business);
   if(owner!=null&&owner.LotCurrent==Registry.Lot(business)&&Find(stock,owner)!=null)return true;
   foreach(StaffData staff in business.Employees){SimDescription d=SimDescription.Find(staff.SimId);Sim sim=d==null?null:d.CreatedSim;if(!staff.Quit&&sim!=null&&sim.LotCurrent==Registry.Lot(business)&&Find(stock,sim)!=null)return true;}
   return false;
  }
  public static bool WorkerCanRestock(BusinessData business,Sim worker)
  {
   if(business==null||worker==null)return false;Household owner=Registry.Household(business);
   foreach(StockData stock in Registry.StockAt(business))if(!stock.Removed&&(stock.SoldOut||ClothingRetail.NeedsRestock(stock))){
    if(!stock.Manufactured){if(owner!=null&&owner.FamilyFunds>=Market.CostToRestock(stock))return true;}
    else if(Find(stock,worker)!=null||ShopFixtures.Wholesale(stock))return true;
   }
   return false;
  }
 }
}
#endif
