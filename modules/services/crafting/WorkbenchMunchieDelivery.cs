using System;
using System.Collections.Generic;
using Sims3.Gameplay;
using Sims3.Gameplay.Abstracts;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.Autonomy;
using Sims3.Gameplay.CAS;
using Sims3.Gameplay.Core;
using Sims3.Gameplay.Interfaces;
using Sims3.Gameplay.ObjectComponents;
using Sims3.Gameplay.Objects;
using Sims3.Gameplay.Objects.ElanvrBusiness;
using Sims3.Gameplay.Objects.CookingObjects;
using Sims3.Gameplay.Objects.Counters;
using Sims3.Gameplay.Objects.FoodObjects;
using Sims3.Gameplay.Objects.Tables;
using Sims3.Gameplay.Utilities;
using Sims3.SimIFace;

namespace Elanvr.OpenForBusiness
{
    internal static class WorkbenchMunchieDelivery
    {
        internal delegate bool Check();

        private sealed class Drop
        {
            public GameObject Furniture;
            public SurfaceSlot Slot;
            public Vector3 Point;
            public Vector3 Forward;
            public float Distance;public int Priority;
        }

        // Keep the lot reservation across routes and food creation, where the
        // simulator can run a second robot before this one has put down food.
        private static readonly Dictionary<Lot, WorkbenchRobotDock> Active = new Dictionary<Lot, WorkbenchRobotDock>();

        internal static bool WantsDelivery(WorkbenchRobotDock dock)
        {
            Lot lot = dock.LotCurrent;
            if (lot == null || Active.ContainsKey(lot)) {
#if GAME
                WorkbenchRobotDiagnostics.State(dock,"FOOD_GATE","reason="+(lot==null?"missing-lot":"delivery-reserved"));
#endif
                return false;
            }
            bool restaurant=WorkbenchMunchieTrip.Available(dock);bool wanted=WantsFood(lot, Household.ActiveHousehold)&&restaurant;
#if GAME
            WorkbenchRobotDiagnostics.State(dock,"FOOD_GATE","wanted="+wanted+"; restaurantOpen="+restaurant+"; payer="+(Household.ActiveHousehold==null?"none":Household.ActiveHousehold.HouseholdId.ToString())+"; funds="+(Household.ActiveHousehold==null?0:Household.ActiveHousehold.FamilyFunds));
#endif
            return wanted;
        }

        private static bool WantsFood(Lot lot, Household payer)
        {
            int hungry=0, servings=0;
            bool wanted=payer != null && WorkbenchMunchieRules.CanAfford(payer.FamilyFunds)
                && WorkbenchMunchieDemand.NeedsFood(lot, out hungry, out servings);
#if GAME
            if(OFBDebug.Enabled)OFBDebug.Write("ROBOT","ROBOT_FOOD_DEMAND; lot="+(lot==null?0:lot.LotId)+"; payer="+(payer==null?"none":payer.HouseholdId.ToString())+"; affordable="+(payer!=null&&WorkbenchMunchieRules.CanAfford(payer.FamilyFunds))+"; hungry="+hungry+"; food="+servings+"; wanted="+wanted);
#endif
            return wanted;
        }

