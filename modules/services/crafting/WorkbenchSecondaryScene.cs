using System;
using System.Collections.Generic;
using Sims3.Gameplay;
using Sims3.Gameplay.Abstracts;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.Interactions;
using Sims3.SimIFace;
using Sims3.SimIFace.SACS;

namespace Elanvr.OpenForBusiness
{
    // Owns only the transient drivers/props it creates. The Servo command's
    // waiting pose is suspended before a paired scene can acquire either Sim.
    internal sealed class WorkbenchSecondaryScene : IDisposable
    {
        internal delegate bool ContextTest();
        private readonly InteractionInstance owner;
        private readonly Sim actor, servo;
        private readonly string kind;
        private readonly ContextTest valid;
        private readonly int generation = Bootstrap.Generation;
        private StateMachineClient driver;
        private GameObject tool;
        private string last;
        private bool external, disposed, failed, draining, repairMotion;

        internal WorkbenchSecondaryScene(InteractionInstance owner, Sim actor, Sim servo, string kind, ContextTest valid)
        { this.owner=owner;this.actor=actor;this.servo=servo;this.kind=kind;this.valid=valid; }

        private bool Live
        {
            get { return !disposed && !failed && Bootstrap.Ready && !ModRemoval.InProgress
                && generation==Bootstrap.Generation && GameStates.IsLiveState && actor!=null && !actor.HasBeenDestroyed
                && actor.CurrentInteraction==owner && !actor.HasExitReason(draining?ExitReason.Default&~ExitReason.UserCanceled:ExitReason.Default)
                && (servo==null || !servo.HasBeenDestroyed && actor.LotCurrent==servo.LotCurrent)
                && valid(); }
        }

        internal bool Start()
        {
            if(!Live)return false;
            if(servo!=null){external=kind=="ServoRepair"?WorkbenchServoCommand.TakeExternalPose(servo,this,owner,true):WorkbenchServoCommand.TakeExternalPose(servo,this,owner);if(!external)return false;}
            if(!BusinessAnimationHandoff.Idle(actor,generation)||!Live)return false;
            if(kind!="ServoRepair"&&servo!=null&&servo!=actor&&(!BusinessAnimationHandoff.Idle(servo,generation)||!Live))return false;
            if(kind=="ServoRepair"){
                if(actor.GetContainedObject(Sim.ContainmentSlots.RightHand)!=null)return false;
                tool=GlobalFunctions.CreateObjectOutOfWorld("OFB_WorkbenchScrewdriver",ProductVersion.BaseGame) as GameObject;
                if(tool==null||!Live)return false;
                tool.SetHiddenFlags(HiddenFlags.Everything);tool.SetPosition(actor.Position);tool.AddToWorld();
                if(!Live)return false;
            }
            // Match the accepted salon/TattooChair contract: body Plays inherit
            // NormalPlus so the standing idle cannot win between cycles.
            driver=StateMachineClient.Acquire(actor,"ElanvrOFB0352"+kind,
                kind=="ServoRepair"||kind=="ServoFault"?AnimationPriority.kAPNormalPlus:AnimationPriority.kAPDefault);
            if(driver==null||!Live)return false;
            driver.UseActorBridgeOrigins=false;driver.SetActor("x",actor);
            if(kind=="ServoRepair"){
                driver.SetActor("y",servo);driver.SetActor("tool",tool);
                driver.AddPersistentSynchronousScriptEventHandler(101,delegate(StateMachineClient sm,IEvent ev){Tool(true);});
                driver.AddPersistentSynchronousScriptEventHandler(102,delegate(StateMachineClient sm,IEvent ev){Tool(false);});
            }
            driver.EnterState("x","Enter");return Live;
        }

        private void Tool(bool show)
        {
            if(!Live||tool==null||tool.HasBeenDestroyed)return;
            if(show){
                var occupied=actor.GetContainedObject(Sim.ContainmentSlots.RightHand);
                if(occupied!=null&&occupied!=tool||tool.Parent!=actor&&!tool.ParentToSlot(actor,Sim.ContainmentSlots.RightHand))
                {failed=true;return;}
            }
            tool.SetHiddenFlags(show?HiddenFlags.Nothing:HiddenFlags.Everything);
            if(!show&&tool.Parent==actor)tool.UnParent();
        }

        internal static uint EndMarker(string phase,int role)
        {
            if(phase.EndsWith("2"))phase=phase.Substring(0,phase.Length-1);
            uint hash=17;foreach(char c in phase)hash=unchecked(hash*31+(uint)c);
            return 50000+(hash%997)*2+(uint)role;
        }
        private int completionMask;
        private uint activeFirst,activeSecond;
        private readonly Dictionary<uint,bool> endHandlers=new Dictionary<uint,bool>();
        private void RegisterEnd(uint id,int bit){if(endHandlers.ContainsKey(id))return;endHandlers.Add(id,true);driver.AddPersistentSynchronousScriptEventHandler(id,delegate(StateMachineClient sm,IEvent ev){if(id==activeFirst||id==activeSecond)completionMask|=bit;});}
        private bool WaitMotion(string state)
        {
            driver.FlushEventQueue();completionMask=0;
            uint first=EndMarker(state,0),second=EndMarker(state=="Cancel"?"Loop":state,1);
            activeFirst=first;activeSecond=second;RegisterEnd(first,1);
            int expected=kind=="ServoRepair"?3:1;
            if(expected==3)RegisterEnd(second,2);
            long deadline=Simulator.TicksElapsed()+(draining?750:22500); // bounded exit; normal phases independent of short props
            if(kind=="ServoRepair"&&state=="Start")repairMotion=true;
            driver.RequestState(false,null,state,DriverRequestFlags.kRequestEmulateEdith,60);
            while(Live&&completionMask!=expected&&Simulator.TicksElapsed()<deadline){driver.FlushEventQueue();if(completionMask!=expected)Simulator.Sleep(0u);}
            if(!Live)return false;driver.FlushEventQueue();return Live&&completionMask==expected;
        }

