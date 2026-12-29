using System;
using Sims3.Gameplay.Interfaces;
using Elanvr.OpenForBusiness;
using System.Collections.Generic;
using Sims3.Gameplay;
using Sims3.Gameplay.Abstracts;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.Autonomy;
using Sims3.Gameplay.CAS;
using Sims3.Gameplay.Interactions;
using Sims3.Gameplay.ObjectComponents;
using Sims3.Gameplay.Objects.CookingObjects;
using Sims3.Gameplay.Objects.Counters;
using Sims3.Gameplay.Objects.FoodObjects;
using Sims3.Gameplay.Objects.ElanvrBusiness;
using Sims3.SimIFace;
using Sims3.SimIFace.Enums;
using Sims3.UI;

namespace Elanvr.OpenForBusiness
{
 [Persistable]public sealed class DisplayFoodHold
 {public int World;public PreparedFood Food;public float RemainingHours;public DisplayFoodHold(){}}
 public static class DisplayFood
 {
  private static bool Pending;
  private static List<DisplayFoodHold> Holds{get{if(Registry.Data.DisplayFood==null)Registry.Data.DisplayFood=new List<DisplayFoodHold>();return Registry.Data.DisplayFood;}}
  public static bool InDisplay(PreparedFood food)
  {
#if GAME
   // 0.40.19: also what is kept in the inventory of a freezer.
   if(food!=null&&food.ItemComp!=null&&food.ItemComp.InventoryParent!=null){RefrigeratedDisplay store=food.ItemComp.InventoryParent.Owner as RefrigeratedDisplay;return store!=null&&!store.HasBeenDestroyed&&store.InWorld;}
#endif
   IGameObject parent=food==null?null:food.Parent;for(int depth=0;parent!=null&&depth<16;depth++){RefrigeratedDisplay display=parent as RefrigeratedDisplay;if(display!=null)return !display.HasBeenDestroyed&&display.InWorld;parent=parent.Parent;}return false;}
  public static void Schedule(){if(Pending||!Bootstrap.Ready)return;Pending=true;BusinessBuildTools.Defer(delegate{Pending=false;Tick();});}
  public static void Sync(PreparedFood food)
  {
   if(food==null)return;DisplayFoodHold hold=null;int world=(int)GameUtils.GetCurrentWorld();foreach(DisplayFoodHold entry in Holds)if(entry.World==world&&entry.Food==food){hold=entry;break;}
   if(food.HasBeenDestroyed){if(hold!=null)Holds.Remove(hold);return;}
   if(InDisplay(food)&&!food.IsSpoiled){if(hold==null){float hours=food.GetTimeToNextSpoilageState();if(hours<=0||Single.IsNaN(hours)||Single.IsInfinity(hours))return;hold=new DisplayFoodHold{World=world,Food=food,RemainingHours=hours};Holds.Add(hold);}food.RemoveSpoilageAlarm();}
   else if(hold!=null){Resume(hold);Holds.Remove(hold);}
  }
  private static void Resume(DisplayFoodHold hold)
  {PreparedFood food=hold.Food;if(food==null||food.HasBeenDestroyed||food.IsSpoiled||hold.RemainingHours<=0)return;food.RemoveSpoilageAlarm();food.AddSpoilageAlarm(hold.RemainingHours*(food.IsInFridge()?food.GetFridgeSpoilageMultiplier():1f));}
  public static void Tick()
  {
   int world=(int)GameUtils.GetCurrentWorld();foreach(DisplayFoodHold hold in new List<DisplayFoodHold>(Holds))if(hold.World==world){if(hold.Food==null||hold.Food.HasBeenDestroyed)Holds.Remove(hold);else Sync(hold.Food);}
   foreach(RefrigeratedDisplay display in Sims3.Gameplay.Queries.GetObjects<RefrigeratedDisplay>())if(display.InWorld&&!display.HasBeenDestroyed)
   {
#if GAME
    foreach(GameObject kept in ShopStorage.Items(display))Sync(kept as PreparedFood);
#endif
    foreach(GameObject obj in display.GetContainedObjectList<GameObject>(display.GetContainmentSlots())){PreparedFood food=obj as PreparedFood;if(food!=null)Sync(food);else foreach(PreparedFood child in obj.GetContainedObjectList<PreparedFood>(obj.GetContainmentSlots()))Sync(child);}
   }
  }
  public static void ReleaseForRemoval(){int world=(int)GameUtils.GetCurrentWorld();foreach(DisplayFoodHold hold in new List<DisplayFoodHold>(Holds))if(hold.World==world){Resume(hold);Holds.Remove(hold);}}
  public static void Stop(){Pending=false;}
 }
}