        internal static bool Deliver(WorkbenchRobotDock dock, Check live, Check launch, bool spoiled)
        {
            Lot lot = dock.LotCurrent;
            Household payer = Household.ActiveHousehold;
            if (lot == null || Active.ContainsKey(lot) || !spoiled && !WantsFood(lot, payer)) return false;

            WorkbenchRobotBody robot = dock.Robot;
            ServingContainer meal = null;
#if GAME
            BusinessAnimationProp carriedFood = null;
#endif
#if GAME
            string foodKind=null;
#endif
            bool committed = false;string stage="context";
#if GAME
            WorkbenchRobotDiagnostics.Event(dock,"FOOD_BEGIN","spoiled="+spoiled);
#endif
            Active.Add(lot, dock);
            try
            {
                Check valid = delegate
                {
                    return live() && dock.Powered && dock.Broken == spoiled && dock.LotCurrent == lot
                        && robot != null && !robot.HasBeenDestroyed && dock.Robot == robot && robot.Home == dock
                        && (spoiled || Household.ActiveHousehold == payer && payer != null
                            && WorkbenchMunchieRules.CanAfford(payer.FamilyFunds));
                };
                stage="launch";if (!valid() || !launch() || !valid()) return false;
                WorkbenchRobotRouting routing = robot.RoutingComponent as WorkbenchRobotRouting;
                if (routing == null || !WorkbenchRobots.Phase(dock, spoiled ? "LoopWalkBad" : "LoopWalk", false)) return false;
                stage="entrance-route";if (!RouteToEntrance(lot, dock.Level, routing, valid)) return false;

                Check obtain=delegate {
                if(!valid()||!spoiled&&!WantsFood(lot,payer))return false;
                stage="meal-factory";meal = CreateMeal(spoiled);
                if (meal == null || !valid()) return false;
#if GAME
                foodKind = meal is PizzaBox ? "Pizza" : spoiled ? "Plate" : "Chinese";
                if (!spoiled)
                {
                    carriedFood = GlobalFunctions.CreateObjectOutOfWorld(foodKind == "Pizza" ? "OFB_WorkbenchPizzaCarry"
                        : "OFB_WorkbenchChineseTrayOne", Sims3.SimIFace.ProductVersion.BaseGame) as BusinessAnimationProp;
                    if (carriedFood == null || !valid()) return false;
                    carriedFood.SetHiddenFlags(HiddenFlags.Everything);
                    if (foodKind == "Chinese") carriedFood.SetModel(new ResourceKey(WorkbenchFoodModels.WorkbenchChineseTray,0x01661233,0x18000001));
                    if (!carriedFood.ParentToSlot(robot,Slot.ContainmentSlot_1)) return false;
                    carriedFood.AddToWorld();
                    carriedFood.SetHiddenFlags(HiddenFlags.Nothing);
                }
                if (!WorkbenchRobots.Phase(dock,"LoopCarry"+foodKind,false) || !valid()) return false;
#endif
                return true;};
                stage="restaurant-trip";
                if(spoiled){if(!obtain())return false;}
                else if(!WorkbenchMunchieTrip.Visit(dock,delegate{return valid();},delegate{return obtain();}))return false;
                if(!valid()||meal==null||meal.HasBeenDestroyed)return false;
                stage="find-and-route-destination";Drop destination = FindDestination(lot, dock.Level, robot, meal, routing, valid, spoiled);
                if (destination == null || !valid()) {
#if GAME
                    WorkbenchRobotDiagnostics.Event(dock,"FOOD_DROP_REJECTED","reason=no-valid-destination-or-context",meal);
#endif
                    return false;
                }

                if (!spoiled && !WantsFood(lot, payer)) return false;
#if GAME
                string height = destination.Furniture == null ? "Floor" : destination.Furniture is TableCoffee ? "Coffee"
                    : destination.Furniture is Counter ? "Counter" : "Table";
                if (!WorkbenchRobots.Phase(dock,"Put"+foodKind+height,true) || !valid()) return false;
                if (carriedFood != null && !carriedFood.HasBeenDestroyed) carriedFood.SetHiddenFlags(HiddenFlags.Everything);
#endif
                stage="place-meal";if (!Place(lot, dock.Level, meal, destination) || !valid()) return false;

                // Commit after native placement. If the funds API changes the
                // balance and throws during its notifications, retain the meal.
                if (spoiled) committed = true;
                else
                {
                    stage="payment";int before = payer.FamilyFunds;
                    if (!WorkbenchMunchieRules.CanAfford(before)) return false;
                    try
                    {
                        payer.ModifyFamilyFunds(-WorkbenchMunchieRules.DeliveryPrice);
                    }
                    finally
                    {
                        committed = payer.FamilyFunds == before - WorkbenchMunchieRules.DeliveryPrice;
                    }
                }

                return committed;
            }
            finally
            {
#if GAME
                WorkbenchRobotDiagnostics.Event(dock,"FOOD_END","stage="+stage+"; committed="+committed+"; spoiled="+spoiled,meal);
#endif
                try
                {
                    if (committed)
                    {
                        if (!spoiled && live()) WorkbenchRobotWear.AfterWork(dock);
                        Bootstrap.Trace("ROBOT_FOOD_DELIVERED; dock=" + dock.ObjectId + "; spoiled=" + spoiled
                            + "; price=" + (spoiled ? 0 : WorkbenchMunchieRules.DeliveryPrice));
                    }
                    else if (meal != null && !meal.HasBeenDestroyed) meal.Destroy();
                }
                finally {
                    try {
#if GAME
                        if (carriedFood != null && !carriedFood.HasBeenDestroyed) carriedFood.Destroy();
#endif
                    } finally { Active.Remove(lot); }
                }
            }
        }

