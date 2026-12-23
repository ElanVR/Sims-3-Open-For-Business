using System;using System.Collections.Generic;
namespace Sims3.SimIFace{
 public struct ObjectGuid{public int Id;public static implicit operator ObjectGuid(int id){return new ObjectGuid{Id=id};}public static bool operator==(ObjectGuid a,ObjectGuid b){return a.Id==b.Id;}public static bool operator!=(ObjectGuid a,ObjectGuid b){return a.Id!=b.Id;}public override bool Equals(object o){return o is ObjectGuid&&((ObjectGuid)o).Id==Id;}public override int GetHashCode(){return Id;}}
 public static class Simulator{public class ObjectInitParameters{public bool AddToObjectManager=true;public ObjectInitParameters(bool safe){}}public static ObjectGuid CurrentTask=new ObjectGuid{Id=1};private static long Ticks;public static int Sleeps;public static long TicksElapsed(){return Ticks++;}public static void Sleep(uint n){Sleeps++;}}
 public struct ResourceKey{public ulong Instance;public uint Type,Group;public ResourceKey(ulong i,uint t,uint g){Instance=i;Type=t;Group=g;}}
 public class InitUnused{}
 public enum HiddenFlags{Nothing,Model,Everything}public enum Slot{None,ContainmentSlot_0,RoutingSlot_0}public enum ProductVersion{BaseGame}public class ResetException:Exception{}
 public struct Vector3{public static Vector3 Zero{get{return new Vector3(0,0,0);}}public static Vector3 UnitY{get{return new Vector3(0,1,0);}}public float x,y,z;public Vector3(float a,float b,float c){x=a;y=b;z=c;}public static Vector3 operator-(Vector3 a){return new Vector3(-a.x,-a.y,-a.z);}}
}
namespace Sims3.SimIFace.SACS{
 public interface IEvent{}public enum DriverRequestFlags{kRequestEmulateEdith}
 public sealed class StateMachineClient{
  public object BoundActor,Owner;public bool UseActorBridgeOrigins;public int Disposals,Resets;public bool RequestPending;public readonly List<string> States=new List<string>();public Action<StateMachineClient,IEvent> Entered;public static StateMachineClient Acquire(object actor,string graph){Elanvr.OpenForBusiness.RobotNative.Acquires++;if(Elanvr.OpenForBusiness.RobotNative.AcquireHook!=null)Elanvr.OpenForBusiness.RobotNative.AcquireHook();if(Elanvr.OpenForBusiness.VisualNative.FailAcquire)return null;var d=new StateMachineClient{Owner=actor};Elanvr.OpenForBusiness.RobotNative.Drivers.Add(d);return d;}public void SetActor(string name,object actor){BoundActor=actor;}public void EnterState(string actor,string state){}
  public void AddPersistentSynchronousScriptEventHandler(uint id,Action<StateMachineClient,IEvent> callback){Entered=callback;}public void RequestState(bool sync,string actor,string phase,DriverRequestFlags flags,int timeout){if(Disposals!=0)throw new Exception("request after dispose");RequestPending=true;try{States.Add(phase);if(Elanvr.OpenForBusiness.RobotNative.RequestHook!=null)Elanvr.OpenForBusiness.RobotNative.RequestHook(phase);if(Disposals!=0)throw new Exception("disposed while pending");if(Elanvr.OpenForBusiness.RobotNative.EmitEvent&&Entered!=null)Entered(this,null);}finally{RequestPending=false;}}public void FlushEventQueue(){if(Disposals!=0)throw new Exception("flush after dispose");}public void Reset(){if(RequestPending)throw new Exception("reset during request");Resets++;}public void Dispose(){Disposals++;}
 }
}
namespace Sims3.Gameplay.Abstracts{
 public class GameObject{public int ObjectId;public int ParentVisibilityResets;public GameObject(){ObjectId=++Elanvr.OpenForBusiness.VisualNative.Next;Elanvr.OpenForBusiness.VisualNative.Objects[ObjectId]=this;}public void ResetParentVisibilityFlags(){ParentVisibilityResets++;}public bool HasBeenDestroyed,InWorld=true,InInventory;public object Parent,RoutingComponent;public Sims3.SimIFace.Vector3 Position,Forward;public Sims3.SimIFace.HiddenFlags Hidden;public Sims3.Gameplay.Objects.ElanvrBusiness.WorkbenchRobotBody Contained;public virtual void Destroy(){HasBeenDestroyed=true;}public void SetHiddenFlags(Sims3.SimIFace.HiddenFlags f){Hidden=f;}public object GetContainedObject(Sims3.SimIFace.Slot s){return Contained;}public List<T> GetContainedObjectList<T>(object slots)where T:class{var l=new List<T>();if(Contained is T&&!Contained.HasBeenDestroyed)l.Add(Contained as T);return l;}public object GetContainmentSlots(){return null;}public bool ParentToSlot(GameObject parent,Sims3.SimIFace.Slot slot){Parent=parent;parent.Contained=this as Sims3.Gameplay.Objects.ElanvrBusiness.WorkbenchRobotBody;return true;}public void AddToWorld(){InWorld=true;}public void UnParent(){var p=Parent as GameObject;if(p!=null&&p.Contained==this)p.Contained=null;Parent=null;}public void SetPosition(Sims3.SimIFace.Vector3 p){Position=p;}public void SetForward(Sims3.SimIFace.Vector3 p){Forward=p;}public Sims3.SimIFace.Vector3 GetSlotPosition(Sims3.SimIFace.Slot s){return s==Sims3.SimIFace.Slot.RoutingSlot_0?new Sims3.SimIFace.Vector3(0,0,.85f):new Sims3.SimIFace.Vector3(0,.054f,0);}public Sims3.SimIFace.Vector3 GetForwardOfSlot(Sims3.SimIFace.Slot s){return new Sims3.SimIFace.Vector3(0,0,s==Sims3.SimIFace.Slot.RoutingSlot_0?-1:1);}}
}
namespace Sims3.Gameplay.Objects.ElanvrBusiness{
 public sealed class WorkbenchRobotDock:Sims3.Gameplay.Abstracts.GameObject{public int RecipeId=14;public bool Powered,RobotBusy,InProgress;public WorkbenchRobotBody Robot;}
 public sealed class WorkbenchRobotBody:Sims3.Gameplay.Abstracts.GameObject{public WorkbenchRobotDock Home;}
}
namespace Sims3.Gameplay{
 public static class GlobalFunctions{public static Sims3.Gameplay.Abstracts.GameObject CreateObjectOutOfWorld(string name,Sims3.SimIFace.ProductVersion version,string script,Sims3.SimIFace.Simulator.ObjectInitParameters init){Elanvr.OpenForBusiness.VisualNative.Init=init;if(Elanvr.OpenForBusiness.VisualNative.FactoryHook!=null)Elanvr.OpenForBusiness.VisualNative.FactoryHook();var b=Elanvr.OpenForBusiness.VisualNative.WrongType?new Sims3.Gameplay.Abstracts.GameObject():new Sims3.Gameplay.Objects.ElanvrBusiness.BusinessAnimationProp();Elanvr.OpenForBusiness.VisualNative.Created.Add(b);return b;}
public static Sims3.Gameplay.Abstracts.GameObject CreateObjectOutOfWorld(string name,Sims3.SimIFace.ProductVersion version){Elanvr.OpenForBusiness.RobotNative.Created++;var b=new Sims3.Gameplay.Objects.ElanvrBusiness.WorkbenchRobotBody();Elanvr.OpenForBusiness.RobotNative.Bodies.Add(b);if(Elanvr.OpenForBusiness.RobotNative.FactoryHook!=null)Elanvr.OpenForBusiness.RobotNative.FactoryHook();return b;}}
}
namespace Elanvr.OpenForBusiness{
 public static class Bootstrap{public static int Generation=1;public static bool Ready=true;public static readonly List<string> Errors=new List<string>();public static void Trace(string s){}public static void Error(string s,Exception e){Errors.Add(e.Message);}}
 public static class ModRemoval{public static bool InProgress;}
 public static class WorkbenchRobotWorker{public static void Release(Sims3.Gameplay.Objects.ElanvrBusiness.WorkbenchRobotDock dock){}}
 public static class WorkbenchRobotRepair{public static void Release(Sims3.Gameplay.Objects.ElanvrBusiness.WorkbenchRobotDock dock){}}
 public sealed class WorkbenchRobotRouting{public int Cancelled;public void Cancel(){Cancelled++;}}
 public static class RobotNative{public static Action FactoryHook,AcquireHook;public static Action<string> RequestHook;public static int Created,Acquires;public static bool EmitEvent=true;public static readonly List<Sims3.SimIFace.SACS.StateMachineClient> Drivers=new List<Sims3.SimIFace.SACS.StateMachineClient>();public static readonly List<Sims3.Gameplay.Objects.ElanvrBusiness.WorkbenchRobotBody> Bodies=new List<Sims3.Gameplay.Objects.ElanvrBusiness.WorkbenchRobotBody>();}
}

