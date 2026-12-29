using System;
using System.Collections.Generic;
using Sims3.Gameplay;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.ActorSystems.Children;
using Sims3.Gameplay.Autonomy;
using Sims3.Gameplay.Core;
using Sims3.Gameplay.Interactions;
using Sims3.Gameplay.Objects.ElanvrBusiness;
using Sims3.Gameplay.Utilities;
using Sims3.SimIFace;
using Sims3.SimIFace.SACS;
namespace Elanvr.OpenForBusiness
{
 public sealed class WorkbenchTwirl:Interaction<Sim,CraftTwirl>
 {
  private static readonly Dictionary<CraftTwirl,WorkbenchTwirl> Active=new Dictionary<CraftTwirl,WorkbenchTwirl>();
  [Persistable(false)]private StateMachineClient Driver;[Persistable(false)]private bool Pending,SceneCancelled,Entered,Started,Mounted,Ended;[Persistable(false)]private int Generation,Side,Speed;[Persistable(false)]private double Last;[Persistable(false)]private AlarmHandle Alarm=AlarmHandle.kInvalidHandle;
  [DoesntRequireTuning]public sealed class Definition:InteractionDefinition<Sim,CraftTwirl,WorkbenchTwirl>
  {
   public int Speed;public Definition(){}public Definition(int speed){Speed=speed;}
   public override string[] GetPath(bool female){return new[]{WorkbenchUseCatalog.Text(WorkbenchUseCatalog.SpinPath)};}
   protected override string GetInteractionName(Sim actor,CraftTwirl target,InteractionObjectPair pair){return WorkbenchUseCatalog.Text(Speed==0?WorkbenchUseCatalog.SpinSlow:Speed==1?WorkbenchUseCatalog.SpinMedium:WorkbenchUseCatalog.SpinFast);}
   protected override bool Test(Sim actor,CraftTwirl target,bool auto,ref GreyedOutTooltipCallback tip)
   {return Available(actor,target)&&WorkbenchToyRules.CanSpin(actor.SimDescription.Child,actor.SimDescription.Toddler)&&(!auto||actor.Motives.GetValue(CommodityKind.Fun)<100);}
  }
  private static bool Available(Sim actor,CraftTwirl target)
  {return Bootstrap.Ready&&!ModRemoval.InProgress&&actor!=null&&!actor.HasBeenDestroyed&&actor.SimDescription!=null&&actor.Motives!=null&&target!=null&&!target.HasBeenDestroyed&&target.InWorld&&!target.InInventory&&!target.InProgress&&target.Parent==null&&actor.LotCurrent==target.LotCurrent&&!SaleUse.Blocked(target)&&target.User==null&&target.UseCount==0;}
  public static void Bind(CraftTwirl target)
  {if(target.Interactions!=null)foreach(InteractionObjectPair pair in new List<InteractionObjectPair>(target.Interactions))if(pair.InteractionDefinition is Definition)target.RemoveInteractionByType(pair.InteractionDefinition);for(int speed=0;speed<3;speed++)target.AddInteraction(new Definition(speed));}
  private bool Live
  {get{return !SceneCancelled&&Bootstrap.Ready&&!ModRemoval.InProgress&&Generation==Bootstrap.Generation&&Actor!=null&&!Actor.HasBeenDestroyed&&Target!=null&&!Target.HasBeenDestroyed&&Target.InWorld&&!Target.InInventory&&Target.Parent==null&&Target.User==Actor&&Actor.CurrentInteraction==this&&!SaleUse.Blocked(Target);}}
  private bool Phase(string state,bool closing)
  {if(!Live||Driver==null||!closing&&Actor.HasExitReason(ExitReason.Default))return false;Bootstrap.Trace("TOY_TWIRL_PHASE; sim="+Actor.SimDescription.SimDescriptionId+"; object="+Target.ObjectId+"; side="+Side+"; phase="+state);Pending=true;try{Driver.RequestState(true,"x",state,DriverRequestFlags.kRequestEmulateEdith,15);if(!Live)return false;Driver.FlushEventQueue();Poll();return Live&&(closing||!Actor.HasExitReason(ExitReason.Default));}finally{Pending=false;if(SceneCancelled)DisposeDriver();}}
  private void Poll()
  {if(!Live||!Mounted||Ended||Actor.Motives==null)return;double now=Bootstrap.Now,elapsed=Math.Max(0,now-Last);Last=now;Motive fun=Actor.Motives.GetMotive(CommodityKind.Fun);if(fun!=null&&fun.HasDecay)Actor.Motives.ChangeValue(CommodityKind.Fun,(float)(elapsed*WorkbenchToyRules.SpinFunPerHour(Speed)/60));}
  private void Finish()
  {
   if(Ended||!Started||!Live||Driver==null)return;if(Mounted)Phase("Stop",true);Poll();Mounted=false;
   bool dizzy=WorkbenchToyRules.Dizzy(Speed,Actor.Motives.GetValue(CommodityKind.Energy),RandomUtil.GetInt(0,32767));if(dizzy){Phase("Fail",true);Actor.Motives.ChangeValue(CommodityKind.Fun,-25);}
   else Phase("Success",true);Ended=true;
   // Only the original child throw-up resources exist in this staged set.
   // Resolving the toddler age fallback remains a documented porting gap.
   if(dizzy&&Actor.SimDescription.Child&&Live){Phase("VomitStart",true);Phase("VomitLoop",true);Phase("VomitStop",true);}
  }
  protected override bool Run()
  {
   Definition definition=InteractionDefinition as Definition;if(definition==null||!Available(Actor,Target)||!WorkbenchToyRules.CanSpin(Actor.SimDescription.Child,Actor.SimDescription.Toddler))return false;
   Generation=Bootstrap.Generation;Speed=definition.Speed;Target.User=Actor;Active.Add(Target,this);bool success=false;
   try{
    if(Actor.SimDescription.Toddler)ChildUtils.PrepareToddlerForPossibleWalkingRoute(Actor);
    if(!Live||!Actor.RouteToSlot(Target,new[]{Slots.Hash("RoutingSlot_0"),Slots.Hash("RoutingSlot_1")},out Side)||Side<0||Side>1||!Live)return false;
    StandardEntry();Entered=true;if(Actor.SimDescription.Toddler&&!ChildUtils.FixToddlerPosture(Actor,CommodityKind.Standing,Target))return false;if(!BusinessAnimationHandoff.Idle(Actor,Generation)||!Live)return false;
    Pending=true;try{Driver=StateMachineClient.Acquire(Actor,"ElanvrOFB0350Twirl_"+(Actor.SimDescription.Toddler?"p":"c")+Side);}finally{Pending=false;}if(!Live||Driver==null)return false;
    Driver.UseActorBridgeOrigins=false;Driver.SetActor("x",Actor);Driver.SetActor("product",Target);
#if GAME
    Effects=new SceneEffects();Effects.Bind(Driver,"x",delegate(string actor){return Live?Actor:null;});
#endif
    Driver.EnterState("x","Enter");Started=true;if(!Phase("Start",false))return false;if(!Phase("Mount",false))return false;Mounted=true;Last=Bootstrap.Now;Alarm=AlarmManager.Global.AddAlarmRepeating(.5f,TimeUnit.Minutes,Poll,.5f,TimeUnit.Minutes,"OFB Twirl play",AlarmType.NeverPersisted,null);
    int cycle=0;while(Live&&!Actor.HasExitReason(ExitReason.Default)&&Actor.Motives.GetValue(CommodityKind.Fun)<100){if(!Phase(WorkbenchToyRules.SpinLoop(Speed,cycle++),false))break;}success=Live&&!Actor.HasExitReason(ExitReason.Default);Finish();return success;
   }catch(ResetException){throw;}catch(Exception ex){Bootstrap.Error("Toy.Twirl",ex);return false;}
   finally{
    try{if(Live)Finish();}finally{if(Alarm!=AlarmHandle.kInvalidHandle&&AlarmManager.Global!=null)AlarmManager.Global.RemoveAlarm(Alarm);Alarm=AlarmHandle.kInvalidHandle;try{if(Live&&Driver!=null)BusinessAnimationHandoff.Exit(Actor,Driver,Generation);}finally{DisposeDriver();WorkbenchTwirl current;if(Active.TryGetValue(Target,out current)&&current==this)Active.Remove(Target);if(Target!=null&&Target.User==Actor)Target.User=null;if(Entered)StandardExit();}}
   }
  }
#if GAME
  [Persistable(false)]private SceneEffects Effects;
#endif
  private void DisposeDriver(){if(Pending)return;
#if GAME
   if(Effects!=null){Effects.Dispose();Effects=null;}
#endif
   StateMachineClient driver=Driver;Driver=null;if(driver==null)return;if(Actor!=null&&!Actor.HasBeenDestroyed&&Actor.BridgeOrigin!=null&&Actor.BridgeOrigin.IsOnStateMachine(driver))Actor.BridgeOrigin=null;try{driver.Reset();}finally{driver.Dispose();}}
  public static void Stop(){foreach(WorkbenchTwirl action in new List<WorkbenchTwirl>(Active.Values)){action.SceneCancelled=true;if(!action.Pending)action.DisposeDriver();}Active.Clear();}
 }
}
