using System;using System.Collections.Generic;using Elanvr.OpenForBusiness;using Sims3.Gameplay.Abstracts;using Sims3.Gameplay.Core;using Sims3.Gameplay.Objects.ElanvrBusiness;using Sims3.SimIFace;
namespace Sims3.SimIFace{
 public struct ObjectGuid{public ulong Id;public ObjectGuid(ulong id){Id=id;}}
 public struct ResourceKey{public ulong InstanceId;public uint Type,Group;public ResourceKey(ulong i,uint t,uint g){InstanceId=i;Type=t;Group=g;}}
 public struct Vector3{public float x,y,z;public Vector3(float a,float b,float c){x=a;y=b;z=c;}}
 public struct LotLocation{public int mRoom,mLevel;}
 public enum Slot{ContainmentSlot_0,ContainmentSlot_1}
 public enum HiddenFlags{Nothing,Model,Everything}
 public static class World{public static ulong GetLotLocation(Vector3 point,ref LotLocation loc){Native.Lookups++;loc.mRoom=Native.Room;loc.mLevel=Native.Level;return Native.PhysicalLot;}}
 public class ClipInfo{public string mName;public int mPriority;}
 public static class AnimationUtil{public class ActiveClips:IDisposable{public int Count{get{return 2;}}public ClipInfo this[uint i]{get{return new ClipInfo{mName=i==0?"nativeWalk":"munchieLift",mPriority=10000};}}public void Dispose(){Native.ClipDisposals++;}}public static ActiveClips GetActiveClips(ObjectGuid id){Native.ClipReads++;return new ActiveClips();}public static bool SetRig(GameObject body,ResourceKey rig){Native.Rigs++;Native.LastRig=rig;return Native.RigOK;}}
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
  public Vector3 GetSlotPosition(Slot s){if(s!=Slot.ContainmentSlot_1)throw new Exception("wrong food slot");Native.ProbeReads++;return new Vector3(Position.x,Position.y+1.367f,Position.z);}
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
 public class WorkbenchRobotDock:GameObject{public WorkbenchRobotBody Robot;public bool InProgress;public int RecipeId=16;}
 public class WorkbenchRobotBody:GameObject{public WorkbenchRobotDock Home;}
 public class BusinessAnimationProp:GameObject{}
}
namespace Elanvr.OpenForBusiness{
 public static class OFBDebug{public static bool Enabled;}
 public static class Bootstrap{public static void Trace(string text){}public static int Generation=1;public static bool Ready=true;public static Queue<Action> Pending=new Queue<Action>();public static void Defer(Action a){Pending.Enqueue(a);}public static void Drain(){while(Pending.Count!=0)Pending.Dequeue()();}}
 public static class ModRemoval{public static bool InProgress;}
 public static class WorkbenchRobots{public static bool EnsureBody(WorkbenchRobotDock dock){Native.Ensures++;dock.Robot=new WorkbenchRobotBody{Home=dock,Parent=dock};return true;}public static void Suspend(GameObject dock){Native.Suspends++;}}
 public static class WorkbenchRobotWorker{public static void Bind(WorkbenchRobotDock dock){Native.Binds++;}}
 public static class WorkbenchRobotDiagnostics{public static void State(WorkbenchRobotDock d,string n,string v){Native.Events.Add(n);}public static void Event(WorkbenchRobotDock d,string n,string v){Native.Events.Add(n);}}
}
public static class Native{
 public static Lot WorldLot=new Lot{LotId=ulong.MaxValue,IsWorldLot=true},Shop=new Lot{LotId=100};public static ulong PhysicalLot=100;public static int Room=5,Level,Lookups,Suspends,Binds,Rigs,Ensures,ClipReads,ClipDisposals,ProbeReads;public static bool RigOK=true;public static ResourceKey LastRig;public static Dictionary<ulong,GameObject> Objects=new Dictionary<ulong,GameObject>();public static List<WorkbenchRobotDock> Docks=new List<WorkbenchRobotDock>();public static List<BusinessAnimationProp> Props=new List<BusinessAnimationProp>();public static List<ulong> Children=new List<ulong>();public static List<string> Events=new List<string>();
 public static WorkbenchRobotBody Seed(){Bootstrap.Drain();Bootstrap.Ready=true;Bootstrap.Generation++;ModRemoval.InProgress=false;Sims3.Gameplay.GameStates.IsLiveState=true;PhysicalLot=Shop.LotId;Room=5;Level=0;Shop.Added=Shop.Removed=WorldLot.Added=WorldLot.Removed=0;Lookups=Suspends=Binds=Rigs=Ensures=ClipReads=ClipDisposals=ProbeReads=0;OFBDebug.Enabled=false;RigOK=true;Docks.Clear();Props.Clear();Events.Clear();Children.Clear();var dock=new WorkbenchRobotDock{InternalLotCurrent=Shop};var body=new WorkbenchRobotBody{Home=dock,InternalLotCurrent=WorldLot,Parent=dock,Position=new Vector3(8,0,9)};dock.Robot=body;Docks.Add(dock);return body;}
}
