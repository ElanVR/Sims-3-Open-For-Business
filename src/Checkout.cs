using System;
using System.Collections.Generic;
using Sims3.Gameplay;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.Autonomy;
using Sims3.Gameplay.Interactions;
using Sims3.Gameplay.Objects.Register;
using Sims3.Gameplay.Objects.ElanvrBusiness;
using Sims3.Gameplay.Socializing;
using Sims3.SimIFace;

namespace Elanvr.OpenForBusiness
{
 // This ticket protects the basket while the native master/receiver pair runs.
 // Only the master may settle or release it; a late receiver cannot release
 // a later attempt. The ticket does not replace native synchronization.
 public sealed class CheckoutCycle
 {
  public readonly VisitData Visit;
  public readonly Sim Buyer,Cashier;
  public readonly BusinessRegister Register;
  public readonly Receipt Receipt;
  public readonly int Generation=Bootstrap.Generation;
  public readonly List<BasketItem> Items;
  public Checkout CustomerAction,ClerkAction;
  public CheckoutResult Result=CheckoutResult.Fail(CheckoutFailure.Cancelled,"Not started");
  public string Evidence="";
  private string mStage="Dispatch";
  public string Stage{get{return mStage;}set{mStage=value;Bootstrap.Trace("CHECKOUT_STAGE; buyer="+Visit.SimId+"; cashier="+Cashier.SimDescription.SimDescriptionId+"; register="+Register.ObjectId+"; stage="+value);}}
  public bool Released;
  public CheckoutCycle(VisitData visit,Sim cashier,BusinessRegister register)
  {Visit=visit;Buyer=visit.Sim;Cashier=cashier;Register=register;Receipt=visit.Receipt;Items=new List<BasketItem>(visit.BasketItems);}
  public bool OwnsVisit{get{return !Released&&Bootstrap.Ready&&Generation==Bootstrap.Generation&&Visit.CheckoutCycle==this&&Visit.Receipt==Receipt&&Visit.NativeAction==CustomerAction;}}
  public bool AllowsPartner(Sim a,Sim b){return OwnsVisit&&((a==Buyer&&b==Cashier)||(a==Cashier&&b==Buyer));}
  public bool SameBasket
  {
   get{if(Visit.BasketItems==null||Visit.BasketItems.Count!=Items.Count)return false;for(int i=0;i<Items.Count;i++)if(Visit.BasketItems[i]!=Items[i])return false;return true;}
  }
  public void Release()
  {
   if(Released)return;bool owns=OwnsVisit;Released=true;if(!owns)return;
   Visit.CheckoutCycle=null;Visit.Pending=false;Visit.NativeAction=null;Visit.CashierSimId=0;Visit.RegisterId=0;
   if(Visit.Completed){Visit.CheckoutFailures=0;Visit.Phase=VisitPhase.Served;StepAway(Buyer);}
   else{
    Visit.CheckoutFailures++;Visit.NextAction=Bootstrap.Now+5;
    CustomerBrain brain=CustomerBehaviour.Brain(Visit);
    if(Result.RejectBasket||Visit.CheckoutFailures>=3){brain.Abandoning=true;brain.QueueNext=Bootstrap.Now;}
    else if(Result.Failure==CheckoutFailure.RouteFailed){brain.RouteFailures++;brain.FailedRegister=Register.ObjectId.Value;brain.RetryRegisterAfter=Bootstrap.Now+10;brain.QueueRegister=0;brain.ChosenRegister=0;}
    CustomerBasket.DeferCarryRecovery(Visit);
   }
   Bootstrap.Trace("Checkout cycle ended: customer="+Buyer.SimDescription.FullName+" ("+Visit.SimId+"); cashier="+Cashier.SimDescription.FullName+"; stage="+Stage+"; result="+Result+"; paid="+Visit.Completed+"; failures="+Visit.CheckoutFailures+"; "+Evidence);
   CheckoutDiagnostics.Released(this);
  }
  // TS2: a customer who has paid leaves the register. A paid NPC who lingered on the checkout
  // spot (an autonomous social, a family member) blocked the next customer, whose checkout then
  // failed with RouteFailed. The NPC steps off the spot with TS3's own route-away (0.36.23).
  // 0.40.10: the player's own Sim also steps off, unless the player already queued something else.
  private static bool HasOrders(Sim buyer)
  {
#if GAME
   if(buyer.InteractionQueue!=null)foreach(InteractionInstance i in buyer.InteractionQueue.InteractionList)if(i!=null&&i!=buyer.CurrentInteraction)return true;
#endif
   return false;
  }
  private static void StepAway(Sim buyer)
  {
#if GAME
   try{if(buyer==null||buyer.HasBeenDestroyed||buyer.IsSelectable&&HasOrders(buyer))return;buyer.RouteAway(1.5f,3f,false,new InteractionPriority(InteractionPriorityLevel.UserDirected),false,true,true,RouteDistancePreference.PreferNearestToRouteOrigin);}
   catch(ResetException){throw;}catch(Exception ex){Bootstrap.Error("Checkout.StepAway",ex);}
#endif
  }
 }

