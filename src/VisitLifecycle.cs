using System;
using Sims3.Gameplay.Abstracts;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.Core;
using Sims3.Gameplay.Interactions;
namespace Elanvr.OpenForBusiness
{
 public static class VisitLifecycle
 {
  public static InteractionInstance Travel(Sim sim,Lot destination)
  {
   if(sim==null||sim.InteractionQueue==null)return null;
   InteractionInstance current=sim.CurrentInteraction;
   if(current!=null&&current.Target==destination&&(current is VisitCommunityLot||current is GoToLot))return current;
   foreach(InteractionInstance action in sim.InteractionQueue.InteractionList)if(action!=null&&action.Target==destination&&(action is VisitCommunityLot||action is GoToLot))return action;
   return null;
  }
  public static bool OtherBusiness(BusinessSession session,Sim sim)
  {
   if(sim==null||sim.SimDescription==null)return false;
   foreach(BusinessSession other in Market.Sessions)if(other!=session&&!other.SituationExited&&other.Business!=null&&other.Lot==sim.LotCurrent){
    StaffData employee=other.Business.Employee(sim.SimDescription.SimDescriptionId);
    if(other.Find(sim.SimDescription.SimDescriptionId)!=null||employee!=null&&!employee.Quit&&!employee.SentHome)return true;
   }
   return false;
  }
  public static bool Prune(BusinessSession session,VisitData visit,bool recovering)
  {
   Sim sim=visit==null?null:visit.Sim;if(session==null||visit==null||sim==null||sim.HasBeenDestroyed||sim.InteractionQueue==null)return false;
   RestaurantParty party=visit.DiningParty;
   if(party!=null){
    RestaurantDiner diner=RestaurantFlow.Member(party,visit.SimId);
    bool linked=party.Business==session.Business&&!party.ReservationReleased&&session.DiningParties.Contains(party)&&diner!=null;
    if(linked)return false; // The restaurant controller settles its live diners.
    if(party.ReservationReleased||party.Business!=session.Business||diner==null)visit.DiningParty=null;
    return Drop(session,visit,"orphan_dining_party");
   }
   if(sim.LotCurrent==session.Lot){visit.ArrivalAction=null;return false;}
   if(visit.Phase!=VisitPhase.Arriving)return !recovering&&Crossing(session.Lot,sim)||Drop(session,visit,"left_business_lot");
   if(sim.IsSelectable||sim.Occupation!=null&&sim.Occupation.IsAtWork)return Drop(session,visit,"arrival_interrupted");
   InteractionInstance travel=Travel(sim,session.Lot);
   if(travel!=null){visit.ArrivalAction=travel;visit.ArrivalAttempted=true;return false;}
   // Car trips can continue under LeaderGoHereWith / Terrain.GoHere (TS3 car routing, NRaas
   // GoHere): the journey is still under way, so the customer keeps the visit for a while.
   if(visit.ArrivalAttempted&&Bootstrap.Now-visit.Started<ArrivalGrace&&Driving(sim))return false;
   // A new, idle recruit gets its initial journey. A finished/failed journey,
   // foreign activity or restored orphan does not reserve a customer forever.
   if(!recovering&&!visit.ArrivalAttempted&&!BusinessSession.HasPendingInteraction(sim))return false;
   return Drop(session,visit,"arrival_no_longer_queued");
  }
  // 0.40.10: the route to a shelf, a table or the queue may step over the edge of the lot. A customer busy with one of
  // the mod's own actions on something of this lot has not left: the visit is only suspended until the Sim is back.
  public static bool Crossing(Lot lot,Sim sim)
  {
   InteractionInstance action=sim==null||lot==null?null:sim.CurrentInteraction;if(action==null||action.GetType().Namespace!=typeof(VisitLifecycle).Namespace)return false;
   GameObject target=action.Target as GameObject;return target!=null&&target.LotCurrent==lot;
  }
  public const double ArrivalGrace=180;
  public static bool Driving(Sim sim)
  {
   if(sim==null||sim.InteractionQueue==null)return false;if(sim.Posture is Sims3.Gameplay.Objects.Vehicles.SittingInVehicle)return true;
   InteractionInstance current=sim.CurrentInteraction;if(current is Sims3.Gameplay.Objects.Vehicles.LeaderGoHereWith||current is Terrain.GoHere)return true;
   foreach(InteractionInstance action in sim.InteractionQueue.InteractionList)if(action is Sims3.Gameplay.Objects.Vehicles.LeaderGoHereWith||action is Terrain.GoHere)return true;
   return false;
  }
  private static bool Drop(BusinessSession session,VisitData visit,string reason)
  {Bootstrap.Trace("VISIT_PRUNED; lot="+session.Business.LotId+"; sim="+visit.SimId+"; reason="+reason);session.Remove(visit,false);return true;}
 }
}
