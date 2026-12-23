using System;
using System.Collections.Generic;
using Sims3.Gameplay;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.ActorSystems;
using Sims3.Gameplay.ActorSystems.Children;
using Sims3.Gameplay.Autonomy;
using Sims3.Gameplay.Controllers;
using Sims3.Gameplay.Core;
using Sims3.Gameplay.Interactions;
using Sims3.Gameplay.Objects.ElanvrBusiness;
using Sims3.Gameplay.Skills;
using Sims3.Gameplay.Utilities;
using Sims3.SimIFace;

namespace Elanvr.OpenForBusiness
{
    public sealed class WorkbenchPlay : Interaction<Sim, WorkbenchArtifact>
    {
        [Persistable(false)]internal bool WaterActive;
        public enum PlayMode { Play, Practice, Show, Slow, Medium, Fast, Repair, Watch }

        [DoesntRequireTuning]
        public sealed class Definition : InteractionDefinition<Sim, WorkbenchArtifact, WorkbenchPlay>
        {
            public PlayMode Mode;
            public Definition() { }
            internal Definition(PlayMode mode) { Mode = mode; }

            protected override string GetInteractionName(Sim actor, WorkbenchArtifact toy, InteractionObjectPair pair)
            {
                string label = Mode.ToString();
                if (Mode == PlayMode.Play)
                    label = toy is CraftKite || toy is CraftKiteEvil ? "Kite"
                        : toy is CraftSprinkler || toy is CraftSprinklerEvil ? "Sprinkler"
                        : toy is CraftJackBox || toy is CraftJackBoxEvil ? "Jack" : label;
                return WorkbenchCatalog.Text(ResourceUtils.HashString64("Elanvr.OFB0350.Play." + label));
            }

            public override string[] GetPath(bool female)
            {
                return Mode >= PlayMode.Slow && Mode <= PlayMode.Fast
                    ? new[] { WorkbenchUseCatalog.Text(WorkbenchUseCatalog.SpinPath) } : new string[0];
            }

            protected override bool Test(Sim actor, WorkbenchArtifact toy, bool autonomous, ref GreyedOutTooltipCallback tip)
            {
                return Available(actor, toy, Mode, autonomous);
            }
        }

        internal static void Bind(WorkbenchArtifact toy)
        {
            if (toy.RecipeId < 1 || toy.RecipeId > 6 && toy.RecipeId != 13 || toy is CraftTwirl) return;
            if (toy.Interactions != null)
                foreach (InteractionObjectPair pair in new List<InteractionObjectPair>(toy.Interactions))
                    if (pair != null && (pair.InteractionDefinition is Definition || pair.InteractionDefinition is WorkbenchTwirl.Definition))
                        toy.RemoveInteractionByType(pair.InteractionDefinition);

            if (toy is CraftBrick)
            {
                toy.AddInteraction(new Definition(PlayMode.Practice));
                toy.AddInteraction(new Definition(PlayMode.Show));
            }
            else if (toy is CraftTwirl)
            {
                toy.AddInteraction(new Definition(PlayMode.Slow));
                toy.AddInteraction(new Definition(PlayMode.Medium));
                toy.AddInteraction(new Definition(PlayMode.Fast));
            }
            else
            {
                toy.AddInteraction(new Definition(PlayMode.Play));
                if (toy is CraftToyRobot) toy.AddInteraction(new Definition(PlayMode.Repair));
            }
        }

        private static bool ValidTarget(Sim actor, WorkbenchArtifact toy)
        {
            return Bootstrap.Ready && !ModRemoval.InProgress && GameStates.IsLiveState && actor != null
                && actor.IsHuman && !actor.HasBeenDestroyed && actor.InWorld && actor.SimDescription != null
                && actor.Motives != null && toy != null && !toy.HasBeenDestroyed && toy.InWorld
                && !toy.InProgress && !toy.InInventory && !toy.IsOnHandTool && !(toy.Parent is OFBWorkbench)
                && toy.LotCurrent != null && toy.LotCurrent == actor.LotCurrent && !SaleUse.Blocked(toy);
        }

