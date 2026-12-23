using System;
using System.Collections.Generic;
using Sims3.Gameplay;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.Autonomy;
using Sims3.Gameplay.Core;
using Sims3.Gameplay.Interactions;
using Sims3.Gameplay.Objects.ElanvrBusiness;
using Sims3.Gameplay.Socializing;
using Sims3.Gameplay.Utilities;
using Sims3.SimIFace;
using Sims3.UI;

namespace Elanvr.OpenForBusiness
{
 // Original chair1008 directly pushes a free Maker/Makee pair. Paid1028
 // launches Show Object70776F86, whose acceptance uses the SALES badge.
 // An offer reserves neither a chair nor a service receipt until accepted.
 public static class SalonOffers
 {
  public static bool Allowed(Sim actor,SalonChair chair,bool free)
  {
   if(!Bootstrap.Ready||ModRemoval.InProgress||!SalonService.EligibleStylist(actor)||actor.SimDescription.IsEP11Bot||actor.InteractionQueue==null||chair==null||chair.HasBeenDestroyed||!chair.InWorld||chair.IsOnHandTool||actor.LotCurrent!=chair.LotCurrent||SalonService.ReservedWorker(actor.SimDescription.SimDescriptionId))return false;
   BusinessData business=Registry.At(chair.LotCurrent);
   if(free)return business==null||business.PublicCommunity||Registry.Owns(actor,business);
   if(business==null||!business.Open)return false;
   if(Registry.Owns(actor,business)&&!business.PublicCommunity)return true;
   StaffData employee=business.Employee(actor.SimDescription.SimDescriptionId);return employee!=null&&!employee.Quit;
  }
  public static bool Customer(Sim actor,Sim target,SalonChair chair,bool free)
  {
   if(!Allowed(actor,chair,free)||!SalonService.EligibleCustomer(target)||target==actor||target.SimDescription.IsEP11Bot||target.SimDescription.AssignedRole!=null||target.SimDescription.IsServicePerson||target.InteractionQueue==null||target.LotCurrent!=chair.LotCurrent)return false;
   BusinessData business=Registry.At(chair.LotCurrent);
   if(!free&&business!=null&&(Registry.Owns(target,business)||business.Employee(target.SimDescription.SimDescriptionId)!=null))return false;
   VisitData visit=business==null?null:Market.Visit(target,business);bool considering=SalonRequest.CanYieldToOffer(visit,chair),owned=Owns(visit)&&((SalonOfferSocial)visit.NativeAction).Seller(actor,chair);
   foreach(InteractionInstance action in target.InteractionQueue.InteractionList)if(action is SalonMakeover||action is SalonRequest&&!(considering&&action==visit.NativeAction)&&!(owned&&SalonRequest.YieldedTo(action,visit,visit.NativeAction)))return false;
   return visit==null||((!visit.Pending&&visit.NativeAction==null)||considering||owned)&&visit.DiningParty==null&&visit.Phase!=VisitPhase.WaitingForCheckout&&MixedBusiness.UnpaidItems(visit)==0;
  }
  public static bool Owns(VisitData visit)
  {SalonOfferSocial offer=visit==null?null:visit.NativeAction as SalonOfferSocial;return offer!=null&&offer.Owns(visit);}
  internal static bool AllowsYielded(VisitData visit,Sim a,Sim b)
  {SalonOfferSocial offer=visit==null?null:visit.NativeAction as SalonOfferSocial;return offer!=null&&offer.Owns(visit)&&offer.Allows(a,b);}
  public static void Choose(Sim actor,SalonChair chair,bool free)
  {
   if(!Allowed(actor,chair,free))return;int generation=Bootstrap.Generation;
   List<ObjectPicker.RowInfo> rows=new List<ObjectPicker.RowInfo>();
   foreach(Sim target in chair.LotCurrent.GetSims())if(Customer(actor,target,chair,free))rows.Add(BusinessUI.Person(target,target.SimDescription,free?global::Elanvr.OpenForBusiness.OFBLocalization.Text("Cambio de imagen gratuito"):global::Elanvr.OpenForBusiness.OFBLocalization.Text("Cambio de imagen · §{0}",Math.Max(0,chair.ServicePrice))));
   Sim selected=BusinessUI.Pick(free?global::Elanvr.OpenForBusiness.OFBLocalization.Text("Ofrecer cambio de imagen gratuito a..."):global::Elanvr.OpenForBusiness.OFBLocalization.Text("Vender cambio de imagen a..."),rows)as Sim;
   if(selected!=null&&generation==Bootstrap.Generation&&!Push(actor,selected,chair,free))Bootstrap.Notify(actor,global::Elanvr.OpenForBusiness.OFBLocalization.Text("El cliente o el sillón ya no están disponibles."),true);
  }
  public static bool Push(Sim actor,Sim target,SalonChair chair,bool free)
  {
   if(!Customer(actor,target,chair,free))return false;
   BusinessData business=Registry.At(chair.LotCurrent);VisitData activeVisit=business==null?null:Market.Visit(target,business);if(Owns(activeVisit))return false;
   if(free){VisitData visit=Registry.At(chair.LotCurrent)==null?null:Market.Visit(target,Registry.At(chair.LotCurrent));if(SalonRequest.CanYieldToOffer(visit,chair))return SalonRequest.QueueAcceptedOffer(visit,chair,actor,true,visit.NativeAction);return SalonRequest.Queue(target,chair,actor,true);}
   SalonOfferSocial action=new SalonOfferSocial.Definition().CreateInstance(target,actor,new InteractionPriority(InteractionPriorityLevel.UserDirected),false,true)as SalonOfferSocial;
   if(action==null)return false;action.Chair=chair;action.Free=free;
   bool added=actor.InteractionQueue.AddNext(action);if(added)SalonWork.PrepareOffer(actor,chair);return added;
  }
  internal static bool Affordable(Sim customer,SalonChair chair)
  {return customer.Household!=null&&customer.FamilyFunds>=Math.Max(0,chair.ServicePrice);}
 }

