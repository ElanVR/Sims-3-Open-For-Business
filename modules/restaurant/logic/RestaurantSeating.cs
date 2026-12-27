using System;
using System.Collections.Generic;
using Sims3.Gameplay.Abstracts;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.ActorSystems;
using Sims3.Gameplay.Interfaces;
using Sims3.Gameplay.ObjectComponents;
using Sims3.Gameplay.Objects;
using Sims3.Gameplay.Objects.CookingObjects;
using Sims3.Gameplay.Objects.Counters;
using Sims3.SimIFace;

namespace Elanvr.OpenForBusiness
{
 // A restaurant reservation must reach the native chair use list. Never set
 // SitData.ContainedSim: that records an actual seated Sim, not a booking.
 public static class RestaurantSeating
 {
  private static Sim Holder(RestaurantParty p,GameObject chair)
  {
   foreach(RestaurantDiner d in p.Diners)if(!d.Removed&&d.Chair==chair)return d.Sim;
   foreach(RestaurantDiner d in p.Diners)if(!d.Removed&&d.Sim!=null)return d.Sim;
   return null;
  }
  private static List<GameObject> Chairs(RestaurantParty p)
  {
   List<GameObject> result=new List<GameObject>();
   foreach(RestaurantDiner d in p.Diners)if(!d.Removed&&d.Chair!=null&&!d.Chair.HasBeenDestroyed){
    if(!result.Contains(d.Chair))result.Add(d.Chair);
    IEatingSurface surface=d.Table as IEatingSurface;if(surface==null||d.Table is Counter||surface.FoodSlotPairs==null)continue;
    foreach(SlotPair pair in surface.FoodSlotPairs){GameObject chair=pair==null?null:d.Table.GetContainedObject(pair.ChairSlot)as GameObject;if(chair!=null&&!chair.HasBeenDestroyed&&SittingHelpers.CastToSittable(chair)!=null&&!result.Contains(chair))result.Add(chair);}
   }return result;
  }
  private static Sim Occupant(GameObject chair)
  {
   ISittable sittable=SittingHelpers.CastToSittable(chair);if(sittable==null||sittable.PartComponent==null||sittable.PartComponent.PartDataList==null)return null;
   foreach(PartData part in sittable.PartComponent.PartDataList.Values){SitData seat=part as SitData;if(seat!=null&&seat.ContainedSim!=null)return seat.ContainedSim;}return null;
  }
  private static bool Member(RestaurantParty p,Sim sim)
  {foreach(RestaurantDiner d in p.Diners)if(!d.Removed&&d.Sim==sim)return true;return false;}
  private static void ReleaseOne(RestaurantSeatHold hold)
  {
   if(!hold.Added)return;hold.Added=false;GameObject chair=hold.Chair;Sim sim=hold.Holder;if(chair==null||chair.HasBeenDestroyed||sim==null||!chair.IsActorUsingMe(sim))return;
   int references=0;foreach(Sim user in chair.ActorsUsingMe)if(user==sim)references++;
   // Preserve the native sitting reference if a reset already cleared ours.
   if(references>1||sim.Posture==null||sim.Posture.Container!=chair)chair.RemoveFromUseList(sim);
  }
  public static void Release(RestaurantParty p)
  {if(p.SeatHolds==null)return;foreach(RestaurantSeatHold hold in p.SeatHolds)ReleaseOne(hold);p.SeatHolds.Clear();}
  public static void Hold(RestaurantParty p)
  {
   if(p.SeatHolds==null)p.SeatHolds=new List<RestaurantSeatHold>();if(!p.SeatingReserved||p.ReservationReleased){Release(p);return;}
   List<GameObject> chairs=Chairs(p);
   foreach(RestaurantSeatHold hold in new List<RestaurantSeatHold>(p.SeatHolds))if(!chairs.Contains(hold.Chair)||hold.Holder!=Holder(p,hold.Chair)){ReleaseOne(hold);p.SeatHolds.Remove(hold);}
   foreach(GameObject chair in chairs){Sim sim=Holder(p,chair);if(sim==null||sim.HasBeenDestroyed)continue;Sim occupant=Occupant(chair);if(occupant!=null&&!Member(p,occupant))continue;
    RestaurantSeatHold owned=null;foreach(RestaurantSeatHold hold in p.SeatHolds)if(hold.Chair==chair){owned=hold;break;}
    if(owned==null){owned=new RestaurantSeatHold{Chair=chair,Holder=sim};p.SeatHolds.Add(owned);}
    if(!chair.IsActorUsingMe(sim)){chair.AddToUseList(sim);owned.Added=true;}
   }
  }
  // 0.40.9: a free chair nobody can walk to (Sims talking beside it) refused the same diner forever.
  // After SeatRefusalLimit native refusals in a row that chair is avoided for a while and the group
  // moves to other seats, exactly as in a seat conflict; without other seats it keeps trying.
  private const int SeatRefusalLimit=3;private const double SeatAvoidMinutes=60;
  private sealed class SeatRefusal{public GameObject Chair;public int Count;public Dictionary<GameObject,double> Avoid=new Dictionary<GameObject,double>();}
  private static readonly Dictionary<RestaurantDiner,SeatRefusal> Refusals=new Dictionary<RestaurantDiner,SeatRefusal>();
  public static void SeatResult(RestaurantDiner d,bool seated)
  {
   if(d==null)return;if(seated||d.Chair==null){Refusals.Remove(d);return;}
   SeatRefusal r;if(!Refusals.TryGetValue(d,out r)){if(Refusals.Count>64)Refusals.Clear();r=new SeatRefusal();Refusals[d]=r;}
   if(r.Chair!=d.Chair){r.Chair=d.Chair;r.Count=0;}if(++r.Count>=SeatRefusalLimit)r.Avoid[d.Chair]=Bootstrap.Now+SeatAvoidMinutes;
  }
  public static bool Avoided(RestaurantParty p,GameObject chair)
  {double until;SeatRefusal r;foreach(RestaurantDiner d in p.Diners)if(!d.Removed&&Refusals.TryGetValue(d,out r)&&r.Avoid.TryGetValue(chair,out until)&&Bootstrap.Now<until&&until-Bootstrap.Now<=SeatAvoidMinutes)return true;return false;}
  private static bool RelocateRefused(BusinessSession session,RestaurantParty p)
  {
   bool refused=false;SeatRefusal r;
   foreach(RestaurantDiner d in p.Diners)if(!d.Removed){if(d.Served&&!d.WaterRequested)return false;if(!RestaurantNative.IsSeated(d)&&d.Chair!=null&&Refusals.TryGetValue(d,out r)&&r.Chair==d.Chair&&r.Count>=SeatRefusalLimit)refused=true;}
   if(!refused||Bootstrap.Now<p.NextSeatRecovery||!RestaurantFlow.OnlyHostActive(p)||RestaurantPeers.HasPending(p))return false;
   p.NextSeatRecovery=Bootstrap.Now+5;if(!RestaurantFlow.Reserve(session,p))return false;
   foreach(RestaurantDiner d in p.Diners)if(!d.Removed){RestaurantNative.FinishWait(p,d.Sim);d.Seated=RestaurantNative.IsSeated(d);}
   RestaurantDiagnostics.Event(p,"SEAT_UNREACHABLE_RELOCATED: order and prepared food retained",null);return true;
  }
  public static bool Refresh(BusinessSession session,RestaurantParty p)
  {
   Hold(p);if(!p.SeatingReserved||p.ReservationReleased)return true;
   GameObject blocked=null;Sim outsider=null;
   foreach(GameObject chair in Chairs(p)){Sim sim=Occupant(chair);if(sim!=null&&!Member(p,sim)){blocked=chair;outsider=sim;break;}}
   if(blocked==null)foreach(RestaurantDiner d in p.Diners)if(!d.Removed&&!d.Served&&d.Table!=null&&!d.Table.HasBeenDestroyed){GameObject food=d.Table.GetContainedObject(d.FoodSlot)as GameObject;if(food!=null&&food!=d.Plate){blocked=d.Chair;break;}}
   if(blocked==null){p.SeatBlockedAt=0;return !RelocateRefused(session,p);}
   bool served=false,assigned=false;foreach(RestaurantDiner d in p.Diners)if(!d.Removed){if(d.Served&&!d.WaterRequested)served=true;if(d.Chair==blocked)assigned=true;}
   if(served&&!assigned){p.SeatBlockedAt=0;return true;}
   if(p.SeatBlockedAt<=0){p.SeatBlockedAt=Bootstrap.Now;RestaurantDiagnostics.Event(p,"SEAT_CONFLICT chair="+blocked.ObjectId+"; outsider="+(outsider==null?"food_slot":outsider.ObjectId.ToString()),null);}
   // Do not move plates already served, cancel another Sim's action or push
   // an outsider out of their posture. A pending native action exits first.
   if(!served&&!RestaurantFlow.HasActiveAction(p)&&!RestaurantPeers.HasPending(p)&&Bootstrap.Now>=p.NextSeatRecovery){
    p.NextSeatRecovery=Bootstrap.Now+5;
    if(RestaurantFlow.Reserve(session,p)){foreach(RestaurantDiner d in p.Diners)if(!d.Removed){RestaurantNative.FinishWait(p,d.Sim);d.Seated=RestaurantNative.IsSeated(d);}p.SeatBlockedAt=0;RestaurantDiagnostics.Event(p,"SEAT_CONFLICT_RELOCATED: order and prepared food retained",null);return false;}
   }
   if(Bootstrap.Now-p.SeatBlockedAt>=20){p.RecoveryInvalid=true;RestaurantDiagnostics.Fault(p,"Seating","ReservedSeatUnavailable; cancel without charging unserved food");}
   // Spare occupied seats cannot invalidate food already delivered. Exact
   // diner seating and food-slot checks still guard the native eat action.
   return served;
  }
  public static void Stop()
  {Refusals.Clear();foreach(BusinessSession session in new List<BusinessSession>(Market.Sessions))foreach(RestaurantParty p in new List<RestaurantParty>(session.DiningParties))Release(p);}
 }
}
