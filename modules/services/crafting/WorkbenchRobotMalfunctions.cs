using System;
using System.Collections.Generic;
using Sims3.Gameplay;
using Sims3.Gameplay.Abstracts;
using Sims3.Gameplay.Controllers;
using Sims3.Gameplay.Core;
using Sims3.Gameplay.Interfaces;
using Sims3.Gameplay.Objects.ElanvrBusiness;
using Sims3.Gameplay.Objects.Miscellaneous;
using Sims3.SimIFace;
namespace Elanvr.OpenForBusiness
{
 internal static class WorkbenchRobotMalfunctions
 {
  public delegate bool Context();
  private sealed class Spot{public ulong Lot;public LotLocation Location;public int Generation=Bootstrap.Generation;public bool Cancelled;}
  private static readonly List<Spot> Active=new List<Spot>();
  public static bool Wake(WorkbenchRobotDock dock)
  {
   // RobotGlobals 2002/BCON 2004: once after thirty completed one-minute
   // idle cycles, draw 0..99 and wake if below ten. Extra UI pulses do not
   // advance the counter, and an unloaded interval is never replayed.
   double minute=Math.Floor(Bootstrap.Now);
   if(double.IsNaN(minute)||double.IsInfinity(minute))return false;
   if(minute<=dock.BrokenIdleMinute){dock.BrokenIdleMinute=minute;return false;}dock.BrokenIdleMinute=minute;
   if(++dock.BrokenIdleCycles<30)return false;dock.BrokenIdleCycles=0;
   int sample=RandomUtil.GetInt(0,99);Bootstrap.Trace("ROBOT_BAD_WAKE; dock="+dock.ObjectId+"; draw="+sample+"; wake="+(sample<10));
   if(sample>=10)return false;dock.Powered=true;return true;
  }
  private static bool Valid(WorkbenchRobotDock dock,Context live)
  {return live()&&WorkbenchRobotWorker.Available(dock)&&dock.Broken&&dock.Powered&&dock.Robot!=null&&!dock.Robot.HasBeenDestroyed&&dock.Robot.Home==dock;}
  private static bool Location(WorkbenchRobotDock dock,Vector3 point,out LotLocation location)
  {location=LotLocation.Invalid;return World.GetLotLocation(point,ref location)==dock.LotCurrent.LotId&&location!=LotLocation.Invalid&&location.mLevel==dock.Level&&Math.Abs(point.y-dock.Robot.Position.y)<.5f;}
  public static bool Step(WorkbenchRobotDock dock,Context live)
  {bool attempted;return Step(dock,live,out attempted);}
  public static bool Step(WorkbenchRobotDock dock,Context live,out bool attempted)
  {
   attempted=false;
   if(!Valid(dock,live)||dock.RecipeId!=14&&dock.RecipeId!=15)return false;
   int draw=RandomUtil.GetInt(0,99);Bootstrap.Trace("ROBOT_BAD_DRAW; dock="+dock.ObjectId+"; draw="+draw+"; attempt="+(draw<35));if(draw>=35)return false;
   attempted=true;
   IGameObject created=null;TrashPile trash=null;Spot spot=null;bool committed=false;int generation=Bootstrap.Generation;string stage="factory";
   try{
    if(dock.RecipeId==15){
     created=GlobalFunctions.CreateObjectOutOfWorld("TrashPileIndoor");trash=created as TrashPile;
     if(trash==null||!Valid(dock,live)||generation!=Bootstrap.Generation)return false;
     trash.OverrideHidden=true;trash.TrashUnits=TrashPile.kTrashUnitsMedium;trash.UpdateVisualState();trash.SetHiddenFlags(HiddenFlags.Everything);
    }
    // The original Find Location uses the robot as reference, normal
    // search and prefer-empty. It does not choose an arbitrary lot corner.
    // Ground-flat is required for trash; water also permits slopes.
    stage="find-location";World.FindGoodLocationParams search=new World.FindGoodLocationParams(dock.Robot.Position);
    search.BooleanConstraints|=FindGoodLocationBooleans.PreferEmptyTiles|FindGoodLocationBooleans.Routable;
    if(dock.RecipeId==14)search.BooleanConstraints|=FindGoodLocationBooleans.AllowOnSlopes;
    Vector3 point,forward;GameObject locator=trash!=null?(GameObject)trash:dock.Robot;
    if(!GlobalFunctions.FindGoodLocation(locator,search,out point,out forward)||!Valid(dock,live)||generation!=Bootstrap.Generation)return false;
    stage="validate-location";LotLocation location;if(!Location(dock,point,out location))return false;
    foreach(Spot other in new List<Spot>(Active)){
     if(other.Generation!=generation){Active.Remove(other);continue;}
     if(other.Lot==dock.LotCurrent.LotId&&other.Location==location)return false;
    }
    spot=new Spot{Lot=dock.LotCurrent.LotId,Location=location};Active.Add(spot);
    stage="route";WorkbenchRobotRouting route=dock.Robot.RoutingComponent as WorkbenchRobotRouting;if(route==null)return false;
    if(!WorkbenchRobots.Phase(dock,"LoopWalkBad",false)||!route.ToPoint(point,dock.LotCurrent,dock.Level,World.GetRoomId(point),1.2f)||spot.Cancelled||!Valid(dock,live)||generation!=Bootstrap.Generation)return false;
    stage="work";if(!WorkbenchRobots.Phase(dock,"WorkBad",true)||spot.Cancelled||!Valid(dock,live)||generation!=Bootstrap.Generation)return false;
    LotLocation current;if(!Location(dock,point,out current)||current!=spot.Location)return false;
    stage="commit";if(trash==null){committed=PuddleManager.AddPuddle(point)!=LotLocation.Invalid;}
    else{
     if(trash.HasBeenDestroyed)return false;trash.SetPosition(point);trash.SetForward(forward);trash.AddToWorld();
     if(spot.Cancelled||!Valid(dock,live)||generation!=Bootstrap.Generation)return false;
     trash.SetHiddenFlags(HiddenFlags.Nothing);committed=true;
    }
    if(committed)Bootstrap.Trace("ROBOT_BAD_JOB; dock="+dock.ObjectId+"; water="+(trash==null)+"; x="+location.mX+"; z="+location.mZ);
    return committed;
   }finally{try{if(!committed&&created!=null&&!created.HasBeenDestroyed)created.Destroy();}finally{if(spot!=null)Active.Remove(spot);if(!committed)Bootstrap.Trace("ROBOT_BAD_ABORT; dock="+dock.ObjectId+"; stage="+stage+"; generation="+generation+"; current-generation="+Bootstrap.Generation);}}
  }
  public static void Stop(){foreach(Spot spot in Active)spot.Cancelled=true;}
 }
}
