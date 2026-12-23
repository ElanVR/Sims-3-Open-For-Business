// Production routing/access code; native planner/animation follower are boundaries.
using System;using System.Collections.Generic;using Elanvr.OpenForBusiness;using Sims3.Gameplay.Actors;using Sims3.Gameplay.Abstracts;using Sims3.Gameplay.Objects.ElanvrBusiness;using Sims3.Gameplay.Routing;using Sims3.SimIFace;
namespace Sims3.Gameplay{public static class GameStates{public static bool IsLiveState=true;}}
namespace Sims3.Gameplay.Utilities{}
namespace Sims3.SimIFace.CAS{[Flags]public enum CASAgeGenderFlags:uint{Adult=32,Male=4096,Human=256}}
namespace Sims3.SimIFace{public class PersistableAttribute:Attribute{public PersistableAttribute(){}public PersistableAttribute(bool p){}}
 public static class World{public static int Snaps,Room;public static int GetRoomId(Vector3 p){return Room;}public static Vector3 SnapToFloor(Vector3 p){Snaps++;p.y=0;return p;}}
 public struct Vector3{public float x,y,z;public Vector3(float a,float b,float c){x=a;y=b;z=c;}public static Vector3 operator-(Vector3 a,Vector3 b){return new Vector3(a.x-b.x,a.y-b.y,a.z-b.z);}public float LengthSqr(){return x*x+y*y+z*z;}}
 public enum Slot{RoutingSlot_0,Door1}public enum RouteOrientationPreference{TowardsObject}public enum RouteStartFlags{None}public enum StopMode{kStop_Hard}public enum TimeUnit{Minutes}public enum AlarmType{NeverPersisted}public enum PathType{SimPath,PortalPath,PortalTraversalPath}
 public struct AlarmHandle{public static AlarmHandle kInvalidHandle=new AlarmHandle();public static bool operator==(AlarmHandle a,AlarmHandle b){return true;}public static bool operator!=(AlarmHandle a,AlarmHandle b){return false;}public override bool Equals(object o){return true;}public override int GetHashCode(){return 0;}}
 public class RouteEvent{public ulong ObjectID;}public struct RouteAnimationSpec{public string Name;public uint mAge,mGender,mSpecies;public RouteAnimationSpec(string n){Name=n;mAge=mGender=mSpecies=0;}public RouteAnimationSpec(string n,uint a,uint g,uint s){Name=n;mAge=a;mGender=g;mSpecies=s;}}
 public struct PlanResult{public bool Good;public bool Succeeded(){return Good;}}
 public struct PathData{public PathType PathType;public ulong ObjectId;public Vector3 PortalStartPos;}
 public class Route:IDisposable{
  public enum RouteOption{CreateSubPaths,PassThroughWalls,PassThroughObjects,RouteAsGhost,DisableAvoidance,BlockedByPeople,BlockedByDynamicFootprints,ConstrainGoalsToSingleLevel,DisallowGoalsOnRoads}
  public Vector3 Goal;public bool DoRouteFail,ReplanAllowed;public PlanResult PlanResult=new PlanResult{Good=true};public uint AgeFlags;public uint Paths=1;public Dictionary<RouteOption,bool> Options=new Dictionary<RouteOption,bool>();public static Route Last;public static uint NextPaths=1;public static PathData NextPath=new PathData{PathType=PathType.SimPath};public static bool PlanOK=true;public static int Starts;public static bool NativeOK=true;
  public static bool NeedDoor;public static PathData[] NextSequence;public PathData[] Sequence;private uint Index;public static Action<int,Route> Hook;public static int Pops;public List<ulong> Ignores=new List<ulong>();
  public bool GetOption(RouteOption n){bool v;return Options.TryGetValue(n,out v)&&v;}
  public void AddObjectToIgnoreForRoute(ulong id){Ignores.Add(id);}public void RemoveObjectToIgnoreForRoute(ulong id){Ignores.Remove(id);}public void PopPath(){Index++;Paths--;Pops++;}

