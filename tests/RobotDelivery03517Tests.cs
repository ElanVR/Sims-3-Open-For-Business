using System;
using Elanvr.OpenForBusiness;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.Abstracts;
using Sims3.Gameplay.ActorSystems;
using Sims3.Gameplay.Autonomy;
using Sims3.Gameplay.CAS;
using Sims3.Gameplay.Core;
using Sims3.Gameplay.Objects;
using Sims3.Gameplay.Objects.ElanvrBusiness;
using Sims3.Gameplay.Objects.CookingObjects;
using Sims3.Gameplay.Objects.FoodObjects;
using Sims3.Gameplay.Objects.Decorations;
using Sims3.Gameplay.Objects.Environment;
using Sims3.Gameplay.Objects.Miscellaneous;
using Sims3.Gameplay.Services;
using Sims3.SimIFace;

internal static class MunchieDeliveryTests
{
    private static int checks;

    private static void Check(bool condition, string message)
    {
        checks++;
        if (!condition) throw new Exception("FAIL: " + message);
    }

    private static WorkbenchRobotDock Setup(bool hungry)
    {
        WorkbenchRobotWorker.Stop();
        Bootstrap.Tasks.Clear();
        Bootstrap.Traces.Clear();RobotWorkNative.Phases.Clear();
        Bootstrap.Generation++;
        Bootstrap.Errors = 0;
        Bootstrap.Now = 0;
        Bootstrap.Ready = true;
        GameStates.IsLiveState = true;
        ModRemoval.InProgress = false;
        Registry.BusinessLot = null;
        RobotWorkNative.RouteHook = RobotWorkNative.SleepHook = RobotWorkNative.AddHook = null;
        RobotWorkNative.FactoryHook = RobotWorkNative.ParentHook = RobotWorkNative.FindHook = null;
        RobotWorkNative.RouteOK = RobotWorkNative.HomeOK = RobotWorkNative.PhaseOK = true;
        RobotWorkNative.ParentOK = RobotWorkNative.FindOK = true;
        RobotWorkNative.WrongFactory = false;
        RobotWorkNative.Routes = RobotWorkNative.Homes = RobotWorkNative.BadDraws = 0;
        RobotWorkNative.Sample = 199;
        RobotWorkNative.BadSample = 99;
        RobotWorkNative.FoodSample = 500;
        RobotWorkNative.Created.Clear();
        Recipe.NameToRecipeHash.Clear();
        Recipe.NameToRecipeHash.Add("DimSum", new Recipe { Key = "DimSum" });
        Recipe.NameToRecipeHash.Add("AutumnSalad", new Recipe { Key = "AutumnSalad" });
        Household.ActiveHousehold = new Household { FamilyFunds = 100 };
        Lot lot = new Lot();
        RobotWorkNative.PlacementLot = lot;
        RobotWorkNative.PointLot = lot.LotId;
        RobotWorkNative.PointLevel = 0;
        RobotWorkNative.Point = new Vector3(4, 0);
        lot.Objects.Add(new Sim { IsSelectable = hungry, Motives = new Motives { Hunger = -60 }, LotCurrent = lot });
        WorkbenchRobotDock dock = new WorkbenchRobotDock { RecipeId = 17, LotCurrent = lot };
        WorkbenchRobots.EnsureBody(dock);
        WorkbenchRobotWorker.Bind(dock);
        return dock;
    }

    private static void Drain()
    {
        int remaining = 12;
        while (Bootstrap.Tasks.Count != 0)
        {
            if (--remaining == 0) throw new Exception("FAIL: runaway delivery scheduling");
            Bootstrap.Tasks.Dequeue()();
        }
    }

    private static void Activate(WorkbenchRobotDock dock)
    {
        Check(WorkbenchRobotWorker.Request(dock, true), "can switch on MunchieBot from the regular command");
        Drain();
    }