        private static ServingContainer CreateMeal(bool spoiled)
        {
            Recipe recipe = null;
            bool chinese = !spoiled && Recipe.NameToRecipeHash.TryGetValue(WorkbenchMunchieRules.ChineseRecipe, out recipe)
                && WorkbenchMunchieRules.Chinese(true, RandomUtil.GetInt(0, 999));
            if (!spoiled && !chinese)
            {
                IGameObject raw = GlobalFunctions.CreateObjectOutOfWorld("FoodPizza");
                PizzaBox pizza = raw as PizzaBox;
                if (raw != null && pizza == null) raw.Destroy();
                return pizza;
            }

            if (spoiled && !Recipe.NameToRecipeHash.TryGetValue("AutumnSalad", out recipe)) return null;
#if GAME
            IFoodContainer created;
            if (chinese)
            {
                WorkbenchTakeoutTray tray = GlobalFunctions.CreateObjectOutOfWorld("OFB_WorkbenchChineseTray",
                    Sims3.SimIFace.ProductVersion.BaseGame) as WorkbenchTakeoutTray;
                if (tray == null) return null;
                try {
                    tray.CreateFinishedFoodFromRecipe(recipe, Recipe.MealQuantity.Group, Quality.Neutral,
                        Math.Max(5,Sims3.Gameplay.Skills.Cooking.RecipeLevelFoodPoints[recipe.CookingSkillLevelRequired]),null,false);
                    created=tray;
                } catch { tray.Destroy(); throw; }
            }
            else created=recipe.CreateFinishedFood(Recipe.MealQuantity.Group, Quality.Neutral);
#else
            IFoodContainer created = recipe.CreateFinishedFood(Recipe.MealQuantity.Group, Quality.Neutral);
#endif
            ServingContainerGroup meal = created as ServingContainerGroup;
            if (meal == null)
            {
                IGameObject stray = created as IGameObject;
                if (stray != null) stray.Destroy();
                return null;
            }
            if (meal.CookingProcess == null)
            {
                meal.Destroy();
                return null;
            }
            if (spoiled) meal.CookingProcess.IsSpoiled = true;
            return meal;
        }

        private static bool RouteToEntrance(Lot lot, int level, WorkbenchRobotRouting routing, Check live)
        {
            Vector3[] entries = lot.LotEntryPnts;
            int start = entries.Length == 0 ? 0 : RandomUtil.GetInt(0, entries.Length - 1);
            for (int offset = 0; offset < entries.Length && live(); offset++)
            {
                Vector3 point = entries[(start + offset) % entries.Length];
                // The native entry marker may be on the pavement. Plan to
                // an accessible point on the lot immediately next to it.
                if (routing.ToPoint(point, lot, level, World.GetRoomId(point), 2f)) return live();
            }
            Vector3 fallback = lot.EntryPoint();
            return live() && OnLevel(lot, level, fallback)
                && routing.ToPoint(fallback, lot, level, World.GetRoomId(fallback), 1.2f) && live();
        }

        private static Drop FindDestination(Lot lot, int level, WorkbenchRobotBody robot, ServingContainer meal,
            WorkbenchRobotRouting routing, Check live, bool spoiled)
        {
            Sim nearby = ClosestDiner(lot, level, robot, spoiled);
            Vector3 origin = nearby == null ? robot.Position : nearby.Position;
            if (!spoiled)
            {
                List<Drop> surfaces = new List<Drop>();
                foreach (GameObject item in lot.GetObjects<GameObject>())
                {
                    ISurface surface = item as ISurface;
                    if (surface == null || !UsableSurface(item, lot, level)) continue;
                    SurfacePair slots = surface.Surface;
                    if (slots.AddOn == null) continue;
                    foreach (SurfaceSlot slot in slots.AddOn.SurfaceSlots)
                    {
                        if (!slots.IsSlotAvailableForPutDown(slot, SurfaceType.Normal, meal)) continue;
                        Vector3 point = item.GetSlotPosition(slot.ContainmentSlot);
                        surfaces.Add(new Drop { Furniture = item, Slot = slot, Point = point, Distance = (point - origin).LengthSqr(),Priority=item is Counter?0:item is TableCoffee?2:1 });
                    }
                }
                surfaces.Sort(delegate(Drop first, Drop second) { int rank=first.Priority.CompareTo(second.Priority);return rank!=0?rank:first.Distance.CompareTo(second.Distance); });
                int[] tries=new int[3];
                foreach (Drop drop in surfaces)
                {
                    if (!live()) return null;
                    if (!ValidSlot(lot, level, meal, drop)) continue;
                    if (tries[drop.Priority]++>=4)continue;
                    if (routing.ToPoint(drop.Point, lot, level, drop.Furniture.RoomId, 1.25f)
                        && live() && ValidSlot(lot, level, meal, drop)) return drop;
                }
            }

            // A hungry Sim can be behind a locked door. After the preferred
            // area, try the robot's reachable area instead of discarding food.
            foreach (Vector3 searchOrigin in new Vector3[] { origin, robot.Position })
            {
                if (!live()) return null;
                World.FindGoodLocationParams search = new World.FindGoodLocationParams(searchOrigin);
                search.MaximumSearchRadius = 4f;
                search.BooleanConstraints |= FindGoodLocationBooleans.PreferEmptyTiles | FindGoodLocationBooleans.Routable;
                Vector3 position, forward;
                if (!GlobalFunctions.FindGoodLocation(meal, search, out position, out forward)) { DropTrace(robot,"floor-search-failed",searchOrigin);continue; }
                if (!live()) return null;
                if (!OnLevel(lot, level, position)) { DropTrace(robot,"wrong-lot-or-floor",position);continue; }
                if (!routing.ToPoint(position, lot, level, World.GetRoomId(position), 1.2f)) { DropTrace(robot,"floor-unreachable",position);continue; }
                if (!live()) return null;
                // Test the selected point itself after arrival. A second tiny
                // FGL search is not a placement test and can change the tile.
                if (!World.TestObjectPlacement(meal.ObjectId, TestObjectPlacementBooleans.Routable, position, forward)) { DropTrace(robot,"floor-obstructed-after-arrival",position);continue; }
                if (!live() || !OnLevel(lot, level, position)) return null;
                DropTrace(robot,"floor-accepted",position);
                return new Drop { Point = position, Forward = forward };
            }
            return null;
        }