  public static Route Create(object proxy,uint flags){return Last=new Route{AgeFlags=flags,Sequence=NextSequence,Paths=NextSequence==null?NextPaths:(uint)NextSequence.Length,PlanResult=new PlanResult{Good=PlanOK}};}
  public void SetOption(RouteOption n,bool v){Options[n]=v;}public PlanResult PlanToPointRadius(Vector3 p,float d,RouteOrientationPreference o,ulong l,int[] rooms){Goal=p;return Plan();}public PlanResult PlanToSlot(object d,Slot s){return Plan();}public PlanResult Plan(){PlanResult=new PlanResult{Good=PlanOK&&(!NeedDoor||GetOption(RouteOption.CreateSubPaths))};return PlanResult;}public uint GetNumPaths(){return Paths;}public PathData GetPathData(uint i){return Sequence==null?NextPath:Sequence[Index+i];}public void Dispose(){}
  public bool Start(RouteAnimationSpec s){Starts++;if(Hook!=null)Hook(Starts,this);return Paths>0&&NativeOK&&AgeFlags==4384&&s.Name=="Walk"&&s.mAge==32&&s.mGender==4096&&s.mSpecies==256;}
 }
}
namespace Sims3.Gameplay.Core{public class Lot{public ulong LotId=1;}public class AlarmManager{public static AlarmManager Global=new AlarmManager();public AlarmHandle AddAlarmRepeating(float n,TimeUnit u,Action a,float b,TimeUnit v,string s,AlarmType t,object owner){return new AlarmHandle();}public void RemoveAlarm(AlarmHandle a){}}}
namespace Sims3.Gameplay.Abstracts{public class GameObject{
 public ulong ObjectId;public virtual Vector3 GetPositionOfSlot(Slot s){return new Vector3((int)s,0,0);}public bool HasBeenDestroyed,InUse;public object Parent,Proxy=new object();public Sims3.Gameplay.Core.Lot LotCurrent;public int Level,RoomId;public Vector3 Position,PositionOnFloor;public Sims3.Gameplay.ObjectComponents.RoutingComponent RoutingComponent;
 public static Dictionary<ulong,GameObject> All=new Dictionary<ulong,GameObject>();public static GameObject GetObject(ulong id){GameObject o;return All.TryGetValue(id,out o)?o:null;}
}}
namespace Sims3.Gameplay.Actors{public class Sim:GameObject{
 public bool SlotOK=true,RadiusOK=true,FaceOK=true;public int SlotCalls,RadiusCalls,FaceCalls;public Action DuringRoute;
 public bool RouteToSlotAndCheckInUse(object s,Slot n){SlotCalls++;return SlotOK;}
 public bool RouteToObjectRadialRange(object s,int min,int max){RadiusCalls++;if(min!=1||max!=2)throw new Exception("FAIL: collect reach range");if(DuringRoute!=null)DuringRoute();return RadiusOK;}
 public bool RouteTurnToFace(Vector3 p){FaceCalls++;return FaceOK;}
}}
namespace Sims3.Gameplay.Objects.ElanvrBusiness{public class WorkbenchRobotDock:GameObject{public int RecipeId;public bool Powered=true;public Vector3 GetSlotPosition(Slot n){return Position;}public Vector3 GetForwardOfSlot(Slot n){return Position;}}public class WorkbenchRobotBody:GameObject{public WorkbenchRobotDock Home;public bool Returning;}public class OFBWorkbench:GameObject{}}
namespace Sims3.Gameplay.Actors{public class Door:GameObject{public enum tSide{A}public bool IsLocked,SideOK=true,OpenOK=true;public int Opens,Closes,Balance;public uint Lane;public int RequiredRoom=-1;public Action OpenHook;
 public List<Slot> GetRoutingSlotsOnSide(tSide s){return new List<Slot>{Slot.RoutingSlot_0,Slot.Door1};}
 public bool GetSideOfDoorInRoom(int room,out tSide s){s=tSide.A;return SideOK&&(RequiredRoom<0||room==RequiredRoom);}public bool Open(uint i,tSide s){Opens++;Balance++;Lane=i;if(OpenHook!=null)OpenHook();return OpenOK;}public void Close(uint i,tSide s){Closes++;Balance--;}}}
