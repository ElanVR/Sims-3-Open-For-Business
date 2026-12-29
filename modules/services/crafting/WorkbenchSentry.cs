using System;
using System.Collections.Generic;
using System.Reflection;
using Sims3.Gameplay.ActorSystems;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.Abstracts;
using Sims3.Gameplay.Autonomy;
using Sims3.Gameplay.Core;
using Sims3.Gameplay.Interactions;
using Sims3.Gameplay.Objects.ElanvrBusiness;
using Sims3.Gameplay.Objects.Decorations;
using Sims3.Gameplay.Objects.Environment;
using Sims3.Gameplay.Objects.Miscellaneous;
using Sims3.Gameplay.Services;
using Sims3.SimIFace;

namespace Elanvr.OpenForBusiness
{
    internal static class WorkbenchSentry
    {
        internal delegate bool Check();

        private sealed class Target
        {
            public Sim Sim;
            public InteractionInstance Action;
            public BurglarSituation Burglary;
        }

        private static readonly Dictionary<Sim, Target> Reserved = new Dictionary<Sim, Target>();
        // EA's swipe action targets terrain. Its chosen object becomes available
        // only after the action selects one, before it routes to steal it.
        private static readonly FieldInfo SwipeObject = typeof(TraitFunctions.SwipeSomething).GetField(
            "mObjectToSteal", BindingFlags.Instance | BindingFlags.NonPublic);
        private static readonly Type KickGnome = typeof(GardenGnome).GetNestedType("KickGnome", BindingFlags.NonPublic | BindingFlags.Public);
        private static readonly Type KickFlamingo = typeof(Flamingo).GetNestedType("KickOver", BindingFlags.NonPublic | BindingFlags.Public);

        internal static bool HasThreat(WorkbenchRobotDock dock)
        {
            bool found=Find(dock, false) != null;
#if GAME
            WorkbenchRobotDiagnostics.State(dock,"SENTRY_GATE","threat="+found);
#endif
            return found;
        }

        private static bool Eligible(WorkbenchRobotDock dock, Sim sim)
        {
            return sim != null && !sim.HasBeenDestroyed && sim.InWorld && sim.LotCurrent == dock.LotCurrent
                && sim.Level == dock.Level && sim.IsHuman && sim.SimDescription != null
                && sim.SimDescription.TeenOrAbove && sim.RabbitHoleCurrent == null && sim.InteractionQueue != null;
        }

        private static BurglarSituation OngoingBurglary(Sim sim)
        {
            BurglarSituation situation = ServiceSituation.FindServiceSituationInvolving(sim) as BurglarSituation;
            if (situation == null || situation.Worker != sim || situation.Lot != sim.LotCurrent) return null;
            return situation.Child is BurglarSituation.Stealing || situation.Child is BurglarSituation.RouteToLot
                ? situation : null;
        }

        private static bool IsMischief(Sim sim, InteractionInstance action)
        {
            if (action == null || action.Cancelled) return false;
            GameObject target = action.Target as GameObject;
            if (action is TraitFunctions.SwipeSomething)
            {
                target = SwipeObject == null ? null : SwipeObject.GetValue(action) as GameObject;
                return target != null && !target.HasBeenDestroyed && target.InWorld && target.LotCurrent == sim.LotCurrent
                    && (target is Newspaper || target is GardenGnome || target is Flamingo);
            }
            if (target == null || target.HasBeenDestroyed || !target.InWorld || target.LotCurrent != sim.LotCurrent) return false;
            return KickGnome != null && KickGnome.IsInstanceOfType(action) && target is GardenGnome
                || KickFlamingo != null && KickFlamingo.IsInstanceOfType(action) && target is Flamingo
                || action is TrashcanOutside.KnockOver && target is TrashcanOutside;
        }

        private static Target Find(WorkbenchRobotDock dock, bool malfunction)
        {
            if (dock.LotCurrent == null) return null;
            Target mischief = null;
            List<Target> randomTargets = malfunction ? new List<Target>() : null;
            foreach (Sim sim in dock.LotCurrent.GetSims())
            {
                if (!Eligible(dock, sim) || Reserved.ContainsKey(sim)) continue;
                if (malfunction)
                {
                    // This native reaction does not need to replace the target's
                    // interaction in the malfunction case.
                    randomTargets.Add(new Target { Sim = sim });
                    continue;
                }
                BurglarSituation burglary = OngoingBurglary(sim);
                if (burglary != null) return new Target { Sim = sim, Burglary = burglary };
                InteractionInstance action = sim.CurrentInteraction;
                if (mischief == null && IsMischief(sim, action)) mischief = new Target { Sim = sim, Action = action };
            }
            if (!malfunction) return mischief;
            return randomTargets.Count == 0 ? null : randomTargets[RandomUtil.GetInt(0, randomTargets.Count - 1)];
        }

        private static bool Relevant(WorkbenchRobotDock dock, Target target, bool malfunction)
        {
            if (!Eligible(dock,target.Sim)) return false;
            return malfunction || (target.Burglary != null ? OngoingBurglary(target.Sim) == target.Burglary
                : target.Sim.CurrentInteraction == target.Action && IsMischief(target.Sim,target.Action));
        }

