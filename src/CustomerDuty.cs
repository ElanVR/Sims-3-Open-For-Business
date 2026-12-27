using System;
using System.Collections.Generic;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.Interactions;
using Sims3.Gameplay.Socializing;
namespace Elanvr.OpenForBusiness
{
 public static class CustomerDuty
 {
  public static void Acquire(VisitData visit)
  {
   Sim sim=visit==null?null:visit.Sim;
   if(sim==null||sim.IsSelectable||!visit.Held||sim.Autonomy==null||visit.AutonomyLocked)return;
   sim.Autonomy.IncrementAutonomyDisabled();visit.AutonomyLocked=true;
  }
  public static void Release(VisitData visit)
  {
   if(visit==null||!visit.AutonomyLocked)return;Sim sim=visit.Sim;
   if(sim!=null&&sim.Autonomy!=null)sim.Autonomy.DecrementAutonomyDisabled();visit.AutonomyLocked=false;
  }
  public static bool Protected(VisitData visit)
  {return visit!=null&&visit.Held&&(visit.DiningParty!=null&&!visit.DiningParty.ReservationReleased||visit.Pending||visit.AdmissionPending||!visit.Completed&&visit.BasketCount>0);}
  public static void Refresh(VisitData visit)
  {
   if(!Protected(visit)){Release(visit);return;}Acquire(visit);
   Sim sim=visit.Sim;if(sim==null||sim.IsSelectable||sim.InteractionQueue==null)return;
   foreach(InteractionInstance action in new List<InteractionInstance>(sim.InteractionQueue.InteractionList)){
    if(action==null||action.GetType().Namespace==typeof(CustomerDuty).Namespace||EmployeeDuty.ChildCare(action))continue;
    if(!action.Autonomous&&!(action is SocialInteraction))continue;
    string type=action.GetType().FullName;
    // Resets and emergencies must be able to interrupt the shopping role.
    if(type.Contains("Fire")||type.Contains("Escape")||type.Contains("Die")||type.Contains("Hospital")||type.Contains("ReactTo"))continue;
    sim.InteractionQueue.CancelInteraction(action,false);
   }
   EmployeeDuty.CancelIncomingSocials(sim);
  }
 }
}
