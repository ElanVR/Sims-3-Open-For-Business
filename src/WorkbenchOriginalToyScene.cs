using System;
using Sims3.Gameplay;
using Sims3.Gameplay.Abstracts;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.Interactions;
using Sims3.Gameplay.Objects.ElanvrBusiness;
using Sims3.SimIFace;
using Sims3.SimIFace.SACS;

namespace Elanvr.OpenForBusiness
{
    internal sealed class WorkbenchOriginalToyScene : IDisposable
    {
        private readonly Sim actor;
        private readonly WorkbenchArtifact toy;
        private readonly InteractionInstance owner;
        private readonly int generation = Bootstrap.Generation;
        private readonly string kind;
        private readonly Vector3 origin, forward;
        private StateMachineClient driver;
        private GameObject hand, flyer, spool, tool;
        private bool failed, carried, disposed;
#if GAME
        private readonly SceneEffects effects = new SceneEffects();
#endif
        private string last;

        internal WorkbenchOriginalToyScene(Sim actor, WorkbenchArtifact toy, InteractionInstance owner)
        {
            this.actor = actor; this.toy = toy; this.owner = owner;
            origin = toy.Position; forward = toy.ForwardVector;
            kind = toy is CraftBrick ? "Brick" : toy is CraftFireTruck ? "Truck"
                : toy is CraftToyRobot ? "Robot" : toy is CraftKite || toy is CraftKiteEvil ? "Kite"
                : toy is CraftSprinkler || toy is CraftSprinklerEvil ? "Sprinkler" : "Jack";
        }

        private bool Live
        {
            get { return !disposed && !failed && generation == Bootstrap.Generation && Bootstrap.Ready
                && !ModRemoval.InProgress && !actor.HasBeenDestroyed && !toy.HasBeenDestroyed
                && actor.CurrentInteraction == owner && toy.User == actor && toy.InWorld
                && !toy.InInventory && !SaleUse.Blocked(toy) && actor.LotCurrent == toy.LotCurrent; }
        }

        // 0.40.10: the clown faces the Sim, at the distance where the original hand meets the crank (tools/build_toy_motion_0410.py).
        private const float ClownReach = .675f;

        internal bool Route()
        {
            if (kind == "Brick" || kind == "Truck" || kind == "Robot" || kind == "Sprinkler")
            {
                int slot = kind == "Truck" ? 5 : kind == "Sprinkler" ? 6 : 0;
                return actor.RouteToSlot(toy, (Slot)ResourceUtils.HashString32("RoutingSlot_" + slot));
            }
            Vector3 point = toy.Position + toy.ForwardVector * (kind == "Jack" ? ClownReach : -.55f);
            return actor.RouteToPointRadius(point, .08f) && Live && actor.RouteTurnToFace(toy.Position);
        }

        private GameObject Prop(string name)
        {
            GameObject prop = GlobalFunctions.CreateObjectOutOfWorld("OFB_" + name, ProductVersion.BaseGame) as GameObject;
            if (prop == null) throw new InvalidOperationException("Toy accessory unavailable: " + name);
            bool retained = false;
            try
            {
                if (!Live) return null;
                prop.SetHiddenFlags(HiddenFlags.Everything);
                prop.SetPosition(actor.Position); prop.SetForward(actor.ForwardVector);
                prop.AddToWorld();
                if (!Live) return null;
                retained = true;
                return prop;
            }
            finally { if (!retained && !prop.HasBeenDestroyed) prop.Destroy(); }
        }

        internal bool Start(bool repair)
        {
            if (!Live || !BusinessAnimationHandoff.Idle(actor, generation) || !Live) return false;
            if (kind == "Robot")
            {
                hand = Prop("WorkbenchToyRobotHand");
                if (repair) tool = Prop("WorkbenchScrewdriver");
            }
            if (kind == "Kite")
            {
                hand = Prop(toy.Defective ? "WorkbenchKiteHandEvil" : "WorkbenchKiteHand");
                flyer = Prop(toy.Defective ? "WorkbenchKiteFlyerEvil" : "WorkbenchKiteFlyer");
                spool = Prop("WorkbenchKiteSpool");
            }
            if (!Live) return false;
            driver = StateMachineClient.Acquire(actor, "ElanvrOFB0351Toy" + kind + (actor.SimDescription.Toddler ? "p" : actor.SimDescription.Child ? "c" : "a"));
            if (!Live || driver == null) return false;
            driver.UseActorBridgeOrigins = false; driver.SetActor("x", actor);
            if (kind == "Kite")
            {
                if (hand == null || flyer == null || spool == null) return false;
                driver.SetActor("held", hand); driver.SetActor("flyer", flyer); driver.SetActor("spool", spool);
                toy.HiddenForPlay = true; toy.SetHiddenFlags(HiddenFlags.Model);
            }
            else driver.SetActor("product", toy);
            if (kind == "Robot")
            {
                if (hand == null || repair && tool == null) return false;
                driver.SetActor("hand", hand);
                if (tool != null) driver.SetActor("tool", tool);
            }
            foreach (uint value in new uint[] { 100,101,102,103,104,105,106,111,112 })
            {
                uint id = value;
                driver.AddPersistentSynchronousScriptEventHandler(id, delegate(StateMachineClient sm, IEvent ev) { Event(id); });
            }
#if GAME
            effects.Bind(driver, "x,product,flyer", delegate(string who) { return !Live ? null : who == "x" ? actor : who == "product" ? toy : flyer; });
#endif
            driver.EnterState("x", "Enter");
            if (kind == "Truck")
            {
                if (actor.GetContainedObject(Sim.ContainmentSlots.RightHand) != null
                    || !toy.ParentToSlot(actor, Sim.ContainmentSlots.RightHand)) return false;
                carried = true;
            }
            return Live;
        }

