using System;
using System.Collections.Generic;
using Sims3.Gameplay;
using Sims3.Gameplay.Abstracts;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.ActorSystems;
using Sims3.Gameplay.Autonomy;
using Sims3.Gameplay.Core;
using Sims3.Gameplay.Interactions;
using Sims3.Gameplay.Skills;
using Sims3.Gameplay.Utilities;
using Sims3.SimIFace;

namespace Elanvr.OpenForBusiness
{
    public sealed class WorkbenchServoFault : Interaction<Sim, Sim>
    {
        private bool Bound;
        private int BoundGeneration;
        private WorkbenchServoState BoundState;
        private static readonly Dictionary<Sim, WorkbenchServoFault> Repairs = new Dictionary<Sim, WorkbenchServoFault>();

        [DoesntRequireTuning]
        public sealed class Definition : InteractionDefinition<Sim, Sim, WorkbenchServoFault>
        {
            public bool Repair;
            public Definition() { }
            internal Definition(bool repair) { Repair = repair; }

            protected override string GetInteractionName(Sim sim, Sim target, InteractionObjectPair pair)
            {
                return WorkbenchUseCatalog.Text(Repair ? WorkbenchUseCatalog.Repair : WorkbenchUseCatalog.RunAmok);
            }

            protected override bool Test(Sim sim, Sim target, bool autonomous, ref GreyedOutTooltipCallback tooltip)
            {
                return Repair && !autonomous && CanRepair(sim, target, WorkbenchServoNeeds.Find(target));
            }
        }

        public override void Init(ref InteractionInstanceParameters parameters)
        {
            base.Init(ref parameters);
            PosturePreconditions = WorkbenchServoCommand.Standing();
        }

        private static bool CanRepair(Sim sim, Sim target, WorkbenchServoState state)
        {
            return Bootstrap.Ready && !ModRemoval.InProgress && state != null && state.Broken && sim != null
                && target != null && sim != target && !sim.HasBeenDestroyed && !target.HasBeenDestroyed
                && sim.IsHuman && sim.SimDescription != null && sim.SimDescription.TeenOrAbove
                && sim.LotCurrent != null && sim.LotCurrent == target.LotCurrent && state.PoweredDown && !state.Malfunctioning && !Repairs.ContainsKey(target);
        }

        // The private queued instance must pass EA's insertion and transition
        // tests, while the unbound menu definition remains unavailable.
        public override bool Test()
        {
            Definition definition=InteractionDefinition as Definition;
            if(definition!=null&&definition.Repair)return base.Test();
            return Bound&&Bootstrap.Ready&&!ModRemoval.InProgress&&GameStates.IsLiveState
                &&BoundGeneration==Bootstrap.Generation&&Actor!=null&&Actor==Target&&!Actor.HasBeenDestroyed&&Actor.InWorld
                &&WorkbenchServoNeeds.Find(Actor)==BoundState&&BoundState!=null&&BoundState.MalfunctionPending
                &&!BoundState.Broken&&!BoundState.PoweredDown&&!BoundState.Recharging&&!BoundState.BootPending;
        }
        internal static bool TryQueue(Sim sim, WorkbenchServoState state, long minute)
        {
            if(sim==null||state==null||!Bootstrap.Ready||ModRemoval.InProgress||!GameStates.IsLiveState
                ||minute<0||state.Broken||state.PoweredDown||state.Recharging||state.BootPending
                ||sim.HasBeenDestroyed||!sim.InWorld||sim.LotCurrent==null||sim.InteractionQueue==null
                ||sim.RabbitHoleCurrent!=null||sim.Occupation!=null&&sim.Occupation.IsAtWork)return false;
            if(sim.CurrentInteraction is WorkbenchServoCommand)return false;
            foreach(InteractionInstance queued in sim.InteractionQueue.InteractionList)if(queued is WorkbenchServoCommand)return false;
            if(sim.CurrentInteraction is WorkbenchServoFault)return true;
            foreach(InteractionInstance pending in sim.InteractionQueue.InteractionList)
                if(pending is WorkbenchServoFault)return true;
            // 0.40.10: the caller asks for a new draw once per hour, at minute 0 (TS2 7F79182B:1019); a pending one resumes any minute.
            if(!state.MalfunctionPending){
                if(sim.MoodManager==null||sim.MoodManager.MoodValue>=0)return false;
                int draw=RandomUtil.GetInt(0,WorkbenchServoRules.MalfunctionDrawSize-1);
                if(!WorkbenchServoRules.StartsMalfunction(sim.MoodManager.MoodValue,draw))return false;
            }
            WorkbenchServoFault run=new Definition(false).CreateInstance(sim,sim,
                new InteractionPriority(InteractionPriorityLevel.CriticalNPCBehavior),false,false)as WorkbenchServoFault;
            if(run==null)return false;
            run.Bound=true;run.BoundGeneration=Bootstrap.Generation;run.BoundState=state;
            bool previous=state.MalfunctionPending;state.MalfunctionPending=true;
            if(!sim.InteractionQueue.AddNext(run)){state.MalfunctionPending=previous;return false;}
#if GAME
            WorkbenchRobotDiagnostics.Servo(sim,"MALFUNCTION_QUEUED","minute="+minute+"; mood="+(sim.MoodManager==null?"none":sim.MoodManager.MoodValue.ToString())+"; resume="+previous+"; water="+(WorkbenchServoWater.Exposure(sim)??"none"));
#endif
            // Let the native bath/pool/hot-tub interaction exit and the standing
            // precondition get him out. Never snap a swimming Servo onto land.
            InteractionInstance current=sim.CurrentInteraction;
            if(current!=null&&current!=run)sim.InteractionQueue.CancelInteraction(current,false);
            return true;
        }

