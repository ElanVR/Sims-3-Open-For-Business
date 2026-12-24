using System;
using System.Collections.Generic;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.Autonomy;
using Sims3.Gameplay.Core;
using Sims3.Gameplay.CAS;
using Sims3.Gameplay.Interactions;
using Sims3.Gameplay.Socializing;
using Sims3.Gameplay.Objects.ElanvrBusiness;
using Sims3.SimIFace;
using Sims3.UI;

namespace Elanvr.OpenForBusiness
{
 // TS2 100F reserves the next customer, and 1004 waits for the stylist.
 // The click must enter a real queue before a worker is idle. No service
 // receipt, chair use-list or employee reservation belongs to this waiter.
 public sealed class SalonRequest:Interaction<Sim,SalonChair>,IPreventSocialization
 {
  private static readonly List<SalonRequest> Waiting=new List<SalonRequest>();
  private readonly int Generation=Bootstrap.Generation;
  private bool Registered,AtChair,Handoff,BrowseStarted,OfferYielded,SkipBrowsing;
  public bool WaitingForService{get{return Registered&&AtChair&&!Handoff&&Current;}}
  private VisitData BrowseVisit;private Receipt BrowseReceipt;
  public bool SocializationAllowed(Sim a,Sim b){return OfferYielded&&SalonOffers.AllowsYielded(BrowseVisit,a,b);}
  public string GreyedOutTooltipText(Sim a,Sim b){return global::Elanvr.OpenForBusiness.OFBLocalization.Text("Está decidiendo o esperando un cambio de imagen.");}
  [DoesntRequireTuning]public sealed class Definition:InteractionDefinition<Sim,SalonChair,SalonRequest>
  {
   public ulong StylistId;public bool Free;internal bool Invitation;public VisitData BrowseVisit;
   public Definition(){}public Definition(ulong stylist,bool free){StylistId=stylist;Free=free;}
   public Definition(VisitData visit){BrowseVisit=visit;}
   public override string[] GetPath(bool female){return StylistId==0?new string[0]:new[]{Free?global::Elanvr.OpenForBusiness.OFBLocalization.Text("Pedir cambio de imagen gratuito a..."):global::Elanvr.OpenForBusiness.OFBLocalization.Text("Comprar cambio de imagen de...")};}
   protected override void AddInteractions(InteractionObjectPair pair,Sim actor,SalonChair target,List<InteractionObjectPair> results)
   {
    if(StylistId!=0||Invitation||BrowseVisit!=null){results.Add(pair);return;}
    if(!Free)results.Add(pair);
    BusinessData business=Registry.At(target.LotCurrent);
    foreach(Sim stylist in target.LotCurrent.GetSims())if(stylist!=actor&&SalonService.Provider(stylist,target,business))results.Add(new InteractionObjectPair(new Definition(stylist.SimDescription.SimDescriptionId,Free),target));
   }
   protected override string GetInteractionName(Sim a,SalonChair t,InteractionObjectPair p)
   {if(BrowseVisit!=null)return global::Elanvr.OpenForBusiness.OFBLocalization.Text("Examinar servicio de cambio de imagen");if(StylistId!=0){SimDescription stylist=SimDescription.Find(StylistId);if(stylist!=null)return stylist.FullName+(Free?"":" (§"+Math.Max(0,t.ServicePrice)+")");}return Free?global::Elanvr.OpenForBusiness.OFBLocalization.Text("Pedir cambio de imagen gratuito"):global::Elanvr.OpenForBusiness.OFBLocalization.Text("Comprar cambio de imagen (§{0})",Math.Max(0,t.ServicePrice));}
   protected override bool Test(Sim a,SalonChair t,bool auto,ref GreyedOutTooltipCallback tip){using(BusinessTravel.Assume(a,t,auto))return TestHere(a,t,auto,ref tip);}private bool TestHere(Sim a,SalonChair t,bool auto,ref GreyedOutTooltipCallback tip)
   {
    if(BrowseVisit!=null)return !auto&&CanAsk(a,t,false)&&BrowseVisit.Sim==a&&BrowseVisit.Business==Registry.At(t.LotCurrent)&&!BrowseVisit.Completed;
    if(auto)return false;
    if(Invitation)return Bootstrap.Ready&&!ModRemoval.InProgress&&SalonService.EligibleCustomer(a)&&t!=null&&!t.HasBeenDestroyed&&t.InWorld;
    if(!CanAsk(a,t,Free))return false;
    if(!Free&&MixedBusiness.Busy(a,Registry.At(t.LotCurrent),false,ref tip))return false;
    if(StylistId==0)return true;
    SimDescription d=SimDescription.Find(StylistId);return d!=null&&d.CreatedSim!=a&&SalonService.Provider(d.CreatedSim,t,Registry.At(t.LotCurrent));
   }
  }
  public static bool CanAsk(Sim customer,SalonChair chair,bool free)
  {
   if(!Bootstrap.Ready||ModRemoval.InProgress||!SalonService.EligibleCustomer(customer)||chair==null||chair.HasBeenDestroyed||!chair.InWorld||chair.IsOnHandTool)return false;
   BusinessData b=Registry.At(chair.LotCurrent);
   if(free)return b==null&&chair.LotCurrent!=null&&!chair.LotCurrent.IsCommunityLot;
   return b!=null&&b.Open&&!Registry.Owns(customer,b);
  }
  public static bool Queue(Sim customer,SalonChair chair,Sim stylist,bool free)
  {
   if(!Bootstrap.Ready||ModRemoval.InProgress||!SalonService.EligibleCustomer(customer)||chair==null||chair.HasBeenDestroyed||customer.InteractionQueue==null)return false;
   foreach(InteractionInstance action in customer.InteractionQueue.InteractionList)if(action is SalonRequest&&((SalonRequest)action).Target==chair)return false;
   Definition definition=new Definition(stylist==null?0:stylist.SimDescription.SimDescriptionId,free);definition.Invitation=free&&stylist!=null;
   InteractionInstance request=definition.CreateInstance(chair,customer,new InteractionPriority(customer.IsSelectable?InteractionPriorityLevel.UserDirected:InteractionPriorityLevel.CriticalNPCBehavior),false,true);
   bool added=request!=null&&customer.InteractionQueue.Add(request);
   Bootstrap.Trace("SALON_REQUEST_QUEUE; customer="+customer.SimDescription.SimDescriptionId+"; chair="+chair.ObjectId+"; free="+free+"; added="+added);return added;
  }
  // The decision owns a real queue entry before any progress meter exists.
  // It reserves neither chair nor worker; other chairs and retail stay available.
  public static bool QueueBrowse(VisitData visit,SalonChair chair)
  {
   if(visit==null||visit.Sim==null||visit.Sim.IsSelectable||!CanAsk(visit.Sim,chair,false)||!MixedBusiness.CanStartService(visit)||visit.NativeAction!=null||visit.Business!=Registry.At(chair.LotCurrent)||visit.Sim.LotCurrent!=chair.LotCurrent||(visit.CompletedActivities&CustomerActivity.Styling)!=0||visit.Sim.InteractionQueue==null||Market.Visit(visit.Sim,visit.Business)!=visit)return false;
   Sim customer=visit.Sim;
   foreach(InteractionInstance old in customer.InteractionQueue.InteractionList)if(old is SalonRequest)return false;
   SalonRequest request=new Definition(visit).CreateInstance(chair,customer,new InteractionPriority(InteractionPriorityLevel.CriticalNPCBehavior),false,true)as SalonRequest;
   if(request==null)return false;
   request.BrowseVisit=visit;request.BrowseReceipt=visit.Receipt;
   visit.Activity=CustomerActivity.Styling;visit.Pending=true;visit.NativeAction=request;
   bool added=false;
   try{CustomerDuty.Refresh(visit);added=customer.InteractionQueue.Add(request);Bootstrap.Trace("SALON_BROWSE_QUEUE; customer="+visit.SimId+"; chair="+chair.ObjectId+"; added="+added);return added;}
   finally{if(!added)request.ReleaseBrowse();}
  }
  private bool Live
  {get{return Bootstrap.Ready&&Generation==Bootstrap.Generation&&!ModRemoval.InProgress&&SalonService.EligibleCustomer(Actor)&&Target!=null&&!Target.HasBeenDestroyed&&Target.InWorld&&!Target.IsOnHandTool&&Actor.LotCurrent==Target.LotCurrent&&!Actor.HasExitReason(ExitReason.Default);}}
  private bool VisitLive
  {get{return BrowseVisit==null||BrowseVisit.Sim==Actor&&BrowseVisit.Receipt==BrowseReceipt&&!BrowseVisit.Completed&&BrowseVisit.Business!=null&&BrowseVisit.Business.Open&&Registry.At(Target.LotCurrent)==BrowseVisit.Business&&Market.Visit(Actor,BrowseVisit.Business)==BrowseVisit&&BrowseVisit.Phase==VisitPhase.Browsing&&BrowseVisit.Activity==CustomerActivity.Styling;}}
  private bool OwnsBrowse
  {get{return BrowseVisit!=null&&BrowseVisit.Receipt==BrowseReceipt&&BrowseVisit.Pending&&BrowseVisit.NativeAction==this;}}
  private bool Current{get{return !OfferYielded&&Live&&VisitLive&&(BrowseVisit==null||OwnsBrowse);}}
  internal static bool Considering(VisitData visit)
  {SalonRequest request=visit==null?null:visit.NativeAction as SalonRequest;return request!=null&&request.BrowseVisit==visit&&!request.SkipBrowsing&&request.AtChair&&request.Current&&request.Actor.CurrentInteraction==request;}
  internal static bool CanYieldToOffer(VisitData visit,SalonChair chair)
  {SalonRequest request=visit==null?null:visit.NativeAction as SalonRequest;return request!=null&&request.Target==chair&&SalonBrowsing.Considering(visit);}
  internal static bool YieldedTo(InteractionInstance action,VisitData visit,InteractionInstance successor)
  {SalonRequest request=action as SalonRequest;return request!=null&&request.OfferYielded&&request.BrowseVisit==visit&&request.BrowseReceipt==visit.Receipt&&visit.NativeAction==successor;}
  internal static bool YieldToOffer(VisitData visit,SalonChair chair,InteractionInstance successor)
  {
   if(successor==null||!CanYieldToOffer(visit,chair))return false;
   SalonRequest request=visit.NativeAction as SalonRequest;
   request.OfferYielded=true;request.AtChair=false;
   visit.NativeAction=successor;visit.Pending=true;CustomerIndicators.Hide(visit);
   request.Actor.AddExitReason(ExitReason.StageComplete);CustomerDuty.Refresh(visit);return true;
  }
  // A direct free offer or an accepted sales pitch skips a second decision,
  // but keeps a customer-owned queue entry through the worker wait.
  internal static bool QueueAcceptedOffer(VisitData visit,SalonChair chair,Sim stylist,bool free,InteractionInstance owner)
  {
   if(visit==null||visit.Sim==null||visit.NativeAction!=owner||visit.Completed||visit.Business==null||!visit.Business.Open||Market.Visit(visit.Sim,visit.Business)!=visit||visit.Sim.InteractionQueue==null)return false;
   Sim customer=visit.Sim;bool browsing=CanYieldToOffer(visit,chair);
   if(!browsing&&!SalonOffers.Owns(visit))return false;
   Definition definition=new Definition(stylist==null?0:stylist.SimDescription.SimDescriptionId,free);definition.Invitation=free&&stylist!=null;
   SalonRequest request=definition.CreateInstance(chair,customer,new InteractionPriority(customer.IsSelectable?InteractionPriorityLevel.UserDirected:InteractionPriorityLevel.CriticalNPCBehavior),false,true)as SalonRequest;
   if(request==null)return false;request.BrowseVisit=visit;request.BrowseReceipt=visit.Receipt;request.SkipBrowsing=true;
   if(browsing){if(!YieldToOffer(visit,chair,request))return false;}
   else{visit.NativeAction=request;visit.Pending=true;}
   bool added=false;
   try{CustomerDuty.Refresh(visit);added=customer.InteractionQueue.Add(request);return added;}
   finally{if(!added)request.ReleaseBrowse();}
  }
  private void ReleaseBrowse(){ReleaseBrowse(true);}
  private void ReleaseBrowse(bool refresh)
  {
   AtChair=false;
   // Clear only our action even if another owner replaced this visit's
   // receipt while we yielded. The new receipt and its money stay untouched.
   if(BrowseVisit==null||BrowseVisit.NativeAction!=this)return;
   bool userCanceled=Cancelled&&(CancelledReason&ExitReason.UserCanceled)!=0;
   if(!Handoff&&(BrowseStarted||userCanceled)&&Bootstrap.Ready&&Generation==Bootstrap.Generation&&!ModRemoval.InProgress&&BrowseVisit.Receipt==BrowseReceipt&&Market.Visit(Actor,BrowseVisit.Business)==BrowseVisit){
    BrowseVisit.CompletedActivities|=CustomerActivity.Styling;
    if(BrowseVisit.Activity==CustomerActivity.Styling)BrowseVisit.Activity=CustomerActivity.None;
    Bootstrap.Trace("SALON_BROWSE_RELEASE; customer="+BrowseVisit.SimId+"; chair="+Target.ObjectId+"; automaticRetrySuppressed=True");
   }
   BrowseVisit.Pending=false;BrowseVisit.NativeAction=null;BrowseVisit.NextAction=Bootstrap.Now+2;
   CustomerIndicators.Hide(BrowseVisit);if(refresh)CustomerDuty.Refresh(BrowseVisit);
  }
  private bool StartService(Sim stylist,VisitData visit,bool free)
  {
   if(BrowseVisit==null)return SalonService.Start(Actor,stylist,Target,visit,free);
   if(!Current)return false;
   // Release only this browse owner. Start installs its own cycle/action;
   // our finally must never clear that successor or a replacement receipt.
   Handoff=true;
   try{
    ReleaseBrowse(false);
    if(SalonService.Start(Actor,stylist,Target,visit,free))return true;
    if(!Live||!VisitLive||visit.Pending||visit.NativeAction!=null)return false;
    visit.Pending=true;visit.NativeAction=this;AtChair=true;return false;
   }finally{Handoff=false;CustomerDuty.Refresh(visit);}
  }
  internal static bool Turn(SalonChair chair,Sim customer)
  {foreach(SalonRequest request in Waiting)if(request.Target==chair&&(request.Current||request.Handoff&&request.Live&&request.VisitLive))return request.Actor==customer;return true;}
  private bool First
  {get{foreach(SalonRequest request in Waiting)if(request.Current&&request.Target==Target)return request==this;return false;}}
  // A settled visit may buy another service. Keep its old receipt immutable;
  // reuse the existing, debt-checked retail rollover only after all owners left.
  private VisitData PrepareVisit(BusinessData business)
  {
   if(business==null||Registry.Owns(Actor,business))return null;
   BusinessSession session=Market.Session(business,true);if(session==null)return null;
   VisitData visit=Actor.IsSelectable?session.AdmitPlayer(Actor):session.Admit(Actor);
   if(visit!=null&&visit.Completed&&!visit.Pending&&visit.NativeAction==null&&visit.DiningParty==null&&visit.CheckoutCycle==null&&visit.Receipt!=null&&!visit.Receipt.InFlight&&MixedBusiness.UnpaidItems(visit)==0){
    if(!CustomerBehaviour.ResumeShopping(visit))return null;visit.PaidService=false;visit.Activity=CustomerActivity.None;
   }
   return visit;
  }
  protected override bool Run()
  {if(!BusinessTravel.Arrive(Actor,Target,Autonomous))return false;
   Definition definition=InteractionDefinition as Definition;if(definition==null||!Current)return false;
   double started=Bootstrap.Now;BrowseStarted=BrowseVisit!=null;
   Bootstrap.Trace("SALON_REQUEST_WAIT; customer="+Actor.SimDescription.SimDescriptionId+"; chair="+Target.ObjectId);
   try{
    // The original shared Browse approaches the chair before its interest
    // meter. Original global SLOT35 browses at 2..3 tiles; SLOT10 waits
    // at 2..5. The native annulus faces the chair and keeps alternative goals.
    if(!Actor.RouteToObjectRadialRange(Target,2f,BrowseVisit!=null&&!SkipBrowsing?3f:5f)||!Current)return false;
    AtChair=true;Actor.LoopIdle();if(!Current)return false;
    if(BrowseVisit!=null)Bootstrap.Trace("SALON_BROWSE_ARRIVED; customer="+BrowseVisit.SimId+"; chair="+Target.ObjectId);
    if(BrowseVisit!=null&&!SkipBrowsing){
     StandardEntry(false);BeginCommodityUpdates();bool finished=false;
     try{
      bool ready=SalonBrowsing.Ready(BrowseVisit,Target,0);
      while(Current&&!ready){
       double before=Bootstrap.Now;
       if(!Current||!DoTimedLoop(1,ExitReason.Default)||!Current)return false;
       ready=SalonBrowsing.Ready(BrowseVisit,Target,Math.Max(0,Bootstrap.Now-before));
      }
      if(!Current)return false;finished=true;
     }finally{EndCommodityUpdates(finished);StandardExit(false,false);}
     if(!Current)return false;
     started=Bootstrap.Now;
    }
    Waiting.Add(this);Registered=true;
    while(Current){
     BusinessData business=Registry.At(Target.LotCurrent);
     if(business!=null&&!business.Open&&!definition.Free){Reject(global::Elanvr.OpenForBusiness.OFBLocalization.Text("El negocio ha cerrado."),"business_closed");return false;}
     if(!definition.Free&&business==null){Reject(global::Elanvr.OpenForBusiness.OFBLocalization.Text("Este sillón no ofrece un servicio de pago."),"business_missing");return false;}
     int price=definition.Free||Target.OfferFreeMakeovers||business==null||Registry.Owns(Actor,business)?0:Math.Max(0,Target.ServicePrice);
     if(price>0&&(Actor.Household==null||Actor.FamilyFunds<price)){Reject(global::Elanvr.OpenForBusiness.OFBLocalization.Text("No tienes fondos suficientes para este cambio de imagen."),"funds");return false;}
     if(First&&Target.Available){
      Sim stylist;
      if(definition.Free&&definition.StylistId!=0){SimDescription d=SimDescription.Find(definition.StylistId);stylist=d==null?null:d.CreatedSim;if(stylist==Actor||!SalonService.FreeWorker(stylist,Target))stylist=null;}
      else stylist=SalonService.Worker(Target,business,Actor,definition.StylistId);
      if(stylist!=null){
       VisitData visit=business!=null&&!business.Open&&definition.Free?null:PrepareVisit(business);
       if(!definition.Free&&business!=null&&!Registry.Owns(Actor,business)&&visit==null){Reject(global::Elanvr.OpenForBusiness.OFBLocalization.Text("No se puede iniciar otra visita mientras haya una atención pendiente."),"visit_unavailable");return false;}
       if(!(visit==BrowseVisit&&OwnsBrowse)&&!MixedBusiness.CanStartService(visit)){Reject(global::Elanvr.OpenForBusiness.OFBLocalization.Text("Termina primero la compra o el servicio pendiente."),"visit_busy");return false;}
       if(StartService(stylist,visit,definition.Free))return true;
      }
     }
     if(Bootstrap.Now-started>=SalonRules.CustomerWaitTicks/30.0){
      if(business!=null)business.Customer(Actor.SimDescription.SimDescriptionId).Change(SalonRules.WaitLoyalty);
      Reject(global::Elanvr.OpenForBusiness.OFBLocalization.Text("No hay un estilista disponible para atenderte."),"wait_timeout");return false;
     }
     Simulator.Sleep(30u);
    }
    return false;
   }catch(ResetException){throw;}catch(Exception ex){Bootstrap.Error("Salon request",ex);return false;}
   finally{ReleaseWait();ReleaseBrowse();}
  }
  private void Reject(string message,string reason)
  {Bootstrap.Trace("SALON_REQUEST_REJECT; customer="+Actor.SimDescription.SimDescriptionId+"; chair="+Target.ObjectId+"; reason="+reason);Bootstrap.Notify(Actor,message,true);}
  private void ReleaseWait(){if(Registered){Registered=false;Waiting.Remove(this);}}
  public override void Cleanup(){ReleaseWait();ReleaseBrowse();base.Cleanup();}
  public static void Stop(){Waiting.Clear();}
 }
}
