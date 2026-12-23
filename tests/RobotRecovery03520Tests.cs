using System;using System.Collections.Generic;using Elanvr.OpenForBusiness;using Sims3.Gameplay.Abstracts;using Sims3.Gameplay.Core;using Sims3.Gameplay.Objects.ElanvrBusiness;using Sims3.SimIFace;
namespace Sims3.SimIFace{
 public struct ObjectGuid{public ulong Id;public ObjectGuid(ulong id){Id=id;}}
 public struct ResourceKey{public ulong InstanceId;public uint Type,Group;public ResourceKey(ulong i,uint t,uint g){InstanceId=i;Type=t;Group=g;}}
 public struct Vector3{public float x,y,z;public Vector3(float a,float b,float c){x=a;y=b;z=c;}}
 public struct LotLocation{public int mRoom,mLevel;}
 public enum HiddenFlags{Nothing,Model,Everything}
 public static class World{public static ulong GetLotLocation(Vector3 point,ref LotLocation loc){Native.Lookups++;loc.mRoom=Native.Room;loc.mLevel=Native.Level;return Native.PhysicalLot;}}
 public static class AnimationUtil{public static bool SetRig(GameObject body,ResourceKey rig){Native.Rigs++;Native.LastRig=rig;return Native.RigOK;}}
 public interface ISlots{ulong[] GetChildren(ObjectGuid id,uint bone);}
 public class FakeSlots:ISlots{public ulong[] GetChildren(ObjectGuid id,uint bone){if(bone!=4272843137U)throw new Exception("wrong retirement anchor");return Native.Children.ToArray();}}
}
namespace Sims3.Gameplay.Interfaces{public interface IGameObject{}}
namespace Sims3.Gameplay.Abstracts{
 public class GameObject:Sims3.Gameplay.Interfaces.IGameObject{
  public static ulong Next=10;public ObjectGuid ObjectId;public ResourceKey Key;public bool HasBeenDestroyed,InWorld=true,InInventory,IsOnHandTool;public GameObject Parent;public Lot InternalLotCurrent;public Lot LotCurrent{get{return Parent==null?InternalLotCurrent:Parent.LotCurrent;}}public int RoomId,Level;public HiddenFlags Hidden;public Vector3 Position,Forward;public int Pre,Post,Moves,LotChanges,VisibilityResets;public Action UnparentHook,PreHook;
  public GameObject(){ObjectId=new ObjectGuid(++Next);Native.Objects[ObjectId.Id]=this;}
  public static GameObject GetObject(ObjectGuid id){GameObject obj;return Native.Objects.TryGetValue(id.Id,out obj)?obj:null;}public ResourceKey GetResourceKey(){return Key;}
  public void DoPreLeavingValidSpatialConfiguration(){Pre++;if(PreHook!=null)PreHook();}public void DoPostReachingValidSpatialConfiguration(){Post++;}
  public bool UnParent(){Parent=null;if(UnparentHook!=null)UnparentHook();return true;}public void SetPosition(Vector3 point){Moves++;Position=point;}public void SetForward(Vector3 forward){Forward=forward;}
  public void SetHiddenFlags(HiddenFlags flags){Hidden=flags;}public void ResetParentVisibilityFlags(){VisibilityResets++;}public void Destroy(){HasBeenDestroyed=true;}
  public void InternalOnSetRoomAndLevel(int room,int level,int oldRoom,Lot oldLot){RoomId=room;Level=level;}public void LotChanged(Lot old,int level,int room){LotChanges++;}
 }
}
namespace Sims3.Gameplay.Core{
 public class Lot{public ulong LotId;public bool IsWorldLot;public int Added,Removed;public void RemoveObjectFromLot(ObjectGuid id,bool destroyed){Removed++;GameObject.GetObject(id).InternalLotCurrent=Native.WorldLot;}public void AddObjectToLot(ref Sims3.Gameplay.Interfaces.IGameObject obj,ObjectGuid id){Added++;((GameObject)obj).InternalLotCurrent=this;}}
 public static class LotManager{public static event Action EnteringBuildBuyMode,ExitingBuildBuyMode;public static void Enter(){if(EnteringBuildBuyMode!=null)EnteringBuildBuyMode();}public static void Exit(){if(ExitingBuildBuyMode!=null)ExitingBuildBuyMode();}public static int EnterHandlers{get{return EnteringBuildBuyMode==null?0:EnteringBuildBuyMode.GetInvocationList().Length;}}public static int ExitHandlers{get{return ExitingBuildBuyMode==null?0:ExitingBuildBuyMode.GetInvocationList().Length;}}}
}
namespace Sims3.Gameplay{
 public static class GameStates{public static bool IsLiveState=true;}
 public static class Queries{public static T[] GetObjects<T>(){var result=new List<T>();foreach(var d in Native.Docks)if(d is T)result.Add((T)(object)d);foreach(var d in Native.Props)if(d is T)result.Add((T)(object)d);return result.ToArray();}}
}
namespace Sims3.Gameplay.Objects.ElanvrBusiness{
 public class WorkbenchRobotDock:GameObject{public bool FoodTripAway;public WorkbenchRobotBody Robot;public bool InProgress;public int RecipeId=16;}
 public class WorkbenchRobotBody:GameObject{public WorkbenchRobotDock Home;}
 public class BusinessAnimationProp:GameObject{}
}
namespace Elanvr.OpenForBusiness{public static class WorkbenchMunchieTrip{public static bool IsActive(WorkbenchRobotDock d){return false;}public static bool Recover(WorkbenchRobotDock d){return true;}public static bool TryExpected(WorkbenchRobotBody b,out Lot l,out int level){l=null;level=0;return false;}}
 public static class Bootstrap{public static int Generation=1;public static bool Ready=true;public static Queue<Action> Pending=new Queue<Action>();public static void Defer(Action a){Pending.Enqueue(a);}public static void Drain(){while(Pending.Count!=0)Pending.Dequeue()();}}
 public static class ModRemoval{public static bool InProgress;}
 public static class WorkbenchRobots{public static bool EnsureBody(WorkbenchRobotDock dock){Native.Ensures++;dock.Robot=new WorkbenchRobotBody{Home=dock,Parent=dock};return true;}public static void Suspend(GameObject dock){Native.Suspends++;}}
 public static class WorkbenchRobotWorker{public static void Bind(WorkbenchRobotDock dock){Native.Binds++;}}
 public static class WorkbenchRobotDiagnostics{public static void State(WorkbenchRobotDock d,string n,string v){Native.Events.Add(n);}public static void Event(WorkbenchRobotDock d,string n,string v){Native.Events.Add(n);}}
}
public static class Native{
 public static Lot WorldLot=new Lot{LotId=ulong.MaxValue,IsWorldLot=true},Shop=new Lot{LotId=100};public static ulong PhysicalLot=100;public static int Room=5,Level,Lookups,Suspends,Binds,Rigs,Ensures;public static bool RigOK=true;public static ResourceKey LastRig;public static Dictionary<ulong,GameObject> Objects=new Dictionary<ulong,GameObject>();public static List<WorkbenchRobotDock> Docks=new List<WorkbenchRobotDock>();public static List<BusinessAnimationProp> Props=new List<BusinessAnimationProp>();public static List<ulong> Children=new List<ulong>();public static List<string> Events=new List<string>();
 public static WorkbenchRobotBody Seed(){WorkbenchRobotSpatial.Stop();Bootstrap.Drain();Bootstrap.Ready=true;Bootstrap.Generation++;ModRemoval.InProgress=false;Sims3.Gameplay.GameStates.IsLiveState=true;PhysicalLot=Shop.LotId;Room=5;Level=0;Shop.Added=Shop.Removed=WorldLot.Added=WorldLot.Removed=0;Lookups=Suspends=Binds=Rigs=Ensures=0;RigOK=true;Docks.Clear();Props.Clear();Events.Clear();Children.Clear();var dock=new WorkbenchRobotDock{InternalLotCurrent=Shop};var body=new WorkbenchRobotBody{Home=dock,InternalLotCurrent=WorldLot,Parent=dock,Position=new Vector3(8,0,9)};dock.Robot=body;Docks.Add(dock);return body;}
}
class RobotRecovery03520Tests{
 static int Checks;static void Check(bool v,string why){Checks++;if(!v)throw new Exception("FAIL: "+why);}
 static void Main(){try{Run();Console.WriteLine("PASS: "+Checks+" actual spatial/mode/retired-visual recovery checks; native APIs simulated");}catch(Exception e){Console.Error.WriteLine(e);Environment.ExitCode=1;}}
 static void Run(){AppDomain.CurrentDomain.SetData("Slots",new FakeSlots());
  var b=Native.Seed();Check(b.LotCurrent==Native.Shop&&b.InternalLotCurrent==Native.WorldLot,"reproduce inherited lot concealing stale own world cache");Check(WorkbenchRobotSpatial.Refresh(b),"docked cached membership repaired");Check(b.InternalLotCurrent==Native.Shop&&b.RoomId==5&&b.LotChanges==1,"native lot/room transitions applied");b.UnParent();Check(b.LotCurrent==Native.Shop,"undocking retains correct own membership");Check(b.Moves==0,"cache repair does not teleport");int count=Native.Shop.Added;Check(WorkbenchRobotSpatial.Refresh(b)&&Native.Shop.Added==count&&b.LotChanges==1,"stable membership is idempotent");
  b=Native.Seed();b.UnParent();Check(b.LotCurrent.IsWorldLot,"reproduce trace's undocked world lot");Check(WorkbenchRobotSpatial.Refresh(b)&&b.LotCurrent==Native.Shop,"saved undocked body can recover before route guards");
  b=Native.Seed();Native.PhysicalLot=999;Check(!WorkbenchRobotSpatial.Refresh(b)&&Native.Shop.Added==0&&b.InternalLotCurrent==Native.WorldLot,"physical foreign lot not assigned to home");Native.PhysicalLot=100;Native.Level=1;Check(!WorkbenchRobotSpatial.Refresh(b)&&Native.Shop.Added==0,"cross-floor body rejected without repair");
  b=Native.Seed();b.Home.IsOnHandTool=true;Check(!WorkbenchRobotSpatial.Refresh(b)&&Native.Lookups==0,"held base not initialized or relocated");b.Home.IsOnHandTool=false;b.InInventory=true;Check(!WorkbenchRobotSpatial.Refresh(b)&&Native.Lookups==0,"inventory not registered as world actor");b.InInventory=false;b.Home.Robot=null;Check(!WorkbenchRobotSpatial.Refresh(b)&&Native.Lookups==0,"foreign body ownership rejected");
  b=Native.Seed();Check(WorkbenchRobotSpatial.Move(b,new Vector3(12,0,13),new Vector3(0,0,1),delegate{return true;}),"finite original phase reframe completes");Check(b.Pre==1&&b.Post==1&&b.Parent==null&&b.Moves==1&&b.Position.x==12&&b.Forward.z==1,"balanced spatial transaction around one phase position write");
  b=Native.Seed();bool live=true;b.UnparentHook=delegate{live=false;};Check(!WorkbenchRobotSpatial.Move(b,new Vector3(12,0,13),new Vector3(0,0,1),delegate{return live;}),"cancellation while unparenting");Check(b.Pre==1&&b.Post==1&&b.Moves==0,"cancel balances native transaction without position write");
  b=Native.Seed();b.UnparentHook=delegate{Bootstrap.Generation++;};Check(!WorkbenchRobotSpatial.Move(b,new Vector3(12,0,13),new Vector3(0,0,1),delegate{return true;}),"generation changed while unparenting");Check(b.Moves==0&&b.Post==0,"old world not touched after generation changed");
  b=Native.Seed();WorkbenchRobotSpatial.Start();WorkbenchRobotSpatial.Start();Check(LotManager.EnterHandlers==1&&LotManager.ExitHandlers==1,"one pair of mode subscriptions");LotManager.Enter();Check(Native.Suspends==0,"UI callback only defers cleanup");Sims3.Gameplay.GameStates.IsLiveState=false;Bootstrap.Drain();Check(Native.Suspends==1&&Native.Binds==1,"mode entry cancels/rebinds registered robot");LotManager.Exit();Sims3.Gameplay.GameStates.IsLiveState=true;Bootstrap.Drain();Check(Native.Suspends==2&&Native.Binds==2,"return to Live invalidates stale scene");WorkbenchRobotSpatial.Stop();Check(LotManager.EnterHandlers==0&&LotManager.ExitHandlers==0,"shutdown removes mode subscriptions");
  b=Native.Seed();b.Home.InProgress=true;WorkbenchRobotSpatial.Start();LotManager.Exit();Bootstrap.Drain();Check(Native.Suspends==1&&Native.Binds==0,"unfinished robot not registered for work during mode recovery");WorkbenchRobotSpatial.Stop();
  b=Native.Seed();WorkbenchRobotSpatial.Start();LotManager.Enter();LotManager.Exit();Bootstrap.Drain();Check(Native.Suspends==1&&Native.Binds==1,"rapid mode changes discard stale callback");LotManager.Exit();WorkbenchRobotSpatial.Stop();Bootstrap.Drain();Check(Native.Suspends==1,"shutdown invalidates queued mode cleanup");
  b=Native.Seed();WorkbenchRobotSpatial.Start();LotManager.Exit();Bootstrap.Generation++;Bootstrap.Drain();Check(Native.Suspends==0,"world change invalidates queued mode cleanup");WorkbenchRobotSpatial.Stop();
  foreach(int recipe in new[]{14,15,16,17}){b=Native.Seed();b.Home.RecipeId=recipe;WorkbenchRobotVisuals.Recover(b);Check(b.VisibilityResets==1,"parent visibility cache reset for every robot");Check(Native.Rigs==(recipe>=16?1:0),"only rejected flyer rig override restored");if(recipe>=16)Check(Native.LastRig.InstanceId==(recipe==16?12592106132765383862UL:16650866307438779612UL),"original TS2 object rig restored");}
  b=Native.Seed();var retired=new BusinessAnimationProp{Parent=b,Key=new ResourceKey(14255851276498339886UL,0,0)};var other=new BusinessAnimationProp{Parent=b,Key=new ResourceKey(77,0,0)};var foreign=new BusinessAnimationProp{Parent=b.Home,Key=new ResourceKey(2588402185816919896UL,0,0)};Native.Children.Add(retired.ObjectId.Id);Native.Children.Add(other.ObjectId.Id);Native.Children.Add(foreign.ObjectId.Id);WorkbenchRobotVisuals.Recover(b);Check(retired.HasBeenDestroyed&&retired.Parent==null,"retired private child detached and removed");Check(!other.HasBeenDestroyed&&!foreign.HasBeenDestroyed,"unrelated child and another owner's helper preserved");
  b=Native.Seed();var orphan=new BusinessAnimationProp{Key=new ResourceKey(2588402185816919896UL,0,0)};var ordinary=new BusinessAnimationProp{Key=new ResourceKey(9,0,0)};Native.Props.Add(orphan);Native.Props.Add(ordinary);WorkbenchRobotVisuals.RecoverAll();Check(orphan.HasBeenDestroyed&&!ordinary.HasBeenDestroyed,"startup removes registered retired orphans and preserves ordinary props");
  b=Native.Seed();var fresh=b.Home;fresh.Robot=null;Sims3.Gameplay.GameStates.IsLiveState=false;WorkbenchRobotSpatial.Prepare(fresh);Check(Native.Ensures==0,"no body created outside Live");Sims3.Gameplay.GameStates.IsLiveState=true;WorkbenchRobotSpatial.Prepare(fresh);Check(Native.Ensures==1&&fresh.Robot!=null&&fresh.Robot.Home==fresh,"off base prepared after early mode callback");WorkbenchRobotSpatial.Prepare(fresh);Check(Native.Ensures==1,"off body preparation is idempotent");fresh.Robot=null;fresh.IsOnHandTool=true;WorkbenchRobotSpatial.Prepare(fresh);Check(Native.Ensures==1,"held off base not populated");fresh.IsOnHandTool=false;fresh.InProgress=true;WorkbenchRobotSpatial.Prepare(fresh);Check(Native.Ensures==1,"unfinished off base not populated");
  b=Native.Seed();var placed=b.Home;placed.Robot=null;WorkbenchRobotSpatial.Start();LotManager.Exit();Bootstrap.Drain();Check(Native.Ensures==1&&placed.Robot!=null,"Live mode exit prepares newly placed off base");WorkbenchRobotSpatial.Stop();
  b=Native.Seed();Native.RigOK=false;bool failed=false;try{WorkbenchRobotVisuals.Recover(b);}catch(InvalidOperationException){failed=true;}Check(failed,"original rig failure cannot silently publish ready scene");WorkbenchRobotSpatial.Stop();
 }
}
