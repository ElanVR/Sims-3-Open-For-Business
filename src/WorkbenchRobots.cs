using System;
using System.Collections.Generic;
using Sims3.Gameplay;
using Sims3.Gameplay.Abstracts;
using Sims3.Gameplay.Objects.ElanvrBusiness;
using Sims3.SimIFace;
using Sims3.SimIFace.SACS;
namespace Elanvr.OpenForBusiness
{
 public static partial class WorkbenchRobots
 {
  private sealed class Lease
  {
   public WorkbenchRobotDock Dock;public WorkbenchRobotBody Body;public StateMachineClient Driver;
#if GAME
   public Sims3.Gameplay.Actors.Sim StunTarget;public object StunOwner;
   public readonly SceneEffects Effects=new SceneEffects();
#endif
   public bool Pending=true,Ready,Cancelled,RevealAtStart;public string Phase;public int Generation=Bootstrap.Generation;public ObjectGuid Task=Simulator.CurrentTask;
  }
  private static readonly Dictionary<WorkbenchRobotDock,Lease> Poses=new Dictionary<WorkbenchRobotDock,Lease>();
  public static bool Packaged(GameObject obj)
  {WorkbenchRobotDock dock=obj as WorkbenchRobotDock;if(dock==null||dock.HasBeenDestroyed||dock.Powered||dock.RobotBusy||dock.Robot==null||dock.Robot.HasBeenDestroyed||dock.Robot.Home!=dock||dock.Robot.Parent!=dock)return false;var children=dock.GetContainedObjectList<GameObject>(dock.GetContainmentSlots());return children.Count==1&&children[0]==dock.Robot;}
  private static bool Live(Lease lease)
  {return !lease.Cancelled&&lease.Generation==Bootstrap.Generation&&Bootstrap.Ready&&!ModRemoval.InProgress&&!lease.Dock.HasBeenDestroyed&&lease.Dock.InWorld&&!lease.Dock.InInventory&&!lease.Dock.InProgress;}
  public static void Suspend(GameObject obj){WorkbenchRobotDock dock=obj as WorkbenchRobotDock;if(dock!=null){WorkbenchRobotRepair.Release(dock);WorkbenchRobotWorker.Release(dock);ReleaseDock(dock);}}
  public static bool EnsureBody(WorkbenchRobotDock dock)
  {
   // The body polls every simulation tick; a ready scene needs no repeated
   // acquisition diagnostics or pending-lease wait. Revalidate ownership first.
   Lease ready;if(dock!=null&&Poses.TryGetValue(dock,out ready)&&!ready.Pending&&ready.Ready&&Live(ready)&&ready.Body!=null&&!ready.Body.HasBeenDestroyed&&ready.Body.Home==dock)return true;
#if GAME
   WorkbenchRobotDiagnostics.Event(dock,"BODY_ENSURE_BEGIN","");
#endif
   if(dock==null||dock.HasBeenDestroyed||dock.InProgress||!Bootstrap.Ready||ModRemoval.InProgress)return false;
   if(!dock.InWorld||dock.InInventory)return true;
#if GAME
   if(dock.IsOnHandTool||!GameStates.IsLiveState)return true;
#endif
   Lease lease;if(Poses.TryGetValue(dock,out lease)){
    if(lease.Pending&&lease.Task==Simulator.CurrentTask)return false;long deadline=Simulator.TicksElapsed()+75;
    while(lease.Pending&&Live(lease)&&Simulator.TicksElapsed()<deadline)Simulator.Sleep(0u);
#if GAME
    WorkbenchRobotDiagnostics.Event(dock,"BODY_ENSURE_EXISTING","pending="+lease.Pending+"; ready="+lease.Ready+"; cancelled="+lease.Cancelled+"; phase="+lease.Phase);
#endif
    if(Live(lease)&&!lease.Pending&&!lease.Ready&&lease.Driver==null&&lease.Body!=null&&!lease.Body.HasBeenDestroyed&&lease.Body.Home==dock&&Simulator.CurrentTask==lease.Body.ObjectId){
     lease.Pending=true;lease.Task=Simulator.CurrentTask;bool initialized=false;
     try{return initialized=Initialize(lease);}
     finally{lease.Pending=false;if(!initialized||lease.Cancelled){Lease current;if(Poses.TryGetValue(dock,out current)&&current==lease)Poses.Remove(dock);Dispose(lease);}}
    }
    return Live(lease)&&lease.Body!=null&&!lease.Body.HasBeenDestroyed&&lease.Body.Home==dock&&(lease.Ready||Simulator.CurrentTask!=lease.Body.ObjectId);
   }
   // Reserve creation and animation ownership before native calls can yield.
   lease=new Lease{Dock=dock};Poses.Add(dock,lease);bool retained=false;
   try{
    WorkbenchRobotBody contained=dock.GetContainedObject(Slot.ContainmentSlot_0)as WorkbenchRobotBody;
    if(contained!=null&&!contained.HasBeenDestroyed&&contained.Parent==dock){contained.Home=dock;dock.Robot=contained;}
    if(dock.Robot!=null&&(dock.Robot.HasBeenDestroyed||dock.Robot.Home!=dock))dock.Robot=null;
    WorkbenchRobotBody body=dock.Robot;
    if(body==null){string name=dock.RecipeId==14?"WorkbenchHydroBody":dock.RecipeId==15?"WorkbenchCleanBody":dock.RecipeId==16?"WorkbenchSentryBody":"WorkbenchMunchieBody";
     body=GlobalFunctions.CreateObjectOutOfWorld("OFB_"+name,ProductVersion.BaseGame)as WorkbenchRobotBody;if(body==null)return false;bool bound=false;
     try{if(!Live(lease))return false;body.Home=dock;body.SetHiddenFlags(HiddenFlags.Everything);if(!body.ParentToSlot(dock,Slot.ContainmentSlot_0))return false;body.AddToWorld();dock.Robot=body;bound=true;}
     finally{if(!bound&&!body.HasBeenDestroyed)body.Destroy();}
    }
    lease.Body=body;if(!Live(lease)||body.HasBeenDestroyed||body.Home!=dock)return false;
    // Static GameObject helper tasks cannot own a moving actor's scene.
    // Publish a hidden model; its threaded Simulate initializes it on its own task.
    if(Simulator.CurrentTask!=body.ObjectId){retained=true;return true;}
    retained=Initialize(lease);return retained;
   }
   catch(ResetException){throw;}catch(Exception ex){Bootstrap.Error("Craft.RobotBody",ex);return false;}
   finally{
#if GAME
WorkbenchRobotDiagnostics.Event(dock,"BODY_ENSURE_END","retained="+retained+"; cancelled="+lease.Cancelled+"; ready="+lease.Ready);
#endif
lease.Pending=false;if(!retained||lease.Cancelled){Lease current;if(Poses.TryGetValue(dock,out current)&&current==lease)Poses.Remove(dock);Dispose(lease);}}
  }
  private static bool Initialize(Lease lease)
  {
   WorkbenchRobotDock dock=lease.Dock;WorkbenchRobotBody body=lease.Body;string graph=dock.RecipeId==17?"ElanvrOFB0350Munchie":"ElanvrOFB0350Robot"+dock.RecipeId;
#if GAME
   if(dock.RecipeId==16)graph=WorkbenchSentryHover.Graph;else if(dock.RecipeId==17)graph=WorkbenchMunchieHover.Graph;
#endif
#if GAME
   WorkbenchRobotDiagnostics.Event(dock,"BODY_GRAPH_ACQUIRE","task="+Simulator.CurrentTask+"; bodyTask="+body.ObjectId+"; graph="+graph);
#endif
#if GAME
    if(!WorkbenchMunchieTrip.Recover(dock))return false;
    WorkbenchRobotVisuals.Recover(body);WorkbenchRobotSpatial.Refresh(body);
    if(!WorkbenchSentryHover.Apply(body)||!WorkbenchMunchieHover.Apply(body)||!Live(lease)||body.HasBeenDestroyed)return false;
#endif
    lease.Driver=StateMachineClient.Acquire(body,graph);
    if(lease.Driver==null||!Live(lease)||body.HasBeenDestroyed)return false;
    lease.Driver.UseActorBridgeOrigins=false;lease.Driver.SetActor("robot",body);lease.Driver.AddPersistentSynchronousScriptEventHandler(49001,delegate(StateMachineClient driver,IEvent e){if(lease.RevealAtStart&&Live(lease)&&lease.Body!=null&&!lease.Body.HasBeenDestroyed){lease.RevealAtStart=false;lease.Body.SetHiddenFlags(HiddenFlags.Nothing);}});
#if GAME
    lease.Effects.Bind(lease.Driver,"robot",delegate(string actor){return Live(lease)?lease.Body:null;});
#endif
    lease.Driver.EnterState("robot","Enter");
    lease.Phase=body.Parent==dock?"Start":"On";lease.Driver.RequestState(true,"robot",lease.Phase,DriverRequestFlags.kRequestEmulateEdith,2);
    if(!Live(lease)||body.HasBeenDestroyed||body.Home!=dock)return false;
    lease.Ready=true;body.SetHiddenFlags(HiddenFlags.Nothing);
#if GAME
    body.ResetParentVisibilityFlags();
#endif
#if GAME
    if(OFBDebug.Enabled)WorkbenchRobotDiagnostics.Event(dock,"BODY_READY","phase="+lease.Phase+"; hidden="+body.GetHiddenFlags()+"; presentation=original-body; "+WorkbenchSentryHover.Diagnostic(body)+"; "+WorkbenchMunchieHover.Diagnostic(body));
#endif
    return true;
  }
  public static bool Phase(WorkbenchRobotDock dock,string phase,bool wait)
  {return Step(dock,phase,wait,false,Slot.None,false);}
  public static bool Reframe(WorkbenchRobotDock dock,string phase,Slot anchor,bool opposite)
  {return Step(dock,phase,true,true,anchor,opposite);}
  private static bool Step(WorkbenchRobotDock dock,string phase,bool wait,bool reframe,Slot anchor,bool opposite)
  {
   Lease lease;if(dock==null||!Poses.TryGetValue(dock,out lease)||!Live(lease)||!lease.Ready||lease.Pending||lease.Driver==null||lease.Body==null||lease.Body.HasBeenDestroyed||lease.Body.Home!=dock){
#if GAME
WorkbenchRobotDiagnostics.Event(dock,"PHASE_REJECTED","requested="+phase+"; reason=missing-invalid-pending-lease");
#endif
return false;}
   // These graphs have no finite self-transition. Replaying an unchanged
   // state would repeat the carry-graph timeout regression from 0.26.12.
#if GAME
   WorkbenchRobotDiagnostics.Event(dock,"PHASE_BEGIN","current="+lease.Phase+"; requested="+phase+"; wait="+wait+"; reframe="+reframe+"; anchor="+anchor+"; opposite="+opposite+"; same="+(lease.Phase==phase));
#endif
   if(lease.Phase==phase)return !reframe&&phase.StartsWith("Loop");
   lease.Pending=true;lease.Task=Simulator.CurrentTask;
   try{
    if(reframe){WorkbenchRobotBody body=lease.Body;body.SetHiddenFlags(HiddenFlags.Model);lease.RevealAtStart=true;Vector3 point=dock.GetSlotPosition(anchor),forward=dock.GetForwardOfSlot(anchor);if(opposite)forward=-forward;
#if GAME
     if(!WorkbenchRobotSpatial.Move(body,point,forward,delegate{return Live(lease);}))return false;body.ResetParentVisibilityFlags();
#else
     body.UnParent();if(!Live(lease)||body.HasBeenDestroyed)return false;body.SetPosition(point);body.SetForward(forward);
#endif
    }
    lease.Phase=phase;Bootstrap.Trace("ROBOT_PHASE; dock="+dock.ObjectId+"; phase="+phase+"; reframe="+reframe);lease.Driver.RequestState(wait,"robot",phase,DriverRequestFlags.kRequestEmulateEdith,10);if(!Live(lease)||lease.Body.HasBeenDestroyed)return false;lease.Driver.FlushEventQueue();
#if GAME
    ShowBroken(lease);
#endif
    if(wait&&lease.RevealAtStart){lease.RevealAtStart=false;lease.Body.SetHiddenFlags(HiddenFlags.Nothing);Bootstrap.Trace("ROBOT_POSE_EVENT_MISSING; dock="+dock.ObjectId+"; phase="+phase);}return Live(lease);
   }catch(ResetException){CancelOwned(lease);throw;}catch(Exception ex){CancelOwned(lease);Bootstrap.Error("Craft.RobotPhase",ex);return false;}
   finally{
#if GAME
    WorkbenchRobotDiagnostics.Event(dock,"PHASE_END","requested="+phase+"; cancelled="+lease.Cancelled+"; live="+Live(lease)+"; revealPending="+lease.RevealAtStart);
#endif
    lease.Pending=false;Lease current;bool successor=Poses.TryGetValue(dock,out current)&&current!=lease;
    if(lease.RevealAtStart&&!successor&&lease.Generation==Bootstrap.Generation&&Bootstrap.Ready&&!ModRemoval.InProgress&&!dock.HasBeenDestroyed&&dock.InWorld&&!dock.InInventory&&lease.Body!=null&&!lease.Body.HasBeenDestroyed&&lease.Body.Home==dock){lease.RevealAtStart=false;lease.Body.SetHiddenFlags(HiddenFlags.Nothing);}
    if(lease.Cancelled)Dispose(lease);
   }
  }
#if GAME
  // 7F7A90F3/7F4A54F6/7F60F6CF/7FF275F8 «CT - Broken FX»: a robot that works broken smokes and sparks.
  private static void ShowBroken(Lease lease)
  {
   WorkbenchRobotDock dock=lease.Dock;bool on=dock.Broken&&dock.Powered;SceneEffects fx=lease.Effects;
   if(dock.RecipeId==14){fx.Keep("electronic_breakleft",lease.Body,"slot_robotroverhydro_lmalfunction_fx",on);fx.Keep("electronic_breakright",lease.Body,"slot_robotroverhydro_rmalfunction_fx",on);}
   else if(dock.RecipeId==15){fx.Keep("electronic_breakrev",lease.Body,"slot_robotroverclean_fmalfunction_fx",on);fx.Keep("electronic_break",lease.Body,"slot_robotroverclean_rmalfunction_fx",on);}
   else if(dock.RecipeId==16){fx.Keep("electronic_breakright",lease.Body,"slot_robothoversentry_rmalfunction_fx",on);fx.Keep("electronic_breakleft",lease.Body,"slot_robothoversentry_lmalfunction_fx",on);}
   else if(dock.RecipeId==17)fx.Keep("electronic_break",lease.Body,"slot_robothovermunchie_malfunction_fx",on);
  }
  // 7F60F6CF:100E «Defend Lot»: red siren while the sentry deals with an intruder.
  internal static void Siren(WorkbenchRobotDock dock,bool on)
  {Lease lease;if(dock!=null&&Poses.TryGetValue(dock,out lease)&&Live(lease)&&lease.Body!=null&&!lease.Body.HasBeenDestroyed)lease.Effects.Keep("fxrobotredsiren",lease.Body,"slot_robothoversentry_sirenlight_fx",on);}
#endif
  private static void CancelOwned(Lease lease){Lease current;if(Poses.TryGetValue(lease.Dock,out current)&&current==lease)Poses.Remove(lease.Dock);lease.Cancelled=true;}
  public static void Release(WorkbenchRobotBody body)
  {foreach(Lease lease in new List<Lease>(Poses.Values))if(lease.Body==body||lease.Dock.Robot==body){WorkbenchRobotWorker.Release(lease.Dock);ReleaseDock(lease.Dock);}}
  private static void ReleaseDock(WorkbenchRobotDock dock)
  {if(dock.Robot!=null&&!dock.Robot.HasBeenDestroyed){WorkbenchRobotRouting routing=dock.Robot.RoutingComponent as WorkbenchRobotRouting;if(routing!=null)routing.Cancel();}Lease lease;if(!Poses.TryGetValue(dock,out lease))return;Poses.Remove(dock);lease.Cancelled=true;if(!lease.Pending)Dispose(lease);}
  private static void Dispose(Lease lease)
  {
#if GAME
   lease.Effects.Dispose();
#endif
   StateMachineClient driver=lease.Driver;lease.Driver=null;try{if(driver!=null){try{driver.Reset();}finally{driver.Dispose();}}}
   finally{
#if GAME
    Lease successor;if(!Poses.TryGetValue(lease.Dock,out successor)||successor==lease){WorkbenchSentryHover.Restore(lease.Body);WorkbenchMunchieHover.Restore(lease.Body);if(lease.Dock.FoodTripAway&&lease.Body!=null&&!lease.Body.HasBeenDestroyed)lease.Body.SetHiddenFlags(HiddenFlags.Everything);}
#endif
   }}
  public static void Stop(){foreach(WorkbenchRobotDock dock in new List<WorkbenchRobotDock>(Poses.Keys))ReleaseDock(dock);}
 }
}