    private static T Place<T>(WorkbenchRobotDock dock, T obj) where T : GameObject
    {
        obj.LotCurrent = dock.LotCurrent;
        dock.LotCurrent.Objects.Add(obj);
        return obj;
    }

    private static void Security()
    {
        WorkbenchRobotDock dock = Setup(false);
        dock.RecipeId = 16;
        Sim sim = Place(dock, new Sim());
        TrashcanOutside bin = Place(dock, new TrashcanOutside());
        sim.CurrentInteraction = new TrashcanOutside.PickUp { Target = bin };
        Activate(dock);
        Check(RobotWorkNative.Routes == 0 && sim.InteractionQueue.Cancellations == 0, "lifting the trashcan is not a security threat");
        sim.CurrentInteraction = new TrashcanOutside.KnockOver { Target = bin };
        WorkbenchRobotWorker.Pulse();
        Drain();
        Check(RobotWorkNative.Phases.Contains("LoopIdle")&&sim.InteractionQueue.Cancellations == 1 && sim.Reactions == 1 && dock.Wear == 50, "kick is cancelled, native reaction and wear apply");
        Check(sim.Departures == 1 && dock.Robot.Parent == dock, "non-playable guest runs home and robot returns to base");

        dock = Setup(false);
        dock.RecipeId = 16;
        sim = Place(dock, new Sim());
        sim.CurrentInteraction = Place(dock, new GardenGnome()).Kick();
        Sim burglar = Place(dock, new Sim());
        BurglarSituation robbery = new BurglarSituation { Worker = burglar, Lot = dock.LotCurrent, Child = new BurglarSituation.Stealing() };
        burglar.Situation = robbery;
        Activate(dock);
        Check(robbery.Child is BurglarSituation.LeaveUnsuccessful && burglar.Reactions == 1 && sim.Reactions == 0, "live burglar takes priority over garden mischief");
        WorkbenchRobotWorker.Pulse();
        Drain();
        Check(sim.InteractionQueue.Cancellations == 1 && burglar.Reactions == 1, "leaving burglar is not targeted twice");

        dock = Setup(false);
        dock.RecipeId = 16;
        sim = Place(dock, new Sim { IsSelectable = true });
        sim.CurrentInteraction = new TraitFunctions.SwipeSomething(Place(dock, new GameObject()));
        Activate(dock);
        Check(RobotWorkNative.Routes == 0, "ordinary swipe is outside the classic target list");
        sim.CurrentInteraction = new TraitFunctions.SwipeSomething(Place(dock, new Newspaper()));
        WorkbenchRobotWorker.Pulse();
        Drain();
        Check(sim.InteractionQueue.Cancellations == 1 && sim.Departures == 0, "specific theft detected with no forced travel for active Sim");

        dock = Setup(false);
        dock.RecipeId = 16;
        sim = Place(dock, new Sim());
        sim.CurrentInteraction = Place(dock, new Flamingo()).Kick();
        Sim moving = sim;
        RobotWorkNative.RouteHook = delegate { moving.Position = new Vector3(10, 0); };
        Activate(dock);
        Check(sim.Reactions == 0 && sim.InteractionQueue.Cancellations == 0 && dock.Wear == 0, "range rechecked after a moving target's route");
        sim.Position = new Vector3(0, 0);
        RobotWorkNative.RouteHook = delegate { moving.CurrentInteraction = null; };
        WorkbenchRobotWorker.Pulse();
        Drain();
        Check(sim.Reactions == 0 && dock.Wear == 0, "action identity rechecked after route");

        dock = Setup(false);
        dock.RecipeId = 16;
        Registry.BusinessLot = dock.LotCurrent;
        sim = Place(dock, new Sim());
        sim.CurrentInteraction = Place(dock, new Flamingo()).Kick();
        Activate(dock);
        Check(sim.Reactions == 1 && sim.Departures == 0, "business departure remains with the business flow");

        dock = Setup(false);
        dock.RecipeId = 16;
        dock.Powered = true;
        dock.Defective = true;
        sim = Place(dock, new Sim { IsSelectable = true });
        RobotWorkNative.BadSample = 35;
        RobotWorkNative.RouteHook = delegate { RobotWorkNative.BadSample = 36; };
        WorkbenchRobotWorker.Pulse();
        Drain();
        Check(sim.Reactions == 1 && sim.BuffManager.Effects == 1 && sim.InteractionQueue.Cancellations == 0, "broken sentry uses inclusive chance and scares an eligible Sim");
        Check(dock.Wear == 0 && Household.ActiveHousehold.Charges == 0, "malfunction is not normal work or a charge");
    }

