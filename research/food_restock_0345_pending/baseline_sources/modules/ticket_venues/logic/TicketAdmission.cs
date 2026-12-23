using System;
using System.Collections.Generic;
using Sims3.Gameplay;
using Sims3.Gameplay.Abstracts;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.Autonomy;
using Sims3.Gameplay.Core;
using Sims3.Gameplay.Interactions;
using Sims3.Gameplay.Objects.ElanvrBusiness;
using Sims3.Gameplay.Utilities;
using Sims3.SimIFace;
using Sims3.UI;
namespace Elanvr.OpenForBusiness
{
 public static class TicketAdmission
 {
  public static void RecoverProps(){foreach(AdmissionTicketProp prop in Sims3.Gameplay.Queries.GetObjects<AdmissionTicketProp>())if(!prop.HasBeenDestroyed){if(prop.Parent!=null)prop.UnParent();prop.Destroy();}}
  public static bool Controlled(BusinessData b){return b!=null&&b.TicketAdmissionEnabled;}
  // A refusal belongs to this physical visit, including the journey out.
  // Keep it in the persisted business graph until the Sim actually leaves.
  public static bool RefusedHere(BusinessData business,ulong id){return business!=null&&business.AdmissionRefusals!=null&&business.AdmissionRefusals.Contains(id);}
  public static bool Refuse(VisitData visit)
  {
   if(visit==null)return false;bool first=!visit.AdmissionLeaving;visit.AdmissionLeaving=true;
   if(visit.Sim!=null&&!visit.Sim.IsSelectable){if(visit.Business.AdmissionRefusals==null)visit.Business.AdmissionRefusals=new List<ulong>();if(visit.Business.AdmissionRefusals.Contains(visit.SimId))first=false;else visit.Business.AdmissionRefusals.Add(visit.SimId);}
   if(first)Bootstrap.Trace("TICKET_DECLINED; sim="+visit.SimId+"; lot="+visit.Business.LotId+"; leaving=true");return first;
  }
  public static void RefreshFreeList(BusinessData business){if((business.AdmissionFreeList==null||business.AdmissionFreeList.Count==0)&&(business.AdmissionRefusals==null||business.AdmissionRefusals.Count==0))return;Lot lot=Registry.Lot(business);if(lot==null)return;List<ulong> present=new List<ulong>();foreach(Sim sim in lot.GetSims())present.Add(sim.SimDescription.SimDescriptionId);if(business.AdmissionFreeList!=null)foreach(ulong id in new List<ulong>(business.AdmissionFreeList))if(!present.Contains(id))business.AdmissionFreeList.Remove(id);if(business.AdmissionRefusals!=null)foreach(ulong id in new List<ulong>(business.AdmissionRefusals))if(!present.Contains(id))business.AdmissionRefusals.Remove(id);}
  public static bool Considering(VisitData v){return TicketBrowsing.Considering(v);}
  public static bool Remains(VisitData v){Sim sim=v==null?null:v.Sim;return v!=null&&Controlled(v.Business)&&(v.AdmissionAccepted&&v.AdmissionTicket!=0||v.Business.AdmissionFreeList!=null&&v.Business.AdmissionFreeList.Contains(v.SimId))&&!v.AdmissionLeaving&&v.Business.Open&&sim!=null&&!sim.IsSleeping&&!CustomerBehaviour.Brain(v).WantsToLeave&&sim.Motives.GetValue(CommodityKind.Energy)>=-85&&sim.Motives.GetValue(CommodityKind.Hunger)>=-85&&sim.Motives.GetValue(CommodityKind.Bladder)>=-85;}
  // Called by live interactions, never from a pie-menu Test callback.
  public static bool Gate(Sim sim,BusinessData business)
  {
   if(!Controlled(business)||!business.AdmissionEnabled||Exempt(sim,business))return true;if(sim==null||!sim.IsSelectable&&RefusedHere(business,sim.SimDescription.SimDescriptionId))return false;
   BusinessSession session=Market.Session(business,true);VisitData visit=Market.Visit(sim,business)??(sim.IsSelectable?session.AdmitPlayer(sim):session.Admit(sim));
   if(visit==null||visit.AdmissionLeaving&&!sim.IsSelectable)return false;if(Exempt(visit)||visit.AdmissionAccepted&&visit.AdmissionTicket!=0&&!visit.AdmissionLeaving)return true;
   if(!visit.AdmissionPending){TicketMachine machine=Machine(business,sim);if(machine!=null){visit.AdmissionLeaving=false;Queue(visit,machine);}if(sim.IsSelectable)Bootstrap.Notify(sim,global::Elanvr.OpenForBusiness.OFBLocalization.Text("Compra primero el boleto de entrada en la máquina Electrón-Ticket. Después puedes volver a iniciar la compra o pedir mesa."),false);}return false;
  }
  public static void Recover(VisitData visit)
  {visit.AdmissionPending=false;visit.AdmissionDeciding=false;visit.AdmissionAction=null;if(visit.AdmissionTicket!=0&&visit.AdmissionRate<=0)visit.AdmissionRate=visit.Business.AdmissionHourly;if(visit.AdmissionChargeReceipt==null)visit.AdmissionChargeReceipt=new Receipt();visit.AdmissionChargeReceipt.InFlight=false;if(visit.AdmissionChargeReceipt.Completed&&visit.AdmissionChargeUntil>visit.AdmissionPaidUntil)visit.AdmissionPaidUntil=visit.AdmissionChargeUntil;}
  public static bool Exempt(VisitData v){return v!=null&&Exempt(v.Sim,v.Business);}
  public static bool Exempt(Sim sim,BusinessData b){return sim!=null&&b!=null&&(Registry.Owns(sim,b)||b.Employee(sim.SimDescription.SimDescriptionId)!=null||sim.SimDescription.AssignedRole!=null||b.AdmissionFreeList!=null&&b.AdmissionFreeList.Contains(sim.SimDescription.SimDescriptionId));}
  public static TicketMachine Machine(BusinessData b,Sim sim)
  {
   Lot lot=Registry.Lot(b);TicketMachine best=null;float distance=Single.MaxValue;if(lot==null||!b.Open||!b.AdmissionEnabled)return null;
   foreach(TicketMachine machine in lot.GetObjects<TicketMachine>())if(!machine.HasBeenDestroyed&&machine.InWorld&&machine.Enabled&&!machine.InUse&&machine.AvailableTo(sim)){float d=sim==null?0:(sim.Position-machine.Position).LengthSqr();if(d<distance){best=machine;distance=d;}}return best;
  }
  private static double[] Motives(VisitData visit)
  {Sim sim=visit.Sim;return new[]{(double)sim.Motives.GetValue(CommodityKind.Hunger),(double)(sim.MoodManager==null?0:sim.MoodManager.MoodValue),(double)sim.Motives.GetValue(CommodityKind.Bladder),(double)sim.Motives.GetValue(CommodityKind.Energy),(double)sim.Motives.GetValue(CommodityKind.Fun),(double)sim.Motives.GetValue(CommodityKind.Social),(double)sim.Motives.GetValue(CommodityKind.Hygiene),TicketVenueValue.Environment(sim),CustomerBehaviour.Brain(visit).Shopping};}
  public static void End(VisitData v){TicketBrowsing.Forget(v);v.AdmissionAccepted=false;v.AdmissionDeciding=false;v.AdmissionTicket=0;v.AdmissionRate=0;v.AdmissionPaidUntil=0;v.AdmissionChargeUntil=0;v.AdmissionChargeReceipt=new Receipt();v.AdmissionMotives=null;CustomerIndicators.Hide(v);}
  public static TicketMachine ExistingMachine(BusinessData business){Lot lot=Registry.Lot(business);if(lot!=null)foreach(TicketMachine machine in lot.GetObjects<TicketMachine>())if(!machine.HasBeenDestroyed&&machine.InWorld)return machine;return null;}
  public static bool PendingUse(VisitData v){if(!v.AdmissionPending)return false;TicketUse use=v.AdmissionAction;if(use!=null&&v.Sim!=null&&v.Sim.InteractionQueue!=null){if(v.Sim.CurrentInteraction==use)return true;foreach(InteractionInstance action in v.Sim.InteractionQueue.InteractionList)if(action==use)return true;}if(use!=null)use.ReleaseReservation();v.AdmissionPending=false;v.AdmissionDeciding=false;v.AdmissionAction=null;CustomerIndicators.Hide(v);Bootstrap.Trace("TICKET_STALE_ACTION; sim="+v.SimId);return false;}
  public static bool Queue(VisitData v,TicketMachine machine)
  {
   if(v==null||v.Sim==null||!v.Sim.IsSelectable&&(v.AdmissionLeaving||RefusedHere(v.Business,v.SimId))||v.AdmissionPending||machine==null||machine.HasBeenDestroyed||!machine.Enabled||!v.Business.Open||!v.Business.AdmissionEnabled)return false;
   if(v.Completed&&!CustomerBehaviour.ResumeShopping(v))return false;
   if(v.AdmissionTicket!=0&&v.AdmissionAccepted)return true;
   bool queued=false;TicketUse action=null;
   try{action=new TicketUse.Definition(v).CreateInstance(machine,v.Sim,new InteractionPriority(InteractionPriorityLevel.UserDirected),false,true)as TicketUse;
    if(action==null)return false;v.AdmissionPending=true;v.AdmissionAction=action;v.AdmissionAccepted=false;queued=v.Sim.InteractionQueue.Add(action);if(queued)v.AdmissionLeaving=false;Bootstrap.Trace("TICKET_QUEUED; sim="+v.SimId+"; machine="+machine.ObjectId+"; accepted="+queued);return queued;
   }finally{if(!queued&&v.AdmissionAction==action){v.AdmissionPending=false;v.AdmissionAction=null;}}
  }
  public static bool Tick(BusinessSession session,VisitData v,double now)
  {
   if(!Controlled(v.Business))return true;Sim sim=v.Sim;if(sim==null||sim.LotCurrent!=session.Lot)return true;
   if(v.AdmissionLeaving){if(v.BasketCount>0||v.DiningParty!=null)return true;session.Remove(v,!sim.IsSelectable);return false;}
   if(Exempt(v)){if(v.AdmissionTicket!=0)End(v);return true;}
   if(!v.Business.AdmissionEnabled){if(v.AdmissionTicket!=0&&TicketAdmissionRules.Due(now,v.AdmissionPaidUntil))End(v);return true;}
   if(v.AdmissionTicket==0){
    if(v.BasketCount>0||v.DiningParty!=null||v.Completed)return true;
    if(PendingUse(v)||TicketBrowsing.Selling(v))return false;
    if(sim.IsSelectable)return false;
    if(now>=v.NextAction){TicketMachine machine=Machine(v.Business,sim);if(machine!=null&&TicketVisitors.Prepare(v))Queue(v,machine);v.NextAction=now+2;}return false;
   }
   GameObject original=GameObject.GetObject(new ObjectGuid(v.AdmissionTicket));if(original==null||original.HasBeenDestroyed){TicketMachine replacement=ExistingMachine(v.Business);if(replacement==null){End(v);return true;}v.AdmissionTicket=replacement.ObjectId.Value;}
   if(v.AdmissionChargeReceipt!=null&&v.AdmissionChargeReceipt.InFlight||!TicketAdmissionRules.Due(now,v.AdmissionPaidUntil))return true;
   double[] current=Motives(v);bool renew=sim.IsSelectable||TicketAdmissionRules.Renews(v.AdmissionMotives,current,v.Business.Rank);int rate=v.AdmissionRate>0?v.AdmissionRate:v.Business.AdmissionHourly;
   if(!renew||!Charge(v,rate,Math.Max(v.AdmissionPaidUntil,now)+TicketAdmissionRules.Period)){
    if(Refuse(v))CustomerReview.Change(v,-50);End(v);Bootstrap.Trace("TICKET_RENEWAL_DECLINED; sim="+v.SimId);if(v.BasketCount>0||v.DiningParty!=null)return true;session.Remove(v,!sim.IsSelectable);return false;
   }
   CustomerBehaviour.Brain(v).Shopping=TicketAdmissionRules.ShoppingAfterPurchase(CustomerBehaviour.Brain(v).Shopping,rate,Math.Max(1,v.Business.AdmissionBaseRate));if(!sim.IsSelectable&&v.Business.Rank!=10)v.AdmissionMotives=Motives(v);CustomerReview.Change(v,10);Bootstrap.Trace("TICKET_RENEWED; sim="+v.SimId+"; acceptedRate="+rate+"; currentRate="+v.Business.AdmissionHourly);return true;
  }
  public static bool Subscribe(VisitData v,TicketMachine machine)
  {return Subscribe(v,machine,v==null||v.Business==null?0:v.Business.AdmissionHourly);}
  public static bool Subscribe(VisitData v,TicketMachine machine,int quotedRate)
  {
   if(v==null||v.Sim==null||machine==null||machine.HasBeenDestroyed||!machine.Enabled||!v.Business.Open||!v.Business.AdmissionEnabled||v.Sim.LotCurrent!=machine.LotCurrent)return false;
   if(v.AdmissionTicket!=0&&v.AdmissionAccepted)return true;
   if(quotedRate<1)return false;if(!Exempt(v)&&!Charge(v,quotedRate,Bootstrap.Now+TicketAdmissionRules.Period))return false;
   if(v.Business.AdmissionRefusals!=null)v.Business.AdmissionRefusals.Remove(v.SimId);v.AdmissionRate=quotedRate;v.AdmissionTicket=machine.ObjectId.Value;v.AdmissionAccepted=true;v.AdmissionDeciding=false;v.AdmissionLeaving=false;v.AdmissionMotives=Motives(v);CustomerBehaviour.Brain(v).Shopping=TicketAdmissionRules.ShoppingAfterPurchase(CustomerBehaviour.Brain(v).Shopping,quotedRate,Math.Max(1,v.Business.AdmissionBaseRate));CustomerReview.Change(v,20);CustomerIndicators.Hide(v);Bootstrap.Trace("TICKET_SUBSCRIBED; sim="+v.SimId+"; machine="+v.AdmissionTicket+"; acceptedRate="+quotedRate+"; paidUntil="+v.AdmissionPaidUntil);return true;
  }
  public static bool Charge(VisitData v,int amount,double until)
  {
   if(amount<1||v.Sim==null||v.Business==null)return false;
   if(v.AdmissionChargeReceipt==null)v.AdmissionChargeReceipt=new Receipt();if(v.AdmissionChargeReceipt.InFlight)return false;
   if(v.AdmissionChargeReceipt.Completed&&v.AdmissionChargeUntil>v.AdmissionPaidUntil){v.AdmissionPaidUntil=v.AdmissionChargeUntil;return true;}
   if(until<=v.AdmissionPaidUntil)return true;
   if(v.AdmissionChargeReceipt.Completed)v.AdmissionChargeReceipt=new Receipt();v.AdmissionChargeUntil=until;
   if(!Transaction.Execute(v.AdmissionChargeReceipt,new TicketTransfer(v,amount)))return false;
   v.AdmissionPaidUntil=until;v.Business.Revenue+=amount;v.Business.Record(Bootstrap.Now,new global::Elanvr.OpenForBusiness.LedgerText("Electrón-Ticket · una hora"),amount);Bootstrap.Trace("TICKET_CHARGED; sim="+v.SimId+"; amount="+amount+"; paidUntil="+until);return true;
  }
  private sealed class TicketTransfer:ITrade
  {
   private readonly VisitData Visit;private readonly int Amount;public TicketTransfer(VisitData v,int amount){Visit=v;Amount=amount;}
   public int Price{get{return Amount;}}
   public bool Validate(){return Bootstrap.Ready&&Visit.Business.Open&&Visit.Business.AdmissionEnabled&&Market.OwnsBusinessProperty(Visit.Business)&&Visit.Sim!=null&&Visit.Sim.LotCurrent==Registry.Lot(Visit.Business)&&!Visit.AdmissionLeaving&&CustomerBehaviour.Budget(Visit)>=Amount&&Registry.Household(Visit.Business)!=null;}
   public bool MoveItem(){return true;}public void UndoItemMove(){}public void ChangeBuyerFunds(int amount){Visit.Sim.Household.ModifyFamilyFunds(amount);}public void ChangeSellerFunds(int amount){if(!Visit.Business.PublicCommunity)Registry.Household(Visit.Business).ModifyFamilyFunds(amount);}
  }
 }
 public sealed class TicketUse:Interaction<Sim,TicketMachine>
 {
  [DoesntRequireTuning]public sealed class Definition:InteractionDefinition<Sim,TicketMachine,TicketUse>{public VisitData Visit;public Definition(){}public Definition(VisitData v){Visit=v;}protected override string GetInteractionName(Sim a,TicketMachine t,InteractionObjectPair p){return global::Elanvr.OpenForBusiness.OFBLocalization.Text("Comprar boleto de entrada");}protected override bool Test(Sim a,TicketMachine t,bool auto,ref GreyedOutTooltipCallback tip){return Visit!=null&&Visit.Sim==a&&!Visit.Completed&&t.Enabled;}}
  private VisitData Visit{get{Definition def=InteractionDefinition as Definition;return def==null?null:def.Visit;}}private int Generation;private bool Accepted;
  public override void Init(ref InteractionInstanceParameters p){base.Init(ref p);Generation=Bootstrap.Generation;}
  private bool Current{get{return Bootstrap.Ready&&Generation==Bootstrap.Generation&&Visit!=null&&Visit.AdmissionAction==this&&!Visit.Completed&&Visit.Business.Open&&Visit.Business.AdmissionEnabled&&Visit.AdmissionTicket==0&&Target!=null&&!Target.HasBeenDestroyed&&Target.Enabled&&Actor.LotCurrent==Target.LotCurrent&&!Actor.HasExitReason(ExitReason.Canceled|ExitReason.RouteFailed|ExitReason.InterruptionRequested);}}
  // Reservation belongs to an interaction instance, so delayed cleanup of an
  // earlier attempt cannot unlock the next customer's use of this machine.
  public void ReleaseReservation(){if(Target!=null)Target.ReleaseUse(this);}
  private void ReleaseVisit(){VisitData v=Visit;if(v!=null&&v.AdmissionAction==this){v.AdmissionAction=null;v.AdmissionPending=false;v.AdmissionDeciding=false;if(Bootstrap.Ready&&Generation==Bootstrap.Generation)CustomerIndicators.Hide(v);}}
  protected override bool Run()
  {
   if(!Current)return false;VisitData visit=Visit;int quotedRate=visit.Business.AdmissionHourly;StateMachineClient driver=null;GameObject hand=null,printed=null;bool entered=false,declined=false;
   try{
    // TS2 evaluates the venue before acquiring the use slot. Thinking visitors
    // must not reserve every machine while they are still deciding to subscribe.
    if(!Actor.IsSelectable){
     // Custom Route precedes TS2 Browse's meter, while the printing slot
     // remains unclaimed until CT Subscribe. Never decide at the lot entrance.
     if(!Actor.RouteToObjectRadius(Target,2f)||!Current)return false;
     Actor.LookAtManager.SetInteractionLookAt(Target,30,LookAtJointFilter.TorsoBones|LookAtJointFilter.HeadBones);
     if(!TicketBrowsing.Begin(visit,Target,this))return false;CustomerBrain brain=CustomerBehaviour.Brain(visit);Actor.LoopIdle();
     while(Current&&brain.BrowseCycles<15&&brain.Interest<99){CustomerIndicators.Refresh(visit);if(!DoTimedLoop(1,ExitReason.Default))return false;TicketBrowsing.Advance(visit,this);}
     declined=Current&&brain.Interest<99;brain.DecisionRecorded=true;visit.AdmissionDeciding=false;CustomerIndicators.Hide(visit);if(declined){if(TicketAdmission.Refuse(visit))CustomerReview.Change(visit,-50);return false;}if(!Current)return false;
    }
    Actor.LookAtManager.ClearInteractionLookAt();quotedRate=TicketBrowsing.AcceptedRate(visit,visit.Business.AdmissionHourly);Bootstrap.Trace("TICKET_USE_BEGIN; sim="+visit.SimId+"; machine="+Target.ObjectId+"; quotedRate="+quotedRate);
    if(!TicketAdmission.Exempt(visit)&&CustomerBehaviour.Budget(visit)<quotedRate){declined=true;return false;}if(Actor.IsHoldingAnything())return false;
    bool routed=false;
    for(int n=0;n<5&&Current;n++){
     if(Target.ClaimUse(Actor,this)){
      if(Actor.RouteToSlotAndCheckInUse(Target,Slot.RoutingSlot_0)){routed=true;break;}
      ReleaseReservation();if(Actor.HasExitReason(ExitReason.RouteFailed))return false;
     }
     if(!DoTimedLoop(1,ExitReason.Default))return false;
    }
    if(!routed||!Current)return false;Bootstrap.Trace("TICKET_ROUTED; sim="+visit.SimId);StandardEntry();entered=true;
    hand=GlobalFunctions.CreateObjectOutOfWorld("ElanvrOFBTicket",ProductVersion.BaseGame)as GameObject;printed=GlobalFunctions.CreateObjectOutOfWorld("ElanvrOFBTicket",ProductVersion.BaseGame)as GameObject;if(hand==null||printed==null||!Current)return false;
    if(!hand.ParentToSlot(Actor,Sim.ContainmentSlots.RightHand)||!printed.ParentToSlot(Target,Slot.ContainmentSlot_0))return false;hand.AddToWorld();printed.AddToWorld();hand.SetHiddenFlags(HiddenFlags.Everything);printed.SetHiddenFlags(HiddenFlags.Everything);
    if(!ClothingAnimationHandoff.Idle(Actor,Generation))return false;AcquireStateMachine("ElanvrOFBTicketUse"+(Actor.SimDescription.Child?"Child":""));driver=mCurrentStateMachine;driver.SetActor("x",Actor);driver.SetActor("machine",Target);driver.SetActor("ticket",hand);driver.SetActor("printed",printed);
    GameObject heldTicket=hand,printedTicket=printed;
    driver.AddPersistentSynchronousScriptEventHandler(110,delegate(StateMachineClient sm,IEvent e){if(Current){heldTicket.SetHiddenFlags(HiddenFlags.Nothing);printedTicket.SetHiddenFlags(HiddenFlags.Everything);}});
    driver.AddPersistentSynchronousScriptEventHandler(111,delegate(StateMachineClient sm,IEvent e){heldTicket.SetHiddenFlags(HiddenFlags.Everything);});
    driver.AddPersistentSynchronousScriptEventHandler(120,delegate(StateMachineClient sm,IEvent e){if(Current){printedTicket.SetHiddenFlags(HiddenFlags.Nothing);Target.ShowScreen(1);}});
    driver.AddPersistentSynchronousScriptEventHandler(121,delegate(StateMachineClient sm,IEvent e){if(Current)Target.ShowScreen(2);});
    driver.AddPersistentSynchronousScriptEventHandler(131,delegate(StateMachineClient sm,IEvent e){if(Current)Target.ShowScreen(3);});
    driver.EnterState("x","Enter");driver.RequestState(true,"x","Start");if(!Current)return false;
    if(!RestaurantAnimationBridge.Exit(Actor,driver,Generation)||!Current)return false;Bootstrap.Trace("TICKET_ANIMATION_DONE; sim="+visit.SimId);
    // CT Subscribe keeps the quote captured before the animation. A price
    // change during printing must never charge a different, unaccepted rate.
    Accepted=TicketAdmission.Subscribe(visit,Target,quotedRate);if(Accepted)TicketDates.Subscribe(visit,Target,quotedRate);return Accepted;
   }catch(ResetException){throw;}catch(Exception ex){Bootstrap.Error("Ticket machine",ex);return false;}
   finally{
    bool live=Bootstrap.Ready&&Generation==Bootstrap.Generation;bool owned=false;
    try{
    if(driver!=null){ClothingAnimationHandoff.Forget(Actor,driver);if(live){driver.RemoveAllEventHandlers();driver.Dispose();}mCurrentStateMachine=null;}
    if(live){Actor.LookAtManager.ClearInteractionLookAt();foreach(GameObject prop in new[]{hand,printed})if(prop!=null&&!prop.HasBeenDestroyed){if(prop.Parent!=null)prop.UnParent();prop.Destroy();}if(Target!=null&&!Target.HasBeenDestroyed)Target.ShowScreen(Target.Enabled?1:0);if(entered)StandardExit();TicketBrowsing.End(visit,this);}
    }finally{ReleaseReservation();owned=visit.AdmissionAction==this;ReleaseVisit();}
    if(!Accepted&&live&&owned){if(declined)TicketAdmission.Refuse(visit);visit.NextAction=Bootstrap.Now+2;Bootstrap.Trace("TICKET_USE_FAILED; sim="+visit.SimId+"; declined="+declined+"; quotedRate="+quotedRate);}
    if(Accepted&&Bootstrap.Ready&&Generation==Bootstrap.Generation&&!Actor.HasBeenDestroyed)Actor.RouteAway(1f,2f,false,GetPriority(),false,true,true,RouteDistancePreference.PreferNearestToRouteOrigin);
   }
  }
  public override void Cleanup(){try{ReleaseReservation();ReleaseVisit();}finally{base.Cleanup();}}
 }
}
