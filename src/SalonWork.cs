using System;
using System.Collections.Generic;
using Sims3.Gameplay.Interfaces;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.Autonomy;
using Sims3.Gameplay.Interactions;
using Sims3.Gameplay.Objects.ElanvrBusiness;
using Sims3.Gameplay.Socializing;
using Sims3.SimIFace;

namespace Elanvr.OpenForBusiness
{
 // TS2 Be Employee (100C) waits beside the chair; Maker (1006) returns to
 // work through 100B. The waiting duty is deliberately not a chair use:
 // only SalonCycle reserves the customer/stylist service and its use list.
 public sealed class SalonWork:Interaction<Sim,SalonChair>,IPreventSocialization,IBePushedCanCancel
 {
  [Persistable(false)]internal sealed class WorkIntent
  {
   internal Sim Actor;internal SalonChair Chair;internal BusinessData Business;
   internal int Generation;internal bool Allowed=true,UserStopped,OfferPending;internal SalonCycle Service;
  }
  private static readonly Dictionary<ulong,WorkIntent> Intents=new Dictionary<ulong,WorkIntent>();
  [Persistable(false)]private WorkIntent mIntent;
  [Persistable(false)]private int mGeneration;
  [Persistable(false)]private bool mReady,mYielded;

  [DoesntRequireTuning]public sealed class Definition:InteractionDefinition<Sim,SalonChair,SalonWork>
  {
   public BusinessData Business;
   [Persistable(false)]internal WorkIntent Intent;
   public Definition(){}public Definition(BusinessData business){Business=business;}
   internal Definition(BusinessData business,WorkIntent intent){Business=business;Intent=intent;}
   protected override string GetInteractionName(Sim a,SalonChair t,InteractionObjectPair p){return global::Elanvr.OpenForBusiness.OFBLocalization.Text("Ser estilista");}
   protected override bool Test(Sim a,SalonChair t,bool autonomous,ref GreyedOutTooltipCallback tooltip){using(BusinessTravel.Assume(a,t,autonomous))return TestHere(a,t,autonomous,ref tooltip);}private bool TestHere(Sim a,SalonChair t,bool autonomous,ref GreyedOutTooltipCallback tooltip)
   {return CanWork(a,t,Business??(t==null?null:Registry.At(t.LotCurrent)));}
  }
  public override void Init(ref InteractionInstanceParameters p)
  {base.Init(ref p);mGeneration=Bootstrap.Generation;Definition definition=InteractionDefinition as Definition;if(definition!=null)mIntent=definition.Intent;}
  private bool CanYieldWork(){return Active&&Target.Cycle==null&&!Target.InUse&&!SalonService.ReservedWorker(Actor.SimDescription.SimDescriptionId);}
  public BePushedCanCancelResult CanBePushedCancel(Sim pusher){return EmployeeRouting.Permit(this,Actor,pusher,mReady&&!mYielded&&CanYieldWork(),CanYieldWork);}
  public bool SocializationAllowed(Sim a,Sim b){return mYielded||EmployeeOrder.Allows(a,b);}
  public string GreyedOutTooltipText(Sim a,Sim b){return global::Elanvr.OpenForBusiness.OFBLocalization.Text("Está trabajando como estilista.");}