        private bool repairUnwinding;
        private bool Live(WorkbenchServoState state, Lot lot, int generation)
        {
            return Bootstrap.Ready && generation == Bootstrap.Generation && !ModRemoval.InProgress && GameStates.IsLiveState
                && !Actor.HasBeenDestroyed && Actor.CurrentInteraction == this && !Actor.HasExitReason(repairUnwinding?ExitReason.Default&~ExitReason.UserCanceled:ExitReason.Default)
                && !Target.HasBeenDestroyed && lot != null && Actor.LotCurrent == lot && Target.LotCurrent == lot
                && WorkbenchServoNeeds.Find(Target) == state;
        }

        private bool WaitMinute(WorkbenchServoState state, Lot lot, int generation, double length)
        {
            double start = Bootstrap.Now;
            while (Live(state, lot, generation) && Bootstrap.Now >= start && Bootstrap.Now < start + length)
                Simulator.Sleep(30u);
            return Live(state, lot, generation) && Bootstrap.Now >= start + length;
        }

        protected override bool Run()
        {
            Definition definition = InteractionDefinition as Definition;
            WorkbenchServoState state = WorkbenchServoNeeds.Find(Target);
            if (definition == null || state == null || !Bootstrap.Ready) return false;
            int generation = Bootstrap.Generation;
            Lot lot = Actor.LotCurrent;
            if (definition.Repair) return Repair(state, lot, generation);
            if (!Test() || !Live(state, lot, generation)) return false;
            return Malfunction(state, lot, generation);
        }

        private bool Malfunction(WorkbenchServoState state, Lot lot, int generation)
        {
            state.Malfunctioning=true;
            StandardEntry(false);
            RequestWalkStyle(Sim.WalkStyle.Run);
            try
            {
                for (int step = 0; step+1 < WorkbenchServoRules.MalfunctionSteps && Live(state, lot, generation); step++)
                {
                    if (RandomUtil.GetInt(0, 99) < 3) break;
                    bool shocked = RandomUtil.GetInt(0, 99) < 10 && ShockNearest(state, lot, generation);
                    if (!shocked && Live(state, lot, generation) && !RunToFixture(state,lot,generation)) return false;
                    if (!WaitMinute(state, lot, generation, 1)) return false;
                }
                if (!Live(state, lot, generation)) return false;
                if (!lot.IsCommunityLot)
                {
#if GAME
                    if(!OriginalFault(state,lot,generation,"Break"))return false;
#endif
                    state.Broken = true;
                    state.PoweredDown = true;
                    state.RepairRemaining = WorkbenchServoRules.ServoRepairPoints;
                }
                state.MalfunctionPending=false;
                Bootstrap.Trace("SERVO_MALFUNCTION; sim=" + state.SimId + "; broken=" + state.Broken);
                return true;
            }
            finally
            {
                if(generation==Bootstrap.Generation){state.Malfunctioning=false;
#if GAME
                 WorkbenchRobotDiagnostics.Servo(Actor,"MALFUNCTION_END","pending="+state.MalfunctionPending);
#endif
                }
                if (!Actor.HasBeenDestroyed)
                {
                    try { UnrequestWalkStyle(Sim.WalkStyle.Run); }
                    finally { if (generation == Bootstrap.Generation) {
                        StandardExit(false, false);
#if GAME
                        if(state.Broken&&Bootstrap.Ready&&!ModRemoval.InProgress)WorkbenchServoCommand.Queue(Actor,WorkbenchServoCommand.Command.Wait);
#endif
                    } }
                }
            }
        }

#if GAME
        private bool OriginalFault(WorkbenchServoState state,Lot lot,int generation,string phase)
        {
            using(WorkbenchSecondaryScene scene=new WorkbenchSecondaryScene(this,Actor,Actor,"ServoFault",
                delegate{return Live(state,lot,generation);}))
                return scene.Start()&&scene.Phase(phase)&&scene.Finish();
        }
#endif

