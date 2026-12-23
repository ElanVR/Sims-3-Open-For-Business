using System;
using System.Collections.Generic;
using System.Reflection;
using Sims3.Gameplay;
using Sims3.Gameplay.Abstracts;
using Sims3.Gameplay.ActorSystems;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.Autonomy;
using Sims3.Gameplay.CAS;
using Sims3.Gameplay.Core;
using Sims3.Gameplay.Interactions;
using Sims3.Gameplay.ObjectComponents;
using Sims3.Gameplay.Objects.Gardening;
using Sims3.SimIFace;
using Sims3.SimIFace.Enums;

namespace Elanvr.OpenForBusiness
{
    internal static class WorkbenchServoChores
    {
        private const int Interval = 60;
        private static readonly InteractionPriority Priority = new InteractionPriority(InteractionPriorityLevel.Autonomous);
        private static readonly InteractionDefinition FeedToddler = ChildAction("FeedOnFloor");
        private static readonly InteractionDefinition FeedBaby = ChildAction("GiveBottle");
        private static readonly InteractionDefinition ChangeChild = ChildAction("ChangeDiaper");
        private static readonly InteractionDefinition ComfortChild = ChildAction("Snuggle");

        private static InteractionDefinition ChildAction(string name)
        {
            Type type = typeof(Sim).Assembly.GetType("Sims3.Gameplay.ActorSystems.Children." + name);
            FieldInfo field = type == null ? null : type.GetField("Singleton", BindingFlags.Static | BindingFlags.Public);
            return field == null ? null : field.GetValue(null) as InteractionDefinition;
        }

        private static bool Idle(Sim sim)
        {
            if (sim.CurrentInteraction != null || sim.InteractionQueue == null) return false;
            foreach (InteractionInstance pending in sim.InteractionQueue.InteractionList)
                if (pending != null && !pending.Cancelled) return false;
            return true;
        }

        internal static void Tick(Sim sim, WorkbenchServoState state)
        {
            if (!state.DoChores || state.Broken || state.PoweredDown || state.Recharging || state.BootPending
                || state.Power < -80f || sim.Household != Household.ActiveHousehold || sim.LotHome == null
                || sim.LotCurrent != sim.LotHome || !GameStates.IsLiveState || sim.Autonomy == null
                || sim.Autonomy.AutonomyDisabled || sim.InteractionQueue == null) return;

            AutonomyLevel level = AutonomyRestrictions.GetLevel(sim.IsHuman);
            if (level == AutonomyLevel.OffForAllSims || level == AutonomyLevel.OffForSelectableSims && sim.IsSelectable) return;
            double now = Bootstrap.Now;
            if (Double.IsNaN(now) || Double.IsInfinity(now)) return;
            if (state.NextChoresAt <= 0 || state.NextChoresAt > now + Interval || Double.IsNaN(state.NextChoresAt))
                state.NextChoresAt = now + Interval;
            if (now < state.NextChoresAt || !Idle(sim)) return;

            // The household service checks run in this order. Only the task
            // that is chosen uses the Sim's native animation, routing and queue.
            state.NextChoresAt = now + Interval;
            int generation = Bootstrap.Generation;
            InteractionInstance task = FindChildCare(sim) ?? FindRepair(sim) ?? FindCleaning(sim) ?? FindGardening(sim);
            if (task == null || generation != Bootstrap.Generation || !Bootstrap.Ready || ModRemoval.InProgress
                || sim.HasBeenDestroyed || sim.Household != Household.ActiveHousehold || sim.LotCurrent != sim.LotHome
                || !Idle(sim) || state.Broken || state.PoweredDown || state.Recharging) return;
            if (sim.InteractionQueue.Add(task))
                Bootstrap.Trace("SERVO_CHORE; sim=" + sim.ObjectId + "; activity=" + task.GetType().Name);
        }