 public sealed class SalonOfferSocial:SocialInteractionA
 {
  internal SalonChair Chair;internal bool Free;
  private readonly int Generation=Bootstrap.Generation;private bool ReturnedToWork,OfferEnded;
  private VisitData OfferedVisit;private Receipt OfferedReceipt;
  internal bool Seller(Sim seller,SalonChair chair){return Actor==seller&&Chair==chair;}
  internal bool Allows(Sim a,Sim b){return a==Actor&&b==Target||a==Target&&b==Actor;}
  internal bool Owns(VisitData visit)
  {
   if(OfferEnded||!Bootstrap.Ready||Generation!=Bootstrap.Generation||ModRemoval.InProgress||visit==null||visit!=OfferedVisit||visit.Receipt!=OfferedReceipt||visit.NativeAction!=this||!visit.Pending||visit.Completed||!visit.Business.Open||Target==null||Actor==null||Actor.HasBeenDestroyed||Target.HasBeenDestroyed||Chair==null||Chair.HasBeenDestroyed||Actor.LotCurrent!=Chair.LotCurrent||Target.LotCurrent!=Chair.LotCurrent||Market.Visit(Target,visit.Business)!=visit||Registry.At(Chair.LotCurrent)!=visit.Business||Cancelled||Actor.HasExitReason(ExitReason.UserCanceled|ExitReason.CanceledByScript|ExitReason.Canceled|ExitReason.InterruptionRequested|ExitReason.SynchronizationFailed|ExitReason.RouteFailed)||Target.HasExitReason(ExitReason.UserCanceled|ExitReason.CanceledByScript|ExitReason.Canceled|ExitReason.InterruptionRequested|ExitReason.SynchronizationFailed|ExitReason.RouteFailed))return false;
   if(Actor.CurrentInteraction==this)return true;
   if(Actor.InteractionQueue!=null)foreach(InteractionInstance action in Actor.InteractionQueue.InteractionList)if(action==this)return true;
   return false;
  }
  private void ReleaseOffer()
  {
   OfferEnded=true;
   // No decision, receipt or talent state is erased when an offer is rejected.
   if(OfferedVisit==null||OfferedVisit.NativeAction!=this)return;
   OfferedVisit.Pending=false;OfferedVisit.NativeAction=null;OfferedVisit.NextAction=Bootstrap.Now+2;
   CustomerIndicators.Hide(OfferedVisit);CustomerDuty.Refresh(OfferedVisit);
  }
  [Persistable(false)]private AlarmHandle mAlarm=AlarmHandle.kInvalidHandle;
  [DoesntRequireTuning]public new sealed class Definition:SocialInteractionA.Definition
  {
   public Definition():base("Chat",new string[0],null,false){}
   protected override InteractionInstance CreateInstance(ref InteractionInstanceParameters p){SalonOfferSocial action=new SalonOfferSocial();action.Init(ref p);return action;}
   protected override string GetInteractionName(Sim actor,Sim target,InteractionObjectPair pair){return global::Elanvr.OpenForBusiness.OFBLocalization.Text("Ofrecer cambio de imagen");}
   protected override bool Test(Sim actor,Sim target,bool auto,ref GreyedOutTooltipCallback tooltip)
   {return !auto&&Bootstrap.Ready&&actor!=null&&target!=null&&actor!=target&&actor.LotCurrent==target.LotCurrent;}
  }
  protected override bool OnBeginSocialInteractionDone()
  {
   if(!base.OnBeginSocialInteractionDone())return false;
   mAlarm=AlarmManager.Global.AddAlarm(5,TimeUnit.Minutes,delegate{if(Actor!=null&&Actor.CurrentInteraction==this)Actor.AddExitReason(ExitReason.Finished);},"Abren Negocios: ofrecer cambio de imagen",AlarmType.NeverPersisted,Actor);return true;
  }
  protected override SocialInteractionB CreateSocialB(InteractionDefinition definition)
  {
   SocialInteractionB.Definition native=definition as SocialInteractionB.Definition;
   return native==null?base.CreateSocialB(definition):base.CreateSocialB(new SalonOfferReceiver.Definition(native.Key,GetInteractionName(),native.AllowCarryChild));
  }
  protected override bool Run()
  {
   try{
    if(Generation!=Bootstrap.Generation||!SalonOffers.Customer(Actor,Target,Chair,Free))return false;
    BusinessData business=Registry.At(Chair.LotCurrent);
    if(!Free&&!SalonOffers.Affordable(Target,Chair)){Bootstrap.Notify(Actor,global::Elanvr.OpenForBusiness.OFBLocalization.Text("{0} no puede pagar este cambio de imagen.",Target.FullName),false);return false;}
    VisitData considering=business==null?null:Market.Visit(Target,business);
    if(SalonRequest.CanYieldToOffer(considering,Chair)){
     OfferedVisit=considering;OfferedReceipt=considering.Receipt;
     if(!SalonRequest.YieldToOffer(considering,Chair,this))return false;
    }
    if(!base.Run()||Generation!=Bootstrap.Generation||OfferedVisit!=null&&!Owns(OfferedVisit)||!SalonOffers.Customer(Actor,Target,Chair,Free)||Registry.At(Chair.LotCurrent)!=business)return false;
    bool accepted=true;
    if(!Free){
     if(!SalonOffers.Affordable(Target,Chair))return false;
     Relationship relationship=Relationship.Get(Actor,Target,true);
     accepted=CustomerSalesRules.Accept(SalesTechnique.Show,Registry.Talents(Actor.SimDescription.SimDescriptionId).Badge(BadgeKind.Sales),Target.MoodManager.MoodValue,relationship==null?0:relationship.LTR.Liking,CustomerAttention.Personality(Actor,false),false);
     business.Customer(Target.SimDescription.SimDescriptionId).Change(CustomerSalesRules.Loyalty(SalesTechnique.Show,accepted));
     if(relationship!=null)relationship.LTR.UpdateLiking(CustomerSalesRules.Relationship(SalesTechnique.Show,accepted));
     TalentBadges.Sale(Actor,(int)SalesTechnique.Show,accepted);
    }
    Bootstrap.Trace("SALON_OFFER; customer="+Target.SimDescription.SimDescriptionId+"; seller="+Actor.SimDescription.SimDescriptionId+"; chair="+Chair.ObjectId+"; free="+Free+"; accepted="+accepted);
    if(!accepted){Bootstrap.Notify(Actor,global::Elanvr.OpenForBusiness.OFBLocalization.Text("{0} ha rechazado la oferta de cambio de imagen.",Target.FullName),false);return true;}
    Sim stylist=Free?Actor:null;
    return OfferedVisit!=null?SalonRequest.QueueAcceptedOffer(OfferedVisit,Chair,stylist,Free,this):SalonRequest.Queue(Target,Chair,stylist,Free);
   }catch(ResetException){throw;}catch(Exception ex){Bootstrap.Error("Salon offer",ex);return false;}
   finally{ReleaseOffer();RemoveAlarm();ResumeWork();}
  }
  private void RemoveAlarm(){if(mAlarm!=AlarmHandle.kInvalidHandle){AlarmHandle alarm=mAlarm;mAlarm=AlarmHandle.kInvalidHandle;AlarmManager.Global.RemoveAlarm(alarm);}}
  private void ResumeWork(){if(ReturnedToWork)return;ReturnedToWork=true;SalonWork.ResumeAfterOffer(Actor,Chair,this);}
  public override void Cleanup(){try{ReleaseOffer();RemoveAlarm();ResumeWork();}finally{base.Cleanup();}}
 }

 public sealed class SalonOfferReceiver:SocialInteractionB
 {
  [DoesntRequireTuning]public new sealed class Definition:SocialInteractionB.Definition
  {
   public Definition(){}
   public Definition(string key,string name,bool carry):base(key,name,carry){}
   protected override InteractionInstance CreateInstance(ref InteractionInstanceParameters p){SalonOfferReceiver receiver=new SalonOfferReceiver();receiver.Init(ref p);return receiver;}
  }
 }
}