        private bool RunToFixture(WorkbenchServoState state,Lot lot,int generation)
        {
            List<GameObject> destinations = new List<GameObject>();
            foreach (GameObject candidate in lot.GetObjects<GameObject>())
                if (!(candidate is Sim) && !WorkbenchRobotJobs.Protected(candidate) && candidate.Level == Actor.Level)
                    destinations.Add(candidate);
            if (destinations.Count == 0) return Live(state,lot,generation);
            GameObject destination=destinations[RandomUtil.GetInt(0,destinations.Count-1)];
#if GAME
            // Original independent 50% draws can start either, both or neither.
            bool arms=RandomUtil.GetInt(0,99)<50,head=RandomUtil.GetInt(0,99)<50;
            using(WorkbenchServoRunOverlay overlay=new WorkbenchServoRunOverlay(this,Actor,
                delegate{return Live(state,lot,generation);})) {
                if(!overlay.Start(arms,head))return false;
                WorkbenchRobotDiagnostics.Servo(Actor,"AMOK_ROUTE_BEGIN","arms="+arms+"; head="+head);
                bool routed=Actor.RouteToObjectRadialRange(destination,1f,2f);
                WorkbenchRobotDiagnostics.Servo(Actor,"AMOK_ROUTE_RETURN","routed="+routed);
                bool completed=Live(state,lot,generation)&&overlay.Finish();
                WorkbenchRobotDiagnostics.Servo(Actor,"AMOK_ROUTE_END","routed="+routed+"; completed="+completed);
                return completed;
            }
#else
            Actor.RouteToObjectRadialRange(destination,1f,2f);
            return Live(state,lot,generation);
#endif
        }

        private bool ShockNearest(WorkbenchServoState state, Lot lot, int generation)
        {
            Sim other = null;
            float distance = Single.MaxValue;
            foreach (Sim sim in lot.GetSims())
            {
                if (sim == Actor || sim.Level!=Actor.Level || !ShockTarget(sim, lot)) continue;
                float next = (sim.Position - Actor.Position).LengthSqr();
                if (next < distance) { other = sim; distance = next; }
            }
            if (other == null || !Actor.RouteToObjectRadialRange(other, 1f, 2f) || !Live(state, lot, generation)
                || !ShockTarget(other, lot) || (other.Position - Actor.Position).LengthSqr() > 6.25f
                || !Actor.RouteTurnToFace(other.Position) || !Live(state, lot, generation)) return false;
#if GAME
            return WorkbenchServoDischarge.Execute(this,Actor,other,delegate{return Live(state,lot,generation);});
#else
            Shock(other);return true;
#endif
        }

        private static bool ShockTarget(Sim other, Lot lot)
        {
            return other != null && !other.HasBeenDestroyed && other.InWorld && other.IsHuman && other.LotCurrent == lot
                && other.SimDescription != null && other.SimDescription.TeenOrAbove && !other.SimDescription.IsPregnant
                && other.RabbitHoleCurrent == null;
        }

        private static void Shock(Sim sim)
        {
            sim.PlayReaction(ReactionTypes.Shocked, ReactionSpeed.ImmediateWithoutOverlay);
            if (!sim.HasBeenDestroyed && sim.BuffManager != null) sim.BuffManager.AddElement(BuffNames.Dazed, Origin.FromElectrocution);
        }

