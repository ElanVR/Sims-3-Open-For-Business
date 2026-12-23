using System;
using System.Collections.Generic;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.Autonomy;
using Sims3.Gameplay.Core;
using Sims3.Gameplay.Interactions;

namespace Elanvr.OpenForBusiness
{
 // TS2's alternate visitor controller runs before ordinary lot autonomy.
 // In TS3 a customer can arrive independently of our population controller.
 public static class TicketVisitors
 {
  public static bool Eligible(Sim sim,BusinessSession session)
  {
   if(sim==null||sim.HasBeenDestroyed||sim.SimDescription==null||sim.Household==null||sim.IsSelectable||!sim.IsHuman||!sim.SimDescription.ChildOrAbove||sim.SimDescription.IsDead||sim.IsSleeping||sim.LotCurrent!=session.Lot||TicketAdmission.Exempt(sim,session.Business)||TicketAdmission.RefusedHere(session.Business,sim.SimDescription.SimDescriptionId)||Market.IsEmployeeAnywhere(sim.SimDescription.SimDescriptionId)||sim.Occupation!=null&&sim.Occupation.IsAtWork)return false;
   return sim.SimDescription.CareerManager==null||sim.SimDescription.CareerManager.School==null||!sim.SimDescription.CareerManager.School.IsAtWork;
  }
  public static void Observe(BusinessSession session)
  {
   if(session==null||!session.Business.Open||!TicketAdmission.Controlled(session.Business)||!session.Business.AdmissionEnabled||TicketAdmission.ExistingMachine(session.Business)==null)return;
   foreach(Sim sim in session.Lot.GetSims()){
    if(!Eligible(sim,session)||Market.Visit(sim)!=null||sim.Autonomy==null||!sim.Autonomy.AllowedToRunMetaAutonomy||Blocking(sim,session.Lot)!=null)continue;
    VisitData visit=session.Admit(sim);if(visit!=null){visit.Phase=VisitPhase.Browsing;visit.NextAction=Bootstrap.Now;Bootstrap.Trace("TICKET_VISITOR_FOUND; lot="+session.Business.LotId+"; sim="+visit.SimId);}
   }
  }
  private static bool Replaceable(InteractionInstance action,Sim sim,Lot lot)
  {
   if(action==null)return true;
   // A recruited VisitCommunityLot can remain queued after its route arrives.
   // Retire only travel to THIS lot, never travel to work/home/another venue.
   if((action is VisitCommunityLot||action is GoToLot)&&action.Target==lot&&sim.LotCurrent==lot)return true;
   if(action.GetType().Namespace==typeof(TicketVisitors).Namespace)return false;
   string name=action.GetType().FullName;
   if(name.Contains("Fire")||name.Contains("Escape")||name.Contains("Hospital")||name.Contains("Die")||name.Contains("ReactTo")||name.Contains("GoHome")||name.Contains("Eat")||name.Contains("Sleep")||name.Contains("Toilet")||name.Contains("Shower")||name.Contains("Bath"))return false;
   return action.Autonomous||action.GetPriority().Level<=InteractionPriorityLevel.Autonomous;
  }
  public static InteractionInstance Blocking(Sim sim,Lot lot)
  {
   if(sim==null||sim.InteractionQueue==null)return sim==null?null:sim.CurrentInteraction;
   if(!Replaceable(sim.CurrentInteraction,sim,lot))return sim.CurrentInteraction;
   foreach(InteractionInstance action in sim.InteractionQueue.InteractionList)if(!Replaceable(action,sim,lot))return action;
   return null;
  }
  public static bool Prepare(VisitData visit)
  {
   Sim sim=visit.Sim;if(sim==null||sim.InteractionQueue==null||sim.IsSelectable)return false;Lot lot=Registry.Lot(visit.Business);
   InteractionInstance blocker=Blocking(sim,lot);if(blocker!=null){Bootstrap.Trace("TICKET_WAIT; sim="+visit.SimId+"; action="+blocker.GetType().FullName);return false;}
   CustomerDuty.Acquire(visit);
   foreach(InteractionInstance action in new List<InteractionInstance>(sim.InteractionQueue.InteractionList))if(action!=null&&Replaceable(action,sim,lot))sim.InteractionQueue.CancelInteraction(action,false);
   return true;
  }
 }
}
