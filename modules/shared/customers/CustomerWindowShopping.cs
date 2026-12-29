using System;
using System.Collections.Generic;
using Sims3.Gameplay.Abstracts;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.Autonomy;
using Sims3.Gameplay.Core;
using Sims3.Gameplay.Interactions;
using Sims3.Gameplay.Utilities;
using Sims3.SimIFace;
namespace Elanvr.OpenForBusiness
{
 public static class CustomerWindowShopping
 {
  // Open-world adapter: only idle passers-by on this lot, once per opening.
  // Never replace a school/work role or a player-directed interaction.
  private sealed class Attempts{public double Opening;public List<ulong> Sims=new List<ulong>();}
  private static readonly Dictionary<BusinessData,Attempts> Tried=new Dictionary<BusinessData,Attempts>();
  public static void Stop(){Tried.Clear();}
  public static void Tick(BusinessSession session)
  {
   BusinessData b=session.Business;if(!b.Open||Market.IsHomeBusiness(b)||!MixedBusiness.HasRetail(b)){Tried.Remove(b);return;}
   Attempts attempts;if(!Tried.TryGetValue(b,out attempts)||attempts.Opening!=b.SessionStarted){attempts=new Attempts{Opening=b.SessionStarted};Tried[b]=attempts;}List<ulong> ids=attempts.Sims;
   foreach(Sim sim in session.Lot.GetSims()){
    if(sim==null||sim.HasBeenDestroyed||sim.IsSelectable||!sim.IsHuman||!sim.SimDescription.ChildOrAbove||sim.RoomId!=0||sim.IsSleeping||Market.Visit(sim)!=null||Registry.Owns(sim,b)||Market.IsEmployeeAnywhere(sim.SimDescription.SimDescriptionId)||sim.SimDescription.AssignedRole!=null||!sim.Autonomy.AllowedToRunMetaAutonomy||BusinessSession.HasPendingInteraction(sim)||(sim.Occupation!=null&&sim.Occupation.IsAtWork))continue;
    if(sim.SimDescription.CareerManager!=null&&sim.SimDescription.CareerManager.School!=null&&sim.SimDescription.CareerManager.School.IsAtWork)continue;
    ulong id=sim.SimDescription.SimDescriptionId;if(ids.Contains(id))continue;ids.Add(id);
    if(!CustomerWindowRules.Look(false,true,RandomUtil.GetInt(0,99)))continue;
    List<Windows> windows=new List<Windows>();foreach(Windows window in session.Lot.GetObjects<Windows>())if(Products(window,b).Count>0)windows.Add(window);
    if(windows.Count==0)continue;Windows chosen=RandomUtil.GetRandomObjectFromList(windows);
    sim.InteractionQueue.Add(new WindowShop.Definition(b).CreateInstance(chosen,sim,new InteractionPriority(InteractionPriorityLevel.UserDirected),false,true));
   }
  }
  public static List<StockData> Products(Windows window,BusinessData business)
  {
   List<StockData> result=new List<StockData>();if(window==null||window.HasBeenDestroyed||!window.ConnectsToRoom(0))return result;int inside=window.GetAdjoiningRoom(0);if(inside<=0)return result;
   List<WindowProduct> descriptors=new List<WindowProduct>();Dictionary<ulong,StockData> objects=new Dictionary<ulong,StockData>();
   foreach(StockData stock in Registry.StockAt(business))if(stock.Available){GameObject product=stock.Shown;ulong id=stock.Display.ObjectId.Value;objects[id]=stock;descriptors.Add(new WindowProduct{Id=id,Room=product.RoomId,SaleFlags=1,Valid=true,Distance=(product.PositionOnFloor-window.PositionOnFloor).Length()});}
   foreach(ulong id in CustomerWindowRules.Candidates(inside,descriptors))result.Add(objects[id]);return result;
  }
 }
 public sealed class WindowShop:Interaction<Sim,Windows>
 {
  [DoesntRequireTuning]public sealed class Definition:InteractionDefinition<Sim,Windows,WindowShop>
  {
   public BusinessData Business;public int Generation;public Definition(){}public Definition(BusinessData b){Business=b;Generation=Bootstrap.Generation;}
   protected override string GetInteractionName(Sim a,Windows t,InteractionObjectPair p){return global::Elanvr.OpenForBusiness.OFBLocalization.Text("Mirar el escaparate");}
   protected override bool Test(Sim a,Windows t,bool auto,ref GreyedOutTooltipCallback tip){return Bootstrap.Ready&&Generation==Bootstrap.Generation&&Business!=null&&Business.Open&&CustomerWindowShopping.Products(t,Business).Count>0;}
  }
  protected override bool Run()
  {
   Definition d=InteractionDefinition as Definition;if(d==null||!Bootstrap.Ready||d.Generation!=Bootstrap.Generation||!d.Business.Open||Actor.RoomId!=0)return false;
   List<StockData> products=CustomerWindowShopping.Products(Target,d.Business);if(products.Count==0)return false;StockData stock=RandomUtil.GetRandomObjectFromList(products);
   Vector3 center=Target.Transform*new Vector3((Target.BoundingBox.min.x+Target.BoundingBox.max.x)*.5f,0,0)-.5f*Target.ForwardVector;
   Vector3 direction=Target.GetRoomIdContainingFrontTile()==0?Target.ForwardVector:-Target.ForwardVector;
   Route route=Actor.CreateRoute();route.PlanToPointRadialRange(center,1.25f+Target.Dimensions.z,2, direction,45,RouteDistancePreference.PreferNearestToRouteDestination,RouteOrientationPreference.TowardsObject,Target.LotCurrent.LotId,new int[]{0});
   if(!route.PlanResult.Succeeded()||!Actor.DoRoute(route))return false;
   StandardEntry();BeginCommodityUpdates();bool done=false;
   try{Actor.LookAtManager.SetInteractionLookAt(stock.Shown,30,LookAtJointFilter.TorsoBones|LookAtJointFilter.HeadBones);Actor.LoopIdle();for(int n=0;n<4;n++){if(!Bootstrap.Ready||d.Generation!=Bootstrap.Generation||!d.Business.Open||!stock.Available||!DoTimedLoop(RandomUtil.GetInt(1,6)+1,ExitReason.Default))return false;}done=true;}
   finally{Actor.LookAtManager.ClearInteractionLookAt();EndCommodityUpdates(done);StandardExit();}
   // Browsing is the original next interaction; looking does not reserve goods,
   // create a customer record, add a bag or charge either household.
   if(CustomerWindowRules.Enter(RandomUtil.GetInt(0,99))&&Bootstrap.Ready&&d.Generation==Bootstrap.Generation&&d.Business.Open&&stock.Available){BusinessSession session=Market.Session(d.Business,true);VisitData visit=session==null?null:session.Admit(Actor);if(visit!=null){visit.Phase=VisitPhase.Browsing;visit.Stock=stock;Actor.InteractionQueue.PushAsContinuation(RetailConsideration.CreateBrowse(stock,Actor,GetPriority()),true);}}
   return true;
  }
 }
}
