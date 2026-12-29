using System;using System.Collections.Generic;using Elanvr.OpenForBusiness;using Sims3.Gameplay.Actors;using Sims3.Gameplay.Objects.ElanvrBusiness;using Sims3.Gameplay.Interactions;using Sims3.SimIFace;
class CustomerQueueFlowTests{
 static int checks;static void Check(bool value,string why){if(!value)throw new Exception(why);checks++;}
 static VisitData Setup(){Bootstrap.Ready=true;Bootstrap.Generation=1;World.Session=new BusinessSession();World.Positions.Clear();World.Loops=World.Ends=0;World.Route=true;World.OnLoop=World.OnRoute=null;VisitData v=new VisitData{SimId=3,QueueStarted=3,Phase=VisitPhase.WaitingForCheckout,Shopping=new CustomerBrain{QueueRegister=7}};v.Business=new BusinessData();World.Session.Customers.Add(v);World.Actor=new Sim{LotCurrent=World.Session.Lot};World.Target=new BusinessRegister{ObjectId=new ObjectGuid{Value=7},CashierSimId=5};return v;}
 static bool Run(VisitData v){return new WaitForCheckout().RunForTest(World.Actor,World.Target,new WaitForCheckout.Definition(v));}
 static void Main(){
  VisitData v=Setup();VisitData first=new VisitData{SimId=1,QueueStarted=1,Phase=VisitPhase.WaitingForCheckout,Shopping=new CustomerBrain{QueueRegister=7}},second=new VisitData{SimId=2,QueueStarted=2,Phase=VisitPhase.WaitingForCheckout,Shopping=new CustomerBrain{QueueRegister=7}};World.Session.Customers.Add(first);World.Session.Customers.Add(second);
  World.OnLoop=delegate{if(World.Loops==1)first.Completed=true;else v.Pending=true;};Check(Run(v),"waiting ends when payment is dispatched");
  Check(World.Loops==2&&World.Positions.Count==2&&World.Positions[0]==2&&World.Positions[1]==1,"one interaction keeps FIFO place and advances only after front customer completes");Check(World.Ends==1,"continuous waiting balances commodity cleanup");
  v=Setup();World.Route=false;Check(!Run(v)&&v.Shopping.RouteFailures==1&&World.Loops==0,"failed physical route returns for retry instead of fictitious waiting");
  v=Setup();World.OnRoute=delegate{Bootstrap.Generation++;};Check(!Run(v)&&World.Loops==0,"world transition during route cannot start an obsolete wait");
  v=Setup();World.OnLoop=delegate{v.Shopping.Abandoning=true;};Check(Run(v)&&World.Loops==1,"abandonment releases the current wait for the drop interaction");
  v=Setup();World.OnLoop=delegate{World.Target.HasBeenDestroyed=true;};Check(Run(v)&&World.Loops==1,"deleting till releases wait");
  v=Setup();World.OnLoop=delegate{World.Actor.LotCurrent=new object();};Check(Run(v)&&World.Loops==1,"leaving lot releases wait");
  v=Setup();World.OnLoop=delegate{v.Shopping.QueueRegister=8;};Check(Run(v)&&World.Loops==1,"moving to another till releases the old line");
  Check(!new WaitForCheckout().SocializationAllowed(World.Actor,new Sim()),"native ordinary social test rejects distraction while queuing");
  v=Setup();World.OnLoop=delegate{if(World.Loops==3)v.Pending=true;};Check(Run(v)&&World.Loops==3&&World.Positions.Count==1,"unchanged queue does not repeat routing or release autonomy between two-minute waits");
  Console.WriteLine(checks+" physical queue assertions passed (production wait interaction; native planner and simulator yields simulated)");
 }
}
namespace Sims3.SimIFace{public struct ObjectGuid{public ulong Value;}public struct Vector3{}public enum ExitReason{Default}}
namespace Sims3.Gameplay.Interfaces{}
namespace Sims3.Gameplay.Socializing{public interface IPreventSocialization{bool SocializationAllowed(Sim a,Sim b);string GreyedOutTooltipText(Sim a,Sim b);}}
namespace Sims3.Gameplay.Interactions{public class DoesntRequireTuningAttribute:Attribute{}public class InteractionObjectPair{}public delegate string GreyedOutTooltipCallback();public abstract class InteractionDefinition{}public abstract class InteractionDefinition<A,T,I>:InteractionDefinition{protected abstract string GetInteractionName(A actor,T target,InteractionObjectPair pair);protected abstract bool Test(A actor,T target,bool auto,ref GreyedOutTooltipCallback tip);}public abstract class Interaction<A,T>{protected A Actor;protected T Target;protected InteractionDefinition InteractionDefinition;protected abstract bool Run();public bool RunForTest(A a,T t,InteractionDefinition d){Actor=a;Target=t;InteractionDefinition=d;return Run();}protected void StandardEntry(){}protected void StandardExit(){}protected void BeginCommodityUpdates(){}protected void EndCommodityUpdates(bool v){World.Ends++;}protected bool DoTimedLoop(float n,ExitReason r){World.Loops++;if(World.Loops>5)throw new Exception("wait failed to terminate");if(World.OnLoop!=null)World.OnLoop();return true;}}}
namespace Sims3.Gameplay.Actors{public class Sim{public object LotCurrent;public Vector3 Position;}}
namespace Sims3.Gameplay.CAS{public class SimDescription{public Sim CreatedSim;public static SimDescription Find(ulong id){return new SimDescription{CreatedSim=new Sim()};}}}
namespace Sims3.Gameplay.Objects.ElanvrBusiness{public class BusinessRegister{public bool HasBeenDestroyed;public ObjectGuid ObjectId;public ulong CashierSimId;}}
namespace Elanvr.OpenForBusiness{
 public enum VisitPhase{WaitingForCheckout}public class BusinessData{}public class CustomerBrain{public bool Abandoning;public int RouteFailures;public ulong QueueRegister;}
 public class CheckoutCycle{public bool AllowsPartner(Sim a,Sim b){return false;}}
 public class VisitData{public BusinessData Business;public ulong SimId;public double QueueStarted;public bool Pending,Completed;public VisitPhase Phase;public CustomerBrain Shopping;public CheckoutCycle CheckoutCycle;}
 public class BusinessSession{public object Lot=new object();public List<VisitData>Customers=new List<VisitData>();}
 public static class World{public static BusinessSession Session;public static Sim Actor;public static BusinessRegister Target;public static List<int>Positions=new List<int>();public static int Loops,Ends;public static bool Route;public static Action OnLoop,OnRoute;}
 public static class Bootstrap{public static bool Ready;public static int Generation;}
 public static class Market{public static BusinessSession Session(BusinessData b,bool create){return World.Session;}}
 public static class CustomerBasket{public static void EnsureCarry(VisitData v){}}
 public static class CustomerBehaviour{public static CustomerBrain Brain(VisitData v){return v.Shopping;}}
 public static class RegisterRules{public static bool Before(double a,ulong aid,double b,ulong bid){return a<b||a==b&&aid<bid;}}
 public static class RegisterRouting{public static bool RouteQueuedCustomer(Sim sim,BusinessRegister till,int position){World.Positions.Add(position);if(World.OnRoute!=null)World.OnRoute();return World.Route;}public static bool RouteQueuedCustomer(Sim sim,BusinessRegister till,int position,Vector3 cashier){return RouteQueuedCustomer(sim,till,position);}}
}
