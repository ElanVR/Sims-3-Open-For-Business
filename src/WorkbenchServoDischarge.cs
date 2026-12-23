using System;
using System.Collections.Generic;
using Sims3.Gameplay;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.ActorSystems;
using Sims3.Gameplay.Autonomy;
using Sims3.Gameplay.Interactions;
using Sims3.SimIFace;
using Sims3.SimIFace.SACS;
namespace Elanvr.OpenForBusiness
{
 // Social Servo Electrocute (7FC4C8E6) calls Electrocute Me with type 2:
 // motive damage, but explicitly no direct death or fire roll.
 public sealed class WorkbenchServoDischarge:Interaction<Sim,Sim>
 {
  internal delegate bool Check();
  private Check Valid;private InteractionInstance Caller;private int Generation;
  private bool Closed,Done,Completed;
  [DoesntRequireTuning]public sealed class Definition:InteractionDefinition<Sim,Sim,WorkbenchServoDischarge>
  {
   protected override string GetInteractionName(Sim a,Sim t,InteractionObjectPair p){return WorkbenchUseCatalog.Text(WorkbenchUseCatalog.RunAmok);}
   protected override bool Test(Sim a,Sim t,bool auto,ref GreyedOutTooltipCallback tip){return false;}
  }
  public override void Init(ref InteractionInstanceParameters p){base.Init(ref p);PosturePreconditions=WorkbenchServoCommand.Standing();}
  public override bool Test()
  {return !Closed&&Valid!=null&&Generation==Bootstrap.Generation&&Bootstrap.Ready&&!ModRemoval.InProgress&&GameStates.IsLiveState
    &&Actor!=null&&Target!=null&&!Actor.HasBeenDestroyed&&!Target.HasBeenDestroyed&&Actor.InWorld&&Target.InWorld
    &&Target.CurrentInteraction==Caller&&Actor.LotCurrent==Target.LotCurrent&&Actor.Level==Target.Level
    &&Actor.SimDescription!=null&&Actor.SimDescription.TeenOrAbove&&!Actor.SimDescription.IsPregnant
    &&(Actor.Position-Target.Position).LengthSqr()<=6.25f&&Valid();}
  private bool Live{get{return Test()&&Actor.CurrentInteraction==this&&!Actor.HasExitReason(ExitReason.Default);}}
  internal static bool Execute(InteractionInstance owner,Sim servo,Sim victim,Check valid)
  {
   if(victim==null||victim.InteractionQueue==null||valid==null||!valid())return false;
   WorkbenchServoDischarge action=new Definition().CreateInstance(servo,victim,new InteractionPriority(InteractionPriorityLevel.CriticalNPCBehavior),false,false)as WorkbenchServoDischarge;
   if(action==null)return false;action.Caller=owner;action.Valid=valid;action.Generation=Bootstrap.Generation;
   if(!action.Test()||!victim.InteractionQueue.AddNext(action))return false;
   try{
    InteractionInstance prior=victim.CurrentInteraction;if(prior!=null&&prior!=action)victim.InteractionQueue.CancelInteraction(prior,false);
    double until=Bootstrap.Now+30;
    while(!action.Done&&action.Test()&&Bootstrap.Now<until)Simulator.Sleep(0u);
    return action.Done&&action.Completed;
   }finally{action.Closed=true;if(!action.Done&&!victim.HasBeenDestroyed&&victim.InteractionQueue!=null)victim.InteractionQueue.CancelInteraction(action,false);}
  }
  private bool Phase(StateMachineClient driver,string phase)
  {if(!Live)return false;driver.RequestState(true,null,phase,DriverRequestFlags.kRequestEmulateEdith,15);if(!Live)return false;driver.FlushEventQueue();return Live;}
  protected override bool Run()
  {
   StateMachineClient driver=null;List<VisualEffect> effects=new List<VisualEffect>();bool entered=false,external=false;
   try{
    if(!Live||!Actor.RouteTurnToFace(Target.Position)||!Live)return false;
    external=WorkbenchServoCommand.TakeExternalPose(Target,this,Caller);if(!external)return false;
    if(!BusinessAnimationHandoff.Idle(Actor,Generation)||!Live||!BusinessAnimationHandoff.Idle(Target,Generation)||!Live)return false;
    StandardEntry();entered=true;driver=StateMachineClient.Acquire(Actor,"ElanvrOFB03528ServoDischarge");
    if(driver==null||!Live)return false;driver.UseActorBridgeOrigins=false;driver.SetActor("x",Target);driver.SetActor("y",Actor);driver.EnterState("y","Enter");
    foreach(string name in new[]{"r_hand_elec1","l_forearmtarget_elec1"}){
     VisualEffect effect=VisualEffect.Create(name);if(effect!=null){effects.Add(effect);effect.ParentTo(Actor,Sim.FXJoints.RightHand);effect.Start();}
    }
    if(!Phase(driver,"Shock")||!Phase(driver,"Stop"))return false;
    // Rebind both underlying postures before releasing the isolated body
    // layer, as in the accepted business scenes; never yield from finally.
    if(!BusinessAnimationHandoff.Idle(Actor,Generation)||!Live||!BusinessAnimationHandoff.Idle(Target,Generation)||!Live||!Phase(driver,"Exit"))return false;
    foreach(CommodityKind kind in new[]{CommodityKind.Hunger,CommodityKind.Energy,CommodityKind.Bladder,CommodityKind.Hygiene,CommodityKind.Fun})Actor.Motives.ChangeValue(kind,-36);
    WorkbenchServoState state=WorkbenchServoNeeds.Find(Actor);
    if(state!=null){state.Power=WorkbenchServoRules.Clamp(state.Power-36);if(!state.Broken&&!state.PoweredDown&&!state.Recharging)state.MalfunctionPending=true;}
    if(Actor.BuffManager!=null){Actor.BuffManager.AddElement(BuffNames.Dazed,Origin.FromElectrocution);if(state==null)Actor.BuffManager.AddElement(BuffNames.SingedElectricity,Origin.FromElectrocution);}
    Completed=true;
#if GAME
    WorkbenchRobotDiagnostics.Servo(Target,"DISCHARGE_COMPLETED","victim="+Actor.ObjectId+"; originalType=2; directDeath=False");
#endif
    return true;
   }catch(ResetException){throw;}catch(Exception ex){Bootstrap.Error("Servo.Discharge",ex);return false;}
   finally{
    try{foreach(VisualEffect effect in effects)try{effect.Stop();effect.Dispose();}catch(Exception ex){Bootstrap.Error("Servo.DischargeFX",ex);}}
    finally{try{if(driver!=null){try{ClothingAnimationHandoff.Forget(Actor,driver);ClothingAnimationHandoff.Forget(Target,driver);}finally{try{driver.Reset();}finally{driver.Dispose();}}}}
     finally{try{if(external)WorkbenchServoCommand.GiveBackExternalPose(Target,this);}finally{try{if(entered)StandardExit();}finally{Done=true;}}}}
   }
  }
 }
}