        private static bool Approach(WorkbenchRobotDock dock, Target target, Check live, bool malfunction)
        {
            WorkbenchRobotBody robot=dock.Robot;
            WorkbenchRobotRouting routing=robot==null?null:robot.RoutingComponent as WorkbenchRobotRouting;
            if (routing==null || !WorkbenchRobots.Phase(dock,malfunction?"LoopWalkBad":"LoopWalk",false)) return false;
            int leg=0,stalled=0;
            while (live() && dock.Powered && dock.Broken==malfunction && robot!=null && !robot.HasBeenDestroyed
                && dock.Robot==robot && robot.Home==dock && Relevant(dock,target,malfunction))
            {
                Vector3 observed=target.Sim.Position,origin=robot.Position;leg++;
                // To() follows a native path to a snapshot of the target's position.
                // Keep the reservation and update that path here, without docking.
                bool routed=routing.To(target.Sim,1.75f);
                if (!live() || !dock.Powered || dock.Broken!=malfunction || robot.HasBeenDestroyed
                    || dock.Robot!=robot || robot.Home!=dock || !Relevant(dock,target,malfunction)) return false;
                if (!routed) {
#if GAME
                    WorkbenchRobotDiagnostics.Event(dock,"SENTRY_TRACK_STOP","reason=route-failed; leg="+leg,target.Sim);
#endif
                    return false;
                }
                float distance=(robot.Position-target.Sim.Position).LengthSqr();
                if (distance<=6.25f) return true;
                // A successful zero-length path must not spin forever when neither
                // actor moves. A moving, still-valid threat keeps its pursuit.
                bool moved=(observed-target.Sim.Position).LengthSqr()>.25f || (origin-robot.Position).LengthSqr()>.25f;
                stalled=moved?0:stalled+1;
#if GAME
                WorkbenchRobotDiagnostics.Event(dock,"SENTRY_TRACK_REPLAN","leg="+leg+"; observedBefore="+observed+"; observedNow="+target.Sim.Position+"; distanceSquared="+distance+"; stalled="+stalled,target.Sim);
#endif
                if (stalled>=3) return false;
                Simulator.Sleep(0u);
            }
            return false;
        }

        internal static bool Intervene(WorkbenchRobotDock dock, Check live, Check launch, bool malfunction)
        {
            Target target = Find(dock, malfunction);
            if (target == null) {
#if GAME
                WorkbenchRobotDiagnostics.Event(dock,"SENTRY_NO_TARGET","malfunction="+malfunction);
#endif
                return false;
            }
            Sim sim = target.Sim;
            Reserved.Add(sim, target);string stage="launch";bool completed=false;
#if GAME
            WorkbenchRobotDiagnostics.Event(dock,"SENTRY_BEGIN","malfunction="+malfunction+"; burglary="+(target.Burglary!=null),sim);
#endif
            try
            {
                if (!live() || !launch() || !live() || !dock.Powered || dock.Broken != malfunction) return false;
#if GAME
                WorkbenchRobots.Siren(dock,!malfunction);
#endif
                stage="route-to-target";
                if (!Approach(dock,target,live,malfunction)) return false;
                // Finish the travelling pose before the stationary intervention.
                if (!WorkbenchRobots.Phase(dock,"LoopIdle",false) || !live()) return false;
                stage="intervention";if (!malfunction)
                {
                    if (target.Burglary != null)
                    {
                        if (OngoingBurglary(sim) != target.Burglary) return false;
                        #if !GAME
                        BurglarSituation.SetToLeavingUnsuccessfulState(sim);
#endif
                    }
                    else
                    {
                        if (sim.CurrentInteraction != target.Action || !IsMischief(sim, target.Action)) return false;
                        sim.InteractionQueue.CancelInteraction(target.Action, false);
                    }
                }
                if (live() && !sim.HasBeenDestroyed)
                {
                    #if GAME
                    stage="shock";
                    if(!WorkbenchSentryShock.Execute(dock,sim,delegate{return live()&&dock.Powered&&dock.Broken==malfunction&&Eligible(dock,sim);}))return false;
                    if(!malfunction&&target.Burglary!=null&&OngoingBurglary(sim)==target.Burglary)BurglarSituation.SetToLeavingUnsuccessfulState(sim);
#else
                    sim.PlayReaction(ReactionTypes.Shocked, ReactionSpeed.ImmediateWithoutOverlay);
                    if (sim.BuffManager != null) sim.BuffManager.AddElement(BuffNames.Dazed, Origin.FromElectrocution);
#endif
                    if (live() && !sim.IsSelectable && target.Burglary == null && sim.LotHome != sim.LotCurrent
                        && Registry.At(sim.LotCurrent) == null)
                    {
                        Sim.MakeSimGoHome(sim, false, new InteractionPriority(InteractionPriorityLevel.High),
                            Sim.WalkStyle.Run, null, null, null);
                    }
                }
                if (!malfunction && live()) WorkbenchRobotWear.AfterWork(dock);
                Bootstrap.Trace("ROBOT_SENTRY; dock=" + dock.ObjectId + "; target=" + sim.ObjectId
                    + "; malfunction=" + malfunction + "; burglary=" + (target.Burglary != null));
                completed=true;return true;
            }
            finally {
#if GAME
                WorkbenchRobots.Siren(dock,false);
                WorkbenchRobotDiagnostics.Event(dock,"SENTRY_END","stage="+stage+"; completed="+completed,sim);
#endif
                Reserved.Remove(sim);
            }
        }
    }
}