    private static void Main()
    {
        try
        {
            WorkbenchRobotDock dock = Setup(false);
            Activate(dock);
            Check(RobotWorkNative.Routes == 0 && dock.Robot.Parent == dock, "hungry visitors alone do not launch a delivery");
            dock = Setup(true);
            Household.ActiveHousehold.FamilyFunds = 39;
            Activate(dock);
            Check(RobotWorkNative.Routes == 0 && RobotWorkNative.Created.Count == 0, "can't afford the delivery");

            dock = Setup(true);
            TableDining table = new TableDining { LotCurrent = dock.LotCurrent, Position = new Vector3(3, 0) };
            dock.LotCurrent.Objects.Add(table);
            Activate(dock);
            PizzaBox pizza = RobotWorkNative.Created[0] as PizzaBox;
            Check(pizza != null && pizza.IsServed && pizza.Parent == table && pizza.InWorld, "pizza boundary serves the native box on the table");
            Check(Household.ActiveHousehold.FamilyFunds == 60 && Household.ActiveHousehold.Charges == 1, "charge once after placement");
            Check(dock.Wear == 50 && dock.Robot.Parent == dock && !dock.RobotBusy, "successful delivery increments wear and returns to dock");
            WorkbenchRobotWorker.Pulse();
            Drain();
            Check(RobotWorkNative.Created.Count == 1 && Household.ActiveHousehold.Charges == 1, "existing pizza prevents another order");

            dock = Setup(true);
            RobotWorkNative.FoodSample = 501;
            dock.LotCurrent.Objects.Add(new Sim { IsSelectable = true, Motives = new Motives { Hunger = -70 }, LotCurrent = dock.LotCurrent });
            Activate(dock);
            ServingContainerGroup meal = RobotWorkNative.Created[0] as ServingContainerGroup;
            Check(meal != null && meal.CookingProcess.Recipe.Key == "DimSum" && meal.Parent == null && meal.InWorld, "native dim sum goes on the ground when no surface exists");
            WorkbenchRobotWorker.Pulse();
            Drain();
            Check(RobotWorkNative.Created.Count == 1 && Household.ActiveHousehold.Charges == 1, "native dim sum portions cover more than one diner");

            dock = Setup(true);
            WorkbenchRobotDock other = new WorkbenchRobotDock { RecipeId = 17, LotCurrent = dock.LotCurrent, Powered = true };
            WorkbenchRobots.EnsureBody(other);
            WorkbenchRobotWorker.Bind(other);
            RobotWorkNative.SleepHook = delegate { Check(!WorkbenchMunchieDelivery.WantsDelivery(other), "same-lot reservation survives a yield"); };
            Activate(dock);
            Check(RobotWorkNative.Created.Count == 1 && Household.ActiveHousehold.Charges == 1, "two bots on one lot place one order for the same need");

            dock = Setup(true);
            RobotWorkNative.RouteOK = false;
            Activate(dock);
            Check(RobotWorkNative.Routes == 10 && Bootstrap.Now == 4, "five attempts with an entry and fallback route and four minute waits");
            Check(Household.ActiveHousehold.Charges == 0 && RobotWorkNative.Created.Count == 0 && dock.Robot.Parent == dock, "failed routes don't deliver or bill and robot docks");

            dock = Setup(true);
            WorkbenchRobotDock interrupted = dock;
            RobotWorkNative.FactoryHook = delegate { WorkbenchRobotWorker.Request(interrupted, false); };
            Activate(dock);
            Check(Household.ActiveHousehold.Charges == 0 && RobotWorkNative.Created[0].HasBeenDestroyed, "switching off during creation discards the unpaid object");
            Check(dock.Robot.Parent == dock && !dock.Powered && !dock.RobotBusy, "switch off finishes with a docked idle robot");

            dock = Setup(true);
            Household first = Household.ActiveHousehold;
            Household second = new Household { FamilyFunds = 200 };
            RobotWorkNative.AddHook = delegate { Household.ActiveHousehold = second; };
            Activate(dock);
            Check(first.Charges == 0 && RobotWorkNative.Created[0].HasBeenDestroyed, "family change cancels the first family's provisional delivery");
            Check(second.Charges == 1 && second.FamilyFunds == 160 && RobotWorkNative.Created.Count == 2, "retry starts a separate delivery for the current family");

            dock = Setup(true);
            RobotWorkNative.AddHook = delegate { Bootstrap.Generation++; };
            Activate(dock);
            Check(Household.ActiveHousehold.Charges == 0 && RobotWorkNative.Created[0].HasBeenDestroyed, "world generation change does not charge or leave a meal");

            dock = Setup(true);
            Household.ActiveHousehold.BeforeCharge = delegate { throw new InvalidOperationException("funds unavailable"); };
            Activate(dock);
            Check(Bootstrap.Errors == 1 && RobotWorkNative.Created[0].HasBeenDestroyed && Household.ActiveHousehold.Charges == 0, "failed debit undoes placement");

            dock = Setup(true);
            Household.ActiveHousehold.AfterCharge = delegate { throw new InvalidOperationException("funds notification failed"); };
            Activate(dock);
            Check(Bootstrap.Errors == 1 && Household.ActiveHousehold.Charges == 1 && !RobotWorkNative.Created[0].HasBeenDestroyed, "notification failure after debit retains the delivered meal");

            dock = Setup(true);
            dock.Powered = true;
            dock.Defective = true;
            RobotWorkNative.BadSample = 35;
            RobotWorkNative.AddHook = delegate { RobotWorkNative.BadSample = 36; };
            WorkbenchRobotWorker.Pulse();
            Drain();
            Check(RobotWorkNative.Created.Count == 1 && ((ServingContainer)RobotWorkNative.Created[0]).IsSpoiled, "broken hover bot delivers spoiled food on the inclusive draw");
            Check(Household.ActiveHousehold.Charges == 0 && dock.Wear == 0 && RobotWorkNative.BadDraws == 2, "broken food is free and has a new decision before idling");

            World.PlacementOK=true;World.FindCalls=World.PlacementChecks=0;
            dock=Setup(true);Activate(dock);
            Check(World.FindCalls==1&&World.PlacementChecks==1,"arrived floor point is tested once in place, without a second search");
            Check(Household.ActiveHousehold.Charges==1,"validated food commits exactly once");
            World.FindCalls=World.PlacementChecks=0;
            dock=Setup(true);RobotWorkNative.RouteHook=delegate{RobotWorkNative.RouteOK=World.FindCalls!=1;};Activate(dock);
            Check(World.FindCalls==2&&Household.ActiveHousehold.Charges==1,"unreachable diner area falls back to the robot area");
            World.PlacementOK=false;World.PlacementChecks=0;
            dock=Setup(true);Activate(dock);
            Check(World.PlacementChecks>0&&Household.ActiveHousehold.Charges==0,"obstruction after arrival prevents payment");
            foreach(var food in RobotWorkNative.Created)Check(food.HasBeenDestroyed,"unplaced food cleaned after obstruction");
            World.PlacementOK=true;
            int deliveryChecks = checks;
            Security();
            Console.WriteLine("PASS: " + deliveryChecks + " autonomous food delivery checks and " + (checks - deliveryChecks) + " security checks");
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine(ex);
            Environment.Exit(1);
        }
    }
}
