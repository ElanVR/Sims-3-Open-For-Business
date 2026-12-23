using Sims3.Gameplay.Actors;
using Sims3.Gameplay.Autonomy;
using Sims3.Gameplay.Core;
using Sims3.Gameplay.Objects.CookingObjects;
using Sims3.Gameplay.Objects.ElanvrBusiness;
namespace Elanvr.OpenForBusiness
{
 internal static class WorkbenchMunchieDemand
 {
  public static bool NeedsFood(Lot lot,out int hungry,out int food)
  {
   hungry=food=0;if(lot==null)return false;
   foreach(Sim sim in lot.GetSims())if(sim!=null&&!sim.HasBeenDestroyed&&sim.Motives!=null&&WorkbenchMunchieRules.Hungry(sim.IsSelectable,sim.Motives.GetValue(CommodityKind.Hunger)))hungry++;
   if(hungry==0)return false;
   foreach(ServingContainer meal in lot.GetObjects<ServingContainer>()){
    if(meal==null||meal.HasBeenDestroyed||!meal.InWorld||meal.InInventory||meal.CookingProcess==null||!meal.HasFood)continue;
    bool nativeTakeout=meal is ServingContainerGroup&&meal.CookingProcess.Recipe!=null&&meal.CookingProcess.Recipe.Key==WorkbenchMunchieRules.ChineseRecipe;
    if(meal is PizzaBox||meal is WorkbenchTakeoutTray||nativeTakeout)
     food+=WorkbenchMunchieRules.TakeoutFood(meal.IsSpoiled||meal.CookingProcess.FoodState==FoodCookState.Burnt,meal.GetNumServingsLeft());
    else food+=WorkbenchMunchieRules.OrdinaryFood(meal.CookingProcess.FoodPoints,meal.CookingProcess.FoodState==FoodCookState.Burnt,meal.IsSpoiled);
   }
   return WorkbenchMunchieRules.NeedsFood(hungry,food);
  }
 }
}