        [System.Diagnostics.Conditional("GAME")]
        private static void DropTrace(WorkbenchRobotBody robot,string reason,Vector3 point)
        {
#if GAME
            if (OFBDebug.Enabled) WorkbenchRobotDiagnostics.Event(robot.Home,"FOOD_DROP_CANDIDATE","reason="+reason+"; point="+point);
#endif
        }

        private static Sim ClosestDiner(Lot lot, int level, WorkbenchRobotBody robot, bool spoiled)
        {
            Sim candidate = null;
            float distance = float.MaxValue;
            foreach (Sim sim in lot.GetSims())
            {
                if (sim == null || sim.HasBeenDestroyed || sim.Level != level || sim.Motives == null) continue;
                if (!spoiled && !WorkbenchMunchieRules.Hungry(sim.IsSelectable, sim.Motives.GetValue(CommodityKind.Hunger))) continue;
                float next = (sim.Position - robot.Position).LengthSqr();
                if (next >= distance) continue;
                candidate = sim;
                distance = next;
            }
            return candidate;
        }

        private static bool OnLevel(Lot lot, int level, Vector3 position)
        {
            LotLocation cell = LotLocation.Invalid;
            return World.GetLotLocation(position, ref cell) == lot.LotId && cell != LotLocation.Invalid && cell.mLevel == level;
        }

        private static bool UsableSurface(GameObject item, Lot lot, int level)
        {
            return (item is TableDining || item is TableCoffee || item is Counter)
                && !item.HasBeenDestroyed && item.InWorld && !item.InInventory && !item.IsOnHandTool
                && item.UseCount == 0 && item.LotCurrent == lot && item.Level == level && !SaleUse.Blocked(item);
        }

        private static bool ValidSlot(Lot lot, int level, ServingContainer meal, Drop drop)
        {
            return UsableSurface(drop.Furniture, lot, level)
                && (drop.Furniture.GetSlotPosition(drop.Slot.ContainmentSlot) - drop.Point).LengthSqr() < .01f
                && ((ISurface)drop.Furniture).Surface.IsSlotAvailableForPutDown(drop.Slot, SurfaceType.Normal, meal);
        }

        private static bool Place(Lot lot, int level, ServingContainer meal, Drop drop)
        {
            if (meal.HasBeenDestroyed) return false;
            if (drop.Furniture != null)
            {
                if (!ValidSlot(lot, level, meal, drop) || !meal.ParentToSlot(drop.Furniture, drop.Slot.ContainmentSlot)) return false;
            }
            else
            {
                if (!OnLevel(lot, level, drop.Point)) return false;
                meal.SetPosition(drop.Point);
                meal.SetForward(drop.Forward);
            }
            PizzaBox pizza = meal as PizzaBox;
            if (pizza != null)
            {
                pizza.IsServed = true;
                pizza.CreateFoodOrSetMaterial();
            }
            meal.AddToWorld();
            return !meal.HasBeenDestroyed && meal.InWorld && meal.LotCurrent == lot;
        }
    }
}
