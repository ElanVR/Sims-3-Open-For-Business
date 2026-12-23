using System;
using Sims3.Gameplay.EventSystem;
namespace Elanvr.OpenForBusiness
{
 // Native restaurant/dining events feed TS3 wishes, opportunities and memory
 // listeners. Publish only after the real meal finishes; water is no meal.
 public static class RestaurantSocialEvents
 {
  public static void Ate(RestaurantParty p,RestaurantDiner d)
  {
   if(d==null||d.WaterRequested||!d.Served||!d.Eaten||d.RestaurantEventRecorded||d.Sim==null)return;
   d.RestaurantEventRecorded=true;
#if GAME
   RestaurantCoupons.RecordMeal(p,d);
#endif
   try{EventTracker.SendEvent(EventTypeId.kAteAtRestaurant,d.Sim,p.Podium);}
   catch(Exception ex){Bootstrap.Error("Restaurant.DiningEvent",ex);}
   if(!p.AllEaten)return;int count=0;foreach(RestaurantDiner other in p.Diners)if(!other.Removed&&!other.WaterRequested)count++;
   if(count<2)return;
   foreach(RestaurantDiner other in p.Diners)if(!other.Removed&&other.RestaurantEventRecorded&&!other.GroupEventRecorded&&other.Sim!=null){
    other.GroupEventRecorded=true;try{EventTracker.SendEvent(EventTypeId.kAteAtRestaurantWithOthers,other.Sim,p.Podium);foreach(RestaurantDiner companion in p.Diners)if(companion!=other&&!companion.Removed&&companion.Sim!=null)EventTracker.SendEvent(EventTypeId.kAteAtRestaurantWithSim,other.Sim,companion.Sim);}catch(Exception ex){Bootstrap.Error("Restaurant.GroupDiningEvent",ex);}
   }
  }
 }
}
