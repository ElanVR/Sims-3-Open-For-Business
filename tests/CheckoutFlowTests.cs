using System;
class CheckoutFlowTests
{
 static int checks;
 static void Check(bool value,string name){if(!value)throw new Exception(name);checks++;}
 static CheckoutHost New(bool master,bool npc){return new CheckoutHost{IsMaster=master,Actor=new Sim(),Target=new Sim{ProtectedDuty=npc}};}
 static void Main()
 {
  CheckoutHost c=New(true,true);Check(c.Execute(),"protected hired cashier completes transaction");Check(c.Payments==1&&c.Target.InteractionQueue.Linked!=null,"payment and linked cashier action created");Check(!c.SocialTestRequested&&c.Actor.IgnoredSocialWait,"reserved sale bypasses ordinary-social availability only");Check(c.Entered==1&&c.Exited==1&&c.CommodityEnds==1&&c.CommoditySuccess,"successful transaction balances entry and commodities");Check(c.Finishes==1&&c.SyncCompletes==1,"linked transaction finishes");
  Check(c.BagAtRoute&&c.BagAtAnimation&&c.BagAtSettlement&&!c.CurrentVisit.BagHeld,"basket stays in hand until successful settlement");
  c=New(true,false);Check(c.Execute()&&c.Payments==1,"active household cashier uses same transaction");
  c=New(true,true);c.CustomerRoute=false;Check(!c.Execute()&&c.Payments==0&&c.Entered==0,"failed customer route cannot charge or animate");
  Check(c.CurrentVisit.BagHeld,"failed approach keeps the same basket");
  c=New(true,true);c.Sync=false;Check(!c.Execute()&&c.Payments==0&&c.Entered==0,"failed synchronization cannot charge");
  Check(c.CurrentVisit.BagHeld,"failed synchronization retains basket");
  c=New(true,true);c.Actor.WaitResult=false;Check(!c.Execute()&&c.Payments==0,"cashier not routed cannot charge");
  c=New(true,true);c.HasRegister=false;Check(!c.Execute()&&c.Target.InteractionQueue.Linked==null,"missing register cannot queue linked action");
  c=New(true,true);c.Target.LotCurrent=new object();Check(!c.Execute()&&c.Payments==0,"different lots cannot checkout");
  c=New(true,true);c.AnimationThrows=true;bool thrown=false;try{c.Execute();}catch(InvalidOperationException){thrown=true;}Check(thrown&&c.Payments==0&&c.Exited==1&&c.CommodityEnds==1&&!c.CommoditySuccess,"animation error cleans up without charging");
  c=New(false,true);Check(c.Execute()&&c.Payments==0&&c.Actor.SynchronizationLevel==Sim.SyncLevel.Routed,"cashier slave routes and does not duplicate payment");
  c=New(false,true);c.MerchantRoute=false;Check(!c.Execute()&&c.Actor.RouteFailed&&c.Finishes==1&&c.SyncCompletes==1&&c.Exited==1,"cashier route failure releases linked synchronization");
  c=New(true,true);c.CompletePayment=false;Check(!c.Execute()&&!c.CommoditySuccess&&c.Finishes==1,"failed settlement is not reported as successful");
  Check(c.BagAtSettlement&&c.CurrentVisit.BagHeld,"failed settlement keeps bag and goods for retry");
  Console.WriteLine(checks+" checkout flow assertions passed (production method, simulator doubles; not an in-game test)");
 }
}
public enum ExitReason {Default,RouteFailed}
public enum InteractionPriorityLevel {CriticalNPCBehavior}
public class InteractionPriority{public InteractionPriority(InteractionPriorityLevel l){}}
public class Sim
{
 public enum SyncLevel{Started,Routed}public enum SyncRole{Initiator}
 static readonly object Lot=new object();public object LotCurrent=Lot;public bool ProtectedDuty,IgnoredSocialWait,WaitResult=true,RouteFailed;
 public Sim SynchronizationTarget;public SyncLevel SynchronizationLevel;public SyncRole SynchronizationRole;public Queue InteractionQueue=new Queue();
 public bool WaitForSynchronizationLevelWithSimAndIgnoreSocialTest(Sim target,SyncLevel level,float timeout){IgnoredSocialWait=true;return WaitResult;}
 public void AddExitReason(ExitReason reason){RouteFailed=reason==ExitReason.RouteFailed;}
}
public class Queue{public CheckoutHost Linked;public void AddNext(CheckoutHost c){Linked=c;}}
public class Definition{public object CreateInstance(Sim actor,Sim target,InteractionPriority p,bool auto,bool cancel){return new CheckoutHost{Actor=target,Target=actor};}}
public class Visit{public bool Completed,BagHeld=true;}
public static class CustomerBasket{public static void RemoveCarry(Visit v){v.BagHeld=false;}}
public class StateMachine{public bool Throws;public void RequestState(bool wait,string actor,string state){if(Throws)throw new InvalidOperationException();}}
public partial class CheckoutHost
{
 public bool IsMaster=true,CancellableByPlayer=true,CustomerRoute=true,MerchantRoute=true,HasRegister=true,Sync=true,AnimationThrows,CompletePayment=true,SocialTestRequested;
 public Sim Actor,Target;public Definition InteractionDefinition=new Definition();public CheckoutHost LinkedInteractionInstance;public StateMachine mCurrentStateMachine=new StateMachine();public Visit CurrentVisit=new Visit();
 public bool BagAtRoute,BagAtAnimation,BagAtSettlement;
 public int Payments,Entered,Exited,CommodityEnds,Finishes,SyncCompletes;public bool CommoditySuccess;
 public bool Execute(){return RunAuthorizedCheckout();}
 bool SafeToSync(){return true;}bool TryGetRegister(Sim sim){return HasRegister;}bool RouteCustomerToRegister(){BagAtRoute=CurrentVisit.BagHeld;return CustomerRoute;}bool RouteMerchantToRegister(){return MerchantRoute;}
 bool StartSync(bool master,bool ignore,object callback,float minutes,bool social){SocialTestRequested=social;return Sync&&(!social||!Target.ProtectedDuty);}
 void StandardEntry(){Entered++;}void StandardExit(){Exited++;}void BeginCommodityUpdates(){}void EndCommodityUpdates(bool done){CommodityEnds++;CommoditySuccess=done;}
 void EnterStateMachine(string name,string state,string actor,string target){BagAtAnimation=CurrentVisit.BagHeld;mCurrentStateMachine.Throws=AnimationThrows;}
 void PostAnimation(){EnterStateMachine("ElanvrOFBCheckoutLow","Start","x","y");mCurrentStateMachine.RequestState(true,"x","Money");BagAtSettlement=CurrentVisit.BagHeld;Payments++;CurrentVisit.Completed=CompletePayment;if(CompletePayment)CustomerBasket.RemoveCarry(CurrentVisit);}void DoLoop(ExitReason r){}void FinishLinkedInteraction(bool master){Finishes++;}void WaitForSyncComplete(){SyncCompletes++;}
}
