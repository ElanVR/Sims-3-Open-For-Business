#if GAME
using System;
using System.Collections.Generic;
using Sims3.Gameplay;
using Sims3.Gameplay.Abstracts;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.CAS;
using Sims3.Gameplay.Core;
using Sims3.Gameplay.Objects.CookingObjects;
using Sims3.Gameplay.Objects.FoodObjects;
using Sims3.Gameplay.Objects.Gardening;
using Sims3.Gameplay.Objects.ElanvrBusiness;
using Sims3.UI;
namespace Elanvr.OpenForBusiness
{
 // 0.40.19: a sold ingredient, seed or harvest is first replaced by another of the same product, at no cost: from the
 // worker's or the family inventory, or lying on the business lot (never off a plant). Without one, an ingredient is
 // bought again wholesale (ShopFixtures.RestockIngredient, ShopStorage.Restock); seeds and other harvests wait.
 public static class HarvestRestock
 {
  public static bool Is(GameObject obj){return obj is Ingredient||obj is PlantableNonIngredient;}
  public static bool Needed(StockData s){return s!=null&&s.Manufactured&&String.IsNullOrEmpty(s.FoodRecipeKey)&&!CraftedRestock.Applies(s);}
  public static bool Matches(StockData s,Sim worker,GameObject obj)
  {
   if(s==null||s.Removed||!Is(obj)||obj.HasBeenDestroyed||obj.UseCount!=0||obj.IsOnHandTool||obj.CatalogName!=s.Name||!Market.CanMark(obj)||Registry.StockFor(obj)!=null)return false;
   BusinessData business=Registry.ForStock(s);if(business==null)return false;Household owner=Registry.Household(business);Inventory inv=Inventory.ParentInventory(obj);
   if(inv!=null)return worker!=null&&inv==worker.Inventory||owner!=null&&owner.SharedFamilyInventory!=null&&inv==owner.SharedFamilyInventory.Inventory;
   Ingredient food=obj as Ingredient;PlantableNonIngredient other=obj as PlantableNonIngredient;
   return obj.InWorld&&obj.LotCurrent==Registry.Lot(business)&&!(obj.Parent is Plant)&&!(obj.Parent is Sim)&&!(food!=null&&food.IsOnSpawner)&&!(other!=null&&other.IsOnSpawner);
  }
  private static GameObject First(StockData s,Sim worker,IEnumerable<GameObject> source){foreach(GameObject obj in source)if(Matches(s,worker,obj))return obj;return null;}
  public static GameObject Find(StockData s,Sim worker)
  {
   if(!Needed(s))return null;BusinessData business=Registry.ForStock(s);if(business==null)return null;Household owner=Registry.Household(business);Lot lot=Registry.Lot(business);GameObject found=null;
   if(worker!=null&&worker.Inventory!=null)found=First(s,worker,worker.Inventory.FindAll<GameObject>(false));
   if(found==null&&owner!=null&&owner.SharedFamilyInventory!=null)found=First(s,worker,owner.SharedFamilyInventory.Inventory.FindAll<GameObject>(false));
   if(found==null&&lot!=null){found=First(s,worker,new List<Ingredient>(lot.GetObjects<Ingredient>()).ConvertAll<GameObject>(delegate(Ingredient i){return i;}));if(found==null)found=First(s,worker,new List<PlantableNonIngredient>(lot.GetObjects<PlantableNonIngredient>()).ConvertAll<GameObject>(delegate(PlantableNonIngredient i){return i;}));}
   return found;
  }
  // Like FoodRestock.AnySupply: within reach of the owner or of an employee who is on the lot.
  public static bool AnySupply(StockData s)
  {
   if(!Needed(s))return false;if(Find(s,null)!=null)return true;BusinessData business=Registry.ForStock(s);if(business==null)return false;Lot lot=Registry.Lot(business);Sim owner=Registry.Owner(business);
   if(owner!=null&&owner.LotCurrent==lot&&Find(s,owner)!=null)return true;
   foreach(StaffData staff in business.Employees){SimDescription d=SimDescription.Find(staff.SimId);Sim sim=d==null?null:d.CreatedSim;if(!staff.Quit&&sim!=null&&sim.LotCurrent==lot&&Find(s,sim)!=null)return true;}
   return false;
  }
 }
 public static class FoodRestock
 {
  public static bool Applies(StockData stock){
#if GAME
   if(stock!=null&&stock.Stored)return !String.IsNullOrEmpty(stock.FoodRecipeKey);
#endif
   return stock!=null&&stock.Manufactured&&!stock.BulkProduce&&(!String.IsNullOrEmpty(stock.FoodRecipeKey)||stock.Display is ServingContainer||stock.Parent is RefrigeratedDisplay&&!ShopFixtures.IsIngredient(stock));}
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
    else if(Find(stock,worker)!=null||HarvestRestock.Find(stock,worker)!=null||ShopFixtures.Wholesale(stock))return true;
   }
   return false;
  }
 }
}
#endif