        private static bool OutdoorToy(WorkbenchArtifact toy)
        {
            return toy is CraftKite || toy is CraftKiteEvil || toy is CraftSprinkler || toy is CraftSprinklerEvil;
        }

        private static bool Available(Sim actor, WorkbenchArtifact toy, PlayMode mode, bool autonomous)
        {
            if (actor == null || actor.SimDescription == null || actor.SimDescription.ToddlerOrBelow) return false;
            if (!ValidTarget(actor, toy) || mode == PlayMode.Watch && toy.User == actor) return false;
            if (mode == PlayMode.Watch) return toy.User != null && !actor.SimDescription.ToddlerOrBelow;
            if (toy.User != null || toy.UseCount > 0) return false;
            if (autonomous && (mode != PlayMode.Play && mode != PlayMode.Medium || actor.Motives.GetValue(CommodityKind.Fun) > 40))
                return false;
            if (OutdoorToy(toy) && (toy.Parent != null || toy.RoomId != 0)) return false;
            if (mode == PlayMode.Repair) return toy is CraftToyRobot && toy.Defective && actor.SimDescription.TeenOrAbove;
            if (mode == PlayMode.Show) return toy is CraftBrick && toy.PlayPractice >= 100 && !actor.SimDescription.ToddlerOrBelow;
            if (mode == PlayMode.Practice) return toy is CraftBrick && toy.PlayPractice < 100 && !actor.SimDescription.ToddlerOrBelow;
            if (toy is CraftTwirl)
                return WorkbenchToyRules.CanSpin(actor.SimDescription.Child, actor.SimDescription.Toddler) && toy.Parent == null;
            return !actor.SimDescription.ToddlerOrBelow || toy is CraftFireTruck || toy is CraftToyRobot;
        }

        private bool Live(int generation, Sim holder)
        {
            return generation == Bootstrap.Generation && ValidTarget(Actor, Target)
                && Target.User == holder && Actor.CurrentInteraction == this
                && !Actor.HasExitReason(ExitReason.Default);
        }

        protected override bool Run()
        {
            Definition definition = InteractionDefinition as Definition;
            if (definition == null || !Available(Actor, Target, definition.Mode, Autonomous)) return false;
            PlayMode mode = definition.Mode;
            int generation = Bootstrap.Generation;
            Sim holder = mode == PlayMode.Watch ? Target.User : Actor;
            if (mode != PlayMode.Watch) Target.User = Actor;
            bool entered = false;
            try
            {
                if (Actor.SimDescription.Toddler) ChildUtils.PrepareToddlerForPossibleWalkingRoute(Actor);
                if (!Live(generation, holder))return false;
                if (mode == PlayMode.Watch) {
                    if(!Actor.RouteToObjectRadialRange(Target,1.6f,2.3f)||!Live(generation,holder))return false;
                } else {
                    scene=new WorkbenchOriginalToyScene(Actor,Target,this);
                    if(!scene.Route()||!Live(generation,holder))return false;
                }
                if (OutdoorToy(Target) && !Actor.IsOutside) return false;

                StandardEntry();
                entered = true;
                if (mode == PlayMode.Show) InviteWatchers();
                if (mode == PlayMode.Watch) return Watch(generation, holder);
                if (!scene.Start(mode==PlayMode.Repair))return false;
                bool result = mode == PlayMode.Repair ? Repair(generation) : Play(generation, mode);
                return scene.Finish() && result;
            }
            finally
            {
                WaterActive=false;
                try { if(scene!=null)scene.Dispose(); }
                finally { if (Target.User == Actor) Target.User = null; }
                if (entered && generation == Bootstrap.Generation && !Actor.HasBeenDestroyed) StandardExit();
            }
        }

        [Persistable(false)]private WorkbenchOriginalToyScene scene;

        private bool Wait(int generation, Sim holder, double minutes)
        {
            double start = Bootstrap.Now;
            double until = start + minutes;
            while (Live(generation, holder) && Bootstrap.Now >= start && Bootstrap.Now < until)
            {
                Simulator.Sleep(15u);
            }
            return Live(generation, holder) && Bootstrap.Now >= until;
        }

