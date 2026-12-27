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
        [Persistable(false)]internal bool Popped;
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
                if (autonomous && Mode == PlayMode.Watch && IsJack(toy) && actor.Motives.GetValue(CommodityKind.Fun) > (actor.SimDescription.Toddler ? 90 : 40)) return false;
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
                if (IsJack(toy)) toy.AddInteraction(new Definition(PlayMode.Watch));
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

        private static bool IsJack(WorkbenchArtifact toy) { return toy is CraftJackBox || toy is CraftJackBoxEvil; }

        private static bool OutdoorToy(WorkbenchArtifact toy)
        {
            return toy is CraftKite || toy is CraftKiteEvil || toy is CraftSprinkler || toy is CraftSprinklerEvil;
        }

        private static bool Available(Sim actor, WorkbenchArtifact toy, PlayMode mode, bool autonomous)
        {
            // 0.40.10 (user, TS2 difference 33): toddlers can crank and watch the clown, 7FE1FE8A:2005 and 2007.
            if (actor == null || actor.SimDescription == null || actor.SimDescription.ToddlerOrBelow && !(actor.SimDescription.Toddler
                && IsJack(toy) && (mode == PlayMode.Play || mode == PlayMode.Watch))) return false;
            if (autonomous && IsJack(toy) && Afraid(actor)) return false;
            if (!ValidTarget(actor, toy) || mode == PlayMode.Watch && toy.User == actor) return false;
            if (mode == PlayMode.Watch) return toy.User != null && !(IsJack(toy) && HasPopped(toy.User));
            if (toy.User != null || toy.UseCount > 0) return false;
            if (autonomous && (mode != PlayMode.Play && mode != PlayMode.Medium || actor.Motives.GetValue(CommodityKind.Fun) > 40))
                return false;
            if (OutdoorToy(toy) && (toy.Parent != null || toy.RoomId != 0)) return false;
            if (mode == PlayMode.Repair) return toy is CraftToyRobot && toy.Defective && actor.SimDescription.TeenOrAbove;
            if (mode == PlayMode.Show) return toy is CraftBrick && toy.PlayPractice >= 100 && !actor.SimDescription.ToddlerOrBelow;
            if (mode == PlayMode.Practice) return toy is CraftBrick && toy.PlayPractice < 100 && !actor.SimDescription.ToddlerOrBelow;
            if (toy is CraftTwirl)
                return WorkbenchToyRules.CanSpin(actor.SimDescription.Child, actor.SimDescription.Toddler) && toy.Parent == null;
            return true;
        }

        // The native moodlet stands for the TS2 memory of fear of the clown.
        private static bool Afraid(Sim sim) { return sim.BuffManager != null && sim.BuffManager.HasElement(BuffNames.Scared); }

        private static bool HasPopped(Sim holder)
        {
            WorkbenchPlay play = holder.CurrentInteraction as WorkbenchPlay;
            return play != null && play.Popped;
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
                // Natively a toddler "standing" sits on the floor.
                if (Actor.SimDescription.Toddler && !ChildUtils.FixToddlerPosture(Actor, CommodityKind.Standing, Target)) return false;
                if (mode == PlayMode.Show) InviteWatchers();
                if (mode == PlayMode.Watch) return IsJack(Target) ? WatchJack(generation, holder) : Watch(generation, holder);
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
            bool kite=Target is CraftKite||Target is CraftKiteEvil;CraftToyRobot robot=Target as CraftToyRobot;
            // As in the original, play goes on until this toy cannot give more fun.
            int cycles=jack?WorkbenchToyRules.CrankTurns(RandomUtil.GetInt(0,6)):mode==PlayMode.Show?2:brick||!Actor.Motives.HasMotive(CommodityKind.Fun)?6:120;
            for(int cycle=0;cycle<cycles&&Live(generation,Actor);cycle++){
                if(robot!=null){
                    if(robot.Defective){if(!scene.Phase("Bad"))return false;Actor.Motives.ChangeValue(CommodityKind.Fun,-25);break;}
                    if(WorkbenchRobotWear.AfterPlay(robot))break;
                }
                if(kite&&WorkbenchToyRules.Struck(Target.Defective,Actor.SimDescription.TeenOrAbove,RandomUtil.GetInt(0,99)))return Lightning(generation);
                if(jack)AttractToddlers();
                string phase=brick?(mode==PlayMode.Practice?"Teach":"Perform"):jack?"Crank":cycle%2==0?"Play1":"Play2";
                double before=Bootstrap.Now;
                if(!scene.Phase(phase))return false;
                AddFun(before);
                if(mode==PlayMode.Practice){Target.PlayPractice=Math.Min(100,Target.PlayPractice+17);if(Target.PlayPractice==100)break;}
                if(water){
                    // Only the faulty one leaves puddles, 7F05E901:200C.
                    if(Target.Defective)PuddleManager.AddPuddle(Actor.PositionOnFloor);
                    if(Actor.BuffManager!=null)Actor.BuffManager.AddElement(BuffNames.Soaked,Origin.None);
                }
                if(Actor.Motives.GetValue(CommodityKind.Fun)>=WorkbenchToyRules.FunCap(Target.RecipeId))break;
            }
            if(!Live(generation,Actor))return false;
            if(jack){
                Popped=true;
                if(!scene.Phase(Target.Defective?"Bad":"Good"))return false;
                if(Target.Defective)Scare(Actor);
                return scene.Phase(Target.Defective?"CloseBad":"CloseGood");
            }
            return scene.Phase("Stop");
        }

        private void AddFun(double since)
        {
            float gain=WorkbenchToyRules.FunGain(Target.RecipeId,Bootstrap.Now-since,Actor.Motives.GetValue(CommodityKind.Fun));
            if(gain>0)Actor.Motives.ChangeValue(CommodityKind.Fun,gain);
        }

        // 0.40.10 (user, TS2 difference 28): lightning strikes the faulty kite, 7FEF86EB:200A. Same discharge as the Servo's: it never kills.
        private bool Lightning(int generation)
        {
            if(!scene.Phase("Strike")||!scene.Finish())return false;
            scene.Dispose();
            List<VisualEffect> effects=new List<VisualEffect>();
            try
            {
                using(WorkbenchSecondaryScene shock=new WorkbenchSecondaryScene(this,Actor,null,"KiteShocka",delegate{return Live(generation,Actor);}))
                {
                    if(!shock.Start())return false;
                    foreach(string name in new string[]{"r_hand_elec1","l_forearmtarget_elec1"}){
                        VisualEffect effect=VisualEffect.Create(name);
                        if(effect!=null){effects.Add(effect);effect.ParentTo(Actor,name[0]=='r'?Sim.FXJoints.RightHand:Sim.FXJoints.LeftHand);effect.Start();}
                    }
                    if(!shock.Phase("Shock"))return false;
                    StopEffects(effects);
                    foreach(CommodityKind kind in new CommodityKind[]{CommodityKind.Hunger,CommodityKind.Energy,CommodityKind.Bladder,CommodityKind.Hygiene,CommodityKind.Fun})
                        if(Actor.Motives.HasMotive(kind))Actor.Motives.ChangeValue(kind,WorkbenchToyRules.ShockDamage);
                    if(Actor.BuffManager!=null){
                        Actor.BuffManager.AddElement(BuffNames.Dazed,Origin.FromElectrocution);
                        if(WorkbenchServoNeeds.Find(Actor)==null)Actor.BuffManager.AddElement(BuffNames.SingedElectricity,Origin.FromElectrocution);
                    }
                    Bootstrap.Trace("KITE_LIGHTNING; sim="+Actor.SimDescription.SimDescriptionId);
                    return shock.Phase("Stop")&&shock.Finish();
                }
            }
            finally{StopEffects(effects);}
        }

        private static void StopEffects(List<VisualEffect> effects)
        {
            foreach(VisualEffect effect in effects)try{effect.Stop();effect.Dispose();}catch(Exception ex){Bootstrap.Error("Toy.KiteFX",ex);}
            effects.Clear();
        }

        // 0.40.10 (user, TS2 difference 33): every turn of the crank calls the idle toddlers of the room, 7FE1FE8A:2002.
        private void AttractToddlers()
        {
            foreach (Sim other in Target.LotCurrent.GetSims())
            {
                if (other == null || other == Actor || other.SimDescription == null || !other.SimDescription.Toddler || other.CurrentInteraction != null
                    || other.InteractionQueue == null || other.InteractionQueue.Count > 0 || other.RoomId != Actor.RoomId || other.Level != Actor.Level
                    || (other.Position - Target.Position).Length() > WorkbenchToyRules.AttractDistance
                    || !Available(other, Target, PlayMode.Watch, true)) continue;
                other.InteractionQueue.Add(new Definition(PlayMode.Watch).CreateInstance(Target, other,
                    new InteractionPriority(InteractionPriorityLevel.Autonomous), true, true));
            }
        }

        // 0.40.10 (user, TS2 difference 13): the scare of the faulty clown; the native "Scared" moodlet replaces the TS2 memory of fear.
        private static void Scare(Sim sim)
        {
            if(sim.TraitManager==null||!WorkbenchToyRules.Scares(CustomerAttention.Personality(sim,true)))return;
            sim.Motives.ChangeValue(CommodityKind.Fun,WorkbenchToyRules.ScareFun);
            if(sim.Motives.HasMotive(CommodityKind.Bladder))sim.Motives.ChangeValue(CommodityKind.Bladder,WorkbenchToyRules.ScareBladder);
            if(sim.BuffManager!=null)sim.BuffManager.AddElement(BuffNames.Scared,Origin.None);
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

        // 0.40.10 (user, TS2 difference 13): "Watch" on the Clown-in-a-Box, 7FE1FE8A:2005. The watcher waits for the clown and
        // then finishes its own reaction even if the player has already left.
        private bool WatchJack(int generation, Sim holder)
        {
            bool toddler = Actor.SimDescription.Toddler, afraid = toddler && Afraid(Actor);
            Actor.LoopIdle();
            double before = Bootstrap.Now;
            while (!afraid && Live(generation, holder) && !HasPopped(holder))
            {
                Simulator.Sleep(15u);
                if (Bootstrap.Now - before >= 1) { AddFun(before); before = Bootstrap.Now; }
            }
            if (generation != Bootstrap.Generation || !Live(generation, holder)) return false;
            if (!afraid) AddFun(before);
            bool faulty = Target.Defective;
            int nice = Actor.TraitManager == null ? 500 : CustomerAttention.Personality(Actor, true);
            int[] rolls = new int[4];
            for (int n = 0; n < rolls.Length; n++) rolls[n] = RandomUtil.GetInt(0, 5);
            using (WorkbenchSecondaryScene spectator = new WorkbenchSecondaryScene(this, Actor, null,
                "JackWatch" + (toddler ? "p" : Actor.SimDescription.Child ? "c" : "a"), delegate { return ValidTarget(Actor, Target); }))
            {
                if (!spectator.Start()) return false;
                if (faulty && !toddler) Scare(Actor);
                foreach (string phase in toddler ? WorkbenchToyRules.ToddlerWatchPhases(faulty || afraid) : WorkbenchToyRules.WatchPhases(faulty, nice, rolls))
                    if (!spectator.Phase(phase)) return false;
                Bootstrap.Trace("JACK_WATCHED; sim=" + Actor.SimDescription.SimDescriptionId + "; faulty=" + faulty + "; nice=" + nice + "; toddler=" + toddler + "; afraid=" + afraid);
                return spectator.Finish();
            }
        }

        private bool Watch(int generation, Sim holder)
        {
            using(WorkbenchSecondaryScene spectator=new WorkbenchSecondaryScene(this,Actor,null,
                "Watch"+(Actor.SimDescription.Child?"c":"a"),delegate{return Live(generation,holder);})){ 
                double before=Bootstrap.Now;
                if(!spectator.Start())return false;
                int draw=RandomUtil.GetInt(0,99);
                string reaction=Actor.SimDescription.Child?(draw<50?"Shrug":"Nod")
                    :draw<50?"Shrug":draw<75?"Approval":"Nod";
                if(!spectator.Phase(reaction)||!Live(generation,holder)
                    ||!spectator.Phase("Start")||!spectator.Phase("Clap")||!spectator.Phase("Stop"))return false;
                if(Live(generation,holder))AddFun(before);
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
            CraftToyRobot robot = Target as CraftToyRobot;
            if (robot != null) WorkbenchRobotWear.Protect(robot);
            return true;
        }
    }
}
