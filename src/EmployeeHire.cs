using System;
using System.Collections.Generic;
using Sims3.Gameplay;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.Autonomy;
using Sims3.Gameplay.Interactions;
using Sims3.Gameplay.Socializing;
using Sims3.Gameplay.Utilities;
using Sims3.SimIFace;
using Sims3.UI;
namespace Elanvr.OpenForBusiness
{
 public sealed class EmployeeHire:SocialInteraction
 {
  [Persistable(false)]private EmployeeHireReceiver mReceiver;
  [Persistable(false)]private StateMachineClient mDriver;
  [Persistable(false)]private VisitData mVisit;
  [Persistable(false)]private Receipt mReceipt;
  private bool mPaired,mCommodities,mHired;
  public static bool Context(Sim actor,Sim target,out BusinessData business)
  {
   business=actor==null?null:Registry.At(actor.LotCurrent);
   if(!Bootstrap.Ready||ModRemoval.InProgress||actor==null||target==null||actor==target||actor.HasBeenDestroyed||target.HasBeenDestroyed||actor.SimDescription==null||target.SimDescription==null||actor.LotCurrent==null||actor.LotCurrent!=target.LotCurrent||!actor.SimDescription.TeenOrAbove||!BusinessUI.Valid(actor,business)||!EmployeeRecruitment.Eligible(business,target.SimDescription))return false;
   VisitData visit=Market.Visit(target,business);
   return visit==null||!visit.Pending&&!visit.AdmissionPending&&!visit.AdmissionDeciding&&(visit.DiningParty==null||visit.DiningParty.ReservationReleased);
  }
  public static bool Accepts(Sim actor,Sim target){Relationship relation=Relationship.Get(actor,target,false);return relation!=null&&relation.LTR.Liking>=10;}
  [DoesntRequireTuning]public sealed class Definition:InteractionDefinition<Sim,Sim,EmployeeHire>
  {
   public override string[] GetPath(bool female){return new[]{OFBLocalization.Text("Negocio{0}",Localization.Ellipsis)};}
   protected override string GetInteractionName(Sim actor,Sim target,InteractionObjectPair pair){return OFBLocalization.Text("Contratar");}
   protected override bool Test(Sim actor,Sim target,bool autonomous,ref GreyedOutTooltipCallback tooltip)
   {BusinessData business;if(autonomous||!Context(actor,target,out business))return false;if(BusinessPresentation.CanHire(Market.EmployeeCount(business),0))return true;tooltip=delegate{return OFBLocalization.Text("Ya has contratado al máximo número de empleados que puede tener tu tienda. Si quieres contratar a este Sim, primero tendrás que darle la patada a algún otro.");};return false;}
  }
  public static readonly InteractionDefinition Singleton=new Definition();
  protected override SocialInteractionB CreateSocialB(InteractionDefinition definition)
  {mReceiver=base.CreateSocialB(definition)as EmployeeHireReceiver;return mReceiver;}
  private bool Prepare()
  {
   mVisit=Market.Visit(Target);mReceipt=mVisit==null?null:mVisit.Receipt;int generation=Bootstrap.Generation;double until=Bootstrap.Now+5;
   List<InteractionInstance> previous=new List<InteractionInstance>();
   if(Target.InteractionQueue!=null)foreach(InteractionInstance action in new List<InteractionInstance>(Target.InteractionQueue.InteractionList))if(action is Browse||action is ClothingBrowse||action is PetShopBrowse||action is WaitForHelp){previous.Add(action);Target.InteractionQueue.CancelInteraction(action,false);}
   if(mVisit!=null)mVisit.NextAction=Math.Max(mVisit.NextAction,until);
   while(Target.InteractionQueue!=null&&previous.Exists(delegate(InteractionInstance action){return action==Target.CurrentInteraction||new List<InteractionInstance>(Target.InteractionQueue.InteractionList).Contains(action);})){if(!Bootstrap.Ready||generation!=Bootstrap.Generation||Bootstrap.Now>=until||Actor.HasExitReason(ExitReason.Default))return false;Simulator.Sleep(0u);}
   if(mVisit!=null&&mVisit.Receipt==mReceipt)CustomerBasket.RemoveCarry(mVisit);
   return Actor.GetObjectInLeftHand()==null&&Actor.GetObjectInRightHand()==null&&Target.GetObjectInLeftHand()==null&&Target.GetObjectInRightHand()==null;
  }
  private bool CancelledOffer{get{return Actor.HasExitReason(ExitReason.Canceled|ExitReason.UserCanceled|ExitReason.CanceledByScript|ExitReason.RouteFailed|ExitReason.SynchronizationFailed|ExitReason.InterruptionRequested)||Target.HasExitReason(ExitReason.Canceled|ExitReason.UserCanceled|ExitReason.CanceledByScript|ExitReason.RouteFailed|ExitReason.SynchronizationFailed|ExitReason.InterruptionRequested);}}
  private bool Play(bool accepted,int generation)
  {
   string graph=accepted?"ElanvrOFBHireAccept":"ElanvrOFBHireReject";
   mDriver=StateMachineClient.Acquire(Actor,graph);if(mDriver==null)return false;
   mDriver.SetActor("x",Actor);mDriver.SetActor("y",Target);mDriver.EnterState("x","Enter");mDriver.EnterState("y","Enter");
   Bootstrap.Trace("HIRE_SCENE; actor="+Actor.SimDescription.SimDescriptionId+"; target="+Target.SimDescription.SimDescriptionId+"; graph="+graph);
   mDriver.RequestState(true,"x","Start");mDriver.FlushEventQueue();
   if(!Bootstrap.Ready||generation!=Bootstrap.Generation||CancelledOffer||Target.CurrentInteraction!=mReceiver)return false;
   mDriver.RequestState(true,null,"Exit");return Bootstrap.Ready&&generation==Bootstrap.Generation&&!CancelledOffer;
  }
  // 7F710547:1000 and 1004: Social 10 or -4 for both; relationship 5 or -8 (0.40.10, TS2 difference 46).
  public static void ApplySocial(Sim actor,Sim target,bool accepted)
  {
   Relationship relation=Relationship.Get(actor,target,true);if(relation!=null){relation.MakeAcquaintances();relation.LTR.UpdateLiking(accepted?5:-8);}
   actor.Motives.SetValue(CommodityKind.Social,Math.Max(-100,Math.Min(100,actor.Motives.GetValue(CommodityKind.Social)+(accepted?10:-4))));
   target.Motives.SetValue(CommodityKind.Social,Math.Max(-100,Math.Min(100,target.Motives.GetValue(CommodityKind.Social)+(accepted?10:-4))));
  }
  protected override bool Run()
  {
   int generation=Bootstrap.Generation;BusinessData business=null;bool completed=false;mPaired=mCommodities=mHired=false;
   try{
    if(!Context(Actor,Target,out business)||!BusinessPresentation.CanHire(Market.EmployeeCount(business),0))return false;BusinessData offered=business;if(!Prepare())return false;
    // Native social routing owns both positions, facing and synchronization.
    mPaired=true;if(!BeginSocialInteraction(new EmployeeHireReceiver.Definition(),true,1f,false))return false;
    if(!Context(Actor,Target,out business)||business!=offered||mReceiver==null||Target.CurrentInteraction!=mReceiver||CancelledOffer)return false;
    BeginCommodityUpdates();mCommodities=true;bool accepted=Accepts(Actor,Target);
    if(accepted){bool confirm=BusinessDialog.OfferJob(Actor,business,Target.SimDescription);if(!confirm||generation!=Bootstrap.Generation||!Context(Actor,Target,out business)||business!=offered||CancelledOffer)return false;}
    if(accepted&&Target.SimDescription.Occupation!=null){bool confirm=TwoButtonDialog.Show(OFBLocalization.Text("{0} ya tiene un trabajo. ¿Seguro que quieres darle uno nuevo a este Sim?",Target.FullName),OFBLocalization.Text("Aceptar"),OFBLocalization.Text("Cancelar"));if(!confirm||generation!=Bootstrap.Generation||!Context(Actor,Target,out business)||business!=offered||CancelledOffer)return false;}
    if(!Play(accepted,generation))return false;
    // The native receiver finishes once, outside finally, before customer-role
    // removal can cancel queued business actions belonging to the old visit.
    FinishLinkedInteraction();WaitForSyncComplete();mPaired=false;
    if(!Bootstrap.Ready||generation!=Bootstrap.Generation||CancelledOffer||!Context(Actor,Target,out business)||business!=offered)return false;
    if(!accepted){ApplySocial(Actor,Target,false);Bootstrap.Trace("HIRE_REJECTED; actor="+Actor.SimDescription.SimDescriptionId+"; target="+Target.SimDescription.SimDescriptionId);completed=true;return true;}
    if(!Market.Hire(business,Target.SimDescription))return false;mHired=true;
    StaffData staff=business.Employee(Target.SimDescription.SimDescriptionId);staff.SentHome=false;staff.Unassigned=true;
    BusinessData expected=business;VisitData oldVisit=mVisit;Receipt oldReceipt=mReceipt;Sim worker=Target;
    Bootstrap.Defer(delegate{if(!Bootstrap.Ready||generation!=Bootstrap.Generation||!Registry.Data.Businesses.Contains(expected)||expected.Employee(staff.SimId)!=staff||staff.Quit||staff.SentHome)return;BusinessSession session=Market.Session(expected,false);if(oldVisit!=null&&oldVisit.Receipt==oldReceipt&&session!=null&&session.Find(staff.SimId)==oldVisit){oldVisit.Departure=null;session.Remove(oldVisit,false);}expected.StaffOnDuty=true;Bootstrap.Bind(worker);if(session!=null)session.WakeStaff();});
    ApplySocial(Actor,Target,true);Bootstrap.Trace("HIRE_ACCEPTED; lot="+business.LotId+"; employee="+staff.SimId+"; wage="+staff.HourlyWage);
    Bootstrap.Notify(Actor,OFBLocalization.Text("¡Felicidades! ¡{0} empezará a trabajar de inmediato! No olvides asignarle una tarea al personal recién incorporado.",Target.FullName),false);completed=true;return true;
   }catch(ResetException){throw;}catch(Exception ex){Bootstrap.Error("EmployeeHire",ex);return false;}
   finally{
    if(mPaired){Actor.AddExitReason(ExitReason.Finished);CopyExitReasonToLinkedInteraction();}
    StateMachineClient driver=mDriver;mDriver=null;try{if(driver!=null)driver.Reset();}catch(SacsErrorException ex){Bootstrap.Error("EmployeeHire.Reset",ex);}finally{if(driver!=null)driver.Dispose();}
    if(mCommodities)EndCommodityUpdates(completed);
    if(!mHired&&mVisit!=null&&mVisit.Receipt==mReceipt){VisitData visit=mVisit;Receipt receipt=mReceipt;Bootstrap.Defer(delegate{if(Bootstrap.Ready&&generation==Bootstrap.Generation&&visit.Receipt==receipt&&!visit.Completed&&visit.Phase==VisitPhase.Browsing&&Market.Visit(Target,visit.Business)==visit){visit.NextAction=Bootstrap.Now+1;if(visit.BasketCount>0)CustomerBasket.EnsureCarry(visit);}});}
   }
  }
 }
 public sealed class EmployeeHireReceiver:SocialInteractionB
 {
  [DoesntRequireTuning]public new sealed class Definition:SocialInteractionB.Definition
  {
   public Definition():base(null,OFBLocalization.Text("Contratar"),false){}
   protected override InteractionInstance CreateInstance(ref InteractionInstanceParameters parameters){EmployeeHireReceiver action=new EmployeeHireReceiver();action.Init(ref parameters);return action;}
  }
 }
}
