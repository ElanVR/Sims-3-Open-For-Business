using System;
using Sims3.Gameplay;
using Sims3.Gameplay.Abstracts;
using Sims3.Gameplay.Core;
using Sims3.Gameplay.Interfaces;
using Sims3.Gameplay.Objects.ElanvrBusiness;
using Sims3.SimIFace;
namespace Elanvr.OpenForBusiness
{
 internal static class WorkbenchRobotSpatial
 {
  private static bool Listening;private static int Epoch;
  internal static void Start()
  {if(Listening)return;LotManager.EnteringBuildBuyMode+=Mode;LotManager.ExitingBuildBuyMode+=Mode;Listening=true;}
  internal static void Stop()
  {Epoch++;if(!Listening)return;LotManager.EnteringBuildBuyMode-=Mode;LotManager.ExitingBuildBuyMode-=Mode;Listening=false;}
  private static void Mode()
  {
   int epoch=++Epoch,generation=Bootstrap.Generation;
   // Scene disposal must run in a simulation task, never in the UI callback.
   Bootstrap.Defer(delegate{
    if(!Listening||epoch!=Epoch||generation!=Bootstrap.Generation||!Bootstrap.Ready||ModRemoval.InProgress)return;
    foreach(WorkbenchRobotDock dock in Sims3.Gameplay.Queries.GetObjects<WorkbenchRobotDock>()){
     if(dock==null||dock.HasBeenDestroyed)continue;
     WorkbenchRobots.Suspend(dock);if(!dock.InProgress)WorkbenchRobotWorker.Bind(dock);
     Prepare(dock);
     // Its own threaded task reacquires the original pose on return to Live.
     // Do not create/reveal actors while a base is held by the hand tool.
     WorkbenchRobotDiagnostics.Event(dock,"MODE_SCENE_INVALIDATED","live="+GameStates.IsLiveState+"; held="+dock.IsOnHandTool);
    }
   });
  }
  internal static void Prepare(WorkbenchRobotDock dock)
  {
   if(dock!=null&&dock.FoodTripAway&&!WorkbenchMunchieTrip.IsActive(dock)&&!WorkbenchMunchieTrip.Recover(dock))return;
   // Off/new bases still need a visible body even when no work is eligible.
   // The scheduler also calls this after an exit callback that ran too early.
   if(Bootstrap.Ready&&!ModRemoval.InProgress&&GameStates.IsLiveState&&dock!=null&&!dock.HasBeenDestroyed&&!dock.InProgress&&dock.InWorld&&!dock.InInventory&&!dock.IsOnHandTool&&(dock.Robot==null||dock.Robot.HasBeenDestroyed))WorkbenchRobots.EnsureBody(dock);
  }
  internal delegate bool Check();
  internal static bool Move(WorkbenchRobotBody body,Vector3 point,Vector3 forward,Check live)
  {
   if(body==null||body.HasBeenDestroyed||!live())return false;int generation=Bootstrap.Generation;
   body.DoPreLeavingValidSpatialConfiguration();
   try{
    if(generation!=Bootstrap.Generation||body.HasBeenDestroyed||!live())return false;
    body.UnParent();
    if(generation!=Bootstrap.Generation||body.HasBeenDestroyed||!live())return false;
    body.SetPosition(point);body.SetForward(forward);
   }finally{
    if(generation==Bootstrap.Generation&&!body.HasBeenDestroyed)body.DoPostReachingValidSpatialConfiguration();
   }
   return generation==Bootstrap.Generation&&live()&&Refresh(body);
  }
  internal static bool Refresh(WorkbenchRobotBody body)
  {
   if(body==null||body.HasBeenDestroyed||body.Home==null||body.Home.HasBeenDestroyed||body.Home.Robot!=body||!body.InWorld||body.InInventory||body.Home.IsOnHandTool||!body.Home.InWorld||body.Home.InInventory)return false;
   WorkbenchRobotDock dock=body.Home;Lot expected=dock.LotCurrent;
   int expectedLevel=dock.Level;Lot tripLot;int tripLevel;if(WorkbenchMunchieTrip.TryExpected(body,out tripLot,out tripLevel)){expected=tripLot;expectedLevel=tripLevel;}
   if(expected==null||expected.IsWorldLot)return false;
   // LotCurrent inherits its parent's cache while docked. After UnParent,
   // the body's own cache may still be the world lot from factory/save load.
   // Resolve the physical point; never assign a lot just because it owns us.
   LotLocation location=new LotLocation();ulong physical=World.GetLotLocation(body.Position,ref location);
   if(physical!=expected.LotId||location.mLevel!=expectedLevel){WorkbenchRobotDiagnostics.State(dock,"SPATIAL_REJECTED","physicalLot="+physical+"; physicalLevel="+location.mLevel+"; expectedLot="+expected.LotId+"; expectedLevel="+dock.Level);return false;}
   Lot previous=body.InternalLotCurrent;int room=body.RoomId,level=body.Level;
   if(previous==expected&&room==location.mRoom&&level==location.mLevel)return true;
   // Same public native sequence used by LotManager.AddObjectToLot. This
   // repairs script-side spatial membership; it never moves the object.
   if(previous!=expected){if(previous!=null)previous.RemoveObjectFromLot(body.ObjectId,false);IGameObject obj=body;expected.AddObjectToLot(ref obj,body.ObjectId);}
   body.InternalOnSetRoomAndLevel(location.mRoom,location.mLevel,room,previous);
   if(previous!=expected)body.LotChanged(previous,level,room);
   WorkbenchRobotDiagnostics.Event(dock,"SPATIAL_REFRESH","previousLot="+(previous==null?"none":previous.LotId.ToString())+"; physicalLot="+physical+"; level="+location.mLevel+"; room="+location.mRoom);
   return body.InternalLotCurrent==expected&&body.Level==expectedLevel;
  }
 }
}
