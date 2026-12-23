using System;
using Sims3.Gameplay;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.Autonomy;
using Sims3.Gameplay.Interactions;
using Sims3.Gameplay.Socializing;
using Sims3.SimIFace;
namespace Elanvr.OpenForBusiness
{
 // SocialInteractionA remains the serialized/API parent of existing socials.
 // Its Chat Run is bypassed: native routing/sync plus ONE finite source scene.
 public delegate string OriginalSceneSelector();
 public abstract class OriginalBusinessSocial:SocialInteractionA
 {
  [Persistable(false)]private SocialInteractionB OriginalReceiver;
  [Persistable(false)]private StateMachineClient OriginalDriver;
  private bool OriginalPaired;
  private bool OriginalCanBegin(int generation)
  {return Bootstrap.Ready&&generation==Bootstrap.Generation&&Actor!=null&&Target!=null&&!Actor.HasBeenDestroyed&&!Target.HasBeenDestroyed&&Actor.LotCurrent==Target.LotCurrent&&Actor.CurrentInteraction==this&&!Actor.HasExitReason(ExitReason.Canceled|ExitReason.UserCanceled|ExitReason.CanceledByScript|ExitReason.RouteFailed|ExitReason.SynchronizationFailed|ExitReason.InterruptionRequested);}
  protected bool OriginalLive(int generation)
  {return Bootstrap.Ready&&generation==Bootstrap.Generation&&Actor!=null&&Target!=null&&!Actor.HasBeenDestroyed&&!Target.HasBeenDestroyed&&Actor.LotCurrent==Target.LotCurrent&&Actor.CurrentInteraction==this&&!Actor.HasExitReason(ExitReason.Canceled|ExitReason.UserCanceled|ExitReason.CanceledByScript|ExitReason.RouteFailed|ExitReason.SynchronizationFailed|ExitReason.InterruptionRequested)&&!Target.HasExitReason(ExitReason.Canceled|ExitReason.UserCanceled|ExitReason.CanceledByScript|ExitReason.RouteFailed|ExitReason.SynchronizationFailed|ExitReason.InterruptionRequested);}
  protected override SocialInteractionB CreateSocialB(InteractionDefinition definition)
  {OriginalReceiver=base.CreateSocialB(definition);return OriginalReceiver;}
  protected bool OriginalScene(string label){return OriginalScene(delegate{return label;},null);}
  protected bool OriginalScene(OriginalSceneSelector choose,string follow)
  {
   int generation=Bootstrap.Generation;bool commodities=false,completed=false;
   try{
    // Preparing a sale cancels the old Browse. Its exit flags belong to that
    // finished action; native BeginSocialInteraction initializes the new B.
    // Do not veto synchronization with the previous interaction's flags.
    if(!OriginalCanBegin(generation))return false;OriginalPaired=true;
    Bootstrap.Trace("ORIGINAL_SOCIAL_ROUTE; actor="+Actor.SimDescription.SimDescriptionId+"; target="+Target.SimDescription.SimDescriptionId+"; previousTargetExit="+Target.ExitReason);
    if(!BeginSocialInteraction(new BusinessSocialReceiver.Definition(null,GetInteractionName(),false),true,1f,false)||OriginalReceiver==null||Target.CurrentInteraction!=OriginalReceiver||!OriginalLive(generation))return false;
    BeginCommodityUpdates();commodities=true;string label=choose();
    if(String.IsNullOrEmpty(label)||!OriginalLive(generation))return false;
    foreach(string phase in label.Split('|'))if(!PlayOriginal(phase,generation))return false;
    if(follow!=null&&!PlayOriginal(follow,generation))return false;
    FinishLinkedInteraction();WaitForSyncComplete();OriginalPaired=false;
    completed=OriginalLive(generation);return completed;
   }finally{
    if(OriginalPaired){Actor.AddExitReason(ExitReason.Finished);CopyExitReasonToLinkedInteraction();OriginalPaired=false;}
    ReleaseOriginal();if(commodities)EndCommodityUpdates(completed);
   }
  }
  private bool PlayOriginal(string label,int generation)
  {
   ReleaseOriginal();string graph="ElanvrOFB0340"+label+(Target.SimDescription.Child?"Child":"Adult");
   if(!BusinessAnimationHandoff.Idle(Actor,generation)||!BusinessAnimationHandoff.Idle(Target,generation)||!OriginalLive(generation)||Target.CurrentInteraction!=OriginalReceiver)return false;
   OriginalDriver=StateMachineClient.Acquire(Actor,graph);if(OriginalDriver==null)return false;
   OriginalDriver.UseActorBridgeOrigins=false;
   OriginalDriver.SetActor("x",Actor);OriginalDriver.SetActor("y",Target);OriginalDriver.EnterState("x","Enter");OriginalDriver.EnterState("y","Enter");
   Bootstrap.Trace("ORIGINAL_BUSINESS_SCENE; action="+GetType().Name+"; graph="+graph+"; actor="+Actor.SimDescription.SimDescriptionId+"; target="+Target.SimDescription.SimDescriptionId);
   OriginalDriver.RequestState(true,"x","Start");OriginalDriver.FlushEventQueue();
   if(label.IndexOf("And",StringComparison.Ordinal)>=0){if(!OriginalLive(generation)||Target.CurrentInteraction!=OriginalReceiver)return false;OriginalDriver.RequestState(true,"x","LoopFollow");OriginalDriver.FlushEventQueue();}
   if(!OriginalLive(generation)||Target.CurrentInteraction!=OriginalReceiver)return false;
   if(!BusinessAnimationHandoff.Idle(Actor,generation)||!BusinessAnimationHandoff.Idle(Target,generation)||!OriginalLive(generation)||Target.CurrentInteraction!=OriginalReceiver)return false;
   OriginalDriver.RequestState(true,null,"Exit");return OriginalLive(generation);
  }
  private void ReleaseOriginal()
  {StateMachineClient driver=OriginalDriver;OriginalDriver=null;if(driver==null)return;try{driver.Reset();}catch(SacsErrorException ex){Bootstrap.Error("OriginalBusinessScene.Reset",ex);}finally{driver.Dispose();}}
 }
}