        internal bool Phase(string phase)
        {
            if(!Live||driver==null)return false;
            string state=last==phase?phase+"2":phase;last=state;
            // Global requests advance both original human roles together.
            if(kind=="ServoRepair"||kind=="ServoFault"){if(!WaitMotion(state))return false;}
            else driver.RequestState(true,null,state,DriverRequestFlags.kRequestEmulateEdith,60);
            if(!Live)return false;driver.FlushEventQueue();
            if(kind=="ServoRepair"&&phase=="Start"&&!WorkbenchServoCommand.ReleaseExternalPose(servo,this))return false;
            return Live;
        }

        internal bool CompleteRepair()
        {return kind=="ServoRepair"&&finished&&!draining&&Live&&WorkbenchServoCommand.CompleteRepair(servo,this);}

        // An explicit Run step, never called by Dispose/finally. A player
        // cancellation still owns the action; all severe exits remain fatal.
        internal bool CancelRepair()
        {
            if(kind!="ServoRepair"||finished||driver==null||!repairMotion)return false;
            draining=true;Bootstrap.Trace("SERVO_REPAIR_CANCEL_BEGIN; phase="+last+"; ready="+Live);if(!Live)return false;
            // Prepare the Servo's own pose during the mechanic's exit instead
            // of starting a second wait after that animation has finished.
            bool returning=WorkbenchServoCommand.RequestBrokenPoseReturn(servo,this);
            if(!WaitMotion("Cancel")){Bootstrap.Trace("SERVO_REPAIR_CANCEL_ABORTED; step=animation");return false;}
            Bootstrap.Trace("SERVO_REPAIR_CANCEL_MOTION_END; poseReady="+WorkbenchServoCommand.BrokenPoseReturned(servo,this));
            if(!returning&&!WorkbenchServoCommand.RequestBrokenPoseReturn(servo,this)){Bootstrap.Trace("SERVO_REPAIR_CANCEL_ABORTED; step=return-request");return false;}
            long deadline=Simulator.TicksElapsed()+225;
            while(Live&&!WorkbenchServoCommand.BrokenPoseReturned(servo,this)&&Simulator.TicksElapsed()<deadline)Simulator.Sleep(0u);
            if(!Live||!WorkbenchServoCommand.BrokenPoseReturned(servo,this)){Bootstrap.Trace("SERVO_REPAIR_CANCEL_ABORTED; step=return-pose");return false;}
            Bootstrap.Trace("SERVO_REPAIR_CANCEL_POSE_READY");
            // Start prepared the native standing layer. The exit clip ends
            // upright, so a second idle request here only delays releasing it.
            finished=true;driver.RequestState(true,null,"Exit",DriverRequestFlags.kRequestEmulateEdith,15);
            Bootstrap.Trace("SERVO_REPAIR_CANCEL_END; ready="+Live);return Live;
        }

        private bool finished;
        // Finish is an explicit, yielding step of Run, never disposal/finally.
        internal bool Finish()
        {
            if(finished)return Live;
            if(!Live||driver==null||!BusinessAnimationHandoff.Idle(actor,generation)||!Live)return false;
            if(kind!="ServoRepair"&&servo!=null&&servo!=actor&&(!BusinessAnimationHandoff.Idle(servo,generation)||!Live))return false;
            finished=true;driver.RequestState(true,null,"Exit",DriverRequestFlags.kRequestEmulateEdith,15);
            if(!Live)return false;driver.FlushEventQueue();return Live;
        }
        public void Dispose()
        {
            if(disposed)return;disposed=true;
            StateMachineClient owned=driver;driver=null;
            try{
                if(owned!=null){
                    try{Forget(actor,owned);if(servo!=null&&servo!=actor)Forget(servo,owned);}
                    finally{try{owned.Reset();}finally{owned.Dispose();}}
                }
            }finally{
                try{if(tool!=null&&!tool.HasBeenDestroyed){if(tool.Parent!=null)tool.UnParent();tool.Destroy();}}
                finally{if(external)WorkbenchServoCommand.GiveBackExternalPose(servo,this);}
            }
        }

        private static void Forget(Sim sim,StateMachineClient owned)
        {if(!sim.HasBeenDestroyed&&sim.BridgeOrigin!=null&&sim.BridgeOrigin.IsOnStateMachine(owned))sim.BridgeOrigin=null;}
    }
}
