using System;
using System.Collections.Generic;
using Sims3.Gameplay;
using Sims3.Gameplay.Abstracts;
using Sims3.Gameplay.Core;
using Sims3.Gameplay.Objects.ElanvrBusiness;
using Sims3.Gameplay.Objects.RabbitHoles;
using Sims3.SimIFace;
namespace Elanvr.OpenForBusiness
{
 // The one visible robot keeps its scene and identity. Only this owned trip
 // can temporarily authorize a foreign restaurant lot for native steering.
 internal static class WorkbenchMunchieTrip
 {
  internal delegate bool Check();
  private sealed class Journey{public WorkbenchRobotDock Dock;public WorkbenchRobotBody Body;public Restaurant Restaurant;public Lot Origin,Expected;public int OriginLevel,Level,Generation=Bootstrap.Generation;public Check Live;public string Stage="start";}
  private static readonly Dictionary<WorkbenchRobotDock,Journey> Active=new Dictionary<WorkbenchRobotDock,Journey>();
  private static bool Context(Journey j){Journey owner;return Active.TryGetValue(j.Dock,out owner)&&owner==j&&j.Generation==Bootstrap.Generation&&Bootstrap.Ready&&!ModRemoval.InProgress&&GameStates.IsLiveState&&WorkbenchRobotWorker.Available(j.Dock)&&j.Dock.Robot==j.Body&&j.Body!=null&&!j.Body.HasBeenDestroyed&&j.Body.Home==j.Dock&&j.Dock.LotCurrent==j.Origin;}
  private static bool Live(Journey j){return Context(j)&&j.Live();}
  private static bool Open(Restaurant r){RabbitHole root=r==null?null:r.RabbitHoleProxy??r;return r!=null&&!r.HasBeenDestroyed&&r.IsOpen&&root!=null&&!root.HasBeenDestroyed&&root.InWorld&&root.LotCurrent!=null&&!root.LotCurrent.IsWorldLot;}
  private static Restaurant Find(WorkbenchRobotDock dock){Restaurant best=null;float nearest=float.MaxValue;foreach(Restaurant r in Sims3.Gameplay.Queries.GetObjects<Restaurant>()){if(!Open(r))continue;Vector3 delta=(r.RabbitHoleProxy??r).Position-dock.Position;delta.y=0;float distance=delta.LengthSqr();if(best==null||distance<nearest){best=r;nearest=distance;}}return best;}
  internal static bool Available(WorkbenchRobotDock dock){return dock!=null&&dock.RecipeId==17&&Find(dock)!=null;}
  internal static bool IsActive(WorkbenchRobotDock dock){Journey j;return dock!=null&&Active.TryGetValue(dock,out j)&&Context(j);}
  internal static bool TryExpected(WorkbenchRobotBody body,out Lot lot,out int level){lot=null;level=0;Journey j;if(body==null||body.Home==null||body.Home.RecipeId!=17||!Active.TryGetValue(body.Home,out j)||j.Body!=body||!Context(j))return false;lot=j.Expected;level=j.Level;return lot!=null;}
  private static bool Wait(Journey j,double minutes){double until=Bootstrap.Now+minutes;while(Live(j)&&Bootstrap.Now<until)Simulator.Sleep(30u);return Live(j);}
  private static bool Fade(Journey j,bool reveal){if(!Live(j))return false;if(reveal)j.Body.SetHiddenFlags(HiddenFlags.Nothing);j.Body.SetOpacity(reveal?1f:0f,1f);for(int i=0;i<30&&Live(j);i++)Simulator.Sleep(1u);if(!Live(j))return false;if(!reveal)j.Body.SetHiddenFlags(HiddenFlags.Everything);return true;}
  private static bool Point(WorkbenchRobotBody body,Lot lot,int level,Vector3 near,ref Vector3 point,ref Vector3 forward){point=near;if(!GlobalFunctions.FindGoodLocationNearbyOnLevel(body,level,ref point,ref forward,FindGoodLocationBooleans.PreferEmptyTiles|FindGoodLocationBooleans.Routable))return false;LotLocation cell=LotLocation.Invalid;return World.GetLotLocation(point,ref cell)==lot.LotId&&cell.mLevel==level;}
  private static bool Relocate(Journey j,Lot lot,int level,Vector3 point,Vector3 forward){if(!Live(j))return false;j.Expected=lot;j.Level=level;return WorkbenchRobotSpatial.Move(j.Body,point,forward,delegate{return Live(j);});}
  internal static bool Visit(WorkbenchRobotDock dock,Check live,Check obtain)
  {
   if(dock==null||dock.RecipeId!=17||Active.ContainsKey(dock)||!live())return false;Restaurant r=Find(dock);if(r==null)return false;
   Journey j=new Journey{Dock=dock,Body=dock.Robot,Origin=dock.LotCurrent,OriginLevel=dock.Level,Expected=dock.LotCurrent,Level=dock.Level,Restaurant=r,Live=live};Active.Add(dock,j);bool bought=false;
   try{bought=Run(j,obtain);}finally{Bootstrap.Trace("ROBOT_FOOD_TRIP_END; dock="+dock.ObjectId+"; stage="+j.Stage+"; obtained="+bought+"; generation="+j.Generation+"; currentGeneration="+Bootstrap.Generation);Journey owner;if(Active.TryGetValue(dock,out owner)&&owner==j)Active.Remove(dock);}
   // Recovery is outside finally: world/mode invalidation defers it to Prepare.
   if(j.Generation!=Bootstrap.Generation)return false;
   if(dock.FoodTripAway&&!Recover(dock))return false;return bought&&live();
  }
  private static bool Run(Journey j,Check obtain)
  {
   if(!Live(j)||!Open(j.Restaurant))return false;WorkbenchRobotDock dock=j.Dock;WorkbenchRobotBody body=j.Body;RabbitHole root=j.Restaurant.RabbitHoleProxy??j.Restaurant;Lot destination=root.LotCurrent;int level=root.Level;
   Vector3 door=root.Position;if(root.EnterSlots!=null&&root.EnterSlots.Count>0)door=root.GetPositionOfSlot(root.EnterSlots[0]);Vector3 forward=root.ForwardVector,landing=door,delta=door-root.Position;delta.y=0;if(delta.LengthSqr()>.01f){delta/=delta.Length();landing=door+delta*3f;forward=-delta;}
   j.Stage="restaurant-landing";Vector3 point=landing;if(!Point(body,destination,level,landing,ref point,ref forward))return false;landing=point;
   dock.FoodReturnPosition=body.Position;dock.FoodReturnForward=body.ForwardVector;Vector3 travel=root.Position-body.Position;travel.y=0;double minutes=Math.Min(45.0,Math.Sqrt(travel.LengthSqr())*.03);
   Bootstrap.Trace("ROBOT_FOOD_TRIP_BEGIN; dock="+dock.ObjectId+"; restaurant="+root.ObjectId+"; travelMinutes="+minutes);
   j.Stage="outward-trip";dock.FoodTripAway=true;if(!Fade(j,false)||!Wait(j,minutes)||!Open(j.Restaurant)||!Relocate(j,destination,level,landing,forward)||!Fade(j,true))return false;
   j.Stage="restaurant-entry";WorkbenchRobotRouting routing=body.RoutingComponent as WorkbenchRobotRouting;
   if(routing==null||!routing.ToPoint(door,destination,level,World.GetRoomId(door),1.2f)||!Live(j)||!Fade(j,false)||!Wait(j,5.0)||!Open(j.Restaurant))return false;
   // The purchase creates the meal, but the debit remains at successful placement.
   j.Stage="obtain-food";if(!obtain()||!Live(j))return false;Bootstrap.Trace("ROBOT_FOOD_TRIP_OBTAINED; dock="+dock.ObjectId+"; charged=False");
   j.Stage="return-trip";if(!Fade(j,true)||!routing.ToPoint(landing,destination,level,World.GetRoomId(landing),1.2f)||!Live(j)||!Fade(j,false)||!Wait(j,minutes))return false;
   j.Stage="home-landing";j.Expected=j.Origin;j.Level=j.OriginLevel;Vector3 home=dock.FoodReturnPosition,homeForward=dock.FoodReturnForward;
   if(!Point(body,j.Origin,j.OriginLevel,home,ref home,ref homeForward)||!Relocate(j,j.Origin,j.OriginLevel,home,homeForward)||!Fade(j,true))return false;
   dock.FoodTripAway=false;Bootstrap.Trace("ROBOT_FOOD_TRIP_RETURNED; dock="+dock.ObjectId);return true;
  }
  private static void ClearCarry(WorkbenchRobotBody body)
  {
   // Only the private transport prop in Munchie's food slot belongs to this
   // recovery. Never destroy a real meal or an unrelated contained object.
   BusinessAnimationProp prop=body.GetContainedObject(Slot.ContainmentSlot_1)as BusinessAnimationProp;
   if(prop!=null&&!prop.HasBeenDestroyed)prop.Destroy();
  }
  internal static bool Recover(WorkbenchRobotDock dock)
  {
   if(dock==null||dock.RecipeId!=17||!dock.FoodTripAway)return true;if(IsActive(dock))return true;
   int generation=Bootstrap.Generation;WorkbenchRobotBody body=dock.Robot;Lot lot=dock.LotCurrent;
   if(!Bootstrap.Ready||ModRemoval.InProgress||!GameStates.IsLiveState||!WorkbenchRobotWorker.Available(dock)||body==null||body.HasBeenDestroyed||body.Home!=dock||lot==null)return false;
   ClearCarry(body);Vector3 point=dock.FoodReturnPosition,forward=dock.FoodReturnForward;
   if(!Point(body,lot,dock.Level,point,ref point,ref forward)){point=dock.GetSlotPosition(Slot.RoutingSlot_0);forward=dock.GetForwardOfSlot(Slot.RoutingSlot_0);if(!Point(body,lot,dock.Level,point,ref point,ref forward))return false;}
   body.SetHiddenFlags(HiddenFlags.Everything);body.SetOpacity(0f,0f);
   if(!WorkbenchRobotSpatial.Move(body,point,forward,delegate{return generation==Bootstrap.Generation&&Bootstrap.Ready&&!ModRemoval.InProgress&&GameStates.IsLiveState&&WorkbenchRobotWorker.Available(dock)&&dock.Robot==body;}))return false;
   dock.FoodTripAway=false;body.ResetParentVisibilityFlags();body.SetOpacity(1f,0f);body.SetHiddenFlags(HiddenFlags.Nothing);Bootstrap.Trace("ROBOT_FOOD_TRIP_RECOVERED; dock="+dock.ObjectId);return true;
  }
  internal static void Stop(){Active.Clear();}
 }
}
