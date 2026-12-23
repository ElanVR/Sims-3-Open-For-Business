using System;
using Sims3.Gameplay.Actors;
namespace Elanvr.OpenForBusiness
{
 // New courses retain already-comped, served prices until the same real
 // receipt settles the accumulated account. Empty plates are not new food.
 public static class RestaurantCourses
 {
  public static int Due(RestaurantDiner d)
  {if(d==null||d.Removed||d.Receipt.Completed)return 0;return (int)Math.Min(Int32.MaxValue,(long)d.CarriedBill+(d.Served&&!d.Complimentary?d.Price:0));}
  public static bool CanOrder(RestaurantParty p)
  {return RestaurantService.Handles(p)&&RestaurantFlow.IsLive(p)&&p.PlayerParty&&p.Stage==RestaurantStage.WaitingBill&&(p.AllEaten||p.VisitorFlow&&(p.OriginalDiningState==99||p.OriginalDiningState==RestaurantRules.FinalState))&&!p.Receipt.Completed&&!p.Receipt.InFlight&&!RestaurantPeers.HasPending(p);}
  public static bool RequestVisitor(Sim actor,RestaurantParty p)
  {
   RestaurantDiner member=actor==null?null:RestaurantFlow.Member(p,actor.SimDescription.SimDescriptionId);
   if(!CanOrder(p)||!p.VisitorFlow||member==null)return false;
   p.VisitorResumeSeating=!p.SeatingReserved;foreach(RestaurantDiner d in p.Diners)if(!d.Removed&&!RestaurantNative.IsSeated(d))p.VisitorResumeSeating=true;
   p.VisitorNextCourse=true;RestaurantService.SetStage(p,RestaurantStage.ClearingCourse,p.OriginalDiningState==99?99:RestaurantRules.FinalState);RestaurantDiagnostics.Event(p,"VISITOR_ORDER_MORE_REQUESTED",member);return true;
  }
  public static bool Order(Sim actor,RestaurantParty p,bool group,bool water)
  {
   RestaurantDiner member=actor==null?null:RestaurantFlow.Member(p,actor.SimDescription.SimDescriptionId);if(member==null||!CanOrder(p))return false;
   RestaurantDiner choice=new RestaurantDiner{SimId=member.SimId,MenuDecision=2,MenuPricePercent=member.MenuPricePercent};
   if(water)RestaurantMenu.QuoteWater(p,choice);else RestaurantMenuDialog.Choose(actor,p,choice,false);
   if(choice.FoodGuid==0||!CanOrder(p))return false;
   foreach(RestaurantDiner d in p.Diners)if(!d.Removed&&(group||d==member))d.NextCourseGuid=choice.FoodGuid;
   RestaurantService.SetStage(p,RestaurantStage.ClearingCourse,RestaurantRules.FinalState);return true;
  }
  public static bool Tick(BusinessSession session,RestaurantParty p)
  {
   if(p.Stage!=RestaurantStage.ClearingCourse)return false;
   bool dirty=false;
   foreach(RestaurantDiner d in p.Diners)if(d.Plate!=null&&!d.Plate.HasBeenDestroyed){dirty=true;if(!RestaurantFlow.HasTask(p,d,RestaurantTask.Clean)&&Bootstrap.Now>=d.NextAction){Sim waiter=RestaurantFlow.Worker(session,StaffJob.Waiter);if(waiter!=null)RestaurantNative.QueueClean(waiter,p,d);}}
   if(dirty)return true;
   foreach(RestaurantDiner d in p.Diners)if(!d.Removed&&d.NextCourseGuid!=0&&d.NextCourseGuid!=1000){RestaurantMenuEntry entry=RestaurantMenu.Find(d.NextCourseGuid);if(entry==null||!p.Business.RestaurantMenuGuids.Contains(d.NextCourseGuid)){foreach(RestaurantDiner clear in p.Diners)clear.NextCourseGuid=0;RestaurantService.SetStage(p,RestaurantStage.WaitingBill,RestaurantRules.FinalState);return true;}}
   RestaurantService.DiscardTray(p);p.Kitchen=null;p.ChefId=0;p.CookVariant=0;p.ChefSkill=0;p.BatchReady=p.BatchServing=p.BatchDelivered=p.TrayReturned=false;p.ServeUpscaleChosen=p.ServeUpscale=false;p.TrayOutcomeChosen=p.TrayWillDrop=p.TrayDropped=p.DropEffectApplied=p.WaiterPracticeAwarded=false;
   foreach(RestaurantDiner d in p.Diners)if(!d.Removed){
    if(p.VisitorNextCourse){d.AutoWaitCycles=0;d.AutoWaitPenaltyApplied=false;d.SeatedMenuReads=0;d.MenuReviewed=false;d.RestaurantEventRecorded=d.GroupEventRecorded=false;}
    d.SkipCurrentCourse=!p.VisitorNextCourse&&d.NextCourseGuid==0;if(d.SkipCurrentCourse)continue;
    uint guid=d.NextCourseGuid;d.NextCourseGuid=0;
    d.CarriedBill=Due(d);if(d.Receipt.Completed)d.Receipt=new Receipt();
    d.Plate=null;d.Prepared=d.Ordered=d.Served=d.Eaten=d.SupplyCharged=d.CompChosen=d.CookingOutcomeChosen=d.Burnt=d.DropRequested=false;
    d.Complimentary=d.FreeMealGranted=false;d.MealReviewRecorded=d.BillReviewRecorded=false;d.WaitPenaltyUnits=0;d.FoodGuid=0;d.RecipeKey=null;d.Price=0;d.SupplyCost=0;d.Kitchen=null;d.ChefId=0;d.WaterRequested=d.WaterConsumed=false;
    if(guid==1000)RestaurantMenu.QuoteWater(p,d);else if(guid!=0)RestaurantMenu.Quote(p,d,guid);
   }
   bool rejoin=p.VisitorFlow&&p.VisitorResumeSeating;p.VisitorResumeSeating=false;p.VisitorNextCourse=false;p.OrderSubmitted=false;p.OrderTaking=false;p.WaitStarted=Bootstrap.Now;
   if(rejoin){p.SeatingReserved=true;p.HostCompleted=true;p.HostReturned=true;p.HostReserved=false;p.ReceptionComplete=true;p.EscortStarted=p.EscortArrived=true;p.EscortFailed=false;RestaurantSeating.Hold(p);foreach(RestaurantDiner d in p.Diners)if(!d.Removed){d.Followed=true;d.Seated=RestaurantNative.IsSeated(d);}RestaurantService.SetStage(p,RestaurantStage.Seating,RestaurantRules.SeatingState);}
   else RestaurantService.SetStage(p,RestaurantStage.WaitingOrder,RestaurantRules.WaitingOrderState);
   foreach(RestaurantDiner d in p.Diners)if(!d.Removed&&!d.SkipCurrentCourse&&(!rejoin||d.Seated))RestaurantNative.QueueWait(p,d);
   RestaurantDiagnostics.Event(p,"NEXT_COURSE: unpaid account preserved",null);return true;
  }
 }
}
