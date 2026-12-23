using System.Collections.Generic;
using Sims3.Gameplay.Abstracts;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.Interfaces;
using Sims3.Gameplay.Objects;
using Sims3.Gameplay.Objects.ElanvrBusiness;
using Sims3.Gameplay.Objects.CookingObjects;
using Sims3.Gameplay.Objects.Gardening;
using Sims3.Gameplay.Objects.Miscellaneous;
using Sims3.SimIFace;
using Sims3.SimIFace.Enums;
namespace Elanvr.OpenForBusiness
{
 internal static class WorkbenchRobotJobs
 {
  internal static bool Protected(GameObject target)
  {
   if(target==null||target.HasBeenDestroyed||!target.InWorld||target.InInventory||target.IsOnHandTool||target.UseCount!=0)return true;
   var seen=new List<GameObject>();GameObject current=target;
   while(current!=null&&!seen.Contains(current)){if(current is Sim)return true;seen.Add(current);StockData stock=Registry.StockFor(current);if(stock!=null&&!stock.Removed)return true;current=current.Parent as GameObject;}
   ServingContainer plate=target as ServingContainer;
   if(plate!=null)foreach(BusinessSession session in Market.Sessions)foreach(RestaurantParty party in session.DiningParties)foreach(RestaurantDiner diner in party.Diners)if(diner.Plate==plate)return true;
   return false;
  }
  public static bool Valid(WorkbenchRobotDock dock,GameObject target)
  {
   if(!WorkbenchRobotWorker.Available(dock)||Protected(target)||target.LotCurrent!=dock.LotCurrent||target.Level!=dock.Level)return false;
   if(dock.RecipeId==14){Fire fire=target as Fire;if(fire!=null)return fire.CanExtinguish();Plant plant=target as Plant;return plant!=null&&plant.Alive&&plant.GetSoil()!=null&&plant.GetSoil().Dampness!=SoilDampness.Wet;}
   if(dock.RecipeId==15){
    if(target is TrashPile||target is AshPile)return target.Parent==null;
    Newspaper paper=target as Newspaper;if(paper!=null)return paper.IsOld&&paper.Parent==null;
    PizzaBox pizza=target as PizzaBox;if(pizza!=null)return pizza.IsSpoiled||!pizza.HasFoodLeft();
    ServingContainer plate=target as ServingContainer;return plate!=null&&!(plate.Parent is IBuffetTable)&&plate.Washable&&(!plate.HasFood||plate.IsSpoiled);
   }
   return false;
  }
  public static GameObject Find(WorkbenchRobotDock dock,List<GameObject> ignored,List<GameObject> reserved)
  {
   GameObject best=null;float distance=float.MaxValue;bool fireFound=false;Vector3 origin=dock.Robot!=null&&!dock.Robot.HasBeenDestroyed&&dock.Robot.Parent==null?dock.Robot.Position:dock.Position;
   int scanned=0,skippedIgnored=0,skippedReserved=0,invalid=0,eligible=0;
   foreach(GameObject target in dock.LotCurrent.GetObjects<GameObject>()){
    scanned++;if(ignored.Contains(target)){skippedIgnored++;continue;}if(reserved.Contains(target)){skippedReserved++;continue;}if(!Valid(dock,target)){invalid++;continue;}eligible++;bool fire=target is Fire;if(fireFound&&!fire)continue;float d=(target.Position-origin).LengthSqr();
    if(best==null||fire&&!fireFound||d<distance){best=target;distance=d;fireFound=fire;}
   }
#if GAME
   WorkbenchRobotDiagnostics.State(dock,"TASK_SCAN","scanned="+scanned+"; ignored="+skippedIgnored+"; reserved="+skippedReserved+"; invalidOrUnneeded="+invalid+"; eligible="+eligible+"; selected="+(best==null?"none":best.ObjectId.ToString())+"; firePriority="+fireFound);
#endif
   return best;
  }
  public static bool Complete(WorkbenchRobotDock dock,GameObject target)
  {
   if(!Valid(dock,target))return false;Fire fire=target as Fire;if(fire!=null){fire.ExtinguishFire();return true;}Plant plant=target as Plant;if(plant!=null){plant.WaterLevel=100;return true;}
   // Native disposable rubbish/food only. Custom shopping bags, purchases
   // and other cleanable furnishings are never valid candidates.
   target.Destroy();return true;
  }
 }
}
