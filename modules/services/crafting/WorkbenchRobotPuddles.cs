using System;
using System.Collections.Generic;
using Sims3.Gameplay.Abstracts;
using Sims3.Gameplay.Controllers;
using Sims3.Gameplay.Objects.ElanvrBusiness;
using Sims3.SimIFace;
namespace Elanvr.OpenForBusiness
{
 internal static class WorkbenchRobotPuddles
 {
  public delegate bool Context();
  private struct Key:IEquatable<Key>
  {
   public ulong Lot;public LotLocation Location;
   public bool Equals(Key other){return Lot==other.Lot&&Location==other.Location;}
   public override bool Equals(object other){return other is Key&&Equals((Key)other);}
   public override int GetHashCode(){return Lot.GetHashCode()^Location.GetHashCode();}
  }
  private sealed class Lease{public Key Key;public int Generation=Bootstrap.Generation;}
  private static readonly Dictionary<Key,Lease> Active=new Dictionary<Key,Lease>();
  private sealed class Failure{public Key Key;public int Generation,Room;public double Until;}
  private static readonly Dictionary<WorkbenchRobotDock,List<Failure>> Ignored=new Dictionary<WorkbenchRobotDock,List<Failure>>();
  private static bool Valid(WorkbenchRobotDock dock,Key key)
  {GameObject blocker;return WorkbenchRobotWorker.Available(dock)&&dock.LotCurrent.LotId==key.Lot&&dock.Level==key.Location.mLevel&&World.HasPuddle(key.Lot,key.Location)&&PuddleManager.CanMopPuddle(key.Lot,key.Location,out blocker,false);}
  private static bool Reserve(WorkbenchRobotDock dock,List<Failure> failures,List<Key> attempted,out Lease chosen,out Vector3 point)
  {
   chosen=null;point=Vector3.Zero;
   // Same complete floor-feature query as Sim.MopPuddles. Its location
   // argument is a sentinel, not the centre of a connected-puddle search.
   LotLocation[] puddles=World.GetPuddles(dock.LotCurrent.LotId,LotLocation.Invalid);if(puddles==null)return false;
   List<Key> ignored=new List<Key>(attempted);
   for(int i=failures.Count-1;i>=0;i--){Failure f=failures[i];Vector3 position=Vector3.Zero;World.GetWorldPosition(f.Key.Lot,f.Key.Location,ref position);
    if(f.Generation!=Bootstrap.Generation||Bootstrap.Now>=f.Until||!World.HasPuddle(f.Key.Lot,f.Key.Location)||World.GetRoomId(position)!=f.Room){failures.RemoveAt(i);Bootstrap.Trace("ROBOT_PUDDLE_RETRY_READY; dock="+dock.ObjectId);}
    else if(!ignored.Contains(f.Key))ignored.Add(f.Key);
   }
   Vector3 origin=dock.Robot.Position;float nearest=float.MaxValue;
   foreach(LotLocation location in puddles){
    Key key=new Key{Lot=dock.LotCurrent.LotId,Location=location};Lease owner;
    if(ignored.Contains(key)||Active.TryGetValue(key,out owner)&&owner.Generation==Bootstrap.Generation||!Valid(dock,key))continue;
    Vector3 position=Vector3.Zero;World.GetWorldPosition(key.Lot,key.Location,ref position);float distance=(position-origin).LengthSqr();
    if(chosen==null||distance<nearest){chosen=new Lease{Key=key};point=position;nearest=distance;}
   }
   if(chosen==null)return false;Active[chosen.Key]=chosen;return true;
  }
  public static void Clean(WorkbenchRobotDock dock,Context live,Context launch)
  {
   if(dock.RecipeId!=15||!live()||!dock.Powered||dock.Robot==null||dock.Robot.HasBeenDestroyed)return;
   List<Failure> failures;if(!Ignored.TryGetValue(dock,out failures)){failures=new List<Failure>();Ignored.Add(dock,failures);}List<Key> attempted=new List<Key>();
   Lease lease;Vector3 point;
   while(live()&&dock.Powered&&Reserve(dock,failures,attempted,out lease,out point)){
    try{
     if(!launch()||!live()||!dock.Powered)return;
     WorkbenchRobotRouting routing=dock.Robot.RoutingComponent as WorkbenchRobotRouting;if(routing==null)return;
     if(!WorkbenchRobots.Phase(dock,"LoopWalk",false)||!routing.ToPoint(point,dock.LotCurrent,lease.Key.Location.mLevel,World.GetRoomId(point),1.2f)){
      if(live()&&dock.Powered){attempted.Add(lease.Key);failures.Add(new Failure{Key=lease.Key,Generation=Bootstrap.Generation,Room=World.GetRoomId(point),Until=Bootstrap.Now+5});Bootstrap.Trace("ROBOT_PUDDLE_ROUTE_FAILED; dock="+dock.ObjectId+"; x="+lease.Key.Location.mX+"; z="+lease.Key.Location.mZ+"; retryAt="+(Bootstrap.Now+5));}continue;
     }
     if(!live()||!dock.Powered)return;if(!Valid(dock,lease.Key))continue;
     if(!WorkbenchRobots.Phase(dock,"Work",true)||!live()||!dock.Powered)return;
     if(Valid(dock,lease.Key)){PuddleManager.RemovePuddle(lease.Key.Lot,lease.Key.Location);if(live())WorkbenchRobotWear.AfterWork(dock);Bootstrap.Trace("ROBOT_PUDDLE; dock="+dock.ObjectId+"; lot="+lease.Key.Lot+"; x="+lease.Key.Location.mX+"; z="+lease.Key.Location.mZ);}
    }finally{Lease owner;if(Active.TryGetValue(lease.Key,out owner)&&owner==lease)Active.Remove(lease.Key);}
   }
  }
  public static void Forget(WorkbenchRobotDock dock){Ignored.Remove(dock);}
  public static void Stop(){foreach(Key key in new List<Key>(Active.Keys))if(Active[key].Generation!=Bootstrap.Generation||!Bootstrap.Ready||ModRemoval.InProgress)Active.Remove(key);}
 }
}