        private static InteractionInstance Create(Sim actor, GameObject target, InteractionDefinition definition)
        {
            InteractionObjectPair pair = new InteractionObjectPair(definition, target);
            InteractionInstanceParameters parameters = new InteractionInstanceParameters(pair, actor, Priority, true, true);
            GreyedOutTooltipCallback tooltip = null;
            if (definition.Test(ref parameters, ref tooltip) != InteractionTestResult.Pass) return null;
            return definition.CreateInstanceFromParameters(ref parameters);
        }

        private static bool Claimed(Sim servo, GameObject obj)
        {
            foreach (Sim other in servo.LotCurrent.GetSims())
            {
                if (other == servo || other == null || other.InteractionQueue == null) continue;
                foreach (InteractionInstance next in other.InteractionQueue.InteractionList)
                    if (next != null && !next.Cancelled && next.Target == obj) return true;
            }
            return false;
        }

        private static InteractionInstance FindChildCare(Sim servo)
        {
            foreach (Sim child in servo.LotCurrent.GetSims())
            {
                if (child == null || child.HasBeenDestroyed || child.Household != servo.Household
                    || child.SimDescription == null || !child.SimDescription.ToddlerOrBelow
                    || child.Motives == null || child.BuffManager == null || Claimed(servo, child)) continue;
                InteractionDefinition definition = null;
                if (child.BuffManager.HasElement(BuffNames.Hungry) || child.BuffManager.HasElement(BuffNames.VeryHungry)
                    || child.BuffManager.HasElement(BuffNames.Starving))
                    definition = child.SimDescription.Toddler ? FeedToddler : FeedBaby;
                else if (child.BuffManager.HasElement(BuffNames.Smelly)) definition = ChangeChild;
                else if (child.Motives.GetValue(CommodityKind.Social) < -30f) definition = ComfortChild;
                if (definition == null) continue;
                InteractionInstance task = Create(servo, child, definition);
                if (task != null) return task;
            }
            return null;
        }

        private static InteractionInstance FindRepair(Sim servo)
        {
            foreach (GameObject obj in servo.LotCurrent.GetObjects<GameObject>())
            {
                if (obj == null || !obj.IsRepairable || obj.Repairable == null || !obj.Repairable.Broken
                    || obj.IsInPublicResidentialRoom || obj.IsInHiddenResidentialRoom
                    || WorkbenchRobotJobs.Protected(obj) || Claimed(servo, obj)) continue;
                foreach (InteractionObjectPair pair in obj.GetAllInteractionsForActor(servo))
                {
                    if (!(pair.InteractionDefinition is RepairableComponent.IRepairingInteractionDefinition)) continue;
                    InteractionInstance task = Create(servo, obj, pair.InteractionDefinition);
                    if (task != null) return task;
                }
            }
            return null;
        }

        private static InteractionInstance FindCleaning(Sim servo)
        {
            Dictionary<GameObject, int> blocked = new Dictionary<GameObject, int>();
            foreach (GameObject obj in servo.LotCurrent.GetObjects<GameObject>())
                if (obj != null && (WorkbenchRobotJobs.Protected(obj) || Claimed(servo, obj))) blocked[obj] = Int32.MaxValue;
            return servo.LotCurrent.FindNearestObjectToClean(servo, true, true, blocked);
        }

        private static InteractionInstance FindGardening(Sim servo)
        {
            foreach (Plant plant in servo.LotCurrent.GetObjects<Plant>())
            {
                if (plant == null || !plant.Alive || WorkbenchRobotJobs.Protected(plant) || Claimed(servo, plant)) continue;
                InteractionInstance task = null;
                if (plant.GetSoil() != null && plant.GetSoil().Dampness != SoilDampness.Wet)
                    task = Create(servo, plant, Plant.WaterPlant.Singleton);
                if (task == null) task = Create(servo, plant, Plant.WeedPlant.Singleton);
                if (task != null) return task;
            }
            return null;
        }
    }
}