        private void Held(GameObject prop, bool left, bool visible)
        {
            if (prop == null || prop.HasBeenDestroyed) return;
            if (visible)
            {
                Slot slot = left ? Sim.ContainmentSlots.LeftHand : Sim.ContainmentSlots.RightHand;
                var occupied = actor.GetContainedObject(slot);
                if (occupied != null && occupied != prop || prop.Parent != actor && !prop.ParentToSlot(actor, slot))
                { failed = true; return; }
            }
            prop.SetHiddenFlags(visible ? HiddenFlags.Nothing : HiddenFlags.Everything);
        }

        private void Event(uint id)
        {
            if (!Live) return;
            if (kind == "Kite")
            {
                if (id == 101 || id == 102) Held(hand, false, id == 101);
                else if (id == 103 || id == 104) flyer.SetHiddenFlags(id == 103 ? HiddenFlags.Nothing : HiddenFlags.Everything);
                else if (id == 111 || id == 112) Held(spool, true, id == 111);
            }
            else if (kind == "Robot")
            {
                if (id == 100) { Held(hand, false, false); Held(tool, false, false); }
                else if (id == 101 || id == 104)
                { toy.HiddenForPlay = id == 101; toy.SetHiddenFlags(id == 101 ? HiddenFlags.Model : HiddenFlags.Nothing);
#if GAME
                  Lights(id == 104 ? "Shown" : "Hidden");
#endif
                }
                else if (id == 102 || id == 103) Held(hand, false, id == 102);
                else if (id == 105 || id == 106) Held(tool, true, id == 105);
            }
        }

#if GAME
        // Lights of the original scripts: 7FB2BFA0:1005 truck siren, 7F15FF26:100D/1003 toy robot heart, bulb and eyes.
        private void Lights(string phase)
        {
            if (kind == "Truck")
            {
                if (phase == "Start" || phase == "Stop") effects.Keep("firetrucksirenall", toy, "slot_toyfiretruck_lights_fx", phase == "Start");
            }
            else if (kind == "Robot" && (phase == "Shown" || phase == "Hidden" || phase == "Bad" || phase == "Stop"))
            {
                bool on = phase == "Shown" && !toy.Defective;
                effects.Keep("toyrobotheart", toy, "slot_robottoy_body_fx", on);
                effects.Keep("toyrobotbulb", toy, "slot_robottoy_head_fx", on);
                effects.Keep("toyroboteyes", toy, "slot_robottoy_head_fx", on);
                effects.Keep("toyrobotevilfx", toy, "slot_robottoy_head_fx", phase == "Bad");
            }
        }
#endif
        internal bool Phase(string phase)
        {
            if (!Live || driver == null || actor.HasExitReason(ExitReason.Default)) return false;
            string state = last == phase ? phase + "2" : phase;
            last = state;
#if GAME
            Lights(phase);
#endif
            driver.RequestState(true, "x", state, DriverRequestFlags.kRequestEmulateEdith, 15);
            if (!Live) return false;
            driver.FlushEventQueue();
            return Live && !actor.HasExitReason(ExitReason.Default);
        }

        internal bool Finish()
        {
            return driver == null || generation != Bootstrap.Generation || !Bootstrap.Ready
                || actor.HasBeenDestroyed || actor.CurrentInteraction != owner
                || BusinessAnimationHandoff.Exit(actor, driver, generation);
        }

        public void Dispose()
        {
            if (disposed) return;
            disposed = true;
#if GAME
            effects.Dispose();
#endif
            StateMachineClient owned = driver; driver = null;
            try
            {
                if (owned != null)
                {
                        if (!actor.HasBeenDestroyed && actor.BridgeOrigin != null && actor.BridgeOrigin.IsOnStateMachine(owned))
                            actor.BridgeOrigin = null;
                        try { owned.Reset(); } finally { owned.Dispose(); }
                }
            }
            finally
            {
                try
                {
                    foreach (GameObject prop in new GameObject[] { hand, flyer, spool, tool })
                        if (prop != null && !prop.HasBeenDestroyed) { if (prop.Parent != null) prop.UnParent(); prop.Destroy(); }
                }
                finally
                {
                    if (generation == Bootstrap.Generation && !toy.HasBeenDestroyed && toy.User == actor)
                    {
                        if (carried && toy.Parent == actor)
                        { toy.UnParent(); toy.SetPosition(origin); toy.SetForward(forward); }
                        toy.HiddenForPlay = false; toy.SetHiddenFlags(HiddenFlags.Nothing);
                    }
                }
            }
        }
    }
}
