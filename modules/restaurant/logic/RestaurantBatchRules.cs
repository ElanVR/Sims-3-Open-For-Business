using System;
using System.Collections.Generic;
namespace Elanvr.OpenForBusiness
{
 // Group service follows the original podium/server controller. A routed
 // waiter or a clip ending cannot acknowledge food that was not placed.
 public static class RestaurantBatchRules
 {
  public static bool CanStart(IList<RestaurantDiner> diners)
  {
   if(diners==null)return false;bool any=false;
   foreach(RestaurantDiner d in diners)if(d!=null&&!d.Removed&&!d.SkipCurrentCourse&&!d.WaterRequested){any=true;if(!d.Ordered||d.FoodGuid==0||d.Served||d.Eaten)return false;}
   return any;
  }
  public static bool CourseServed(IList<RestaurantDiner> diners)
  {
   if(diners==null)return false;bool any=false;
   foreach(RestaurantDiner d in diners)if(d!=null&&!d.Removed&&!d.SkipCurrentCourse){any=true;if(!d.Served)return false;}
   return any;
  }
  public static bool CanBeginEating(RestaurantParty party,RestaurantDiner diner)
  {return party!=null&&diner!=null&&!diner.Removed&&!diner.SkipCurrentCourse&&diner.Served&&!diner.Eaten&&(party.ServiceVersion==0||party.BatchDelivered&&CourseServed(party.Diners));}
  public static int GroupChefSkill(int snapshot)
  {return Math.Max(0,Math.Min(10,snapshot));}
  public static bool RequireFreshPreparation(RestaurantParty party)
  {if(party==null||party.BatchReady||party.BatchDelivered)return false;foreach(RestaurantDiner d in party.Diners)if(!d.Removed&&(d.Plate!=null||d.Served))return false;return true;}
 }
}
