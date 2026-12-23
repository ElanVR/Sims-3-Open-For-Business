using System;
using Sims3.Gameplay;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.Interactions;
using Sims3.SimIFace;
using Sims3.SimIFace.SACS;

namespace Elanvr.OpenForBusiness
{
    // TS2 7F79182B:1018 starts two optional overlays before routing and stops
    // them on arrival. These drivers never own the pelvis or locomotion.
    internal sealed class WorkbenchServoRunOverlay : IDisposable
    {
        internal delegate bool ContextTest();
        private readonly InteractionInstance owner;
        private readonly Sim actor;
        private readonly ContextTest valid;
        private readonly int generation = Bootstrap.Generation;
        private StateMachineClient driver;
        private bool disposed, started, finished, exitEntered;
        private long exitTick;

        internal WorkbenchServoRunOverlay(InteractionInstance owner, Sim actor, ContextTest valid)
        { this.owner=owner;this.actor=actor;this.valid=valid; }

        private bool Live
        {
            get { return !disposed && Bootstrap.Ready && !ModRemoval.InProgress && GameStates.IsLiveState
                && generation==Bootstrap.Generation && actor!=null && !actor.HasBeenDestroyed
                && actor.CurrentInteraction==owner && !actor.HasExitReason(ExitReason.Default) && valid(); }
        }

        internal bool Start(bool arms, bool head)
        {
            if(started || !Live)return false;
            started=true;
            if(!arms&&!head)return true;
            driver=StateMachineClient.Acquire(actor,"ElanvrOFB03538ServoRun",AnimationPriority.kAPNormalPlus);
            if(driver==null||!Live)return false;
            driver.UseActorBridgeOrigins=false;driver.SetActor("x",actor);
            driver.EnterState("x","Enter");
            if(!Live)return false;
            // Do not wait for a body clip or request Idle: the native route
            // must run while this masked half-second motion cycles above it.
            driver.RequestState(false,"x",arms?(head?"LoopBoth":"LoopFlail"):"LoopSpin",DriverRequestFlags.kRequestEmulateEdith,15);
            return Live;
        }

        internal bool Finish()
        {
            if(!started||!Live)return false;
            if(finished||driver==null){finished=true;return Live;}
            // EmulateEdith's blocking wait can be renewed by a looping clip.
            // Observe the Exit state ourselves; never await AnimationDone on
            // this layer and never let its shutdown retain the route forever.
            driver.AddOneShotStateEnteredEventHandler("Exit",delegate(StateMachineClient sm,IEvent ev){exitEntered=true;exitTick=Simulator.TicksElapsed();});
            long deadline=Simulator.TicksElapsed()+75;
            driver.RequestState(false,"x","Exit",DriverRequestFlags.kRequestDoNotWaitForAnimation,0);
            while(Live&&!exitEntered&&Simulator.TicksElapsed()<deadline){driver.FlushEventQueue();if(!exitEntered)Simulator.Sleep(0u);}
            // Leave the underlying walking/standing driver alive while this
            // layer fades. Dispose resets only the controller owned here.
            while(Live&&exitEntered&&Simulator.TicksElapsed()<exitTick+6&&Simulator.TicksElapsed()<deadline){driver.FlushEventQueue();Simulator.Sleep(0u);}
            if(!Live)return false;
            WorkbenchRobotDiagnostics.Servo(actor,exitEntered?"AMOK_OVERLAY_EXIT_READY":"AMOK_OVERLAY_EXIT_TIMEOUT","bounded=True");
            finished=true;return true;
        }

        public void Dispose()
        {
            if(disposed)return;disposed=true;
            StateMachineClient owned=driver;driver=null;
            if(owned==null)return;
            try {
                if(actor!=null&&!actor.HasBeenDestroyed&&actor.BridgeOrigin!=null&&actor.BridgeOrigin.IsOnStateMachine(owned))actor.BridgeOrigin=null;
            } finally { try { owned.Reset(); } finally { owned.Dispose(); } }
        }
    }
}
