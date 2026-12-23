using System;
using System.Collections.Generic;
using Sims3.Gameplay;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.Autonomy;
using Sims3.Gameplay.EventSystem;
using Sims3.Gameplay.Interactions;
using Sims3.Gameplay.ObjectComponents;
using Sims3.Gameplay.Objects.ElanvrBusiness;
using Sims3.Gameplay.Skills;
using Sims3.Gameplay.Utilities;
using Sims3.SimIFace;
using Sims3.SimIFace.SACS;
namespace Elanvr.OpenForBusiness
{
 // RobotGlobals 2014 + RepairTracker 7F1E64D3. Keep the saved repair
 // points on the base; native scenes, alarms and tool leases are transient.
 public sealed class WorkbenchRobotRepair:Interaction<Sim,WorkbenchRobotDock>
 {
  private static readonly Dictionary<WorkbenchRobotDock,WorkbenchRobotRepair> Active=new Dictionary<WorkbenchRobotDock,WorkbenchRobotRepair>();
  [Persistable(false)]private StateMachineClient Driver;
  [Persistable(false)]private BusinessAnimationProp Tool;
  [Persistable(false)]private Skill Handiness;
  [Persistable(false)]private AlarmHandle Alarm=AlarmHandle.kInvalidHandle;
  [Persistable(false)]private int Generation;
  [Persistable(false)]private bool SceneCancelled,Entered,Started,Stopped,Failed,Completed;

  public override void Init(ref InteractionInstanceParameters parameters)
  {base.Init(ref parameters);PosturePreconditions=WorkbenchServoCommand.Standing();}