        // EP3 Social-ServoRepair 7FD47F19:100B/1005: Fun and Social
        // recover at +100/hour while receiving repair, capped by native motives.
        // Account elapsed simulation time after each yield; never add on reload,
        // cancellation, replacement state or a foreign generation.
        private void RepairMotives(WorkbenchServoState state,Lot lot,int generation,ref double clock)
        {
            double now=Bootstrap.Now;
            if(Double.IsNaN(clock))return;
            double elapsed=now-clock;clock=now;
            if(elapsed<=0||!Live(state,lot,generation)||!state.Broken||Target.Motives==null)return;
            float gain=(float)(elapsed*100.0/60.0);
            Target.Motives.ChangeValue(CommodityKind.Fun,gain);
            Target.Motives.ChangeValue(CommodityKind.Social,gain);
        }
        private bool WaitRepair(WorkbenchServoState state,Lot lot,int generation,double length,ref double clock)
        {
            double start=Bootstrap.Now;
            while(Live(state,lot,generation)&&Bootstrap.Now>=start&&Bootstrap.Now<start+length){
                Simulator.Sleep(30u);RepairMotives(state,lot,generation,ref clock);
            }
            return Live(state,lot,generation)&&Bootstrap.Now>=start+length;
        }

#if GAME
        private void ShowRepairMeter(WorkbenchServoState state)
        {
            float value=Math.Max(0,Math.Min(1,1-state.RepairRemaining/(float)WorkbenchServoRules.ServoRepairPoints));
            if(Target.ProgressMeter==null){
                ProgressMeter.ShowProgressMeterBase(Target,value,ProgressMeter.GlowType.None,"Sims3.Gameplay.Core.ElanvrServoRepairMeter");
                var created=Target.ProgressMeter as Sims3.Gameplay.Core.ElanvrServoRepairMeter;if(created!=null)created.Owner=this;
            }
            var owned=Target.ProgressMeter as Sims3.Gameplay.Core.ElanvrServoRepairMeter;
            if(owned!=null&&owned.Owner==this)ProgressMeter.UpdateProgressMeterBase(Target,value,ProgressMeter.GlowType.None);
        }
#endif
        private bool RepairWork(WorkbenchServoState state,Lot lot,int generation,ref bool entered,ref bool completed,ref bool learning,ref Skill handiness,ref double repairClock
#if GAME
            ,ref WorkbenchSecondaryScene scene
#endif
        )
        {
#if GAME
                Vector3 point=Target.Position-Target.ForwardVector*.7f;
                if(!Actor.RouteToPointRadius(point,.08f))return false;
#else
                if(!Actor.RouteToObjectRadialRange(Target,1f,2f))return false;
#endif
                if (!Live(state, lot, generation)
                    || !Actor.RouteTurnToFace(Target.Position) || !Live(state, lot, generation) || !state.Broken) return false;
                StandardEntry();
                entered = true;
                handiness = Actor.SkillManager.AddElement(SkillNames.Handiness);
                if (handiness == null) return false;
                handiness.StartSkillGain(5f);learning=true;
#if GAME
                ShowRepairMeter(state);
#endif
#if GAME
                scene=new WorkbenchSecondaryScene(this,Actor,Target,"ServoRepair",
                    delegate{return Live(state,lot,generation)&&state.Broken;});
                WorkbenchRobotDiagnostics.Servo(Target,"REPAIR_START","mechanic="+Actor.ObjectId+"; position="+Actor.Position+"; forward="+Actor.ForwardVector);
                repairClock=Bootstrap.Now;
                if(!scene.Start()||!scene.Phase("Start"))return false;
                RepairMotives(state,lot,generation,ref repairClock);
#endif
                if (state.RepairRemaining <= 0) state.RepairRemaining = WorkbenchServoRules.ServoRepairPoints;
                do
                {
                    double cycleStart=Bootstrap.Now;
#if GAME
                    if(!scene.Phase("Loop"))return false;
                    RepairMotives(state,lot,generation,ref repairClock);
#endif
                    double remaining=200.0/30-(Bootstrap.Now-cycleStart);
                    if (remaining>0&&!WaitRepair(state, lot, generation, remaining,ref repairClock) || !Live(state,lot,generation)||!state.Broken
                        || (Target.Position - Actor.Position).LengthSqr() > 6.25f) return false;
                    int equivalent = (int)((handiness.SkillLevel + handiness.Progress) * 100f);
                    LotLocation standing = LotLocation.Invalid;
                    bool wet = World.GetLotLocation(Actor.PositionOnFloor, ref standing) == lot.LotId
                        && standing != LotLocation.Invalid && World.HasPuddle(lot.LotId, standing);
                    if (RandomUtil.GetInt(0, 99) < WorkbenchServoRules.ServoRepairShock(equivalent, wet))
                    {
#if GAME
                        scene.Finish();scene.Dispose();
#endif
                        Shock(Actor);
                        return false;
                    }
                    int progress = WorkbenchServoRules.ServoRepairStep(equivalent);
                    // Learning changes the next cycle's Handiness, including
                    // when this cycle's original integer decrement was zero.
                    // Native ongoing Handiness learning advances even at level zero.
                    if (!Live(state, lot, generation) || !state.Broken) return false;
                    state.RepairRemaining = Math.Max(0, state.RepairRemaining - progress);
                    state.Power=WorkbenchServoRules.Clamp(state.Power+5);
#if GAME
                    WorkbenchRobotDiagnostics.Servo(Target,"REPAIR_PROGRESS","mechanic="+Actor.ObjectId+"; step="+progress+"; skill="+handiness.SkillLevel+"; skillProgress="+handiness.Progress);
                    ShowRepairMeter(state);
#endif
                }
                while (state.RepairRemaining > 0);
#if GAME
                if(!scene.Phase("Stop"))return false;
                RepairMotives(state,lot,generation,ref repairClock);
                if(!scene.Finish()||!scene.CompleteRepair())return false;
#endif
                state.Broken = false;
                state.PoweredDown = false;
                state.MalfunctionPending=false;
                completed=true;
                Bootstrap.Trace("SERVO_REPAIRED; sim=" + state.SimId + "; mechanic=" + Actor.ObjectId);
                return true;
        }

