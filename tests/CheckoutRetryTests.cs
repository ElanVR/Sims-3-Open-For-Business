// Exercise the production Run wrapper after interrupted synchronization.
// Native routing/animation calls are simulated; this does not run TS3.
using System;using System.Collections.Generic;
using Elanvr.OpenForBusiness;using Sims3.Gameplay.Interactions;using Sims3.Gameplay.Actors;
class CheckoutRetryTests
{
 static int checks;static void Check(bool v,string message){if(!v)throw new Exception(message);checks++;}
 static Checkout New(){Bootstrap.Ready=true;var c=new Checkout();c.Actor=new Sim(1);c.Target=new Sim(2);c.InteractionDefinition=new Definition{Generation=Bootstrap.Generation,Visit=new VisitData{SimId=1,CashierSimId=2,RegisterId=3,Pending=true}};return c;}
 static void Main(){
  Checkout c=New();var linked=new Checkout{IsMaster=false,Actor=c.Target,Target=c.Actor,InteractionDefinition=c.InteractionDefinition};linked.LinkedInteractionInstance=c;c.Target.InteractionQueue.InteractionList.Add(linked);
  var unrelated=new Checkout{IsMaster=false,Actor=c.Target,Target=c.Actor,InteractionDefinition=new Definition{Visit=new VisitData()}};c.Target.InteractionQueue.InteractionList.Add(unrelated);
  c.Actor.SynchronizationTarget=c.Target;c.Actor.SynchronizationLevel=Sim.SyncLevel.Routed;c.Actor.SynchronizationSleeping=true;
  Check(!c.Execute(),"failed synchronized attempt returns failure");Check(c.Actor.SynchronizationTarget==null&&!c.Actor.SynchronizationSleeping,"failed attempt releases its own native synchronization");
  Check(c.LinkedInteractionInstance==null&&linked.LinkedInteractionInstance==null,"both native link pointers released");
  Check(c.Target.InteractionQueue.Canceled.Count==1&&c.Target.InteractionQueue.Canceled[0]==linked,"only failed visit cashier interaction canceled");
  Check(!c.CurrentVisit.Pending&&c.CurrentVisit.NativeAction==null&&c.CurrentVisit.CashierSimId==0&&c.CurrentVisit.RegisterId==0,"failed reservation released");Check(CustomerBasket.Recoveries==1,"unpaid bag recovery deferred");
  VisitData visit=c.CurrentVisit;visit.CashierSimId=2;visit.RegisterId=3;visit.Pending=true;
  var retry=new Checkout{Actor=c.Actor,Target=c.Target,InteractionDefinition=c.InteractionDefinition,Success=true};Check(retry.Execute()&&visit.Completed,"same unpaid visit accepts fresh successful retry");Check(CustomerBasket.Recoveries==1,"completed retry does not recreate removed bag");
  c=New();var other=new Sim(5);c.Actor.SynchronizationTarget=other;Check(!c.Execute()&&c.Actor.SynchronizationTarget==other,"cleanup preserves synchronization owned by another pair");
  c=New();c.Throw=true;bool failed=false;try{c.Execute();}catch(InvalidOperationException){failed=true;}Check(!failed&&!c.CurrentVisit.Pending&&Bootstrap.Errors==1,"exception rolls back reservation and is reported");
  Console.WriteLine(checks+" checkout retry assertions passed (production Run; native queue and sync simulated)");
 }
}
namespace Elanvr.OpenForBusiness
{
 public enum VisitPhase{Waiting,Served}
 public class VisitData{public ulong SimId,CashierSimId,RegisterId;public bool Pending,Completed;public object NativeAction;public double NextAction;public VisitPhase Phase;}
 public static class Bootstrap{public static bool Ready=true;public static int Generation,Errors;public static double Now;public static void Error(string s,Exception e){Errors++;}}
 public static class CustomerBasket{public static int Recoveries;public static void DeferCarryRecovery(VisitData v){Recoveries++;}}
 public static class Market{public static bool CanCheckout(VisitData v){return v!=null&&!v.Completed;}}
 public class Definition{public VisitData Visit;public int Generation;}
 public partial class Checkout:InteractionInstance
 {
  public bool IsMaster=true,Success,Throw;public Sim Actor,Target;public Definition InteractionDefinition;public VisitData CurrentVisit{get{return InteractionDefinition.Visit;}}
  public bool Execute(){return Run();}
  bool RunAuthorizedCheckout(){if(Throw)throw new InvalidOperationException();if(Success)CurrentVisit.Completed=true;return Success;}
 }
}
namespace Sims3.Gameplay.Actors
{
 public class Description{public ulong SimDescriptionId;}
 public class Sim
 {
  public enum SyncLevel{NotStarted,Routed,Completed}public bool SynchronizationSleeping;public Sim SynchronizationTarget;public SyncLevel SynchronizationLevel;public Description SimDescription;public Queue InteractionQueue=new Queue();
  public Sim(ulong id){SimDescription=new Description{SimDescriptionId=id};}
  public void ClearSynchronizationData(){SynchronizationTarget=null;SynchronizationLevel=SyncLevel.Completed;SynchronizationSleeping=false;}
 }
 public class Queue{public List<InteractionInstance>InteractionList=new List<InteractionInstance>(),Canceled=new List<InteractionInstance>();public void CancelInteraction(InteractionInstance i,bool immediate){Canceled.Add(i);}}
}
namespace Sims3.Gameplay.Interactions
{
 public class InteractionInstance
 {
  private InteractionInstance mLinked;public InteractionInstance LinkedInteractionInstance{get{return mLinked;}set{if(value!=null)value.mLinked=this;else if(mLinked!=null)mLinked.mLinked=null;mLinked=value;}}
 }
 public class ResetException:Exception{}
}
