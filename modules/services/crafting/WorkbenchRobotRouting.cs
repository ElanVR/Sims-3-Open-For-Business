using System;
using System.Collections.Generic;
using Sims3.Gameplay;
using Sims3.Gameplay.Abstracts;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.Core;
using Sims3.Gameplay.ObjectComponents;
using Sims3.Gameplay.Objects.ElanvrBusiness;
using Sims3.Gameplay.Routing;
using Sims3.Gameplay.Utilities;
using Sims3.SimIFace;
using Sims3.SimIFace.CAS;
namespace Elanvr.OpenForBusiness
{
 // Native path planner and native steering follower, with the object adapter
 // omitted by EA's nonvirtual GetRouteActionForSubPath. No SetPosition loop,
 // ghost routing, wall bypass or locomotion/default-resource replacement.
 [Persistable]public sealed class WorkbenchRobotRouting:RoutingComponent
 {
  // Route classification selects a valid native locomotion/door profile; it
  // does not change the object's identity, CAS state or original SACS graph.
  internal const uint RouteFlags=(uint)(CASAgeGenderFlags.Adult|CASAgeGenderFlags.Male|CASAgeGenderFlags.Human);
  internal static RouteAnimationSpec WalkSpec(){return new RouteAnimationSpec("Walk",(uint)CASAgeGenderFlags.Adult,(uint)CASAgeGenderFlags.Male,(uint)CASAgeGenderFlags.Human);}
  [Persistable(false)]private RobotFollow Active;
  private static bool DoorRouting(WorkbenchRobotBody body){return body!=null&&body.Home!=null&&body.Home.RecipeId>=14&&body.Home.RecipeId<=17;}
  public WorkbenchRobotRouting(){}public WorkbenchRobotRouting(GameObject owner):base(owner){}
  public override Route CreateRoute()
  {
   Route route=Route.Create(Owner.Proxy,RouteFlags);route.DoRouteFail=false;route.ReplanAllowed=false;
   route.SetOption(Route.RouteOption.CreateSubPaths,false);route.SetOption(Route.RouteOption.PassThroughWalls,false);route.SetOption(Route.RouteOption.PassThroughObjects,false);route.SetOption(Route.RouteOption.RouteAsGhost,false);route.SetOption(Route.RouteOption.DisableAvoidance,false);
   route.SetOption(Route.RouteOption.BlockedByPeople,true);route.SetOption(Route.RouteOption.BlockedByDynamicFootprints,true);route.SetOption(Route.RouteOption.ConstrainGoalsToSingleLevel,true);route.SetOption(Route.RouteOption.DisallowGoalsOnRoads,true);return route;
  }
  [System.Diagnostics.Conditional("GAME")]private void TraceRoute(string name,string detail,GameObject target)
  {
#if GAME
   if(!OFBDebug.Enabled)return;WorkbenchRobotBody body=Owner as WorkbenchRobotBody;
   WorkbenchRobotDiagnostics.Event(body==null?null:body.Home,name,detail+"; hidden="+(body==null?"none":body.GetHiddenFlags().ToString())+"; "+WorkbenchSentryHover.Diagnostic(body)+"; "+WorkbenchMunchieHover.Diagnostic(body)+"; routeBody={"+WorkbenchRobotDiagnostics.Object(body)+"}",target);
#endif
  }
  private static bool PlanLive(WorkbenchRobotBody body,WorkbenchRobotDock home,Lot lot,int level,int generation,GameObject target)
  {
   return generation==Bootstrap.Generation&&Bootstrap.Ready&&!ModRemoval.InProgress&&GameStates.IsLiveState&&body!=null&&!body.HasBeenDestroyed&&body.Parent==null&&body.Home==home&&WorkbenchRobotWorker.Available(home)&&(home.Powered||body.Returning)&&body.LotCurrent==lot&&body.Level==level
    &&(target==null||!target.HasBeenDestroyed&&target.LotCurrent==lot&&target.Level==level);
  }
  private bool PlanNear(Route route,WorkbenchRobotBody body,Vector3 point,Lot lot,int level,int room,float distance,GameObject target,string trace)
  {
   int generation=Bootstrap.Generation;WorkbenchRobotDock home=body.Home;
   if(!PlanLive(body,home,lot,level,generation,target))return false;
   var plan=route.PlanToPointRadius(point,distance,RouteOrientationPreference.TowardsObject,lot.LotId,new int[]{room});TraceRoute(trace,"goal="+point+"; level="+level+"; room="+room+"; radius="+distance+"; result="+plan,target);
   if(!PlanLive(body,home,lot,level,generation,target))return false;if(plan.Succeeded())return true;
   if(!DoorRouting(body))return false;
   route.SetOption(Route.RouteOption.CreateSubPaths,true);plan=route.PlanToPointRadius(point,distance,RouteOrientationPreference.TowardsObject,lot.LotId,new int[]{room});TraceRoute("ROUTE_DOOR_PLAN","source="+trace+"; goal="+point+"; room="+room+"; result="+plan,target);
   if(!PlanLive(body,home,lot,level,generation,target))return false;if(plan.Succeeded())return true;
   if(float.IsNaN(distance)||float.IsInfinity(distance)||distance<=.1f)return false;
   // EA chooses an accessible point within the requested room and reach.
   // Try a narrow annulus first, then the full bounded approach area. No
   // target-footprint ignore, wider service range, species change or teleport.
   for(int attempt=0;attempt<2;attempt++){
    if(!PlanLive(body,home,lot,level,generation,target))return false;
    float minimum=attempt==0?distance*.75f:.1f;
    RouteDistancePreference preference=attempt==0?RouteDistancePreference.PreferNearestToRouteOrigin:RouteDistancePreference.NoPreference;
    plan=route.PlanToPointRadialRange(point,minimum,distance,preference,RouteOrientationPreference.TowardsObject,lot.LotId,new int[]{room});
    TraceRoute("ROUTE_APPROACH_PLAN","source="+trace+"; attempt="+(attempt+1)+"; goal="+point+"; minRadius="+minimum+"; maxRadius="+distance+"; room="+room+"; result="+plan,target);
    if(!PlanLive(body,home,lot,level,generation,target))return false;if(plan.Succeeded())return true;
   }return false;
  }
  public bool To(GameObject target,float distance)
  {
   TraceRoute("ROUTE_TARGET_BEGIN","distance="+distance,target);WorkbenchRobotBody robot=Owner as WorkbenchRobotBody;
#if GAME
   if(!WorkbenchRobotSpatial.Refresh(robot))return false;
#endif
   if(robot==null||target==null||target.HasBeenDestroyed||target.LotCurrent!=robot.LotCurrent||target.Level!=robot.Level)return false;
   using(Route route=CreateRoute()){return PlanNear(route,robot,target.PositionOnFloor,target.LotCurrent,target.Level,target.RoomId,distance,target,"ROUTE_PLAN")&&DoRoute(route);}
  }
  public bool ToDock(WorkbenchRobotDock dock)
  {
   TraceRoute("ROUTE_HOME_BEGIN","slot=RoutingSlot_0",dock);WorkbenchRobotBody robot=Owner as WorkbenchRobotBody;
#if GAME
   if(!WorkbenchRobotSpatial.Refresh(robot))return false;
#endif
   if(robot==null||dock==null||dock!=robot.Home||dock.HasBeenDestroyed||dock.LotCurrent!=robot.LotCurrent||dock.Level!=robot.Level){TraceRoute("ROUTE_HOME_REJECTED","reason=body-home-lot-or-level-mismatch",dock);return false;}
   int generation=Bootstrap.Generation;Lot lot=dock.LotCurrent;int level=dock.Level;
   if(!PlanLive(robot,dock,lot,level,generation,dock))return false;
   using(Route route=CreateRoute()){
    var plan=route.PlanToSlot(dock,Slot.RoutingSlot_0);TraceRoute("ROUTE_HOME_PLAN","slotPosition="+dock.GetSlotPosition(Slot.RoutingSlot_0)+"; slotForward="+dock.GetForwardOfSlot(Slot.RoutingSlot_0)+"; result="+plan,dock);
    if(!PlanLive(robot,dock,lot,level,generation,dock))return false;
    if(!plan.Succeeded()&&DoorRouting(robot)){route.SetOption(Route.RouteOption.CreateSubPaths,true);plan=route.PlanToSlot(dock,Slot.RoutingSlot_0);TraceRoute("ROUTE_DOOR_HOME_PLAN","result="+plan,dock);}
    // Docking remains an exact slot plan; a nearby point cannot substitute it.
    return PlanLive(robot,dock,lot,level,generation,dock)&&plan.Succeeded()&&DoRoute(route);
   }
  }
  public bool ToPoint(Vector3 point,Lot lot,int level,int room,float distance)
  {
   WorkbenchRobotBody robot=Owner as WorkbenchRobotBody;
#if GAME
   if(!WorkbenchRobotSpatial.Refresh(robot))return false;
#endif
   if(robot==null||lot==null||robot.LotCurrent!=lot||robot.Level!=level)return false;point=World.SnapToFloor(point);
   using(Route route=CreateRoute()){return PlanNear(route,robot,point,lot,level,room,distance,null,"ROUTE_POINT_PLAN")&&DoRoute(route);}
  }
  public override bool DoRoute(Route route)
  {
   TraceRoute("ROUTE_FOLLOW_BEGIN","plan="+route.PlanResult,null);WorkbenchRobotBody robot=Owner as WorkbenchRobotBody;if(Active!=null||robot==null||robot.HasBeenDestroyed||robot.Home==null||robot.Parent!=null||!route.PlanResult.Succeeded()){TraceRoute("ROUTE_FOLLOW_REJECTED","reason=active-body-home-parent-or-plan",null);return false;}
   // Native RoutingComponent succeeds when a successful plan emits no
   // actions (already at its destination). Do not force a follower to start.
   if(route.GetNumPaths()==0){TraceRoute("ROUTE_ALREADY_AT_GOAL","paths=0",null);return true;}
   // Utility robots cannot use stairs, lifts, transport or leave their lot.
   // The native planner may emit a portal even on the same destination floor.
   bool split=route.GetOption(Route.RouteOption.CreateSubPaths);uint count=route.GetNumPaths();
   for(uint i=0;i<count;i++){PathData path=route.GetPathData(i);if(path.PathType==PathType.SimPath)continue;Door door=GameObject.GetObject(path.ObjectId)as Door;if((path.PathType!=PathType.PortalPath&&(!split||path.PathType!=PathType.PortalTraversalPath))||!DoorAllowed(robot,door)){TraceRoute("ROUTE_PATH_REJECTED","index="+i+"; pathType="+path.PathType+"; object="+path.ObjectId+"; doorMissing="+(door==null)+"; doorLocked="+(door!=null&&door.IsLocked),door);return false;}}
   // EA's BasicFollowRouteAction follows the current path but does not pop it.
   // Its Sim-only portal actions cannot own a GameObject. Consume each planned
   // segment here, with a route-local door lease and the original steering.
   DoorPass pass=new DoorPass(robot);try{
    for(uint i=0;i<count;i++){
     PathData path=route.GetPathData(0);Door door=path.PathType==PathType.SimPath?null:GameObject.GetObject(path.ObjectId)as Door;
     if(!pass.Valid||path.PathType!=PathType.SimPath&&(door==null||!pass.Open(door,path.PortalStartPos))){TraceRoute("ROUTE_DOOR_REJECTED","index="+i,door);return false;}
     if(door!=null)route.AddObjectToIgnoreForRoute(door.ObjectId); // native GetPathThroughLane ignores only this door's footprint
     RobotFollow action=new RobotFollow(robot,route,pass);Active=action;mRouteActions.Add(action);
     try{RouteAction.ActionResult result=action.PerformAction();TraceRoute("ROUTE_FOLLOW_END","index="+i+"; split="+split+"; pathType="+path.PathType+"; actionResult="+result+"; killType="+action.RouteKillType,null);if(result!=RouteAction.ActionResult.Continue||action.RouteKillType!=FollowRouteAction.KillType.Success)return false;}
     finally{if(Active==action)Active=null;mRouteActions.Remove(action);if(door!=null)route.RemoveObjectToIgnoreForRoute(door.ObjectId);}
     if(!split)return true;if(path.PathType==PathType.PortalTraversalPath)pass.Close();route.PopPath();
    }return true;
   }finally{pass.Close();}
  }
  private static bool DoorAllowed(WorkbenchRobotBody body,Door door){return door!=null&&!door.HasBeenDestroyed&&!door.IsLocked&&door.LotCurrent==body.LotCurrent&&door.Level==body.Level;}
  private sealed class DoorPass
  {
   private sealed class Hold{public Door Door;public Door.tSide Side;public uint Lane;}
   private static readonly Dictionary<Door,DoorPass> Owners=new Dictionary<Door,DoorPass>();
   private readonly WorkbenchRobotBody Body;private readonly int Generation=Bootstrap.Generation,Level;private readonly Lot Lot;private readonly List<Hold> Held=new List<Hold>();
   public DoorPass(WorkbenchRobotBody body){Body=body;Lot=body.LotCurrent;Level=body.Level;}
   public bool Valid{get{if(Generation!=Bootstrap.Generation||!Bootstrap.Ready||ModRemoval.InProgress||!GameStates.IsLiveState||Body.HasBeenDestroyed||Body.LotCurrent!=Lot||Body.Level!=Level)return false;foreach(Hold h in Held)if(!DoorAllowed(Body,h.Door))return false;return true;}}
   public bool Open(Door door,Vector3 approach)
   {
    if(!DoorAllowed(Body,door))return false;foreach(Hold h in Held)if(h.Door==door)return true;
    DoorPass owner;if(Owners.TryGetValue(door,out owner)&&owner!=this)return false;
    Door.tSide side;if(!door.GetSideOfDoorInRoom(World.GetRoomId(Body.Position),out side))return false;
    List<Slot> slots=door.GetRoutingSlotsOnSide(side);if(slots==null||slots.Count==0)return false;uint lane=0;float best=float.MaxValue;
    for(int i=0;i<slots.Count;i++){float distance=(door.GetPositionOfSlot(slots[i])-approach).LengthSqr();if(distance<best){best=distance;lane=(uint)i;}}
    Owners[door]=this;Held.Add(new Hold{Door=door,Side=side,Lane=lane});if(!door.Open(lane,side))return false;return Valid;
   }
   public void Close(){foreach(Hold h in Held){DoorPass owner;if(Owners.TryGetValue(h.Door,out owner)&&owner==this){Owners.Remove(h.Door);if(!h.Door.HasBeenDestroyed)h.Door.Close(h.Lane,h.Side);}}Held.Clear();}
  }
  public void Cancel(){TraceRoute("ROUTE_CANCEL","active="+(Active!=null),null);RobotFollow current=Active;if(current!=null)current.Kill(FollowRouteAction.KillType.Cancel,StopMode.kStop_Hard);}
  private sealed class RobotFollow:BasicFollowRouteAction
  {
   private readonly int Generation=Bootstrap.Generation;private AlarmHandle Guard=AlarmHandle.kInvalidHandle;private double Deadline;private readonly DoorPass Pass;
   public RobotFollow(GameObject owner,Route route,DoorPass pass):base(owner,route){Pass=pass;}
   public bool Live{get{WorkbenchRobotBody body=RoutingObject as WorkbenchRobotBody;return Generation==Bootstrap.Generation&&Bootstrap.Ready&&!ModRemoval.InProgress&&GameStates.IsLiveState&&Pass.Valid&&body!=null&&!body.HasBeenDestroyed&&body.Parent==null&&WorkbenchRobotWorker.Available(body.Home)&&(body.Home.Powered||body.Returning);}}
   protected override void CreateAdaptors()
   {mScriptAdaptor=new RobotScript();mScriptAdaptor.Init(this,RoutingObject,mRoute);mSteeringAdaptor=new RobotSteering();mSteeringAdaptor.Init(this,RoutingObject,mRoute);mPathAdaptor=new PathAdaptor();mPathAdaptor.Init(this,RoutingObject,mRoute);}
   public override FollowRouteAction Clone(){return new RobotFollow(RoutingObject,mRoute,Pass);}
   public override RouteAction.ActionResult PerformAction()
   {
    Deadline=Bootstrap.Now+30;Guard=AlarmManager.Global.AddAlarmRepeating(.5f,TimeUnit.Minutes,Check,.5f,TimeUnit.Minutes,"OFB robot route guard",AlarmType.NeverPersisted,null);
    try{return Live?base.PerformAction():RouteAction.ActionResult.Terminate;}
    finally{if(Guard!=AlarmHandle.kInvalidHandle&&AlarmManager.Global!=null)AlarmManager.Global.RemoveAlarm(Guard);Guard=AlarmHandle.kInvalidHandle;}
   }
   private void Check(){
#if GAME
    if(OFBDebug.Enabled){WorkbenchRobotBody body=RoutingObject as WorkbenchRobotBody;
    WorkbenchRobotDiagnostics.State(body==null?null:body.Home,"ROUTE_WATCHDOG","live="+Live+"; deadline="+Deadline+"; position="+RoutingObject.Position+"; "+WorkbenchSentryHover.Diagnostic(body)+"; "+WorkbenchMunchieHover.Diagnostic(body));
    if(!Live||Bootstrap.Now>=Deadline)WorkbenchRobotDiagnostics.Event(body==null?null:body.Home,"ROUTE_WATCHDOG_CANCEL","reason="+(!Live?"context-invalid":"deadline"));}
#endif
    if(!Live||Bootstrap.Now>=Deadline)Kill(FollowRouteAction.KillType.Cancel,StopMode.kStop_Hard);
   }
   public void OpenDoor(RouteEvent ev)
   {
    Door door=GameObject.GetObject(ev.ObjectID)as Door;if(!Pass.Open(door,RoutingObject.Position))Kill(FollowRouteAction.KillType.RouteFail,StopMode.kStop_Hard);
   }
   public void CloseDoors(){Pass.Close();}
  }
  private sealed class RobotScript:ScriptAdaptor
  {protected override bool OnAboutToStartFollowingRoute(Route route){return ((RobotFollow)mRouteAction).Live;}public override Sim GetAssociatedSim(FollowRouteAction route){return null;}}
  private sealed class RobotSteering:SteeringAdaptor
  {
   // Zero-AGS "walk" is the vehicle profile and has no pedestrian variant.
   // The native walker translates the object; its private SACS still animates
   // the original TS2 robot joints. No Sim is created or occult flag added.
   public override RouteAnimationSpec CreateRouteAnimationSpec(Route route){return WalkSpec();}
   public override bool RouteStart(RouteStartFlags flags)
   {
    bool result=base.RouteStart(flags);
#if GAME
    WorkbenchRobotBody body=mRouteContext.RoutingObject as WorkbenchRobotBody;
    WorkbenchRobotDiagnostics.Event(body==null?null:body.Home,"ROUTE_NATIVE_START","started="+result+"; task="+Simulator.CurrentTask+"; bodyTask="+(body==null?"none":body.ObjectId.ToString())+"; style=Walk; age="+mRouteContext.RouteAnimSpec.mAge+"; gender="+mRouteContext.RouteAnimSpec.mGender+"; species="+mRouteContext.RouteAnimSpec.mSpecies+"; flags="+flags+"; "+WorkbenchSentryHover.Diagnostic(body)+"; "+WorkbenchMunchieHover.Diagnostic(body));
#endif
    return result;
   }
   protected override void HandleEventApproachingPortalObject(RouteContext context,RouteEvent ev){((RobotFollow)mRouteAction).OpenDoor(ev);}
   protected override void HandleEventCompletedPortalObject(RouteContext context,RouteEvent ev){((RobotFollow)mRouteAction).CloseDoors();}
  }
 }
}