namespace Sims3.Gameplay.ObjectComponents{public class RoutingComponent{public GameObject Owner;protected List<RouteAction> mRouteActions=new List<RouteAction>();public RoutingComponent(){}public RoutingComponent(GameObject o){Owner=o;}public virtual Route CreateRoute(){return null;}public virtual bool DoRoute(Route r){return false;}}}
namespace Sims3.Gameplay.Routing{
 public class RouteContext{public GameObject RoutingObject;public RouteAnimationSpec RouteAnimSpec;}
 public class RouteAction{public enum ActionResult{Continue,Terminate}}
 public class FollowRouteAction:RouteAction{public enum KillType{None,Success,RouteFail,Cancel}public GameObject RoutingObject;protected Route mRoute;protected ScriptAdaptor mScriptAdaptor;protected SteeringAdaptor mSteeringAdaptor;protected PathAdaptor mPathAdaptor;public KillType RouteKillType;
  public FollowRouteAction(){}public FollowRouteAction(GameObject o,Route r){RoutingObject=o;mRoute=r;}
  protected virtual void CreateAdaptors(){}public virtual FollowRouteAction Clone(){return null;}public virtual ActionResult PerformAction(){CreateAdaptors();if(!mScriptAdaptor.Allow(mRoute)||!mSteeringAdaptor.RouteStart(RouteStartFlags.None)){RouteKillType=KillType.RouteFail;return ActionResult.Terminate;}if(RouteKillType!=KillType.None)return ActionResult.Terminate;RouteKillType=KillType.Success;return ActionResult.Continue;}
  public void Kill(KillType k,StopMode m){RouteKillType=k;}
 }
 public class BasicFollowRouteAction:FollowRouteAction{public BasicFollowRouteAction(GameObject o,Route r):base(o,r){}}
 public abstract class ScriptAdaptor{protected FollowRouteAction mRouteAction;public void Init(FollowRouteAction a,GameObject o,Route r){mRouteAction=a;}protected abstract bool OnAboutToStartFollowingRoute(Route r);public bool Allow(Route r){return OnAboutToStartFollowingRoute(r);}public abstract Sim GetAssociatedSim(FollowRouteAction a);}
 public class PathAdaptor{public void Init(FollowRouteAction a,GameObject o,Route r){}}
 public abstract class SteeringAdaptor{protected FollowRouteAction mRouteAction;protected RouteContext mRouteContext;private Route Route;public void Init(FollowRouteAction a,GameObject o,Route r){mRouteAction=a;Route=r;mRouteContext=new RouteContext{RoutingObject=o,RouteAnimSpec=CreateRouteAnimationSpec(r)};}public abstract RouteAnimationSpec CreateRouteAnimationSpec(Route r);public virtual bool RouteStart(RouteStartFlags f){return Route.Start(mRouteContext.RouteAnimSpec);}protected virtual void HandleEventApproachingPortalObject(RouteContext c,RouteEvent e){}protected virtual void HandleEventCompletedPortalObject(RouteContext c,RouteEvent e){}}
}
namespace Elanvr.OpenForBusiness{public static class Bootstrap{public static int Generation=1;public static bool Ready=true;public static double Now;}public static class ModRemoval{public static bool InProgress;}public static class WorkbenchRobotWorker{public static bool Available(WorkbenchRobotDock d){return d!=null&&!d.HasBeenDestroyed&&d.Parent==null;}}}
class WorkshopRoutes{
 static int Checks;static void Check(bool b,string s){Checks++;if(!b)throw new Exception("FAIL: "+s);}
 static void Main(){
  foreach(int recipe in new[]{14,15,16,17}){
   var lot=new Sims3.Gameplay.Core.Lot();var dock=new WorkbenchRobotDock{RecipeId=recipe,LotCurrent=lot};var body=new WorkbenchRobotBody{Home=dock,LotCurrent=lot};var route=new WorkbenchRobotRouting(body);body.RoutingComponent=route;var target=new GameObject{LotCurrent=lot};
   Route.Starts=0;Route.NextPaths=1;Route.NativeOK=Route.PlanOK=true;Route.NextPath=new PathData{PathType=PathType.SimPath};
   Check(route.To(target,1.2f),"normal task reaches native follower: "+recipe);Check(Route.Starts==1&&Route.Last.AgeFlags==4384,"native profile selected");
   Check(!Route.Last.Options[Route.RouteOption.PassThroughWalls]&&!Route.Last.Options[Route.RouteOption.RouteAsGhost]&&!Route.Last.Options[Route.RouteOption.DisableAvoidance]&&Route.Last.Options[Route.RouteOption.BlockedByPeople],"preserve collision/avoidance");
   Check(!Route.Last.Options[Route.RouteOption.CreateSubPaths],"preserve the full-path mode confirmed in 0.35.16");
   Check(route.ToPoint(new Vector3(4,1,8),lot,0,0,1.25f)&&Route.Last.Goal.y==0&&World.Snaps>0,"surface-height goal projected to walking floor");
   int before=Route.Starts;Route.NextPaths=0;Check(route.ToDock(dock)&&Route.Starts==before,"successful empty route needs no follower");
   Route.NextPaths=1;Route.PlanOK=false;Check(!route.To(target,1.2f),"failed plan cannot move");Route.PlanOK=true;
   Route.NativeOK=false;Check(!route.ToDock(dock),"native failure propagates");Route.NativeOK=true;
   Route.NextPath=new PathData{PathType=PathType.PortalTraversalPath};Check(!route.ToDock(dock),"stairs/unsupported portal rejected");
   Route.NextPath=new PathData{PathType=PathType.PortalPath,ObjectId=99};GameObject.All[99]=new Door{IsLocked=true,LotCurrent=lot};Check(!route.ToDock(dock),"locked door rejected");
   ((Door)GameObject.All[99]).IsLocked=false;Check(route.ToDock(dock),"unlocked door route allowed");
   body.Parent=dock;Check(!route.ToDock(dock),"cannot follow while parented");body.Parent=null;
   target.Level=1;Check(!route.To(target,1.2f),"cannot change floor");
  }
  // A native plan through a door consists of approach, traversal, then destination.
  foreach(int recipe in new[]{14,15}){
   var lot=new Sims3.Gameplay.Core.Lot();var dock=new WorkbenchRobotDock{RecipeId=recipe,LotCurrent=lot};var body=new WorkbenchRobotBody{Home=dock,LotCurrent=lot};var router=new WorkbenchRobotRouting(body);body.RoutingComponent=router;
   var door=new Door{ObjectId=77,LotCurrent=lot};GameObject.All[77]=door;
   Route.NextSequence=new[]{new PathData{PathType=PathType.PortalPath,ObjectId=77,PortalStartPos=new Vector3(1,0,0)},new PathData{PathType=PathType.PortalTraversalPath,ObjectId=77,PortalStartPos=new Vector3(1,0,0)},new PathData{PathType=PathType.SimPath}};
   Route.NeedDoor=true;Route.Starts=Route.Pops=0;Route.Hook=delegate(int n,Route r){if(n<3)Check(door.Balance==1&&r.Ignores.Contains(77),"only crossing door held and footprint locally ignored");else Check(door.Balance==0&&!r.Ignores.Contains(77),"door released after traversal");};
   Check(router.ToPoint(new Vector3(5,0,5),lot,0,2,1.2f),"failed direct puddle path falls back through door");Check(Route.Starts==3&&Route.Pops==3&&door.Opens==1&&door.Closes==1&&door.Lane==1,"consume all segments once and open correct double-door leaf");Check(Route.Last.Ignores.Count==0,"route-local ignores cleaned");
   Route.Hook=null;Route.Starts=0;Check(router.To(new GameObject{LotCurrent=lot},1.2f)&&Route.Starts==3,"plate or plant fallback uses same door executor");
   Route.Starts=0;Check(router.ToDock(dock)&&Route.Starts==3,"return to base also traverses door");
   door.IsLocked=true;Route.Starts=0;Check(!router.ToDock(dock)&&Route.Starts==0&&door.Balance==0,"locked door rejected before any movement");door.IsLocked=false;
   door.Level=1;Check(!router.ToDock(dock),"door on other floor denied");door.Level=0;door.LotCurrent=new Sims3.Gameplay.Core.Lot();Check(!router.ToDock(dock),"foreign door denied");door.LotCurrent=lot;
   Route.Starts=0;Route.Hook=delegate(int n,Route r){if(n==1)door.IsLocked=true;};Check(!router.ToDock(dock)&&door.Balance==0&&Route.Starts==1,"door locked during yield stops and releases lease");door.IsLocked=false;
   Route.Starts=0;Route.Hook=delegate(int n,Route r){if(n==1)router.Cancel();};Check(!router.ToDock(dock)&&door.Balance==0&&Route.Last.Ignores.Count==0,"cancel during crossing restores door and footprint");
   Route.Hook=null;door.OpenHook=delegate{Bootstrap.Generation++;};Check(!router.ToDock(dock)&&door.Balance==0,"world changes while opening cannot run old route");door.OpenHook=null;
   Route.Starts=0;Route.Hook=delegate(int n,Route r){if(n==1){door.HasBeenDestroyed=true;GameObject.All.Remove(77);}};Check(!router.ToDock(dock)&&Route.Starts==1,"door destroyed between segments fails closed");door.HasBeenDestroyed=false;GameObject.All[77]=door;door.Balance=0;
   Route.Hook=null;door.RequiredRoom=5;World.Room=5;Check(router.ToDock(dock),"door side uses current world room rather than inherited stale room");door.RequiredRoom=-1;World.Room=0;
   Route.NextSequence=new[]{new PathData{PathType=PathType.SimPath},new PathData{PathType=PathType.PortalPath,ObjectId=77},new PathData{PathType=PathType.PortalTraversalPath,ObjectId=77},new PathData{PathType=PathType.SimPath}};Route.Starts=Route.Pops=0;
   Route.Hook=delegate(int n,Route r){Check(door.Balance==((n==2||n==3)?1:0),"door opens only for portal segments of multi-room path");};Check(router.ToDock(dock)&&Route.Starts==4&&Route.Pops==4,"ordinary approach and departure segments preserved around door");
   Route.Hook=null;door.SideOK=false;Check(!router.ToDock(dock),"wrong side or stale room does not force entry");door.SideOK=true;
   Route.NextSequence=new[]{new PathData{PathType=PathType.PortalTraversalPath,ObjectId=404}};Check(!router.ToDock(dock),"stairs and non-door portals not consumed");
   Route.NextSequence=null;Route.NeedDoor=false;Route.NextPath=new PathData{PathType=PathType.SimPath};
  }
  foreach(int recipe in new[]{16,17}){var lot=new Sims3.Gameplay.Core.Lot();var dock=new WorkbenchRobotDock{RecipeId=recipe,LotCurrent=lot};var body=new WorkbenchRobotBody{Home=dock,LotCurrent=lot};var router=new WorkbenchRobotRouting(body);Route.NeedDoor=true;Check(!router.ToDock(dock)&&!Route.Last.GetOption(Route.RouteOption.CreateSubPaths),"flying robot planner unchanged");Route.NeedDoor=false;}
  var sim=new Sim();var bench=new OFBWorkbench();Check(WorkbenchAccess.Route(sim,bench,false)&&sim.SlotCalls==1&&sim.RadiusCalls==0,"craft retains work slot");
  sim.SlotOK=false;Check(WorkbenchAccess.Route(sim,bench,true)&&sim.RadiusCalls==1&&sim.FaceCalls==1,"collect succeeds without work slot");
  bench.InUse=true;int count=sim.RadiusCalls;Check(!WorkbenchAccess.Route(sim,bench,true)&&sim.RadiusCalls==count,"occupied bench blocks collecting");bench.InUse=false;
  sim.DuringRoute=delegate{bench.InUse=true;};Check(!WorkbenchAccess.Route(sim,bench,true),"occupied during route rejected");bench.InUse=false;sim.DuringRoute=null;
  sim.RadiusOK=false;Check(!WorkbenchAccess.Route(sim,bench,true),"unreachable bench cannot transfer product");sim.RadiusOK=true;sim.FaceOK=false;Check(!WorkbenchAccess.Route(sim,bench,true),"failed turn rejects collection");
  Check(!WorkbenchAccess.Route(null,bench,true)&&!WorkbenchAccess.Route(sim,null,true),"null context rejects safely");bench.HasBeenDestroyed=true;Check(!WorkbenchAccess.Route(sim,bench,true),"destroyed bench rejects");
  Check(!WorkbenchToyRules.CanSpin(false,false)&&WorkbenchToyRules.CanSpin(true,false)&&WorkbenchToyRules.CanSpin(false,true),"original toddler/child restriction retained");
  Console.WriteLine("PASS: "+Checks+" actual route/access/age checks; native planner/follower/animation boundaries simulated");
 }
}