 // Restore the 0.9.6/native BuyWithRegister protocol. Both halves are this
 // exact interaction, with IsMaster=false on the receiver/cashier.
 public sealed class Checkout:ShoppingRegister.BuyWithRegister,IPreventSocialization
 {
  [DoesntRequireTuning]
  public sealed class Definition:DefinitionBase<Checkout>
#if GAME
   // TS2: a zombie customer pays at the register like anyone else. TS3 refuses Sim-targeted
   // interactions to zombies unless marked (Special_IsZombieForbidden; user-approved, 0.36.23).
   ,IZombieAllowedDefinition
#endif
  {
   public VisitData Visit;public int Generation;
   [Persistable(false)] public CheckoutCycle Cycle;
   public Definition(){}
   public Definition(CheckoutCycle cycle){Cycle=cycle;Visit=cycle.Visit;Generation=cycle.Generation;}
   protected override string GetInteractionName(Sim a,Sim t,InteractionObjectPair p){return a==null||Visit==null||a.SimDescription.SimDescriptionId==Visit.SimId?global::Elanvr.OpenForBusiness.OFBLocalization.Text("Pagar compra"):global::Elanvr.OpenForBusiness.OFBLocalization.Text("Cobrar compra");}
   protected override bool Test(Sim a,Sim t,bool auto,ref GreyedOutTooltipCallback tooltip)
   {return Bootstrap.Ready&&Generation==Bootstrap.Generation&&Cycle!=null&&Cycle.OwnsVisit&&Cycle.AllowsPartner(a,t)&&!Visit.Completed&&Market.CanCheckout(Visit);}
  }
  private CheckoutCycle Cycle{get{Definition d=InteractionDefinition as Definition;return d==null?null:d.Cycle;}}
  private bool mEntered,mCommodities,mLinked;
  public static bool Dispatch(VisitData visit,Sim cashier,BusinessRegister register)
  {
   Sim buyer=visit==null?null:visit.Sim;
   if(buyer==null||buyer.InteractionQueue==null||cashier==null||register==null||visit.Pending||visit.Completed)return false;
   visit.RegisterId=register.ObjectId.Value;visit.CashierSimId=cashier.SimDescription.SimDescriptionId;
   CheckoutCycle cycle=new CheckoutCycle(visit,cashier,register);visit.CheckoutCycle=cycle;cycle.Stage="Dispatch";
   bool added=false;
   try{
    // A held NPC is performing its reserved shopping role. Ordinary forced
    // actions must not displace this payment; native emergency priorities and
    // explicit player/script cancellation still interrupt it normally.
    InteractionPriorityLevel priority=visit.Held&&!buyer.IsSelectable?InteractionPriorityLevel.CriticalNPCBehavior:InteractionPriorityLevel.UserDirected;
    Checkout action=new Definition(cycle).CreateInstance(cashier,buyer,new InteractionPriority(priority),false,true) as Checkout;
    cycle.CustomerAction=action;
    // Native insertion tests synchronously; publish the complete ticket first.
    visit.NativeAction=action;visit.Pending=true;CheckoutDiagnostics.Begin(cycle);
    if(action!=null)added=buyer.InteractionQueue.Add(action);
    if(!added&&action!=null)Bootstrap.Trace("CHECKOUT_QUEUE_REFUSED; buyer="+visit.SimId+"; "+RefusalDetail(action,cycle,buyer,cashier));
    return added;
   }finally{if(!added){cycle.Result=CheckoutResult.Fail(CheckoutFailure.SyncFailed,"Customer queue rejected reserved checkout");cycle.Release();}}
  }
  // Which part of the insertion test refused the payment (0.36.23 diagnostics).
  private static string RefusalDetail(Checkout action,CheckoutCycle cycle,Sim buyer,Sim cashier)
  {
#if GAME
   try{
    InteractionInstanceParameters parameters=action.GetInteractionParameters();GreyedOutTooltipCallback tooltip=null;
    InteractionTestResult definition=action.InteractionDefinition.Test(ref parameters,ref tooltip);
    return "definitionTest="+definition+"; instanceTest="+action.Test()+"; owns="+cycle.OwnsVisit+"; partner="+cycle.AllowsPartner(buyer,cashier)+"; canCheckout="+Market.CanCheckout(cycle.Visit)+"; phase="+cycle.Visit.Phase+"; age="+buyer.SimDescription.Age+"; queue="+buyer.InteractionQueue.Count+"; head="+(buyer.InteractionQueue.GetHeadInteraction()==null?"none":buyer.InteractionQueue.GetHeadInteraction().GetType().Name)+"; current="+(buyer.CurrentInteraction==null?"none":buyer.CurrentInteraction.GetType().Name+"/"+buyer.CurrentInteraction.GetPriority().Level)+"; posture="+(buyer.Posture==null?"none":buyer.Posture.GetType().Name);
   }catch(ResetException){throw;}catch(Exception ex){return "detailError="+ex.GetType().Name;}
#else
   return "detail=unavailable";
#endif
  }
  public bool SocializationAllowed(Sim a,Sim b){return Cycle!=null&&Cycle.AllowsPartner(a,b);}
  public string GreyedOutTooltipText(Sim a,Sim b){return IsMaster?global::Elanvr.OpenForBusiness.OFBLocalization.Text("Está pagando una compra."):global::Elanvr.OpenForBusiness.OFBLocalization.Text("Está cobrando una compra.");}
  protected override bool TryGetRegister(Sim tender)
  {
   CheckoutCycle cycle=Cycle;if(cycle==null||!cycle.OwnsVisit||!Market.CanCheckout(cycle.Visit)||tender!=cycle.Cashier)return false;
   mRegister=Market.RegisterFor(cycle.Visit,tender);
   return mRegister!=null&&mRegister==cycle.Register&&tender.LotCurrent==mRegister.LotCurrent;
  }
  protected override bool RouteCustomerToRegister(){return RegisterRouting.RouteCustomer(Actor,Target,mRegister);}
  protected override bool Run()
  {
   CheckoutCycle cycle=Cycle;mEntered=mCommodities=mLinked=false;
   try{
    bool done=false;
    try{
     bool actors=cycle!=null&&(IsMaster?cycle.Buyer==Actor&&cycle.Cashier==Target:cycle.Cashier==Actor&&cycle.Buyer==Target);
     if(actors&&cycle.OwnsVisit&&!cycle.Visit.Completed)done=RunAuthorizedCheckout();
    }catch(ResetException){throw;}
    catch(Exception ex){if(IsMaster&&cycle!=null)cycle.Result=CheckoutResult.Fail(CheckoutFailure.AnimationFailed,ex.GetType().Name+": "+ex.Message);Bootstrap.Error(IsMaster?"Checkout.Master":"Checkout.Receiver",ex);Actor.AddExitReason(ExitReason.SynchronizationFailed);}
    // Keep the native finish handshake from 0.9.6. Neither wait runs in a
    // CLR finally handler, including the receiver's wait for the master.
    if(mLinked&&Bootstrap.Ready&&cycle!=null&&cycle.Generation==Bootstrap.Generation){
     CheckoutDiagnostics.Step(cycle,IsMaster?"master FinishLinked begin":"receiver FinishLinked begin");
     FinishLinkedInteraction(IsMaster);WaitForSyncComplete();
     CheckoutDiagnostics.Step(cycle,IsMaster?"master FinishLinked returned":"receiver FinishLinked returned");
    }
    return done;
   }finally{
    // Abort/reset uses only non-yielding cleanup and wakes the native partner.
    if(mLinked){if(IsMaster)Actor.AddExitReason(ExitReason.Finished);CopyExitReasonToLinkedInteraction();}
    try{if(mCommodities)EndCommodityUpdates(cycle!=null&&cycle.Visit.Completed);if(mEntered)StandardExit();}
    finally{
     // As in 0.9.6, the native queue owns synchronization cleanup after Run.
     LinkedInteractionInstance=null;if(IsMaster&&cycle!=null)cycle.Release();
    }
   }
  }
  private bool RunAuthorizedCheckout()
  {
   CheckoutCycle cycle=Cycle;
   if(Actor.LotCurrent!=Target.LotCurrent||!SafeToSync()){if(IsMaster)cycle.Result=CheckoutResult.Fail(CheckoutFailure.SyncFailed,"Pair unavailable or on different lots");return false;}
   if(IsMaster){
    cycle.Stage="Preflight";cycle.Result=Market.PreflightCheckout(cycle.Visit,Target);if(!cycle.Result.Success)return false;
    if(!TryGetRegister(Target)){cycle.Result=CheckoutResult.Fail(CheckoutFailure.RegisterUnavailable,"Reserved cashier/register no longer available");return false;}
    // Equal priority preserves the existing cashier turn. Its finite handoff
    // then uses the native queue's ShouldReenque/Resume protocol on that same
    // instance; higher-priority insertion would mark the turn Cancelled first.
    WorkRegister turn=Target.CurrentInteraction as WorkRegister;
    InteractionPriority receiverPriority=turn==null?new InteractionPriority(InteractionPriorityLevel.CriticalNPCBehavior):turn.GetPriority();
    Checkout receiver=InteractionDefinition.CreateInstance(Actor,Target,receiverPriority,false,CancellableByPlayer) as Checkout;
    if(receiver==null){cycle.Result=CheckoutResult.Fail(CheckoutFailure.SyncFailed,"Native receiver factory failed");return false;}
    receiver.IsMaster=false;cycle.ClerkAction=receiver;receiver.LinkedInteractionInstance=this;
    if(!Target.InteractionQueue.AddNext(receiver)){receiver.LinkedInteractionInstance=null;cycle.ClerkAction=null;cycle.Result=CheckoutResult.Fail(CheckoutFailure.SyncFailed,"Clerk queue rejected linked checkout");return false;}
    mLinked=true;cycle.Stage="RouteCustomer";
    if(!RouteCustomerToRegister()){cycle.Result=CheckoutResult.Fail(CheckoutFailure.RouteFailed,"Customer cannot reach checkout slot");return false;}
#if GAME
    // TS3 reopens the umbrella on a rainy route; paying needs the left hand (0.36.23).
    WaitForCheckout.FoldUmbrella(Actor);
#endif
    Actor.SynchronizationLevel=Sim.SyncLevel.Started;Actor.SynchronizationTarget=Target;Actor.SynchronizationRole=Sim.SyncRole.Initiator;
    cycle.Stage="StartSync";CheckoutDiagnostics.Step(cycle,"master native StartSync begin");
    if(!StartSync(true,false,null,0f,false)||!Actor.WaitForSynchronizationLevelWithSimAndIgnoreSocialTest(Target,Sim.SyncLevel.Routed,30f)){
     cycle.Result=CheckoutResult.Fail(CheckoutFailure.SyncFailed,"Native pair did not reach Routed");return false;
    }
    CheckoutDiagnostics.Step(cycle,"master native Routed");
   }else{
    mLinked=LinkedInteractionInstance==cycle.CustomerAction;
    if(!mLinked||!StartSync(false,false,null,0f,false)||!TryGetRegister(Actor)){Actor.AddExitReason(ExitReason.SynchronizationFailed);return false;}
   }
   if(!cycle.OwnsVisit||!cycle.SameBasket)return false;
   StandardEntry();mEntered=true;BeginCommodityUpdates();mCommodities=true;
   if(IsMaster){PostAnimation();return cycle.Visit.Completed;}
   if(!RouteMerchantToRegister()){Actor.AddExitReason(ExitReason.RouteFailed);return false;}
   Actor.SynchronizationLevel=Sim.SyncLevel.Routed;CheckoutDiagnostics.Step(cycle,"receiver native Routed");
   DoLoop(ExitReason.Default);return cycle.Visit.Completed;
  }
  public override void PostAnimation()
  {
   if(!IsMaster)return;CheckoutCycle cycle=Cycle;
   if(cycle==null||!cycle.OwnsVisit||!cycle.SameBasket)return;
   cycle.Result=Market.PreflightCheckout(cycle.Visit,Target);if(!cycle.Result.Success)return;
   cycle.Stage="Animate";int badge=Registry.Talents(Target.SimDescription.SimDescriptionId).Badge(BadgeKind.Cashier);
   bool played=false;
   CheckoutScene scene=new CheckoutScene(Actor,Target,cycle.Register,badge,cycle);
   try{using(scene){
    try{
     CheckoutDiagnostics.Step(cycle,"native AcquireStateMachine begin: "+scene.GraphName);
     AcquireStateMachine(scene.GraphName);scene.Initialize(mCurrentStateMachine);
     played=scene.Play("Start");
     // TS2 2016 budgets the transaction, not one cycle per basket item.
     int ticks=BadgeServiceRules.CashierStartTicks,loops=0;
     do{
      int variant=BadgeServiceRules.CashierVariant(badge,Sims3.Gameplay.Core.RandomUtil.GetInt(0,12344));
      cycle.Stage="Scan"+loops;played=played&&cycle.OwnsVisit&&cycle.SameBasket&&scene.Play(BadgeServiceRules.LoopState(variant+1,loops));
      ticks+=BadgeServiceRules.CashierLoopTicks(variant);loops++;
     }while(played&&ticks<BadgeServiceRules.CashierBudgetTicks(badge)&&loops<16);
     cycle.Stage="Money";played=played&&scene.Play("Money")&&scene.MoneyFinished;
     cycle.Stage="ExitAnimation";scene.Stop();
    }finally{mCurrentStateMachine=null;}
   }}finally{cycle.Evidence=scene.Evidence;}
   if(!played){cycle.Result=CheckoutResult.Fail(CheckoutFailure.AnimationFailed,"Native checkout animation interrupted; "+cycle.Evidence);return;}
   if(!cycle.OwnsVisit||!cycle.SameBasket||Actor.HasExitReason(ExitReason.Default)||Target.HasExitReason(ExitReason.Default)){
    cycle.Result=CheckoutResult.Fail(CheckoutFailure.Cancelled,"Checkout interrupted or ticket changed before settlement");return;
   }
   // Cash visibility events describe the props; they are not a second payment
   // protocol. Original merchandise/funds checks authorize the real transfer.
   cycle.Stage="Commit";cycle.Result=Market.SettleCheckout(cycle.Visit,Target);
  }
 }
}