        private bool Play(int generation, PlayMode mode)
        {
            if(!scene.Phase("Start"))return false;
            bool jack=Target is CraftJackBox||Target is CraftJackBoxEvil;
            bool brick=Target is CraftBrick;
            bool water=Target is CraftSprinkler||Target is CraftSprinklerEvil;
            WaterActive=water;
            int cycles=jack||mode==PlayMode.Show?2:6;
            for(int cycle=0;cycle<cycles&&Live(generation,Actor);cycle++){
                string phase=brick?(mode==PlayMode.Practice?"Teach":"Perform"):jack?"Crank":cycle%2==0?"Play1":"Play2";
                double before=Bootstrap.Now;
                if(!scene.Phase(phase))return false;
                Actor.Motives.ChangeValue(CommodityKind.Fun,(float)Math.Max(0,Bootstrap.Now-before)*.75f);
                if(mode==PlayMode.Practice){Target.PlayPractice=Math.Min(100,Target.PlayPractice+17);if(Target.PlayPractice==100)break;}
                if(water){
                    PuddleManager.AddPuddle(Actor.PositionOnFloor);
                    if(Actor.BuffManager!=null)Actor.BuffManager.AddElement(BuffNames.Soaked,Origin.None);
                    if(Target.Defective)Actor.Motives.ChangeValue(CommodityKind.Hygiene,-5);
                }
                if(Target is CraftToyRobot&&Target.Defective&&RandomUtil.GetInt(0,99)<35){
                    if(!scene.Phase("Bad"))return false;Actor.Motives.ChangeValue(CommodityKind.Fun,-25);break;
                }
                if(Actor.Motives.GetValue(CommodityKind.Fun)>=100)break;
            }
            if(!Live(generation,Actor))return false;
            if(jack){
                if(!scene.Phase(Target.Defective?"Bad":"Good"))return false;
                if(Target.Defective)Actor.Motives.ChangeValue(CommodityKind.Fun,-25);
                return scene.Phase(Target.Defective?"CloseBad":"CloseGood");
            }
            return scene.Phase("Stop");
        }

        private void InviteWatchers()
        {
            foreach (Sim other in Target.LotCurrent.GetSims())
            {
                if (other == null || other == Actor || other.CurrentInteraction != null || other.InteractionQueue == null
                    || other.RoomId != Actor.RoomId || (other.Position - Actor.Position).LengthSqr() > 16
                    || !Available(other, Target, PlayMode.Watch, true)) continue;
                other.InteractionQueue.Add(new Definition(PlayMode.Watch).CreateInstance(Target, other,
                    new InteractionPriority(InteractionPriorityLevel.Autonomous), true, true));
            }
        }

        private bool Watch(int generation, Sim holder)
        {
            using(WorkbenchSecondaryScene spectator=new WorkbenchSecondaryScene(this,Actor,null,
                "Watch"+(Actor.SimDescription.Child?"c":"a"),delegate{return Live(generation,holder);})){ 
                if(!spectator.Start())return false;
                int draw=RandomUtil.GetInt(0,99);
                string reaction=Actor.SimDescription.Child?(draw<50?"Shrug":"Nod")
                    :draw<50?"Shrug":draw<75?"Approval":"Nod";
                if(!spectator.Phase(reaction)||!Live(generation,holder)
                    ||!spectator.Phase("Start")||!spectator.Phase("Clap")||!spectator.Phase("Stop"))return false;
                if(Live(generation,holder))Actor.Motives.ChangeValue(CommodityKind.Fun,4);
                return Live(generation,holder)&&spectator.Finish();
            }
        }

        private bool Repair(int generation)
        {
            Skill skill = Actor.SkillManager == null ? null : Actor.SkillManager.AddElement(SkillNames.Handiness);
            if (skill == null) return false;
            if(!scene.Phase("RepairStart"))return false;
            for(int n=0;n<6;n++){if(!scene.Phase("Repair"))return false;skill.AddPoints(.2f);}
            if(!scene.Phase("RepairStop"))return false;
            if (!Live(generation, Actor)) return false;
            Target.Defective = false;
            return true;
        }
    }
}
