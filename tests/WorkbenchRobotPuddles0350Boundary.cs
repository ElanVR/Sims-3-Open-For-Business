using System;
using System.Collections.Generic;
namespace Sims3.SimIFace
{
 public struct Vector3{public float x,z;public Vector3(float x,float z){this.x=x;this.z=z;}public static Vector3 Zero{get{return new Vector3();}}public static Vector3 operator-(Vector3 a,Vector3 b){return new Vector3(a.x-b.x,a.z-b.z);}public float LengthSqr(){return x*x+z*z;}}
 public struct LotLocation:IEquatable<LotLocation>{public int mX,mZ;public sbyte mLevel;public short mRoom;public static readonly LotLocation Invalid=new LotLocation{mX=-1,mZ=-1};public bool Equals(LotLocation b){return mX==b.mX&&mZ==b.mZ&&mLevel==b.mLevel;}public override bool Equals(object o){return o is LotLocation&&Equals((LotLocation)o);}public override int GetHashCode(){return mX^mZ^mLevel;}public static bool operator==(LotLocation a,LotLocation b){return a.Equals(b);}public static bool operator!=(LotLocation a,LotLocation b){return !a.Equals(b);}}
 public static class World
 {public static int Room=12;public static bool HasPuddle(ulong lot,LotLocation loc){return Elanvr.OpenForBusiness.PuddleNative.Manager(lot).Has(loc);}public static LotLocation[] GetPuddles(ulong lot,LotLocation sentinel){if(sentinel!=LotLocation.Invalid)throw new Exception("FAIL: not the native MopPuddles sentinel");return Elanvr.OpenForBusiness.PuddleNative.Manager(lot).Snapshot();}public static void GetWorldPosition(ulong lot,LotLocation location,ref Vector3 point){point=new Vector3(location.mX,location.mZ);}public static int GetRoomId(Vector3 point){return Room;}}
}
namespace Sims3.Gameplay.Utilities{public struct AlarmHandle{}}
namespace Sims3.Gameplay.Abstracts{public class GameObject{}}
namespace Sims3.Gameplay.Core{public class Lot{public ulong LotId;public Sims3.Gameplay.Controllers.PuddleManager PuddleManager=new Sims3.Gameplay.Controllers.PuddleManager();}}
namespace Sims3.Gameplay.Controllers
{
 public sealed class PuddleManager
 {
  private Dictionary<Sims3.SimIFace.LotLocation,Sims3.Gameplay.Utilities.AlarmHandle> FloorFeatures=new Dictionary<Sims3.SimIFace.LotLocation,Sims3.Gameplay.Utilities.AlarmHandle>();
  public void Add(Sims3.SimIFace.LotLocation location){FloorFeatures[location]=new Sims3.Gameplay.Utilities.AlarmHandle();}public bool Has(Sims3.SimIFace.LotLocation location){return FloorFeatures.ContainsKey(location);}public Sims3.SimIFace.LotLocation[] Snapshot(){return new List<Sims3.SimIFace.LotLocation>(FloorFeatures.Keys).ToArray();}
  public static bool CanMopPuddle(ulong lot,Sims3.SimIFace.LotLocation location,out Sims3.Gameplay.Abstracts.GameObject blocker,bool ignoreSims){if(ignoreSims)throw new Exception("FAIL: ignores standing Sims");blocker=null;return !Elanvr.OpenForBusiness.PuddleNative.Blocked.Contains(location);}
  public static void RemovePuddle(ulong lot,Sims3.SimIFace.LotLocation location){Elanvr.OpenForBusiness.PuddleNative.Removed++;Elanvr.OpenForBusiness.PuddleNative.Manager(lot).FloorFeatures.Remove(location);}
 }
}
namespace Sims3.Gameplay.Objects.ElanvrBusiness
{
 public class WorkbenchRobotDock{public int ObjectId=1,RecipeId=15,Level;public bool Powered=true;public Sims3.Gameplay.Core.Lot LotCurrent;public WorkbenchRobotBody Robot;}
 public class WorkbenchRobotBody{public bool HasBeenDestroyed;public Sims3.SimIFace.Vector3 Position;public object RoutingComponent;}
}
namespace Elanvr.OpenForBusiness
{
 public static class Bootstrap{public static double Now;public static int Generation=1;public static bool Ready=true;public static void Trace(string s){}}
 public static class ModRemoval{public static bool InProgress;}
 public static class WorkbenchRobotWorker{public static bool Available(Sims3.Gameplay.Objects.ElanvrBusiness.WorkbenchRobotDock dock){return PuddleNative.Available;}}
 public static class WorkbenchRobotWear{public static void AfterWork(Sims3.Gameplay.Objects.ElanvrBusiness.WorkbenchRobotDock dock){PuddleNative.WearJobs++;if(PuddleNative.WearHook!=null)PuddleNative.WearHook(dock);}}
 public static class WorkbenchRobots{public static bool Phase(Sims3.Gameplay.Objects.ElanvrBusiness.WorkbenchRobotDock dock,string phase,bool wait){if(PuddleNative.PhaseHook!=null)PuddleNative.PhaseHook(phase);return PuddleNative.PhaseOK;}}
 public sealed class WorkbenchRobotRouting{public bool ToPoint(Sims3.SimIFace.Vector3 point,Sims3.Gameplay.Core.Lot lot,int level,int room,float distance){if(++PuddleNative.Routes>50)throw new Exception("FAIL: infinite puddle retry");PuddleNative.Points.Add(point);PuddleNative.RouteRoom=room;if(PuddleNative.RouteHook!=null)PuddleNative.RouteHook();return PuddleNative.RouteOK;}}
 public static class PuddleNative
 {
  public static List<Sims3.Gameplay.Core.Lot> Lots=new List<Sims3.Gameplay.Core.Lot>();public static List<Sims3.SimIFace.LotLocation> Blocked=new List<Sims3.SimIFace.LotLocation>();public static List<Sims3.SimIFace.Vector3> Points=new List<Sims3.SimIFace.Vector3>();public static bool Available=true,RouteOK=true,PhaseOK=true;public static int Routes,Removed,RouteRoom,WearJobs;public static Action RouteHook;public static Action<string> PhaseHook;public static Action<Sims3.Gameplay.Objects.ElanvrBusiness.WorkbenchRobotDock> WearHook;
  public static Sims3.Gameplay.Controllers.PuddleManager Manager(ulong lot){foreach(var l in Lots)if(l.LotId==lot)return l.PuddleManager;throw new Exception("Unknown lot");}
 }
}
