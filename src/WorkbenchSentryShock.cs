using System;
using System.Collections.Generic;
using Sims3.Gameplay;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.ActorSystems;
using Sims3.Gameplay.Autonomy;
using Sims3.Gameplay.Interactions;
using Sims3.Gameplay.Objects.ElanvrBusiness;
using Sims3.SimIFace;
namespace Elanvr.OpenForBusiness
{
 // The victim owns its interaction while the robot's existing driver plays
 // both original roles. Never run a Sim animation as an unowned reaction.
 public sealed class WorkbenchSentryShock:Interaction<Sim,WorkbenchRobotBody>
 {
  internal delegate bool Check();
  private Check Context;private int Generation;private bool Done,Closed,Completed;
  [DoesntRequireTuning]public sealed class Definition:InteractionDefinition<Sim,WorkbenchRobotBody,WorkbenchSentryShock>
  {
   protected override string GetInteractionName(Sim sim,WorkbenchRobotBody target,InteractionObjectPair pair){return target.GetLocalizedName();}
   protected override bool Test(Sim sim,WorkbenchRobotBody target,bool autonomous,ref GreyedOutTooltipCallback tooltip){return false;}
  }
  public override void Init(ref InteractionInstanceParameters parameters){base.Init(ref parameters);PosturePreconditions=WorkbenchServoCommand.Standing();}
  // InteractionQueue tests instances both on insertion and before posture
  // transitions. A bound private receiver must pass without already running.
  public override bool Test()
  {return !Closed&&Generation==Bootstrap.Generation&&Bootstrap.Ready&&!ModRemoval.InProgress&&GameStates.IsLiveState&&Context!=null&&Context()&&Actor!=null&&!Actor.HasBeenDestroyed&&Target!=null&&!Target.HasBeenDestroyed&&Target.Home!=null&&Target.Home.RecipeId==16&&Target.Home.Robot==Target&&Actor.LotCurrent==Target.Home.LotCurrent&&Actor.Level==Target.Level&&(Actor.Position-Target.Position).LengthSqr()<=6.25f;}
  private bool Live
  {get{return Test()&&Actor.CurrentInteraction==this&&!Actor.HasExitReason(ExitReason.Default);}}
  internal static bool Execute(WorkbenchRobotDock dock,Sim sim,Check valid)
  {
   if(dock==null||dock.Robot==null||sim==null||sim.HasBeenDestroyed||sim.InteractionQueue==null||!valid())return false;
   WorkbenchSentryShock job=new Definition().CreateInstance(dock.Robot,sim,new InteractionPriority(InteractionPriorityLevel.CriticalNPCBehavior),false,false)as WorkbenchSentryShock;
   if(job==null)return false;job.Context=valid;job.Generation=Bootstrap.Generation;InteractionInstance prior=sim.CurrentInteraction;
   if(!sim.InteractionQueue.AddNext(job))return false;
   WorkbenchRobotDiagnostics.Event(dock,"STUN_QUEUED","",sim);
   try{
    if(prior!=null&&prior!=job)sim.InteractionQueue.CancelInteraction(prior,false);
    double deadline=Bootstrap.Now+60;
    while(!job.Done&&job.Generation==Bootstrap.Generation&&Bootstrap.Ready&&valid()&&!sim.HasBeenDestroyed&&Bootstrap.Now<deadline)Simulator.Sleep(0u);
    return job.Done&&job.Completed&&valid();
   }finally{
    job.Closed=true;if(!job.Done&&!sim.HasBeenDestroyed&&sim.InteractionQueue!=null)sim.InteractionQueue.CancelInteraction(job,false);
    WorkbenchRobotDiagnostics.Event(dock,"STUN_WAIT_END","done="+job.Done+"; completed="+job.Completed,sim);
   }
  }
  protected override bool Run()
  {
   WorkbenchRobotDock dock=Target==null?null:Target.Home;List<VisualEffect> effects=new List<VisualEffect>();bool entered=false;
   try{
    if(!Live||!Actor.RouteTurnToFace(Target.Position)||!Live||!BusinessAnimationHandoff.Idle(Actor,Generation)||!Live)return false;
    StandardEntry();entered=true;
    if(!Live||!WorkbenchRobots.StunPhase(dock,Actor,"StunStart",this)||!Live)return false;
    AddEffect(effects,"r_hand_elec1",Actor,Sim.FXJoints.RightHand);AddEffect(effects,"l_forearmtarget_elec1",Actor,Sim.FXJoints.LeftHand);
    AddEffect(effects,"r_hand_elec1",Target,Slot.ContainmentSlot_0);
    WorkbenchRobotDiagnostics.Event(dock,"STUN_EFFECTS","count="+effects.Count,Actor);
    if(!WorkbenchRobots.StunPhase(dock,Actor,"StunLoop",this)||!Live)return false;
    StopEffects(effects);
    if(!WorkbenchRobots.StunPhase(dock,Actor,"StunStop",this)||!Live)return false;
    if(Actor.BuffManager!=null)Actor.BuffManager.AddElement(BuffNames.Dazed,Origin.FromElectrocution);
    Completed=true;return true;
   }catch(ResetException){throw;}catch(Exception ex){Bootstrap.Error("Craft.SentryShock",ex);return false;}
   finally{
    try{StopEffects(effects);if(Actor!=null&&!Actor.HasBeenDestroyed&&Actor.CurrentInteraction==this&&Generation==Bootstrap.Generation&&Bootstrap.Ready&&GameStates.IsLiveState)BusinessAnimationHandoff.Idle(Actor,Generation);}
    finally{try{WorkbenchRobots.EndStun(dock,Actor,this);}finally{try{if(entered)StandardExit();}finally{Done=true;}}}
   }
  }
  private static void AddEffect(List<VisualEffect> effects,string name,Sims3.Gameplay.Abstracts.GameObject actor,Slot slot)
  {VisualEffect fx=VisualEffect.Create(name);if(fx==null)return;effects.Add(fx);fx.ParentTo(actor,slot);fx.Start();}
  private static void StopEffects(List<VisualEffect> effects)
  {foreach(VisualEffect fx in effects)try{fx.Stop();}catch(Exception ex){Bootstrap.Error("Craft.SentryEffectStop",ex);}effects.Clear();}
 }
}
