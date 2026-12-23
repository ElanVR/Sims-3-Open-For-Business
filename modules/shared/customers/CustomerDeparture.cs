using System;using System.Collections.Generic;
using Sims3.Gameplay.Abstracts;using Sims3.Gameplay.Actors;using Sims3.Gameplay.ActorSystems;using Sims3.Gameplay.Careers;using Sims3.Gameplay.Core;using Sims3.Gameplay.Interactions;using Sims3.SimIFace;
namespace Elanvr.OpenForBusiness
{
 [Persistable]public sealed class CustomerDepartureRequest
 {
  public InteractionDefinition Definition;public GameObject Target;public InteractionPriority Priority;
  public bool Autonomous,Cancellable,Work;public Receipt Receipt;
  [Persistable(false)]public bool Queued,Busy;
 }
 public static class CustomerDeparture
 {
  private static bool Live(VisitData v,Sim sim)
  {return Bootstrap.Ready&&!ModRemoval.InProgress&&v!=null&&v.Business!=null&&v.Receipt!=null&&sim!=null&&!sim.HasBeenDestroyed&&!sim.IsSelectable&&sim.Household!=Sims3.Gameplay.CAS.Household.ActiveHousehold&&v.Held&&!v.Completed&&v.BasketCount>0&&v.Phase!=VisitPhase.Leaving&&sim.LotCurrent!=null&&sim.LotCurrent.LotId==v.Business.LotId&&Market.Visit(sim,v.Business)==v&&!CustomerBehaviour.Brain(v).Abandoning;}
  private static bool Emergency(Sim sim)
  {
   if(sim.SimDescription.IsDead||sim.BuffManager!=null&&sim.BuffManager.HasElement(BuffNames.OnFire))return true;
   foreach(InteractionInstance action in sim.InteractionQueue.InteractionList){if(action==null)continue;string name=action.GetType().FullName;if(name.Contains("Fire")||name.Contains("Escape")||name.Contains("Hospital")||name.Contains("Dying")||name.Contains("Emergency"))return true;}return false;
  }
  private static bool Work(InteractionInstance action){return action is WorkInRabbitHole;}
  private static bool Departure(InteractionInstance action,Sim sim)
  {return action!=null&&!action.Cancelled&&action.CancellableByPlayer&&action.InteractionDefinition!=null&&action.GetType().Assembly!=typeof(CustomerDeparture).Assembly&&(Work(action)||(action is GoHome||action is GoToLot||action is VisitCommunityLot)&&action.Target!=sim.LotCurrent);}
  // Called by the existing synchronous queue observer, not from a UI or route
  // callback which can yield. Native scripted GoHome can be Autonomous=false.
  public static void Observe(Sim sim)
  {
   if(sim==null||sim.InteractionQueue==null)return;VisitData v=Market.Visit(sim);if(!Live(v,sim)||Emergency(sim))return;
   CustomerDepartureRequest request=v.Departure;if(request!=null&&request.Busy)return;bool changed=false;
   if(request!=null&&request.Receipt!=v.Receipt){v.Departure=null;request=null;}
   if(request!=null)request.Busy=true;
   try{
    foreach(InteractionInstance action in new List<InteractionInstance>(sim.InteractionQueue.InteractionList)){
     if(!Departure(action,sim))continue;GameObject target=action.Target as GameObject;if(target==null||target.HasBeenDestroyed)continue;
     if(request==null){request=new CustomerDepartureRequest{Receipt=v.Receipt,Busy=true};v.Departure=request;}
     if(request.Definition==null||Work(action)&&!request.Work){request.Definition=action.InteractionDefinition;request.Target=target;request.Priority=action.GetPriority();request.Autonomous=action.Autonomous;request.Cancellable=action.CancellableByPlayer;request.Work=Work(action);}
     CustomerBehaviour.Brain(v).WantsToLeave=true;changed=true;
     Bootstrap.Trace("CUSTOMER_DEPARTURE_DEFERRED; sim="+v.SimId+"; action="+action.GetType().FullName+"; basket="+v.BasketCount+"; phase="+v.Phase+"; autonomous="+action.Autonomous);
     sim.InteractionQueue.CancelInteraction(action,false);
    }
   }finally{if(request!=null)request.Busy=false;}
   if(changed)Schedule(v,sim,request);
  }
  private static void Schedule(VisitData v,Sim sim,CustomerDepartureRequest request)
  {
   if(request.Queued)return;request.Queued=true;int generation=Bootstrap.Generation;
   Bootstrap.Defer(delegate{
    request.Queued=false;if(generation!=Bootstrap.Generation||v.Departure!=request||request.Receipt!=v.Receipt||!Live(v,sim))return;
    Observe(sim);if(!Live(v,sim)||Emergency(sim))return;BusinessSession session=Market.Session(v.Business,false);if(session==null||session.SituationExited)return;
    // BeginCheckout does not reset patience or reservations if already waiting.
    session.BeginCheckout(v);Bootstrap.Trace("CUSTOMER_DEPARTURE_CHECKOUT; sim="+v.SimId+"; phase="+v.Phase+"; pending="+v.Pending);
   });
  }
  public static bool Resume(VisitData v,bool settled)
  {
   CustomerDepartureRequest request=v.Departure;v.Departure=null;Sim sim=v.Sim;
   if(!settled||request==null||request.Receipt!=v.Receipt||request.Definition==null||request.Target==null||request.Target.HasBeenDestroyed||!Bootstrap.Ready||ModRemoval.InProgress||sim==null||sim.HasBeenDestroyed||sim.IsSelectable||sim.Household==Sims3.Gameplay.CAS.Household.ActiveHousehold||sim.InteractionQueue==null||sim.LotCurrent==null||sim.LotCurrent.LotId!=v.Business.LotId||Emergency(sim))return false;
   // Create a fresh native interaction: a cancelled instance retains exit,
   // route and callback state and must never be queued again.
   InteractionInstance next=null;bool queued=false;try{next=request.Definition.CreateInstance(request.Target,sim,request.Priority,request.Autonomous,request.Cancellable);queued=next!=null&&sim.InteractionQueue.Add(next);}catch(ResetException){throw;}catch(Exception ex){Bootstrap.Error("CustomerDeparture.Resume",ex);}
   Bootstrap.Trace("CUSTOMER_DEPARTURE_RESUMED; sim="+v.SimId+"; paid="+v.Completed+"; queued="+queued+"; action="+(next==null?"none":next.GetType().FullName));return queued;
  }
 }
}