        private bool Repair(WorkbenchServoState state, Lot lot, int generation)
        {
            if (!CanRepair(Actor, Target, state) || !Live(state, lot, generation)) return false;
            Repairs.Add(Target, this);
            bool entered = false, completed = false, learning=false;
            Skill handiness=null;
            double repairClock=Double.NaN;
#if GAME
            WorkbenchSecondaryScene scene=null;
#endif
            try
            {
                bool result=RepairWork(state,lot,generation,ref entered,ref completed,ref learning,ref handiness,ref repairClock
#if GAME
                    ,ref scene
#endif
                );
#if GAME
                if(!result&&scene!=null&&Actor.HasExitReason(ExitReason.UserCanceled)){
                    if(learning&&generation==Bootstrap.Generation&&!Actor.HasBeenDestroyed){handiness.StopSkillGain(5f);learning=false;}
                    repairUnwinding=true;try{scene.CancelRepair();}catch(ResetException){throw;}catch(Exception ex){Bootstrap.Error("Servo.Repair.Cancel",ex);}finally{repairUnwinding=false;}
                }
#endif
                return result;
            }
            finally
            {
                try{
#if GAME
                    RepairMotives(state,lot,generation,ref repairClock);
                    if(!completed)WorkbenchRobotDiagnostics.Servo(Target,"REPAIR_INTERRUPTED","mechanic="+Actor.ObjectId);
                    if(scene!=null)scene.Dispose();
#endif
                }finally{
                    Repairs.Remove(Target);
                    if(learning&&generation==Bootstrap.Generation&&!Actor.HasBeenDestroyed)handiness.StopSkillGain(5f);
#if GAME
                    var meter=Target.ProgressMeter as Sims3.Gameplay.Core.ElanvrServoRepairMeter;
                    if(meter!=null&&meter.Owner==this)ProgressMeter.HideProgressMeter(Target,completed);
#endif
                    if (entered && generation == Bootstrap.Generation && !Actor.HasBeenDestroyed) StandardExit();
                }
            }
        }
    }
}

#if GAME
namespace Sims3.Gameplay.Core
{
 public sealed class ElanvrServoRepairMeter:ProgressMeter
 { [Sims3.SimIFace.Persistable(false)] public Elanvr.OpenForBusiness.WorkbenchServoFault Owner; }
}
#endif