  [DoesntRequireTuning]public sealed class Definition:InteractionDefinition<Sim,WorkbenchRobotDock,WorkbenchRobotRepair>
  {
   protected override string GetInteractionName(Sim actor,WorkbenchRobotDock target,InteractionObjectPair pair)
   {return WorkbenchUseCatalog.Text(WorkbenchUseCatalog.Repair);}
   protected override bool Test(Sim actor,WorkbenchRobotDock target,bool auto,ref GreyedOutTooltipCallback tip)
   {return !auto&&Available(actor,target);}
  }
  private static bool Available(Sim actor,WorkbenchRobotDock target)
  {
   return Bootstrap.Ready&&!ModRemoval.InProgress&&actor!=null&&!actor.HasBeenDestroyed&&actor.InWorld&&actor.SimDescription!=null&&actor.SimDescription.TeenOrAbove&&
    WorkbenchRobotWorker.Available(target)&&target.Broken&&!target.Powered&&!target.RobotBusy&&target.User==null&&target.UseCount==0&&
    (target.Robot==null||!target.Robot.HasBeenDestroyed&&target.Robot.Parent==target)&&actor.LotCurrent==target.LotCurrent&&actor.Level==target.Level;
  }
  public static void Bind(WorkbenchRobotDock target)
  {
   if(target.Interactions!=null)foreach(InteractionObjectPair pair in new List<InteractionObjectPair>(target.Interactions))
    if(pair.InteractionDefinition is Definition)target.RemoveInteractionByType(pair.InteractionDefinition);
   target.AddInteraction(new Definition());
  }
  private bool Context
  {
   get{return !SceneCancelled&&Bootstrap.Ready&&!ModRemoval.InProgress&&Generation==Bootstrap.Generation&&Actor!=null&&!Actor.HasBeenDestroyed&&Actor.InWorld&&
    WorkbenchRobotWorker.Available(Target)&&Target.User==Actor&&!Target.Powered&&!Target.RobotBusy&&Actor.CurrentInteraction==this&&
    Actor.LotCurrent==Target.LotCurrent&&Actor.Level==Target.Level&&Target.Robot!=null&&!Target.Robot.HasBeenDestroyed&&Target.Robot.Parent==Target;}
  }
  private bool Live{get{return Context&&!Failed&&!Actor.HasExitReason(ExitReason.Default);}}
  private void Event(int id)
  {
   if(!Context||Tool==null||Tool.HasBeenDestroyed)return;
   try{
    if(id==121){var held=Actor.GetContainedObject(Sim.ContainmentSlots.RightHand);if(held!=null&&held!=Tool||Tool.Parent!=Actor&&!Tool.ParentToSlot(Actor,Sim.ContainmentSlots.RightHand)){Failed=true;return;}Tool.SetHiddenFlags(HiddenFlags.Nothing);}
    else if(id==122){Tool.SetHiddenFlags(HiddenFlags.Everything);if(Tool.Parent==Actor)Tool.UnParent();}
   }catch(ResetException){SceneCancelled=true;throw;}catch(Exception ex){Failed=true;Bootstrap.Error("Robot.RepairTool",ex);}
  }
  private bool Phase(string name,bool closing)
  {
   if(Driver==null||!(closing?Context:Live))return false;
   Bootstrap.Trace("ROBOT_REPAIR_PHASE; dock="+Target.ObjectId+"; phase="+name+"; remaining="+Target.RepairRemaining);
   Driver.RequestState(true,"x",name,DriverRequestFlags.kRequestEmulateEdith,15);
   if(!(closing?Context:Live))return false;Driver.FlushEventQueue();return closing?Context:Live;
  }
  private void RemoveAlarm()
  {AlarmHandle owned=Alarm;Alarm=AlarmHandle.kInvalidHandle;if(owned!=AlarmHandle.kInvalidHandle&&AlarmManager.Global!=null)try{AlarmManager.Global.RemoveAlarm(owned);}catch(Exception ex){Bootstrap.Error("Robot.RepairAlarm",ex);}}
  private void Tick()
  {
   if(!Live||Completed){RemoveAlarm();return;}
   int score=Handiness==null?0:(int)((Handiness.SkillLevel+Handiness.Progress)*100);
   int before=Target.RepairRemaining;int step=WorkbenchRobotRules.RepairStep(score);
   Target.RepairRemaining=Math.Max(0,before-step);
   // The approved native skill adaptation uses EA's repair gain (5 points
   // per full repair). AddPoints applies native learning/trait modifiers.
   // Never start/stop the Sim's other skill gain sources or reset their meter.
   if(Target.RepairRemaining==0){Completed=true;Target.Defective=false;Target.Wear=0;WorkbenchRobotWear.Protect(Target);RemoveAlarm();}
   if(Handiness!=null)try{Handiness.AddPoints((before-Target.RepairRemaining)*5f/WorkbenchRobotRules.RepairPoints);}catch(Exception ex){Failed=true;Bootstrap.Error("Robot.RepairLearning",ex);}
   Bootstrap.Trace("ROBOT_REPAIR_PROGRESS; dock="+Target.ObjectId+"; skill="+score+"; remaining="+Target.RepairRemaining+"; complete="+Completed);
  }
  protected override bool Run()
  {
#if GAME
   WorkbenchRobotDiagnostics.Event(Target,"REPAIR_BEGIN","actor="+(Actor==null?"none":Actor.ObjectId.ToString()));
#endif
   if(!Available(Actor,Target)||Active.ContainsKey(Target)||Actor.GetContainedObject(Sim.ContainmentSlots.RightHand)!=null)return false;
   Generation=Bootstrap.Generation;Target.User=Actor;Active.Add(Target,this);
   try{
    if(!WorkbenchRobots.EnsureBody(Target)||!Live)return false;
    // Original global SLOT 0 is radial 1..3, optimal 1, facing the base.
    // The private RoutingSlot_0 is the robot launch point, not this route.
    if(!Actor.RouteToObjectRadialRange(Target,1,3)||!Live||!Actor.RouteTurnToFace(Target.Position)||!Live)return false;
    StandardEntry();Entered=true;if(!BusinessAnimationHandoff.Idle(Actor,Generation)||!Live)return false;
    Tool=GlobalFunctions.CreateObjectOutOfWorld("OFB_WorkbenchScrewdriver",ProductVersion.BaseGame)as BusinessAnimationProp;
    if(Tool==null||!Live)return false;Tool.SetHiddenFlags(HiddenFlags.Everything);Tool.AddToWorld();if(!Live)return false;
    Driver=StateMachineClient.Acquire(Actor,"ElanvrOFB0350RobotRepair"+(Target.RecipeId<=15?"Rover":"Hover"));
    if(Driver==null||!Live)return false;Driver.UseActorBridgeOrigins=false;Driver.SetActor("x",Actor);Driver.SetActor("station",Target);Driver.SetActor("tool",Tool);
    Driver.AddPersistentSynchronousScriptEventHandler(121,delegate(StateMachineClient sm,IEvent e){Event(121);});
    Driver.AddPersistentSynchronousScriptEventHandler(122,delegate(StateMachineClient sm,IEvent e){Event(122);});
    Driver.EnterState("x","Enter");if(!Live)return false;
    Handiness=Actor.SkillManager.AddElement(SkillNames.Handiness);
    if(Target.RepairRemaining<=0)Target.RepairRemaining=WorkbenchRobotRules.RepairPoints;
    float interval=WorkbenchRobotRules.RepairIntervalTicks/30f;
    Alarm=AlarmManager.Global.AddAlarmRepeating(interval,TimeUnit.Minutes,Tick,interval,TimeUnit.Minutes,"OFB robot repair",AlarmType.NeverPersisted,null);
    Started=true;if(!Phase("Start",false))return false;int cycle=0;
    while(Live&&!Completed)if(!Phase(cycle++%2==0?"Loop":"Loop2",false))return false;
    RemoveAlarm();Stopped=true;if(!Phase("Stop",true))return false;
    return Completed&&Live&&BusinessAnimationHandoff.Exit(Actor,Driver,Generation)&&Live;
   }catch(ResetException){SceneCancelled=true;throw;}catch(Exception ex){Bootstrap.Error("Robot.Repair",ex);return false;}
   finally{
#if GAME
    WorkbenchRobotDiagnostics.Event(Target,"REPAIR_END","completed="+Completed+"; failed="+Failed+"; cancelled="+SceneCancelled+"; entered="+Entered+"; started="+Started);
#endif
    RemoveAlarm();
    try{
     if(Started&&!Stopped&&Context&&Driver!=null){Stopped=true;Phase("Stop",true);if(Context)BusinessAnimationHandoff.Exit(Actor,Driver,Generation);}
    }finally{
     try{DisposeScene();}
     finally{
      WorkbenchRobotRepair owner;if(Active.TryGetValue(Target,out owner)&&owner==this)Active.Remove(Target);
      if(Target!=null&&Target.User==Actor)Target.User=null;
      try{
       if(Completed&&Generation==Bootstrap.Generation&&Bootstrap.Ready&&!ModRemoval.InProgress&&!Actor.HasBeenDestroyed&&!Target.HasBeenDestroyed){
        var skill=Handiness as Handiness;if(skill!=null)skill.ObjectRepaired(Target,RepairableComponent.RepairableType.Miscellaneous);
        EventTracker.SendEvent(EventTypeId.kRepairedObject,Actor,Target);
       }
      }finally{if(Entered&&Generation==Bootstrap.Generation&&!Actor.HasBeenDestroyed)StandardExit();}
     }
    }
   }
  }
  private void DisposeScene()
  {
   StateMachineClient driver=Driver;Driver=null;BusinessAnimationProp tool=Tool;Tool=null;
   try{if(driver!=null){try{ClothingAnimationHandoff.Forget(Actor,driver);}finally{try{driver.Reset();}finally{driver.Dispose();}}}}
   finally{if(tool!=null&&!tool.HasBeenDestroyed){try{if(tool.Parent!=null)tool.UnParent();}finally{if(!tool.HasBeenDestroyed)tool.Destroy();}}}
  }
  public static void Release(WorkbenchRobotDock target)
  {
   WorkbenchRobotRepair action;if(target!=null&&Active.TryGetValue(target,out action)){action.SceneCancelled=true;action.RemoveAlarm();}
   // Acquire/RequestState can yield. Run owns cleanup until the native call
   // returns, so a second interaction cannot dispose or replace its driver.
  }
  public static void Stop(){foreach(WorkbenchRobotDock target in new List<WorkbenchRobotDock>(Active.Keys))Release(target);}
 }
}
