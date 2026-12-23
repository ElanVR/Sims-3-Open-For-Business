using System;
using System.Collections.Generic;
using Sims3.Gameplay;
using Sims3.Gameplay.Abstracts;
using Sims3.Gameplay.Core;
using Sims3.Gameplay.Objects.ElanvrBusiness;
using Sims3.SimIFace;
namespace Elanvr.OpenForBusiness
{
 // Reserve before scheduling native calls that may yield. The switch is
 // persistent; routes, reservations and running tasks never are.
 internal static class WorkbenchRobotWorker
 {
  private sealed class Run{public WorkbenchRobotDock Dock;public GameObject Target;public readonly List<GameObject> Failed=new List<GameObject>();public int Generation=Bootstrap.Generation;public bool Cancelled,Executing,Prepared;public string Stage="scheduled";
#if GAME
public long Id=WorkbenchRobotDiagnostics.NextId();
#endif
}
  private static readonly List<WorkbenchRobotDock> Docks=new List<WorkbenchRobotDock>();
  private static readonly Dictionary<WorkbenchRobotDock,Run> Runs=new Dictionary<WorkbenchRobotDock,Run>();
  private static readonly Dictionary<GameObject,Run> Targets=new Dictionary<GameObject,Run>();
  private sealed class Failure{public GameObject Target;public object Parent;public Vector3 Position;public int Room,Level,Generation;public double Until;}
  private static readonly Dictionary<WorkbenchRobotDock,List<Failure>> Ignored=new Dictionary<WorkbenchRobotDock,List<Failure>>();
  [System.Diagnostics.Conditional("GAME")]private static void TraceRun(Run run,string stage)
  {
#if GAME
   if(!OFBDebug.Enabled)return;WorkbenchRobotDiagnostics.Event(run.Dock,"RUN", "run="+run.Id+"; stage="+stage+"; cancelled="+run.Cancelled+"; runGeneration="+run.Generation,run.Target);
#endif
  }
#if GAME
  internal static string DiagnosticStatus(WorkbenchRobotDock dock)
  {
   if(!OFBDebug.Enabled)return "debug-disabled";if(dock==null)return "reason=null";Run run;List<Failure> ignored;
   string reason=dock.HasBeenDestroyed?"destroyed":!Bootstrap.Ready?"world-not-ready":ModRemoval.InProgress?"mod-removal":!GameStates.IsLiveState?"not-live-mode":!dock.InWorld?"not-in-world":dock.InInventory?"inventory":dock.IsOnHandTool?"hand-tool":dock.InProgress?"unfinished":dock.Parent!=null?"on-container":dock.LotCurrent==null?"missing-lot":SaleUse.Blocked(dock)?"for-sale":dock.User!=null?"sim-operating":!Supported(dock)?"unsupported":Runs.ContainsKey(dock)?"running":!dock.Powered?"off":"waiting-for-task";
   return "reason="+reason+"; registered="+Docks.Contains(dock)+"; ignored="+(Ignored.TryGetValue(dock,out ignored)?ignored.Count:0)+"; reservedTotal="+Targets.Count+(Runs.TryGetValue(dock,out run)?"; run="+run.Id+"; stage="+run.Stage+"; executing="+run.Executing+"; cancelled="+run.Cancelled+"; runGeneration="+run.Generation+"; target="+(run.Target==null?"none":run.Target.ObjectId.ToString()):"; run=none");
  }
#endif
  private static bool Live(Run run){return !run.Cancelled&&run.Generation==Bootstrap.Generation&&Bootstrap.Ready&&!ModRemoval.InProgress&&GameStates.IsLiveState&&Available(run.Dock);}
  internal static bool Available(WorkbenchRobotDock dock){return dock!=null&&!dock.HasBeenDestroyed&&dock.InWorld&&!dock.InInventory&&!dock.IsOnHandTool&&!dock.InProgress&&dock.Parent==null&&dock.LotCurrent!=null&&!SaleUse.Blocked(dock);}
  private static bool Supported(WorkbenchRobotDock dock)
  {return dock.RecipeId>=14&&dock.RecipeId<=17;}
  public static void Bind(WorkbenchRobotDock dock){if(!Docks.Contains(dock)){Docks.Add(dock);dock.BrokenIdleCycles=0;dock.BrokenIdleMinute=Math.Floor(Bootstrap.Now);dock.BrokenWasPowered=dock.Broken&&dock.Powered;}if(Supported(dock))WorkbenchRobotCommand.Bind(dock);}
  public static bool Request(WorkbenchRobotDock dock,bool on)
  {
#if GAME
   WorkbenchRobotDiagnostics.Event(dock,"SWITCH_REQUEST","requested="+on);
#endif
   if(!Bootstrap.Ready||ModRemoval.InProgress||!Available(dock)||dock.Broken&&on||!Supported(dock)){
#if GAME
    WorkbenchRobotDiagnostics.Event(dock,"SWITCH_REJECTED","requested="+on+"; "+DiagnosticStatus(dock));
#endif
    return false;
   }
   dock.Powered=on;if(!on){Ignored.Remove(dock);WorkbenchRobotPuddles.Forget(dock);CancelRoute(dock);}Bootstrap.Trace("ROBOT_SWITCH; dock="+dock.ObjectId+"; on="+on);Pulse();return true;
  }
  public static void Pulse()
  {
   if(!Bootstrap.Ready||ModRemoval.InProgress||!GameStates.IsLiveState)return;
   foreach(WorkbenchRobotDock dock in new List<WorkbenchRobotDock>(Docks)){
    if(dock==null||dock.HasBeenDestroyed){Release(dock);continue;}
#if GAME
    WorkbenchRobotSpatial.Prepare(dock);
#endif
#if GAME
    WorkbenchRobotDiagnostics.State(dock,"SCHEDULER",DiagnosticStatus(dock));
#endif
    WorkbenchRobotWear.Protection(dock);
    if(!Available(dock)||dock.User!=null||!Supported(dock)||Runs.ContainsKey(dock))continue;
    if(dock.Broken){
     if(!dock.Powered&&dock.BrokenWasPowered){dock.BrokenWasPowered=false;dock.BrokenIdleCycles=0;dock.BrokenIdleMinute=Math.Floor(Bootstrap.Now);}
     if(!dock.Powered&&(dock.Robot==null||dock.Robot.Parent==dock)&&!WorkbenchRobotMalfunctions.Wake(dock))continue;
     dock.BrokenWasPowered=dock.Powered;
     if(dock.NextBrokenWorkAt>Bootstrap.Now+2)dock.NextBrokenWorkAt=Bootstrap.Now+2;
     if(dock.Powered&&Bootstrap.Now<dock.NextBrokenWorkAt)continue;
    }
    if(!dock.Powered&&(dock.Robot==null||dock.Robot.Parent==dock))continue;
    if(dock.RecipeId==17&&!dock.Broken&&(dock.Robot==null||dock.Robot.Parent==dock)&&!WorkbenchMunchieDelivery.WantsDelivery(dock))continue;
    if(dock.RecipeId==16&&!dock.Broken&&(dock.Robot==null||dock.Robot.Parent==dock)&&!WorkbenchSentry.HasThreat(dock))continue;
    Run run=new Run{Dock=dock};Runs.Add(dock,run);dock.RobotBusy=true;TraceRun(run,"scheduled");Bootstrap.Defer(delegate{Prepare(run);});
   }
  }
  // A helper may create the model, but only the visible object's native
  // script task may bind its movement scene and drive its routes.
  private static void Prepare(Run run)
  {
   bool prepared=false;
   try{if(Live(run)&&WorkbenchRobots.EnsureBody(run.Dock)&&Live(run)){run.Prepared=prepared=true;run.Stage="waiting-body-task";TraceRun(run,"prepared-for-body-task");}}
   catch(ResetException){throw;}catch(Exception ex){Bootstrap.Error("Craft.RobotPrepare",ex);}
   finally{if(!prepared){Run owner;if(Runs.TryGetValue(run.Dock,out owner)&&owner==run){Runs.Remove(run.Dock);run.Dock.RobotBusy=false;}Unreserve(run);}}
  }
  internal static void BodyTick(WorkbenchRobotBody body)
  {
   if(body==null||body.HasBeenDestroyed||!Bootstrap.Ready||ModRemoval.InProgress||!GameStates.IsLiveState)return;
   WorkbenchRobotDock dock=body.Home;
   if(dock==null||dock.HasBeenDestroyed||dock.Robot!=body||!dock.InWorld||dock.InInventory||dock.InProgress)return;
   if(Simulator.CurrentTask!=body.ObjectId){
#if GAME
    WorkbenchRobotDiagnostics.Event(dock,"BODY_TASK_REJECTED","task="+Simulator.CurrentTask+"; expected="+body.ObjectId);
#endif
    return;
   }
#if GAME
   if(!WorkbenchMunchieTrip.Recover(dock))return;
#endif
   if(!WorkbenchRobots.EnsureBody(dock))return;
   Run run;if(Runs.TryGetValue(dock,out run)&&run.Prepared&&!run.Executing&&Live(run))Execute(run);
  }
  private static bool Reserve(Run run)
  {
   List<Failure> failures;if(!Ignored.TryGetValue(run.Dock,out failures)){failures=new List<Failure>();Ignored.Add(run.Dock,failures);}
   List<GameObject> ignored=new List<GameObject>(run.Failed);
   for(int i=failures.Count-1;i>=0;i--){Failure f=failures[i];GameObject pending=f.Target;
    if(f.Generation!=Bootstrap.Generation||Bootstrap.Now>=f.Until||pending==null||pending.HasBeenDestroyed||pending.Parent!=f.Parent||pending.RoomId!=f.Room||pending.Level!=f.Level||(pending.Position-f.Position).LengthSqr()>.01f){failures.RemoveAt(i);Bootstrap.Trace("ROBOT_TARGET_RETRY_READY; dock="+run.Dock.ObjectId);}
    else if(!ignored.Contains(pending))ignored.Add(pending);
   }
   GameObject target=WorkbenchRobotJobs.Find(run.Dock,ignored,new List<GameObject>(Targets.Keys));if(target==null){TraceRun(run,"no-object-task");return false;}run.Target=target;Targets.Add(target,run);TraceRun(run,"target-reserved");return true;
  }
  private static void Unreserve(Run run){if(run.Target==null)return;TraceRun(run,"target-release");Run owner;if(Targets.TryGetValue(run.Target,out owner)&&owner==run)Targets.Remove(run.Target);run.Target=null;}
  private static void Ignore(Run run){List<Failure> list;if(run.Target!=null&&Ignored.TryGetValue(run.Dock,out list)){
   GameObject target=run.Target;if(!run.Failed.Contains(target))run.Failed.Add(target);
   list.Add(new Failure{Target=target,Parent=target.Parent,Position=target.Position,Room=target.RoomId,Level=target.Level,Generation=Bootstrap.Generation,Until=Bootstrap.Now+5});
   Bootstrap.Trace("ROBOT_TARGET_RETRY_WAIT; dock="+run.Dock.ObjectId+"; target="+target.ObjectId+"; until="+(Bootstrap.Now+5));}}
  private static WorkbenchRobotRouting Routing(Run run){WorkbenchRobotBody body=run.Dock.Robot;return body==null||body.HasBeenDestroyed||body.Home!=run.Dock?null:body.RoutingComponent as WorkbenchRobotRouting;}
  private static bool Launch(Run run)
  {
   run.Stage="launch";TraceRun(run,"launch-begin");WorkbenchRobotDock dock=run.Dock;if(dock.Robot.Parent==null)return true;
   // RobotGlobals 201C -> 2019: container power-up, route get-out, then
   // the original explicit Snap-Away half-turn.
   return dock.Robot.Parent==dock&&WorkbenchRobots.Reframe(dock,"PowerOn",Slot.ContainmentSlot_0,false)&&Live(run)&&WorkbenchRobots.Reframe(dock,"Undock",Slot.RoutingSlot_0,false)&&Live(run)&&WorkbenchRobots.Reframe(dock,"On",Slot.RoutingSlot_0,true)&&Live(run);
  }
  private static bool Home(Run run)
  {
   run.Stage="return-home";TraceRun(run,"home-begin");WorkbenchRobotDock dock=run.Dock;WorkbenchRobotBody body=dock.Robot;if(body==null||body.HasBeenDestroyed)return false;if(body.Parent==dock)return true;WorkbenchRobotRouting routing=Routing(run);if(routing==null)return false;body.Returning=true;
   try{
    if(!WorkbenchRobots.Phase(dock,dock.Broken?"LoopWalkBad":"LoopWalk",false)||!routing.ToDock(dock)||!Live(run))return false;
    if(!WorkbenchRobots.Reframe(dock,"Dock",Slot.RoutingSlot_0,false)||!Live(run)||!WorkbenchRobots.Reframe(dock,"PowerOff",Slot.ContainmentSlot_0,false)||!Live(run))return false;
    body.SetHiddenFlags(HiddenFlags.Model);
    try{return body.ParentToSlot(dock,Slot.ContainmentSlot_0)&&Live(run)&&WorkbenchRobots.Phase(dock,"Start",true);}
    finally{Run next;bool successor=Runs.TryGetValue(dock,out next)&&next!=run;if(!successor&&run.Generation==Bootstrap.Generation&&Bootstrap.Ready&&!ModRemoval.InProgress&&!dock.HasBeenDestroyed&&dock.InWorld&&!dock.InInventory&&!body.HasBeenDestroyed&&body.Home==dock)body.SetHiddenFlags(HiddenFlags.Nothing);}
   }finally{Run current;if(!Runs.TryGetValue(dock,out current)||current==run)body.Returning=false;}
  }
  private static void BrokenWork(Run run)
  {
   WorkbenchRobotDock dock=run.Dock;if(!Live(run)||!dock.Broken||!dock.Powered)return;
   dock.NextBrokenWorkAt=Bootstrap.Now+2;dock.BrokenWasPowered=true;
   if(!Launch(run)||!Live(run)||!dock.Powered)return;
   bool attempted;
   if(dock.RecipeId==16||dock.RecipeId==17){
    // Hover malfunctions use the inclusive comparison. Ground robots use <35.
    attempted=RandomUtil.GetInt(0,99)<=35;
    if(attempted){
     if(dock.RecipeId==16)attempted=WorkbenchSentry.Intervene(dock,delegate{return Live(run);},delegate{return true;},true);
     else attempted=WorkbenchMunchieDelivery.Deliver(dock,delegate{return Live(run);},delegate{return true;},true);
    }
   }else WorkbenchRobotMalfunctions.Step(dock,delegate{return Live(run);},out attempted);
   if(Live(run)&&dock.Powered){dock.NextBrokenWorkAt=Bootstrap.Now+(attempted?0:2);if(!attempted)WorkbenchRobots.Phase(dock,"LoopIdle",false);}
  }
  private static void DeliverFood(Run run)
  {
   WorkbenchRobotDock dock=run.Dock;
   for(int attempt=0;attempt<WorkbenchMunchieRules.MaximumAttempts;attempt++){
    if(!Live(run)||!dock.Powered||dock.Broken||!WorkbenchMunchieDelivery.WantsDelivery(dock))return;
    bool delivered=WorkbenchMunchieDelivery.Deliver(dock,delegate{return Live(run);},delegate{return Launch(run);},false);
    if(delivered||!Live(run)||!dock.Powered||dock.Broken)return;
    if(attempt==WorkbenchMunchieRules.MaximumAttempts-1)return;
    double next=Bootstrap.Now+WorkbenchMunchieRules.RetryTicks/30.0;
    while(Live(run)&&dock.Powered&&!dock.Broken&&Bootstrap.Now<next)Simulator.Sleep(30u);
   }
  }
  private static void Execute(Run run)
  {
   WorkbenchRobotDock dock=run.Dock;run.Executing=true;run.Stage="ensure-body";TraceRun(run,"begin");
   try{
    if(!Live(run)||!WorkbenchRobots.EnsureBody(dock)||!Live(run))return;
    if(dock.RecipeId==17&&Live(run)&&dock.Powered&&!dock.Broken){run.Stage="food-delivery";DeliverFood(run);}
    if(dock.RecipeId==16&&Live(run)&&dock.Powered&&!dock.Broken)
     WorkbenchSentry.Intervene(dock,delegate{return Live(run);},delegate{return Launch(run);},false);
    run.Stage="search-object-tasks";
    while(dock.RecipeId<=15&&Live(run)&&dock.Powered&&!dock.Broken&&Reserve(run)){
     try{
      if(!Launch(run)||!Live(run))return;if(!dock.Powered)break;WorkbenchRobotRouting routing=Routing(run);if(routing==null)return;if(!WorkbenchRobotJobs.Valid(dock,run.Target))continue;
      run.Stage="route-to-target";TraceRun(run,"route-to-target");
      if(!WorkbenchRobots.Phase(dock,"LoopWalk",false)||!routing.To(run.Target,1.2f)){if(Live(run)&&dock.Powered)Ignore(run);continue;}
      if(!Live(run))return;if(!dock.Powered)break;if(!WorkbenchRobotJobs.Valid(dock,run.Target))continue;
      run.Stage="perform-task";TraceRun(run,"work-begin");
      if(!WorkbenchRobots.Phase(dock,"Work",true)||!Live(run))return;if(!dock.Powered)break;
      // Recheck stock/use/world/reservations after both native yields.
      GameObject target=run.Target;bool completed=WorkbenchRobotJobs.Complete(dock,target);TraceRun(run,"work-result="+completed);if(completed&&Live(run))WorkbenchRobotWear.AfterWork(dock);if(Live(run))Bootstrap.Trace("ROBOT_JOB; dock="+dock.ObjectId+"; target="+target.ObjectId+"; completed="+completed);
     }finally{Unreserve(run);}
    }
    if(dock.RecipeId==14||dock.RecipeId==15){if(Live(run)&&dock.Powered&&!dock.Broken)WorkbenchRobotPuddles.Clean(dock,delegate{return Live(run)&&!dock.Broken;},delegate{return Launch(run);});}
    if(Live(run)&&dock.Broken&&dock.Powered){BrokenWork(run);if(Live(run)&&dock.Powered)return;}
    if(Live(run)&&!Home(run)&&Live(run)){WorkbenchRobots.Phase(dock,"LoopIdle",false);Bootstrap.Trace("ROBOT_HOME_BLOCKED; dock="+dock.ObjectId);}
   }catch(ResetException){throw;}catch(Exception ex){Bootstrap.Error("Craft.RobotWork",ex);}
   finally{TraceRun(run,"end-at="+run.Stage);run.Executing=false;Unreserve(run);Run owner;if(Runs.TryGetValue(dock,out owner)&&owner==run){Runs.Remove(dock);dock.RobotBusy=false;if(dock.Robot!=null&&!dock.Robot.HasBeenDestroyed&&dock.Robot.Home==dock)dock.Robot.Returning=false;if(run.Generation==Bootstrap.Generation&&Docks.Contains(dock)&&(run.Cancelled||dock.Broken&&dock.Powered&&Bootstrap.Now>=dock.NextBrokenWorkAt))Pulse();}}
  }
  private static void CancelRoute(WorkbenchRobotDock dock){if(dock==null||dock.Robot==null||dock.Robot.HasBeenDestroyed)return;WorkbenchRobotRouting routing=dock.Robot.RoutingComponent as WorkbenchRobotRouting;if(routing!=null)routing.Cancel();}
  public static void Release(WorkbenchRobotDock dock)
  {
   if(dock==null)return;
#if GAME
   WorkbenchRobotDiagnostics.Event(dock,"RELEASE",DiagnosticStatus(dock));
#endif
   Docks.Remove(dock);Ignored.Remove(dock);WorkbenchRobotPuddles.Forget(dock);Run run;
   if(Runs.TryGetValue(dock,out run)){
    run.Cancelled=true;
    // Keep the reservation until an executing native call returns. A new
    // generation can detach it: the old task cannot mutate that world.
    if(!run.Executing||run.Generation!=Bootstrap.Generation){Runs.Remove(dock);Unreserve(run);dock.RobotBusy=false;}
   }else dock.RobotBusy=false;
   CancelRoute(dock);
  }
  public static void Stop(){var docks=new List<WorkbenchRobotDock>(Docks);foreach(WorkbenchRobotDock dock in Runs.Keys)if(!docks.Contains(dock))docks.Add(dock);foreach(WorkbenchRobotDock dock in docks)Release(dock);WorkbenchRobotPuddles.Stop();WorkbenchRobotMalfunctions.Stop();}
 }
}
