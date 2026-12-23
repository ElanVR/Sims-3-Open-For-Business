#if GAME
using System;
using System.Collections.Generic;
using Sims3.Gameplay;
using Sims3.Gameplay.Abstracts;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.CAS;
using Sims3.Gameplay.Core;
using Sims3.Gameplay.Objects.ElanvrBusiness;
namespace Elanvr.OpenForBusiness
{
 // Manufactured stock consumes an existing finished unit. Neither a change
 // of language nor the custom name entered at the bench identifies a recipe.
 public static class CraftedRestock
 {
  public static bool Applies(StockData stock){return stock!=null&&stock.Manufactured&&stock.CraftRecipeId>0;}
  public static void Capture(StockData stock,GameObject obj)
  {
   WorkbenchArtifact craft=obj as WorkbenchArtifact;if(stock==null||craft==null||craft.InProgress||stock.CraftRecipeId>0)return;
   stock.CraftRecipeId=craft.RecipeId;stock.CraftPreset=craft.ColorPreset;stock.CraftDefective=craft.Defective;
  }
  private static bool Access(StockData stock,Sim worker,GameObject obj)
  {
   BusinessData business=Registry.ForStock(stock);if(business==null)return false;Household household=Registry.Household(business);Inventory inventory=Inventory.ParentInventory(obj);Sim owner=Registry.Owner(business);
   if(inventory!=null)return worker!=null&&inventory==worker.Inventory||owner!=null&&inventory==owner.Inventory||household!=null&&household.SharedFamilyInventory!=null&&inventory==household.SharedFamilyInventory.Inventory;
   return obj.InWorld&&obj.LotCurrent==Registry.Lot(business);
  }
  public static bool Matches(StockData stock,Sim worker,GameObject obj)
  {
   WorkbenchArtifact craft=obj as WorkbenchArtifact;
   return Applies(stock)&&!stock.Removed&&craft!=null&&!craft.HasBeenDestroyed&&!craft.InProgress&&!craft.IsOnHandTool&&craft.UseCount==0&&!(craft.Parent is OFBWorkbench)&&craft.RecipeId==stock.CraftRecipeId&&craft.ColorPreset==stock.CraftPreset&&craft.Defective==stock.CraftDefective&&Registry.StockFor(craft)==null&&Access(stock,worker,craft);
  }
  private static void Add(StockData stock,Sim worker,List<WorkbenchArtifact> result,IEnumerable<WorkbenchArtifact> source)
  {foreach(WorkbenchArtifact craft in source)if(Matches(stock,worker,craft)&&!result.Contains(craft))result.Add(craft);}
  public static GameObject Find(StockData stock,Sim worker)
  {
   if(!Applies(stock))return null;BusinessData business=Registry.ForStock(stock);if(business==null)return null;var result=new List<WorkbenchArtifact>();Household household=Registry.Household(business);Sim owner=Registry.Owner(business);Lot lot=Registry.Lot(business);
   if(worker!=null&&worker.Inventory!=null)Add(stock,worker,result,worker.Inventory.FindAll<WorkbenchArtifact>(false));
   if(owner!=null&&owner.Inventory!=null)Add(stock,worker,result,owner.Inventory.FindAll<WorkbenchArtifact>(false));
   if(household!=null&&household.SharedFamilyInventory!=null)Add(stock,worker,result,household.SharedFamilyInventory.Inventory.FindAll<WorkbenchArtifact>(false));
   if(lot!=null)Add(stock,worker,result,lot.GetObjects<WorkbenchArtifact>());
   return result.Count==0?null:result[0];
  }
  public static bool AnySupply(StockData stock)
  {
   if(Find(stock,null)!=null)return true;BusinessData business=Registry.ForStock(stock);if(business==null)return false;
   foreach(StaffData staff in business.Employees){Sim worker=WorkbenchService.Sim(staff.SimId);if(!staff.Quit&&worker!=null&&worker.LotCurrent==Registry.Lot(business)&&Find(stock,worker)!=null)return true;}return false;
  }
  public static bool WorkerCanRestock(BusinessData business,Sim worker)
  {if(business==null||worker==null)return false;foreach(StockData stock in Registry.StockAt(business))if(stock.SoldOut&&!stock.Removed&&Find(stock,worker)!=null)return true;return false;}
 }
}
#endif