namespace Sims3.Gameplay.Objects.ElanvrBusiness{public class BusinessAnimationProp:Sims3.Gameplay.Abstracts.GameObject{}}
namespace Elanvr.OpenForBusiness{
 public static class WorkbenchRobotDiagnostics{public static string Object(Sims3.Gameplay.Abstracts.GameObject o){return o==null?"none":o.ObjectId.ToString();}public static void Event(Sims3.Gameplay.Objects.ElanvrBusiness.WorkbenchRobotDock d,string n,string v){}}
 public static class VisualNative{
  public static int Next=50,Attachments;public static bool AttachOK=true,RigOK=true,FailAcquire,WrongType;public static Action FactoryHook,RigHook;public static Sims3.SimIFace.Simulator.ObjectInitParameters Init;
  public static Dictionary<int,Sims3.Gameplay.Abstracts.GameObject> Objects=new Dictionary<int,Sims3.Gameplay.Abstracts.GameObject>();public static Dictionary<int,Sims3.SimIFace.ResourceKey> Rigs=new Dictionary<int,Sims3.SimIFace.ResourceKey>();public static List<Sims3.Gameplay.Abstracts.GameObject> Created=new List<Sims3.Gameplay.Abstracts.GameObject>();
 }
}
namespace Sims3.SimIFace{
 public enum TransformParentingReturnCode{Success,Fail}
 public interface ISlots{TransformParentingReturnCode AttachToBone(ObjectGuid child,ObjectGuid parent,uint bone,bool occupy,bool bind,ref Vector3 offset,ref Vector3 axis,float angle);}
 public static class Slots{public static bool IsSuccess(TransformParentingReturnCode c){return c==TransformParentingReturnCode.Success;}}
 public static class Animation{public static void CreateTransformController(ObjectGuid id){}public static void DisableForceDiscontinuousOnParenting(ObjectGuid id){}}
 public static class AnimationUtil{public static bool SetRig(Sims3.Gameplay.Abstracts.GameObject b,ResourceKey key){Elanvr.OpenForBusiness.VisualNative.Rigs[b.ObjectId]=key;if(Elanvr.OpenForBusiness.VisualNative.RigHook!=null)Elanvr.OpenForBusiness.VisualNative.RigHook();return Elanvr.OpenForBusiness.VisualNative.RigOK;}}
 public class FakeSlots:ISlots{public TransformParentingReturnCode AttachToBone(ObjectGuid child,ObjectGuid parent,uint bone,bool occupy,bool bind,ref Vector3 offset,ref Vector3 axis,float angle){Elanvr.OpenForBusiness.VisualNative.Attachments++;if(bone!=4272843137U||occupy||bind||offset.x!=0||offset.y!=0||offset.z!=0||angle!=0)throw new Exception("FAIL: non-neutral native parenting");if(!Elanvr.OpenForBusiness.VisualNative.AttachOK)return TransformParentingReturnCode.Fail;Elanvr.OpenForBusiness.VisualNative.Objects[child.Id].Parent=Elanvr.OpenForBusiness.VisualNative.Objects[parent.Id];return TransformParentingReturnCode.Success;}}
}
