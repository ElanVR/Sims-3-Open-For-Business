// Production departure policy, native queue observer and Remove/BeginCheckout.
// Engine queue, routes and settlement are simulated and explicitly separate.
using System;using System.Collections.Generic;using System.Reflection;
using Elanvr.OpenForBusiness;using Sims3.Gameplay.Abstracts;using Sims3.Gameplay.Actors;using Sims3.Gameplay.ActorSystems;using Sims3.Gameplay.Core;using Sims3.Gameplay.Interactions;
public static class CustomerDepartureTests0335
{
 static int checks;static void Check(bool ok,string why){if(!ok)throw new Exception(why);checks++;}
 static VisitData Setup(){Bootstrap.Ready=true;Bootstrap.Generation++;Bootstrap.Tasks.Clear();Bootstrap.Events.Clear();Bootstrap.Now=100;ModRemoval.InProgress=false;Market.VisitNow=new VisitData{Business=new BusinessData{LotId=22},SimId=77,Held=true,BasketCount=2,Receipt=new Receipt(),Phase=VisitPhase.Browsing};Sim sim=new Sim{LotCurrent=new Lot{LotId=22}};sim.SimDescription.SimDescriptionId=77;Market.VisitNow.Sim=sim;Market.SessionNow=new BusinessSession{Business=Market.VisitNow.Business};Market.SessionNow.Customers.Add(Market.VisitNow);sim.Autonomy.SituationComponent.Situations.Add(Market.SessionNow);BusinessUseRules.WatchSim(sim);BusinessUseRules.WatchSim(sim);return Market.VisitNow;}
 static InteractionInstance Action(VisitData v,Type kind,bool auto){var d=new InteractionDefinition{Kind=kind};return d.CreateInstance(new Lot{LotId=99},v.Sim,new InteractionPriority(InteractionPriorityLevel.UserDirected),auto,true);}
 static void Push(VisitData v,InteractionInstance i){v.Sim.InteractionQueue.Add(i);}
 public static void Main()
 {
  VisitData v=Setup();InteractionInstance go=Action(v,typeof(GoHome),false);Push(v,go);
  Check(go.Cancelled&&!v.Sim.InteractionQueue.InteractionList.Contains(go),"scripted UserDirected Autonomous=false GoHome is intercepted");
  Check(v.Departure!=null&&v.Departure.Definition==go.InteractionDefinition&&v.Shopping.WantsToLeave,"original destination and intention retained");
  Check(Bootstrap.Tasks.Count==1&&Market.SessionNow.Starts==0,"no checkout/yield inside synchronous queue callback");
  Bootstrap.Drain();Check(v.Phase==VisitPhase.WaitingForCheckout&&Market.SessionNow.Starts==1&&v.BasketCount==2&&!v.Completed,"ordinary cashier queue entered without discarding or marking paid");
  double started=v.QueueStarted;v.Shopping.QueuePatience=28;Bootstrap.Now=130;Push(v,Action(v,typeof(GoHome),false));Bootstrap.Drain();Check(v.QueueStarted==started&&v.Shopping.QueuePatience==28,"repeated departure cannot reset queue patience");
  Check(v.Sim.InteractionQueue.Cancels==2,"rebind and cancellation callback cannot duplicate interception");
  v.Completed=true;Market.SessionNow.Remove(v,true);Check(v.Departure==null&&v.Sim.InteractionQueue.InteractionList.Exists(delegate(InteractionInstance i){return i is GoHome&&!i.Cancelled;}),"after payment native departure resumes and state is cleared");Check(((InteractionDefinition)go.InteractionDefinition).Factories==2,"fresh native instance created instead of reusing cancelled action");
  Check(Bootstrap.Events.IndexOf("release")<Bootstrap.Events.FindIndex(delegate(string s){return s.StartsWith("CUSTOMER_DEPARTURE_RESUMED");}),"departure resumes after customer hold release");
  v=Setup();Push(v,Action(v,typeof(GoHome),false));var work=Action(v,typeof(Sims3.Gameplay.Careers.WorkInRabbitHole),false);Push(v,work);Bootstrap.Drain();v.Completed=true;Market.SessionNow.Remove(v,true);Check(v.Sim.InteractionQueue.InteractionList.Count==1&&v.Sim.InteractionQueue.InteractionList[0] is Sims3.Gameplay.Careers.WorkInRabbitHole,"work intent supersedes ordinary GoHome, no extra GoHome appended");
  v=Setup();var otherlot=Action(v,typeof(Native.GoHereVisit),true);Push(v,otherlot);Bootstrap.Drain();v.Completed=true;Market.SessionNow.Remove(v,true);Check(v.Sim.InteractionQueue.InteractionList[0] is Native.GoHereVisit,"third-party subclass retains native definition and destination");
  v=Setup();v.Sim.IsSelectable=true;go=Action(v,typeof(GoHome),false);Push(v,go);Check(!go.Cancelled&&v.Departure==null,"player customer orders untouched");
  v=Setup();v.Sim.Household=Sims3.Gameplay.CAS.Household.ActiveHousehold;go=Action(v,typeof(GoHome),false);Push(v,go);Check(!go.Cancelled,"active household remains under player control even if not selectable");
  v=Setup();v.Held=false;go=Action(v,typeof(GoHome),false);Push(v,go);Check(!go.Cancelled,"unrelated visitor not held by business");
  v=Setup();v.BasketCount=0;go=Action(v,typeof(GoHome),false);Push(v,go);Check(!go.Cancelled,"empty-handed customer leaves normally");
  v=Setup();v.Completed=true;go=Action(v,typeof(GoHome),false);Push(v,go);Check(!go.Cancelled,"paid customer leaves normally");
  v=Setup();v.Shopping.Abandoning=true;go=Action(v,typeof(GoHome),false);Push(v,go);Check(!go.Cancelled,"original impatience abandonment is not blocked");
  v=Setup();go=Action(v,typeof(GoToLot),true);go.Target=v.Sim.LotCurrent;Push(v,go);Check(!go.Cancelled,"same-lot routing remains permitted");
  v=Setup();go=Action(v,typeof(GoHome),false);go.CancellableByPlayer=false;Push(v,go);Check(!go.Cancelled,"noncancellable forced action respected");
  v=Setup();v.Sim.BuffManager.OnFire=true;go=Action(v,typeof(GoHome),false);Push(v,go);Check(!go.Cancelled,"burning Sim can leave immediately");
  v=Setup();Push(v,Action(v,typeof(Native.ReactToFire),true));go=Action(v,typeof(GoHome),false);Push(v,go);Check(!go.Cancelled,"emergency already queued remains executable");
  v=Setup();go=Action(v,typeof(Native.ReadBook),false);Push(v,go);Check(!go.Cancelled,"departure policy does not reinterpret ordinary interactions");
  v=Setup();go=new OwnAction{Target=new Lot{LotId=99},InteractionDefinition=new InteractionDefinition()};Push(v,go);Check(!go.Cancelled,"owned checkout and business actions exempt");
  v=Setup();Push(v,Action(v,typeof(GoHome),false));Bootstrap.Generation++;Bootstrap.Drain();Check(v.Phase==VisitPhase.Browsing&&Market.SessionNow.Starts==0,"old-world deferred task cannot start payment");
  v=Setup();Push(v,Action(v,typeof(GoHome),false));v.Receipt=new Receipt();Bootstrap.Drain();Check(Market.SessionNow.Starts==0&&!CustomerDeparture.Resume(v,true),"replaced receipt cannot resume stale request or pay another basket");
  v=Setup();Push(v,Action(v,typeof(GoHome),false));v.Sim.LotCurrent=new Lot{LotId=88};Bootstrap.Drain();Check(Market.SessionNow.Starts==0&&!CustomerDeparture.Resume(v,true),"off-lot customer is never teleported or charged");
  v=Setup();go=Action(v,typeof(GoHome),false);Push(v,go);Market.SessionNow.Remove(v,true);Bootstrap.Drain();Check(v.Departure==null&&Market.SessionNow.Starts==0&&go.InteractionDefinition.Factories==1,"unsettled cleanup cannot resume preserved goal or revive removed visit");
  v=Setup();bool once=true;VisitData capture=v;v.Sim.InteractionQueue.AfterCancel=delegate{if(once){once=false;capture.Sim.InteractionQueue.Add(Action(capture,typeof(GoHome),false));}};Push(v,Action(v,typeof(GoHome),false));Bootstrap.Drain();Check(v.Sim.InteractionQueue.Cancels==2&&v.Phase==VisitPhase.WaitingForCheckout&&Bootstrap.Tasks.Count==0,"reentrant native failure callback safely intercepted without infinite recursion");
  v=Setup();Push(v,Action(v,typeof(GoHome),false));v.Sim.BuffManager.OnFire=true;Bootstrap.Drain();Check(Market.SessionNow.Starts==0,"emergency appearing after deferral prevents checkout");
  v=Setup();Push(v,Action(v,typeof(GoHome),false));Bootstrap.Drain();v.Completed=true;ModRemoval.InProgress=true;Market.SessionNow.Remove(v,false);Check(v.Departure==null&&v.Sim.InteractionQueue.InteractionList.Count==0,"mod removal never resumes native travel");
  Console.WriteLine(checks+" production departure/queue/lifecycle assertions; native routing, transaction and binary-save APIs simulated.");
 }
 public class OwnAction:InteractionInstance{}
}
namespace Elanvr.OpenForBusiness
{
 public enum VisitPhase{Arriving,Browsing,WaitingForCheckout,Served,Leaving}public class Receipt{public bool Completed;}public class BusinessData{public ulong LotId;}
 public class CustomerBrain{public bool WantsToLeave,NeedsHelp,Abandoning;public int Interest,QueuePatience,QueueStage;public double QueueNext;}
 public class VisitData{public bool FromOutside;public Sim Sim;public BusinessData Business;public ulong SimId;public bool Held,Pending,WasGreeted,OriginalMeta;public int BasketCount;public Receipt Receipt;public bool Completed{get{return Receipt.Completed;}set{Receipt.Completed=value;}}public CustomerDepartureRequest Departure;public VisitPhase Phase;public CustomerBrain Shopping=new CustomerBrain();public double QueueStarted,NextAction;public object DiningParty;public InteractionInstance NativeAction;public object Stock;public List<object>Basket=new List<object>();}
 public static class Bootstrap{public static bool Ready;public static int Generation;public static double Now;public static Queue<Action>Tasks=new Queue<Action>();public static List<string>Events=new List<string>();public static void Defer(Action a){Tasks.Enqueue(a);}public static void Drain(){int n=0;while(Tasks.Count>0){if(++n>20)throw new Exception("Unbounded callback retry");Tasks.Dequeue()();}}public static void Trace(string s){Events.Add(s);}public static void Error(string s,Exception e){throw new Exception(s,e);}}
 public static class ModRemoval{public static bool InProgress;}
 public static class Market{public static VisitData VisitNow;public static BusinessSession SessionNow;public static VisitData Visit(Sim s){return s==VisitNow.Sim&&SessionNow.Customers.Contains(VisitNow)?VisitNow:null;}public static VisitData Visit(Sim s,BusinessData b){return b==VisitNow.Business?Visit(s):null;}public static BusinessSession Session(BusinessData b,bool create){return b==SessionNow.Business?SessionNow:null;}public static void ReturnBasket(VisitData v){Bootstrap.Events.Add("return");}}
 public static class CustomerBehaviour{public static CustomerBrain Brain(VisitData v){return v.Shopping;}public static void QueuePosition(BusinessSession s,VisitData v){s.Starts++;}}
 public static class CustomerDuty{public static void Release(VisitData v){Bootstrap.Events.Add("release");}}
 public static class VisitLifecycle{public static bool OtherBusiness(BusinessSession s,Sim sim){return false;}}
 public static class RestaurantFlow{public static void RemoveMember(BusinessSession s,VisitData v){}}
 public static class CustomerBasket{public static void RemoveCarry(VisitData v){Bootstrap.Events.Add("removeCarry");}}
 public static class RetailConsideration{public static void Forget(VisitData v){}}public static class TicketBrowsing{public static void Forget(VisitData v){}}
 public static class CustomerIndicators{public static void Hide(VisitData v){}}
 public partial class BusinessSession{public BusinessData Business;public bool SituationExited;public List<VisitData>Customers=new List<VisitData>();public Lot Lot{get{return VisitNowLot;}}public Lot VisitNowLot=new Lot();public int Starts,Tries;private static void CancelOurInteractions(Sim s){}public void TryCheckout(VisitData v){Tries++;}}
 public static partial class BusinessUseRules{private static bool Cancel(Sim sim,InteractionInstance action){return false;}}
}