  public static bool CanWork(Sim sim,SalonChair chair,BusinessData business)
  {
   if(!Bootstrap.Ready||ModRemoval.InProgress||!SalonService.EligibleStylist(sim)||sim.InteractionQueue==null||chair==null||chair.HasBeenDestroyed||!chair.InWorld||chair.IsOnHandTool||BusinessTravel.LotOf(sim)!=chair.LotCurrent||EmployeeDuty.UrgentNeed(sim))return false;
   if(chair.AssignedStylist!=0&&chair.AssignedStylist!=sim.SimDescription.SimDescriptionId)return false;
   if(Registry.At(chair.LotCurrent)!=business)return false;
   if(business==null)return true;
   if(!business.Open)return false;
   if(Registry.Owns(sim,business)&&!business.PublicCommunity)return true;
   StaffData staff=business.Employee(sim.SimDescription.SimDescriptionId);
   return business.StaffOnDuty&&staff!=null&&!staff.Quit&&!staff.SentHome&&!staff.OnBreak&&!staff.Unassigned&&staff.Job==StaffJob.Stylist;
  }
  private bool Active
  {get{return mIntent!=null&&mIntent.Allowed&&mGeneration==Bootstrap.Generation&&mIntent.Generation==mGeneration&&CanWork(Actor,Target,mIntent.Business);}}
  private static void Prune()
  {
   foreach(ulong id in new List<ulong>(Intents.Keys)){
    WorkIntent intent=Intents[id];
    if(intent.Generation!=Bootstrap.Generation||intent.Actor==null||intent.Actor.HasBeenDestroyed||intent.Chair==null||intent.Chair.HasBeenDestroyed)Intents.Remove(id);
   }
  }
  private static WorkIntent IntentFor(Sim sim,SalonChair chair,BusinessData business,bool manual)
  {
   Prune();ulong id=sim.SimDescription.SimDescriptionId;WorkIntent intent;
   if(Intents.TryGetValue(id,out intent)&&intent.Actor==sim&&intent.Chair==chair&&intent.Business==business){if(manual){intent.Allowed=true;intent.UserStopped=false;}else if(!intent.UserStopped)intent.Allowed=true;return intent;}
   if(intent!=null)intent.Allowed=false;
   intent=new WorkIntent{Actor=sim,Chair=chair,Business=business,Generation=Bootstrap.Generation};Intents[id]=intent;return intent;
  }
  private static bool Pending(Sim sim)
  {
   if(sim==null||sim.InteractionQueue==null)return false;
   SalonWork current=sim.CurrentInteraction as SalonWork;if(current!=null&&!current.mYielded)return true;
   foreach(InteractionInstance action in sim.InteractionQueue.InteractionList){SalonWork duty=action as SalonWork;if(duty!=null&&!duty.mYielded)return true;}
   return false;
  }
  private static bool OtherWorkerWaiting(Sim sim,SalonChair chair)
  {Prune();foreach(WorkIntent intent in Intents.Values)if(intent.Actor!=sim&&intent.Chair==chair&&intent.Allowed&&(Pending(intent.Actor)||intent.Service!=null||intent.OfferPending))return true;return false;}
  // Manual requests may be queued behind the Sim's current action. Automatic
  // maintenance and the post-service return respect other queued commands.
  public static bool Queue(Sim sim,SalonChair chair,BusinessData business)
  {return Enqueue(sim,chair,business,true);}
  public static bool Maintain(Sim sim,SalonChair chair,BusinessData business)
  {return Enqueue(sim,chair,business,false);}
  private static bool Enqueue(Sim sim,SalonChair chair,BusinessData business,bool manual)
  {
   if(!CanWork(sim,chair,business)||chair.Cycle!=null||chair.InUse||OtherWorkerWaiting(sim,chair)||SalonService.ReservedWorker(sim.SimDescription.SimDescriptionId)||RestaurantFlow.ReservedWorker(sim.SimDescription.SimDescriptionId))return false;
   if(Pending(sim))return true;
   WorkIntent intent=IntentFor(sim,chair,business,manual);if(!intent.Allowed)return false;
   if(!manual)foreach(InteractionInstance action in sim.InteractionQueue.InteractionList)return false;
   InteractionPriority priority=new InteractionPriority(sim.IsSelectable?InteractionPriorityLevel.UserDirected:InteractionPriorityLevel.CriticalNPCBehavior);
   return sim.InteractionQueue.Add(new Definition(business,intent).CreateInstance(chair,sim,priority,false,true));
  }
  public static bool Ready(Sim sim,SalonChair chair)
  {
   SalonWork duty=sim==null?null:sim.CurrentInteraction as SalonWork;
   if(duty==null||duty.Target!=chair||!duty.mReady||duty.mYielded||!duty.Active)return false;
   foreach(InteractionInstance action in sim.InteractionQueue.InteractionList)if(action!=duty)return false;
   return true;
  }
  private static bool Canceled(Sim sim)
  {return sim.HasExitReason(ExitReason.UserCanceled|ExitReason.Canceled|ExitReason.CanceledByScript|ExitReason.InterruptionRequested|ExitReason.SynchronizationFailed|ExitReason.RouteFailed);}
  private void EndIntent()
  {if(mIntent==null)return;if(Actor.HasExitReason(ExitReason.UserCanceled)||(Cancelled&&(CancelledReason&ExitReason.UserCanceled)!=0))mIntent.UserStopped=true;if(!mYielded||Canceled(Actor)||mIntent.UserStopped)mIntent.Allowed=false;}
  protected override bool Run()
  {if(!BusinessTravel.Arrive(Actor,Target,Autonomous))return false;
   Definition definition=InteractionDefinition as Definition;
   if(mGeneration!=Bootstrap.Generation||definition==null||Actor==null||Target==null)return false;
   if(mIntent==null)mIntent=IntentFor(Actor,Target,definition.Business??Registry.At(Target.LotCurrent),true);
   bool entered=false,commodities=false,done=false;
   try{
    if(!Active||Target.Cycle!=null||Target.InUse||!Actor.RouteToSlot(Target,Slots.Hash("RoutingSlot_1")))return false;
    if(!Active||Target.Cycle!=null||Target.InUse)return false;
    StandardEntry(false);entered=true;BeginCommodityUpdates();commodities=true;
    Actor.LoopIdle();if(!Active)return false;mReady=true;
    Bootstrap.Trace("SALON_WORK_READY; chair="+Target.ObjectId+"; stylist="+Actor.SimDescription.SimDescriptionId);
    done=DoLoop(ExitReason.Default,Idle,null,.5f);return done||mYielded;
   }finally{
    mReady=false;
    EndIntent();
    if(commodities)EndCommodityUpdates(done||mYielded);
    if(entered)StandardExit(false,false);
   }
  }
  private void Idle(StateMachineClient machine,LoopData loop)
  {
   SalonCycle service=Target==null?null:Target.Cycle;
   if(service!=null&&service.Stylist==Actor&&service.Generation==mGeneration&&!service.Released){YieldTo(service);return;}
   if(CanYieldWork()&&EmployeeRouting.YieldIdle(Actor,this)){mYielded=true;mReady=false;return;}
   if(!Active||Target.Cycle!=null||Target.InUse)Actor.AddExitReason(ExitReason.StageComplete);
  }
  private void YieldTo(SalonCycle service)
  {
   if(mIntent==null||!mIntent.Allowed||mGeneration!=Bootstrap.Generation||service.Generation!=mGeneration||service.Stylist!=Actor||service.Chair!=Target)return;
   mIntent.Service=service;mYielded=true;mReady=false;
   if(Actor.CurrentInteraction==this)Actor.AddExitReason(ExitReason.StageComplete);
  }
  internal static void ReleaseForService(SalonCycle service)
  {
   if(service==null||service.Generation!=Bootstrap.Generation||service.Stylist==null)return;
   SalonWork duty=service.Stylist.CurrentInteraction as SalonWork;
   if(duty!=null&&duty.Target==service.Chair){duty.YieldTo(service);return;}
   Prune();WorkIntent intent;
   if(Intents.TryGetValue(service.Stylist.SimDescription.SimDescriptionId,out intent)&&intent.Actor==service.Stylist&&intent.Chair==service.Chair&&intent.Allowed&&intent.OfferPending){intent.OfferPending=false;intent.Service=service;}
  }
  internal static void ResumeAfter(SalonCycle service)
  {
   if(service==null||service.Stylist==null||service.Stylist.SimDescription==null)return;
   Prune();WorkIntent intent;ulong id=service.Stylist.SimDescription.SimDescriptionId;
   if(!Intents.TryGetValue(id,out intent)||intent.Service!=service)return;
   intent.Service=null;
   if(service.Stylist.HasExitReason(ExitReason.UserCanceled))intent.UserStopped=true;
   if(!service.Released||!intent.Allowed||service.Generation!=Bootstrap.Generation||Canceled(service.Stylist)||!CanWork(intent.Actor,intent.Chair,intent.Business)||intent.Chair.Cycle!=null||intent.Chair.InUse||SalonService.ReservedWorker(id)){intent.Allowed=false;return;}
   if(Pending(intent.Actor))return;
   foreach(InteractionInstance action in intent.Actor.InteractionQueue.InteractionList){
    SalonWork prior=action as SalonWork;
    if(action!=service.StylistAction&&(prior==null||!prior.mYielded||prior.mIntent!=intent)){intent.Allowed=false;return;}
   }
   InteractionPriority priority=new InteractionPriority(intent.Actor.IsSelectable?InteractionPriorityLevel.UserDirected:InteractionPriorityLevel.CriticalNPCBehavior);
   if(!intent.Actor.InteractionQueue.AddNext(new Definition(intent.Business,intent).CreateInstance(intent.Chair,intent.Actor,priority,false,true)))intent.Allowed=false;
  }
  public static bool PrepareOffer(Sim stylist,SalonChair chair)
  {
   SalonWork duty=stylist==null?null:stylist.CurrentInteraction as SalonWork;
   if(duty==null||duty.Target!=chair||!duty.mReady||!duty.Active||duty.mYielded)return false;
   duty.mIntent.OfferPending=true;duty.mYielded=true;duty.mReady=false;stylist.AddExitReason(ExitReason.StageComplete);return true;
  }
  public static void ResumeAfterOffer(Sim stylist,SalonChair chair,InteractionInstance offer)
  {
   if(stylist==null||stylist.SimDescription==null)return;Prune();WorkIntent intent;
   if(!Intents.TryGetValue(stylist.SimDescription.SimDescriptionId,out intent)||intent.Actor!=stylist||intent.Chair!=chair||!intent.OfferPending)return;
   intent.OfferPending=false;
   if(stylist.HasExitReason(ExitReason.UserCanceled)||(offer!=null&&offer.Cancelled&&(offer.CancelledReason&ExitReason.UserCanceled)!=0))intent.UserStopped=true;
   if(!intent.Allowed||intent.UserStopped||intent.Service!=null||Canceled(stylist)||!CanWork(stylist,chair,intent.Business)||chair.Cycle!=null||chair.InUse||SalonService.ReservedWorker(stylist.SimDescription.SimDescriptionId)){intent.Allowed=false;return;}
   if(Pending(stylist))return;
   foreach(InteractionInstance action in stylist.InteractionQueue.InteractionList){SalonWork prior=action as SalonWork;if(action!=offer&&(prior==null||!prior.mYielded||prior.mIntent!=intent)){intent.Allowed=false;return;}}
   InteractionPriority priority=new InteractionPriority(stylist.IsSelectable?InteractionPriorityLevel.UserDirected:InteractionPriorityLevel.CriticalNPCBehavior);
   if(!stylist.InteractionQueue.AddNext(new Definition(intent.Business,intent).CreateInstance(chair,stylist,priority,false,true)))intent.Allowed=false;
  }
  public override void Cleanup()
  {mReady=false;if(Actor!=null)EndIntent();base.Cleanup();}
  public static void Stop()
  {foreach(WorkIntent intent in Intents.Values)intent.Allowed=false;Intents.Clear();}
 }
}
