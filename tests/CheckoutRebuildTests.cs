// Production interaction and scene, with two independently scheduled native halves.
// Native queues, routes and playback are doubles; this does not render TS3.
using System;using System.Collections.Generic;using System.Threading;
using Elanvr.OpenForBusiness;using Sims3.Gameplay.Actors;using Sims3.Gameplay.Interactions;using Sims3.Gameplay.Objects.ElanvrBusiness;using Sims3.SimIFace;
class CheckoutRebuildTests
{
 static int checks;static void Check(bool v,string m){if(!v)throw new Exception(m);checks++;}
 static CheckoutCycle New(int count){Engine.Reset();VisitData v=new VisitData();v.Sim=new Sim();v.SimId=v.Sim.SimDescription.SimDescriptionId;for(int i=0;i<count;i++)v.BasketItems.Add(new BasketItem());Sim cashier=new Sim();BusinessRegister register=new BusinessRegister();CheckoutCycle c=new CheckoutCycle(v,cashier,register);v.CheckoutCycle=c;v.Pending=true;v.RegisterId=11;v.CashierSimId=cashier.SimDescription.SimDescriptionId;Checkout a=new Checkout.Definition(c).CreateInstance(cashier,v.Sim,new InteractionPriority(InteractionPriorityLevel.UserDirected),false,true) as Checkout;c.CustomerAction=a;v.NativeAction=a;return c;}
 static bool Run(CheckoutCycle c){bool result=c.CustomerAction.Execute();if(c.ClerkAction!=null){Check(c.Cashier.InteractionQueue.Thread.Join(2000),"clerk exits its native half");if(c.Cashier.InteractionQueue.Error!=null)throw c.Cashier.InteractionQueue.Error;}return result;}
 static void Clean(CheckoutCycle c){Check(!c.Visit.Pending&&c.Visit.NativeAction==null&&c.Visit.CheckoutCycle==null,"visit reservation released");Check(c.Visit.CashierSimId==0&&c.Visit.RegisterId==0,"till reservation released");Check(c.Buyer.SynchronizationTarget==null&&c.Cashier.SynchronizationTarget==null,"both native synchronization targets clear");Check(c.CustomerAction.LinkedInteractionInstance==null&&(c.ClerkAction==null||c.ClerkAction.LinkedInteractionInstance==null),"both linked interaction references clear");Check(Engine.Props.TrueForAll(p=>p.HasBeenDestroyed&&p.Parent==null),"all cash props unparented and destroyed");Check(Engine.Drivers.TrueForAll(d=>d.Disposed&&d.Resets==1),"scene drivers reset/dispose exactly once");Check(c.Buyer.Entries==c.Buyer.Exits&&c.Cashier.Entries==c.Cashier.Exits,"both StandardEntry/Exit balanced");}
 static void Main(){

  CheckoutCycle allocation=New(1);
  using(CheckoutScene allocated=new CheckoutScene(allocation.Buyer,allocation.Cashier,allocation.Register,0,allocation)){
   Check(Engine.Props.Count==0&&Engine.Drivers.Count==0&&allocated.Driver==null,"constructing a scene performs no native allocation or suspension");
   Check(!allocated.Play("Start")&&Engine.States.Length==0,"uninitialized scene cannot request choreography");
   StateMachineClient allocatedDriver=allocation.CustomerAction.TestAcquire(allocated.GraphName);allocated.Initialize(allocatedDriver);Check(Engine.Props.Count==2&&Engine.Drivers.Count==1&&allocated.Driver==allocatedDriver,"scene uses driver acquired by its native interaction after cleanup ownership exists");
   Check(Engine.Props[0].Parent==allocation.Buyer&&allocation.Buyer.GetObjectInLeftHand()==Engine.Props[0]&&Engine.Props[1].Parent==allocation.Cashier&&allocation.Cashier.GetObjectInRightHand()==Engine.Props[1],"initialization anchors cash props to the buyer's left and cashier's right hands before graph entry");
   Check(Engine.Props.TrueForAll(p=>p.Hidden==HiddenFlags.Everything)&&Engine.CashParentAttempts==2&&Engine.Events.Length==0&&Engine.CashAnchoredAtBinding,"both cash props are anchored and hidden before graph binding with one attachment each and no cash callback");
   bool repeated=false;try{allocated.Initialize(allocatedDriver);}catch(InvalidOperationException){repeated=true;}Check(repeated&&Engine.Props.Count==2&&Engine.Drivers.Count==1,"double initialization cannot allocate another driver or cash props");
  }
  allocation.Release();Clean(allocation);
  foreach(int create in new int[]{1,2}){allocation=New(1);Engine.ThrowOnCashCreate=create;Check(!Run(allocation)&&Engine.Payments==0,"partial cash creation failure cannot charge");Clean(allocation);}
  foreach(string actor in new string[]{"x","y","register","customerCash","cashierCash"}){allocation=New(1);Engine.FailActorBinding=actor;Check(!Run(allocation)&&Engine.Payments==0&&Engine.States.Length==0,"native actor binding refusal cannot start choreography: "+actor);Clean(allocation);}
  foreach(string actor in new string[]{"x","y"}){allocation=New(1);Engine.FailActorEnter=actor;Check(!Run(allocation)&&Engine.Payments==0,"native enter refusal cannot start payment: "+actor);Clean(allocation);}
  CheckoutCycle dispatched=New(1);VisitData dispatchVisit=dispatched.Visit;dispatchVisit.Pending=false;dispatchVisit.NativeAction=null;dispatchVisit.CheckoutCycle=null;Check(Checkout.Dispatch(dispatchVisit,dispatched.Cashier,dispatched.Register),"native synchronous queue test sees complete ticket before Add");Check(dispatchVisit.Pending&&dispatchVisit.NativeAction==dispatchVisit.Sim.InteractionQueue.Added&&dispatchVisit.CheckoutCycle.OwnsVisit,"accepted dispatch publishes one authenticated cycle");Check(Run(dispatchVisit.CheckoutCycle),"published native queue action can pay");Clean(dispatchVisit.CheckoutCycle==null?((Checkout.Definition)dispatchVisit.Sim.InteractionQueue.Added.InteractionDefinition).Cycle:dispatchVisit.CheckoutCycle);
  foreach(bool held in new bool[]{false,true})foreach(bool selectable in new bool[]{false,true}){
   dispatched=New(1);dispatchVisit=dispatched.Visit;dispatchVisit.Pending=false;dispatchVisit.NativeAction=null;dispatchVisit.CheckoutCycle=null;dispatchVisit.Held=held;dispatchVisit.Sim.IsSelectable=selectable;
   Check(Checkout.Dispatch(dispatchVisit,dispatched.Cashier,dispatched.Register),"held/selectable buyer dispatch is accepted");CheckoutCycle priorityCycle=dispatchVisit.CheckoutCycle;
   Check(priorityCycle.CustomerAction.GetPriority().Level==(held&&!selectable?InteractionPriorityLevel.CriticalNPCBehavior:InteractionPriorityLevel.UserDirected),"only held NPC shoppers receive native critical shopping priority");
   Check(priorityCycle.CustomerAction.CancellableByPlayer&&!priorityCycle.CustomerAction.MustRun,"reserved NPC checkout remains player cancellable and does not suppress emergency priority insertion");
   Check(Run(priorityCycle)&&Engine.Payments==1,"each supported priority dispatch retains a valid single payment");Clean(priorityCycle);
  }
  foreach(InteractionPriorityLevel routine in new InteractionPriorityLevel[]{InteractionPriorityLevel.NonCriticalNPCBehavior,InteractionPriorityLevel.UserDirected,InteractionPriorityLevel.High,InteractionPriorityLevel.Privacy}){
   dispatched=New(1);dispatchVisit=dispatched.Visit;dispatchVisit.Pending=false;dispatchVisit.NativeAction=null;dispatchVisit.CheckoutCycle=null;dispatchVisit.Held=true;
   Check(Checkout.Dispatch(dispatchVisit,dispatched.Cashier,dispatched.Register),"NPC protected payment dispatches before routine insertion");CheckoutCycle priorityCycle=dispatchVisit.CheckoutCycle;Engine.ForcedAt="Money";Engine.ForcedPriority=routine;
   Check(Run(priorityCycle)&&Engine.Payments==1&&!priorityCycle.Buyer.HasExitReason(ExitReason.HigherPriorityNext),"lower native priority cannot cancel reserved NPC payment: "+routine);Clean(priorityCycle);
  }
  foreach(InteractionPriorityLevel emergency in new InteractionPriorityLevel[]{InteractionPriorityLevel.Fire,InteractionPriorityLevel.Pregnancy,InteractionPriorityLevel.Aging,InteractionPriorityLevel.MaxDeath,InteractionPriorityLevel.RequiredNPCBehavior}){
   dispatched=New(1);dispatchVisit=dispatched.Visit;dispatchVisit.Pending=false;dispatchVisit.NativeAction=null;dispatchVisit.CheckoutCycle=null;dispatchVisit.Held=true;
   Check(Checkout.Dispatch(dispatchVisit,dispatched.Cashier,dispatched.Register),"NPC checkout dispatch remains interruptible by emergencies");CheckoutCycle priorityCycle=dispatchVisit.CheckoutCycle;Engine.ForcedAt="Money";Engine.ForcedPriority=emergency;
   Check(!Run(priorityCycle)&&Engine.Payments==0&&!priorityCycle.Visit.Completed&&priorityCycle.Buyer.HasExitReason(ExitReason.HigherPriorityNext),"genuine higher native priority aborts without a charge: "+emergency);Check(priorityCycle.Result.Failure==CheckoutFailure.Cancelled,"higher priority cancellation retains exact failure diagnostic");Clean(priorityCycle);
  }
  dispatched=New(1);dispatchVisit=dispatched.Visit;dispatchVisit.Pending=false;dispatchVisit.NativeAction=null;dispatchVisit.CheckoutCycle=null;dispatchVisit.Held=true;Check(Checkout.Dispatch(dispatchVisit,dispatched.Cashier,dispatched.Register),"held NPC action accepts explicit player cancellation");CheckoutCycle manuallyCancelled=dispatchVisit.CheckoutCycle;Engine.CancelAt="Money";Check(!Run(manuallyCancelled)&&Engine.Payments==0&&manuallyCancelled.CustomerAction.CancellableByPlayer,"manual cancellation is honored despite NPC critical priority");Clean(manuallyCancelled);
  dispatched=New(1);dispatchVisit=dispatched.Visit;dispatchVisit.Pending=false;dispatchVisit.NativeAction=null;dispatchVisit.CheckoutCycle=null;Engine.RejectCustomerQueue=true;Check(!Checkout.Dispatch(dispatchVisit,dispatched.Cashier,dispatched.Register),"rejected customer queue is not reported as dispatched");CheckoutCycle refused=((Checkout.Definition)dispatchVisit.Sim.InteractionQueue.Added.InteractionDefinition).Cycle;Check(refused.Result.Failure==CheckoutFailure.SyncFailed&&dispatchVisit.CheckoutFailures==1&&Engine.Payments==0,"customer enqueue refusal records failure without payment");Clean(refused);
  CheckoutCycle noClerk=New(1);Engine.RejectClerkQueue=true;Check(!Run(noClerk)&&Engine.Payments==0&&Engine.Drivers.Count==0,"rejected clerk queue never starts scene or settlement");Check(noClerk.ClerkAction==null&&noClerk.Result.Failure==CheckoutFailure.SyncFailed,"rejected clerk unlinks both sides immediately");Clean(noClerk);
  CheckoutCycle c=New(3);Check(Run(c)&&c.Visit.Completed&&Engine.Payments==1,"valid three-item sale settles once");Check(Engine.States=="x:Start,x:Loop1,x:Loop1Repeat,x:Loop1,x:Loop1Repeat,x:Money,x:Exit","one blocking controlling-actor request per object phase; no duplicate partner or timer request");Check(Engine.Events=="201,301,202,302","cash visibility events dispatched by the shared Money scene");Check(!c.Visit.BagHeld&&c.Visit.Phase==VisitPhase.Served,"paid customer releases carry and becomes served");Check(Engine.CommitSawReservation&&Engine.CommitSawDisposedScene,"commit preserves reservation after stopping scene");Check(!Engine.SocialTests,"reserved worker pair bypasses ordinary social availability");Clean(c);
  Check(c.ClerkAction.GetType()==typeof(Checkout)&&!c.ClerkAction.IsMaster,"receiver is the same register interaction with IsMaster=false");Check(Engine.MasterRoleReady&&Engine.NativeAcquire&&Engine.RegisterLookups==2&&Engine.MerchantRoutes==1,"native role setup, register lookup and merchant routing precede the scene");Check(Engine.ActorBindings=="x,y,register,customerCash,cashierCash"&&Engine.ActorEnters=="x,y","one shared scene binds every actor and enters both Sims");Check(Engine.CashCallbackUnparents==0&&Engine.CashCallbackParents==0&&Engine.CashParentAttempts==2,"cash callbacks change visibility while preserving both initialized graph parent roots until cleanup");
  c=New(1);Check(c.CustomerAction.SocializationAllowed(c.Cashier,c.Buyer)&&c.CustomerAction.SocializationAllowed(c.Buyer,c.Cashier),"native presync permits only the authenticated partner in either direction");Check(!c.CustomerAction.SocializationAllowed(new Sim(),c.Buyer),"unrelated social cannot interrupt checkout");Checkout permission=new Checkout.Definition(c).CreateInstance(c.Buyer,c.Cashier,new InteractionPriority(InteractionPriorityLevel.CriticalNPCBehavior),false,true) as Checkout;permission.IsMaster=false;Check(permission.SocializationAllowed(c.Buyer,c.Cashier)&&!permission.SocializationAllowed(new Sim(),c.Cashier),"same-class receiver admits customer handshake and rejects distractions");c.Release();Check(!permission.SocializationAllowed(c.Buyer,c.Cashier),"released ticket grants no social permission");
  c=New(1);Engine.GraphExists=false;Check(!Run(c)&&Engine.Payments==0&&Engine.States.Length==0,"missing live JAZZ resource cannot request choreography or settle");Check(c.Result.Detail.Contains("JAZZ"),"missing resource has explicit diagnostic instead of null dereference");Clean(c);
  c=New(1);Engine.NullDriver=true;Check(!Run(c)&&Engine.Payments==0,"native Acquire null cannot dereference driver or charge");Check(c.Result.Detail.Contains("SACS"),"allocation refusal reports the native driver failure");Clean(c);
  c=New(1);c.Buyer.SimDescription.Child=true;c.Cashier.SimDescription.Badge=3;Check(Run(c)&&Engine.Graph=="ElanvrOFBCheckoutTrainedChild","original child/high-skill sequence selected");Clean(c);
  c=New(1);Engine.Preflight=CheckoutFailure.InsufficientFunds;Check(!Run(c)&&Engine.Payments==0&&Engine.Drivers.Count==0,"unaffordable basket rejected before animation");Check(CustomerBehaviour.Brain(c.Visit).Abandoning&&c.Visit.BagHeld,"rejected basket ends retry loop without charging or deleting carry");Clean(c);
  c=New(2);Engine.RefuseCommit=true;Check(!Run(c)&&!c.Visit.Completed&&Engine.Payments==0,"post-animation transfer rejection never reports payment");Check(c.Result.Failure==CheckoutFailure.TransferFailed&&c.Visit.CheckoutFailures==1,"settlement rejection retains exact failure reason");Clean(c);
  c=New(2);Engine.Route=false;Check(!Run(c)&&Engine.Payments==0&&Engine.Drivers.Count==0,"failed route cannot charge or animate");Check(c.Result.Failure==CheckoutFailure.RouteFailed,"route failure separate from settlement failure");Clean(c);
  c=New(2);Engine.ClerkRoute=false;Check(!Run(c)&&Engine.Payments==0&&Engine.Drivers.Count==0,"clerk route failure wakes customer");Clean(c);
  c=New(2);Engine.CancelAt="Loop1";Check(!Run(c)&&Engine.Payments==0&&c.Visit.BagHeld,"cancelled item phase retains unpaid basket");Clean(c);
  for(int level=0;level<4;level++)foreach(int count in new int[]{1,20}){
   c=New(count);c.Cashier.SimDescription.Badge=level;Engine.Draw=3;
   Check(Run(c)&&Engine.Payments==1,"Badge service keeps every cart size in one authenticated payment");
   int actual=Engine.States.Split(new string[]{"x:Loop"},StringSplitOptions.None).Length-1;
   Check(actual==new int[]{2,7,4,2}[level],"Original tick budget and randomized style drive transaction duration independently of basket size");
   Check(Engine.Graph=="ElanvrOFBCheckout"+(level==0?"Novice":"Trained"),"Money choreography switches at bronze");Clean(c);
  }
  c=New(2);Engine.CancelAt="Loop1Repeat";Check(!Run(c)&&Engine.Payments==0&&c.Visit.BagHeld,"Cancellation between repeated finite scans preserves unpaid cart");Clean(c);
  foreach(uint missing in new uint[]{201,202,301,302}){c=New(1);Engine.MissingCash=missing;Check(Run(c)&&Engine.Payments==1&&c.Visit.Completed,"a missing visual cash callback does not block a completed valid payment: "+missing);Check(c.Evidence.Contains("missing="),"missing visual callback remains in scene evidence");Clean(c);}
  c=New(2);Engine.DelayCash=true;Check(Run(c)&&Engine.Payments==1,"native Money completion authorizes one validated transfer without waiting on visual callback filters");Check(!c.Evidence.Contains("cash-wait begin")&&Engine.SleepCalls==0,"payment has no timer or polling wait for cash events");Check(Engine.States.Split(new string[]{"x:Money"},StringSplitOptions.None).Length==2,"cash completion never replays Money");Check(c.Evidence.Contains("cash=201,301,202,302"),"release evidence includes callbacks drained during graph reset before disposal");Clean(c);
  c=New(1);Engine.DelayCash=true;Engine.CancelDuringCash=true;Check(!Run(c)&&Engine.Payments==0&&c.Visit.BagHeld,"late cancellation cannot authorize payment");Clean(c);
  c=New(1);Engine.DelayCash=true;Engine.QuitDuringCash=true;Check(!Run(c)&&Engine.Payments==0,"world invalidation while awaiting cash cannot authorize payment");Check(c.Cashier.InteractionQueue.Thread.Join(2000),"world invalidation wakes receiver");Check(Engine.Drivers.TrueForAll(d=>d.Disposed)&&Engine.Props.TrueForAll(p=>p.HasBeenDestroyed),"invalid world releases only owned props and scene");
  c=New(1);Engine.DelayCash=true;Engine.ChangeBasketDuringCash=true;Check(!Run(c)&&Engine.Payments==0,"basket changes during late native callbacks cannot charge modified goods");Clean(c);
  c=New(1);Engine.FailParent=true;Check(Run(c)&&Engine.Payments==1&&c.Evidence.Contains("propFailure=True")&&c.Evidence.Contains("cash-preparent:customerCash; parented=False"),"initial hand attachment failure is visual evidence independent of a valid completed trade");Check(Engine.CashParentAttempts==2&&Engine.CashCallbackParents==0,"callbacks never retry failed native parenting inside the live graph");Clean(c);
  // A normal retry uses a fresh driver and no stale completion markers.
  c=New(1);Engine.CancelAt="Money";Check(!Run(c),"first attempt really fails on native cancellation");Clean(c);
  VisitData retry=c.Visit;c.Buyer.ExitReason=c.Cashier.ExitReason=ExitReason.None;Engine.CancelAt=null;Engine.MissingCash=302;Engine.DelayCash=true;Check(Checkout.Dispatch(retry,c.Cashier,c.Register),"retry publishes a fresh authenticated cycle");CheckoutCycle retryCycle=retry.CheckoutCycle;bool retryRan=Run(retryCycle);if(!retryRan)Console.WriteLine(retryCycle.Result.ToString()+retryCycle.Evidence);Check(retryRan&&Engine.Payments==1&&retry.Completed,"same unpaid visit can finish one fresh attempt despite a missing visual event");Clean(retryCycle);
  c=New(1);Sim nextBuyer=new Sim();Check(Run(c)&&Engine.Payments==1,"first buyer pays before the next buyer uses the till");Clean(c);VisitData nextVisit=new VisitData{Sim=nextBuyer,SimId=nextBuyer.SimDescription.SimDescriptionId};nextVisit.BasketItems.Add(new BasketItem());c.Cashier.ExitReason=ExitReason.None;Check(Checkout.Dispatch(nextVisit,c.Cashier,c.Register),"second buyer dispatches to the same cashier and till");CheckoutCycle nextCycle=nextVisit.CheckoutCycle;Check(Run(nextCycle)&&Engine.Payments==2&&nextVisit.Completed,"second buyer completes an independent receipt exactly once");Clean(nextCycle);
  c=New(1);Engine.ThrowAt="Money";Check(!Run(c)&&Engine.Payments==0,"native animation exception releases both halves");Clean(c);
  c=New(1);Engine.ResetAt="Money";bool reset=false;try{c.CustomerAction.Execute();}catch(ResetException){reset=true;}Check(reset&&Engine.Payments==0,"reset propagates without settlement");Check(c.Cashier.InteractionQueue.Thread.Join(2000),"reset nonyield cleanup wakes clerk");Clean(c);
  c=New(1);c.Visit.CheckoutFailures=2;Engine.RefuseCommit=true;Check(!Run(c)&&CustomerBehaviour.Brain(c.Visit).Abandoning,"repeated failure has bounded recovery, not endless payment attempts");Clean(c);
  c=New(1);CheckoutCycle old=c;CheckoutCycle replacement=new CheckoutCycle(c.Visit,c.Cashier,c.Register);c.Visit.CheckoutCycle=replacement;c.Visit.NativeAction=null;old.Release();Check(c.Visit.CheckoutCycle==replacement&&c.Visit.Pending,"old attempt cannot release replacement ticket");
  c=New(1);Receipt receipt=c.Visit.Receipt;c.Visit.Receipt=new Receipt();Check(!Run(c)&&Engine.Payments==0&&c.Visit.Pending,"obsolete receipt cannot charge or clean newer reservation");
  c=New(1);Engine.ChangeBasketAt="Start";Check(!Run(c)&&Engine.Payments==0,"basket mutation during a phase cannot charge different goods");Clean(c);
  Console.WriteLine(checks+" checkout rebuild assertions passed (production classes, two scheduled halves; native engine simulated)");
 }
}
public static class Engine
{
 public static bool Route,ClerkRoute,RefuseCommit,CommitSawReservation,CommitSawDisposedScene,SocialTests,RejectCustomerQueue,RejectClerkQueue,GraphExists,NullDriver,DelayCash,CancelDuringCash,QuitDuringCash,ChangeBasketDuringCash,FailParent,MasterRoleReady,NativeAcquire,InCashCallback,CashAnchoredAtBinding;public static CheckoutFailure Preflight;public static string States,Events,Graph,CancelAt,ThrowAt,ChangeBasketAt,ResetAt,ActorBindings,ActorEnters,ForcedAt;public static InteractionPriorityLevel ForcedPriority;public static uint MissingCash;public static int Draw,Payments,CashCreates,ThrowOnCashCreate,RegisterLookups,MerchantRoutes,SleepCalls,CashCallbackUnparents,CashCallbackParents,CashParentAttempts;public static string FailActorBinding,FailActorEnter;public static List<BusinessAnimationProp>Props=new List<BusinessAnimationProp>();public static List<StateMachineClient>Drivers=new List<StateMachineClient>();public static double Clock;
  public static void Reset(){Draw=0;CashCreates=ThrowOnCashCreate=RegisterLookups=MerchantRoutes=SleepCalls=CashCallbackUnparents=CashCallbackParents=CashParentAttempts=0;FailActorBinding=FailActorEnter=null;Route=ClerkRoute=GraphExists=CashAnchoredAtBinding=true;RefuseCommit=CommitSawReservation=CommitSawDisposedScene=SocialTests=RejectCustomerQueue=RejectClerkQueue=NullDriver=DelayCash=CancelDuringCash=QuitDuringCash=ChangeBasketDuringCash=FailParent=MasterRoleReady=NativeAcquire=InCashCallback=false;Preflight=CheckoutFailure.None;States=Events=ActorBindings=ActorEnters="";CancelAt=ThrowAt=ChangeBasketAt=ResetAt=ForcedAt=null;ForcedPriority=InteractionPriorityLevel.Zero;MissingCash=0;Payments=0;Props.Clear();Drivers.Clear();Clock=0;Bootstrap.Generation=1;Bootstrap.Ready=true;}
}
namespace Elanvr.OpenForBusiness
{
 public static class Bootstrap{public static int Generation=1;public static bool Ready=true;public static double Now{get{return Engine.Clock;}}public static void Error(string s,Exception e){}public static void Trace(string s){}}
 public static class CheckoutDiagnostics{public static void Begin(CheckoutCycle c){}public static void Released(CheckoutCycle c){}public static void Step(CheckoutCycle c,string s){}public static void Scene(Sim s,string p){}}
 public enum VisitPhase{WaitingForCheckout,Served}public enum BadgeKind{Cashier}public class Talent{public int Level;public int Badge(BadgeKind b){return Level;}}
 public static class Registry{public static Talent Talents(ulong id){return new Talent{Level=Sims3.Gameplay.Actors.Sim.ById[id].SimDescription.Badge};}}
 public class BasketItem{}public class VisitData{public Sim Sim;public ulong SimId,RegisterId,CashierSimId;public Receipt Receipt=new Receipt();public bool Completed{get{return Receipt.Completed;}}public List<BasketItem>BasketItems=new List<BasketItem>();public CheckoutCycle CheckoutCycle;public bool Pending,Held,BagHeld=true;public InteractionInstance NativeAction;public int CheckoutFailures;public VisitPhase Phase;public double NextAction;public CustomerBrain Brain=new CustomerBrain();}
 public class CustomerBrain{public bool Abandoning;public double QueueNext,RetryRegisterAfter;public int RouteFailures;public ulong FailedRegister,QueueRegister;}
 public static class CustomerBehaviour{public static CustomerBrain Brain(VisitData v){return v.Brain;}}
 public static class CustomerBasket{public static void DeferCarryRecovery(VisitData v){}}
 public static class RegisterRouting{public static bool RouteCustomer(Sim b,Sim c,BusinessRegister r){return Engine.Route;}}
 public static class Market{public static bool CanCheckout(VisitData v){return v!=null&&!v.Completed;}public static BusinessRegister RegisterFor(VisitData v,Sim c){Engine.RegisterLookups++;return v.CheckoutCycle==null?null:v.CheckoutCycle.Register;}public static CheckoutResult PreflightCheckout(VisitData v,Sim c){return Engine.Preflight==CheckoutFailure.None?CheckoutResult.Ok():CheckoutResult.Fail(Engine.Preflight,"fixture");}public static CheckoutResult SettleCheckout(VisitData v,Sim c){Engine.CommitSawReservation=v.Pending&&v.CheckoutCycle!=null&&v.RegisterId!=0&&v.CashierSimId==c.SimDescription.SimDescriptionId;Engine.CommitSawDisposedScene=Engine.Drivers.TrueForAll(d=>d.Disposed);if(Engine.RefuseCommit)return CheckoutResult.Fail(CheckoutFailure.TransferFailed,"fixture transfer");Engine.Payments++;v.Receipt.Completed=true;v.BagHeld=false;return CheckoutResult.Ok();}}
}
namespace Sims3.Gameplay{public class InteractionObjectPair{}public static class GlobalFunctions{public static object CreateObjectOutOfWorld(string name,ProductVersion v){Engine.CashCreates++;if(Engine.ThrowOnCashCreate==Engine.CashCreates)throw new SacsErrorException();BusinessAnimationProp p=new BusinessAnimationProp();Engine.Props.Add(p);return p;}}}
namespace Sims3.Gameplay.Autonomy{public class DoesntRequireTuningAttribute:Attribute{}}
namespace Sims3.Gameplay.Interfaces{public interface IHasScriptProxy{}}
namespace Sims3.SimIFace
{
 public interface IHasScriptProxy{}public class PersistableAttribute:Attribute{public PersistableAttribute(bool b){}}public enum Slot{L,R}public enum ProductVersion{BaseGame}public enum HiddenFlags{Everything,Nothing}
 public struct ResourceKey{public ResourceKey(ulong i,uint t,uint g){}}public static class ResourceUtils{public static ulong HashString64(string n){return 1;}}
 public static class World{public static bool ResourceExists(ResourceKey k){return Engine.GraphExists;}}
 [Flags]public enum ExitReason{None=0,Finished=1,Canceled=2,RouteFailed=4,SynchronizationFailed=8,InterruptionRequested=16,HigherPriorityNext=32,Default=63}
 public class ResetException:Exception{}public class SacsErrorException:Exception{}public interface IEvent{uint EventId{get;}uint EventSubType{get;}string EventMessage{get;}}public delegate void Handler(StateMachineClient s,IEvent e);
 public static class Simulator{public static void Sleep(uint ticks){Engine.SleepCalls++;Engine.Clock++;foreach(StateMachineClient driver in new List<StateMachineClient>(Engine.Drivers))if(!driver.Disposed)driver.Pump();}}
 public class StateMachineClient:IDisposable
 {
  Sim Buyer,Cashier;Dictionary<uint,Handler>Handlers=new Dictionary<uint,Handler>();public bool Disposed;public int Resets;public event Handler EventFired;int LateCash;
  public static StateMachineClient Acquire(Sim sim,string graph){Engine.Graph=graph;if(Engine.NullDriver)return null;StateMachineClient d=new StateMachineClient();Engine.Drivers.Add(d);return d;}public static string GetDebugString(Sims3.Gameplay.Objects.ElanvrBusiness.Guid id){return "native fixture driver refusal";}
  public void SetActor(string name,IHasScriptProxy a){Engine.ActorBindings+=(Engine.ActorBindings.Length==0?"":",")+name;if(name==Engine.FailActorBinding)throw new SacsErrorException();if(name=="x")Buyer=(Sim)a;if(name=="y")Cashier=(Sim)a;if(name=="customerCash"||name=="cashierCash"){BusinessAnimationProp cash=(BusinessAnimationProp)a;Engine.CashAnchoredAtBinding&=cash.Parent==(name=="customerCash"?Buyer:Cashier)&&cash.Hidden==HiddenFlags.Everything;}}
  public void EnterState(string actor,string state){Engine.ActorEnters+=(Engine.ActorEnters.Length==0?"":",")+actor;if(actor==Engine.FailActorEnter)throw new SacsErrorException();}public void AddPersistentSynchronousScriptEventHandler(uint id,Handler h){Handlers[id]=h;}
  public void FlushEventQueue(){}
  void Emit(uint id){if(id==Engine.MissingCash)return;Engine.InCashCallback=true;try{Handlers[id](this,null);}finally{Engine.InCashCallback=false;}Engine.Events+=(Engine.Events.Length==0?"":",")+id;}
  public void Pump(){if(LateCash==0)return;if(Engine.CancelDuringCash)Buyer.AddExitReason(ExitReason.Canceled);if(Engine.QuitDuringCash)Bootstrap.Generation++;if(Engine.ChangeBasketDuringCash)((Checkout.Definition)Buyer.CurrentInteraction.InteractionDefinition).Visit.BasketItems.Add(new BasketItem());Emit(LateCash++==1?202u:302u);if(LateCash>2)LateCash=0;}
  public void RequestState(bool wait,string actor,string state){Engine.States+=(Engine.States.Length==0?"":",")+actor+":"+state;if(actor!="x"||!wait)throw new Exception("object choreography requires one blocking controlling-actor request");if(state==Engine.ResetAt)throw new ResetException();if(state==Engine.ThrowAt)throw new SacsErrorException();if(state==Engine.CancelAt)Buyer.AddExitReason(ExitReason.Canceled);if(state==Engine.ChangeBasketAt)((Checkout.Definition)Buyer.CurrentInteraction.InteractionDefinition).Visit.BasketItems.Add(new BasketItem());if(state==Engine.ForcedAt)Buyer.InteractionQueue.InsertPriority(Engine.ForcedPriority);Engine.Clock++;if(state=="Money"){Emit(201);Emit(301);if(Engine.CancelDuringCash)Buyer.AddExitReason(ExitReason.Canceled);if(Engine.QuitDuringCash)Bootstrap.Generation++;if(Engine.ChangeBasketDuringCash)((Checkout.Definition)Buyer.CurrentInteraction.InteractionDefinition).Visit.BasketItems.Add(new BasketItem());if(Engine.DelayCash)LateCash=1;else{Emit(202);Emit(302);}}}
  public void Reset(){Resets++;if(LateCash!=0){Pump();Pump();}}public void Dispose(){Disposed=true;}
 }
}
namespace Sims3.Gameplay.Actors
{
 public class Sim:IHasScriptProxy
 {
  public static Dictionary<ulong,Sim>ById=new Dictionary<ulong,Sim>();static ulong Next=1;public class Description{public ulong SimDescriptionId;public bool Child;public int Badge;public string FullName="Shopper";}public Description SimDescription=new Description{SimDescriptionId=Next++};public class ContainmentSlots{public const Slot LeftHand=Slot.L,RightHand=Slot.R;}
  public enum SyncLevel{None,Started,Routed,Completed}public enum SyncRole{None,Initiator,Receiver}public SyncLevel SynchronizationLevel;public Sim SynchronizationTarget;public SyncRole SynchronizationRole;public bool HasBeenDestroyed,IsSelectable;public object Left,Right;public Queue InteractionQueue;public InteractionInstance CurrentInteraction;public int Entries,Exits;public ExitReason ExitReason;public Sims3.Gameplay.Objects.ElanvrBusiness.Guid ObjectId=new Sims3.Gameplay.Objects.ElanvrBusiness.Guid();public static readonly object SharedLot=new object();public readonly object LotCurrent=SharedLot;
  public Sim(){InteractionQueue=new Queue(this);ById[SimDescription.SimDescriptionId]=this;}public object GetObjectInLeftHand(){return Left;}public object GetObjectInRightHand(){return Right;}public bool HasExitReason(ExitReason reason){return (ExitReason&reason)!=0;}public void AddExitReason(ExitReason e){ExitReason|=e;}public void ClearSynchronizationData(){SynchronizationTarget=null;}
  public bool WaitForSynchronizationLevelWithSimAndIgnoreSocialTest(Sim s,SyncLevel level,float timeout){for(int i=0;i<2000;i++){if(s.SynchronizationTarget==this&&s.SynchronizationLevel>=level&&s.SynchronizationRole!=SynchronizationRole)return !HasExitReason(ExitReason.Default);if(HasExitReason(ExitReason.Default))return false;Thread.Sleep(1);}return false;}
 }
 public class Queue
 {
  Sim Owner;public Thread Thread;public Exception Error;public InteractionInstance Added;public Queue(Sim owner){Owner=owner;}
  public bool Add(InteractionInstance a){Added=a;return a.QueueTest()&&!Engine.RejectCustomerQueue;}
  // Match the native queue's priority gate. It cancels the current action
  // when a distinct higher priority action is inserted, unless MustRun.
  public void InsertPriority(InteractionPriorityLevel level){InteractionInstance current=Owner.CurrentInteraction;if(current!=null&&!current.MustRun&&new InteractionPriority(level).CompareTo(current.GetPriority())>0)Owner.AddExitReason(ExitReason.HigherPriorityNext);}
  public bool AddNext(InteractionInstance a){if(!a.QueueTest()||Engine.RejectClerkQueue)return false;Thread=new Thread(delegate(){try{a.Execute();}catch(Exception e){Error=e;}});Thread.Start();return true;}
 }
}
namespace Sims3.Gameplay.Objects.Counters{public class Counter{public bool RouteToObjectOnSurface(Sim s,BusinessRegister r){return Engine.ClerkRoute;}}}
namespace Sims3.Gameplay.Objects.ElanvrBusiness
{
 public class BusinessRegister:IHasScriptProxy{public bool HasBeenDestroyed;public object Parent=new Sims3.Gameplay.Objects.Counters.Counter();public Guid ObjectId=new Guid();public readonly object LotCurrent=Sim.SharedLot;}public struct Guid{public ulong Value{get{return 11;}}}
 public class BusinessAnimationProp:IHasScriptProxy{public Sim Parent;Slot Slot;public bool HasBeenDestroyed;public HiddenFlags Hidden;public bool ParentToSlot(Sim s,Slot slot){Engine.CashParentAttempts++;if(Engine.InCashCallback)Engine.CashCallbackParents++;if(Engine.FailParent)return false;if(Parent!=null)UnParent();Parent=s;Slot=slot;if(slot==Slot.L)s.Left=this;else s.Right=this;return true;}public void UnParent(){if(Engine.InCashCallback)Engine.CashCallbackUnparents++;if(Parent!=null){if(Slot==Slot.L)Parent.Left=null;else Parent.Right=null;}Parent=null;}public void Destroy(){HasBeenDestroyed=true;}public void SetHiddenFlags(HiddenFlags f){Hidden=f;}public void AddToWorld(){}}
}
namespace Sims3.Gameplay.Interactions
{
 public enum InteractionPriorityLevel{Zero,Autonomous,NonCriticalNPCBehavior,UserDirected,High,Privacy,CriticalNPCBehavior,Fire,Pregnancy,Aging,MaxDeath,RequiredNPCBehavior,ESRB}public class InteractionPriority{public InteractionPriorityLevel Level;public float Value;public InteractionPriority(InteractionPriorityLevel p){Level=p;}public int CompareTo(InteractionPriority other){if(Level!=other.Level)return Level>other.Level?1:-1;return Value.CompareTo(other.Value);}}public delegate string GreyedOutTooltipCallback();
 public interface IDefinitionRuntime{bool QueueTest(Sim a,Sim t);InteractionInstance CreateInstance(Sim target,Sim actor,InteractionPriority p,bool auto,bool cancel);}
 public class InteractionDefinition<TActor,TTarget,T>:IDefinitionRuntime where T:InteractionInstance,new(){protected virtual string GetInteractionName(Sim a,Sim t,Sims3.Gameplay.InteractionObjectPair p){return "";}protected virtual bool Test(Sim a,Sim t,bool auto,ref GreyedOutTooltipCallback tip){return true;}public bool QueueTest(Sim a,Sim t){GreyedOutTooltipCallback tip=null;return Test(a,t,false,ref tip);}
  public InteractionInstance CreateInstance(Sim target,Sim actor,InteractionPriority p,bool auto,bool cancel){T a=new T();a.Actor=actor;a.Target=target;a.InteractionDefinition=this;a.Priority=p;a.CancellableByPlayer=cancel;return a;}}
 public class InteractionInstance
 {
  public Sim Actor,Target;public IDefinitionRuntime InteractionDefinition;public InteractionPriority Priority;public InteractionPriority GetPriority(){return Priority;}public bool MustRun;InteractionInstance Linked;public InteractionInstance LinkedInteractionInstance{get{return Linked;}set{InteractionInstance old=Linked;Linked=value;if(old!=null&&old.Linked==this)old.Linked=null;if(value!=null&&value.Linked!=this)value.Linked=this;}}public bool CancellableByPlayer=true;protected StateMachineClient mCurrentStateMachine;
  public bool QueueTest(){return ((IDefinitionRuntime)InteractionDefinition).QueueTest(Actor,Target);}
  public bool Execute(){Actor.CurrentInteraction=this;try{return Run();}finally{Actor.CurrentInteraction=null;Actor.ClearSynchronizationData();}}protected virtual bool Run(){return false;}public bool SafeToSync(){return true;}
  public bool StartSync(bool master,bool ignore,object callback,float minutes,bool test){Engine.SocialTests|=test;if(master){Engine.MasterRoleReady=Actor.SynchronizationTarget==Target&&Actor.SynchronizationLevel==Sim.SyncLevel.Started&&Actor.SynchronizationRole==Sim.SyncRole.Initiator;if(!Engine.MasterRoleReady)throw new Exception("native initiator role was not published before StartSync");}Actor.SynchronizationTarget=Target;Actor.SynchronizationLevel=Sim.SyncLevel.Started;Actor.SynchronizationRole=master?Sim.SyncRole.Initiator:Sim.SyncRole.Receiver;return true;}
  public void AcquireStateMachine(string graph){Engine.NativeAcquire=true;mCurrentStateMachine=StateMachineClient.Acquire(Actor,graph);}public StateMachineClient TestAcquire(string graph){AcquireStateMachine(graph);return mCurrentStateMachine;}
  public void StandardEntry(){Actor.Entries++;}public void StandardExit(){Actor.Exits++;}public void BeginCommodityUpdates(){}public void EndCommodityUpdates(bool success){}
  public bool DoLoop(ExitReason r){for(int i=0;i<2000;i++){if(Actor.HasExitReason(r)||!Elanvr.OpenForBusiness.Bootstrap.Ready||Elanvr.OpenForBusiness.Bootstrap.Generation!=1)return true;Thread.Sleep(1);}throw new Exception("clerk never released");}
  public void CopyExitReasonToLinkedInteraction(){if(Linked!=null)Linked.Actor.AddExitReason(Actor.ExitReason);}
  public void FinishLinkedInteraction(bool master){if(master)Actor.AddExitReason(ExitReason.Finished);if(Linked!=null)Linked.Actor.AddExitReason(Actor.ExitReason);}
  public bool WaitForSyncComplete(){return WaitForSyncComplete(10f);}public bool WaitForSyncComplete(float timeout){Actor.SynchronizationLevel=Sim.SyncLevel.Completed;if(Linked==null)return true;for(int i=0;i<2000;i++){if(Target.SynchronizationLevel==Sim.SyncLevel.Completed)return true;Thread.Sleep(1);}return false;}
 }
}
namespace Sims3.Gameplay.Objects.Register
{
 public class ShoppingRegister
 {
  public class BuyWithRegister:Sims3.Gameplay.Socializing.SocialInteraction
  {
   public class DefinitionBase<T>:InteractionDefinition<Sim,Sim,T> where T:InteractionInstance,new(){}
   public bool IsMaster=true;protected BusinessRegister mRegister;
   protected virtual bool TryGetRegister(Sim tender){return false;}
   protected virtual bool RouteCustomerToRegister(){return Engine.Route;}
   protected virtual bool RouteMerchantToRegister(){Engine.MerchantRoutes++;return mRegister!=null&&Engine.ClerkRoute;}
   public virtual void PostAnimation(){}
  }
 }
}
namespace Sims3.Gameplay.Socializing{public interface IPreventSocialization{bool SocializationAllowed(Sim a,Sim b);string GreyedOutTooltipText(Sim a,Sim b);}public class SocialInteraction:InteractionInstance{}}

namespace Sims3.Gameplay.Core{public static class RandomUtil{public static int GetInt(int min,int max){return Engine.Draw;}}}

namespace Elanvr.OpenForBusiness{public sealed class WorkRegister:Sims3.Gameplay.Interactions.InteractionInstance{}}
