using System;
using System.Collections.Generic;
using Elanvr.OpenForBusiness;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.Interactions;
using Sims3.Gameplay.Interfaces;
using Sims3.Gameplay.Routing;
using Sims3.Gameplay.ObjectComponents;
using Sims3.Gameplay.Objects.ElanvrBusiness;
using Sims3.SimIFace;
class EmployeeYieldTests0315
{
 static int checks;static Sim worker,customer;static BusinessData business;
 static void Check(bool value,string why){if(!value)throw new Exception(why);checks++;}
 static void Setup(){EmployeeRouting.Stop();Bootstrap.Ready=true;Bootstrap.Generation++;Bootstrap.Now=0;ModRemoval.InProgress=false;worker=new Sim();customer=new Sim{LotCurrent=worker.LotCurrent};business=new BusinessData();Registry.Business=business;SalonService.Reserved=false;RestaurantFlow.Assigned=true;}
 static T Duty<T>()where T:InteractionInstance,new(){T duty=new T();duty.Actor=worker;duty.Target=new SalonChair{LotCurrent=worker.LotCurrent};duty.InteractionDefinition=new DutyFactory<T>();worker.CurrentInteraction=duty;worker.InteractionQueue.InteractionList.Add(duty);return duty;}
 static bool Push(){return RoutingComponent.PushSimsStatic(customer,new List<Sim>{worker},1.25f,2.5f,false,false,new InteractionPriority(InteractionPriorityLevel.Zero),true);}
 static void FinishPush(InteractionInstance duty){worker.InteractionQueue.InteractionList.Clear();worker.CurrentInteraction=null;worker.Exit=ExitReason.None;}
 static void Main()
 {
  Setup();var host=Duty<RestaurantHostDuty>();Check(Push(),"native Zero-priority chair push accepted despite CriticalNPCBehavior host duty");Check(!worker.HasExitReason(ExitReason.StageComplete),"permission alone does not abort duty before native movement queues");EmployeeDuty.CancelDistractions(worker);Check(EmployeeRouting.Pending(worker),"worker distraction filter preserves actual native BePushed");host.Poll();Check(worker.HasExitReason(ExitReason.StageComplete)&&host.Released&&!host.Ready,"idle releases station normally for native push");EmployeeRouting.Maintain();Check(worker.InteractionQueue.InteractionList.Count==2,"return cannot overtake pending native push");FinishPush(host);EmployeeRouting.Maintain();Check(worker.InteractionQueue.InteractionList.Count==1&&worker.InteractionQueue.InteractionList[0]is RestaurantHostDuty,"station returns after movement queue fully releases");EmployeeRouting.Maintain();Check(worker.InteractionQueue.InteractionList.Count==1,"return idempotent");
  Setup();var chef=Duty<RestaurantChefDuty>();Check(Push(),"idle chef cooperates with native push");chef.Poll();Check(chef.Released&&!chef.Ready,"chef releases idle without cooking/payment changes");
  Setup();var cashier=Duty<WorkRegister>();cashier.Register=new BusinessRegister();Check(Push(),"idle cashier yields to low-priority movement");cashier.Poll();Check(!cashier.Ready&&worker.HasExitReason(ExitReason.StageComplete),"cashier idle finishes for movement");
  Setup();cashier=Duty<WorkRegister>();cashier.Register=new BusinessRegister();business.CheckoutReserved=true;Check(!Push(),"reserved checkout refuses displacement");Check(!EmployeeRouting.Pending(worker),"protected transaction receives no move");
  Setup();var stylist=Duty<SalonWork>();Check(Push(),"idle stylist accepts native move");stylist.Poll();Check(stylist.mYielded&&!stylist.mReady,"stylist retains work intent during movement handoff");
  Setup();stylist=Duty<SalonWork>();SalonService.Reserved=true;Check(!Push(),"reserved salon pair cannot be displaced");
  Setup();stylist=Duty<SalonWork>();((SalonChair)stylist.Target).InUse=true;Check(!Push(),"occupied salon chair protects active service");
  Setup();var escort=Duty<RestaurantNativeAction>();escort.Data.Task=RestaurantTask.Host;escort.Data.Party=new RestaurantParty{ReceptionFlow=true,EscortArrived=true,ReceptionComplete=true};Check(Push(),"arrived escort accepts footprint push");Check(RestaurantReception.Escort(worker,escort.Data.Party,delegate{return true;}),"escort ends after actual arrival when chair needs its space, before all diners seated");Check(!escort.Data.Party.AllSeated,"host movement does not falsely mark customers seated");
  foreach(RestaurantTask task in new[]{RestaurantTask.Seat,RestaurantTask.Cook,RestaurantTask.Serve,RestaurantTask.Eat}){Setup();escort=Duty<RestaurantNativeAction>();escort.Data.Task=task;escort.Data.Party=new RestaurantParty{ReceptionFlow=true,EscortArrived=true};Check(!Push(),"protected restaurant phase refuses push: "+task);}
  Setup();escort=Duty<RestaurantNativeAction>();escort.Data.Task=RestaurantTask.Host;escort.Data.Party=new RestaurantParty{ReceptionFlow=true,EscortArrived=false};Check(!Push(),"escort cannot skip route arrival");
  Setup();host=Duty<RestaurantHostDuty>();host.Ready=false;Check(!Push(),"station not ready cannot yield through idle permission");
  Setup();host=Duty<RestaurantHostDuty>();worker.IsRouting=true;Check(Push()&&worker.SimRoutingComponent.MidRouteRequests==1,"moving worker uses native mid-route push instead of cancelling task");
  Setup();host=Duty<RestaurantHostDuty>();worker.SimRoutingComponent.CanBePushed=false;Check(!Push(),"native push immunity remains authoritative");
  Setup();host=Duty<RestaurantHostDuty>();Check(host.CanBePushedCancel(worker)==BePushedCanCancelResult.Disallow,"self push refused");customer.LotCurrent=new Sims3.Gameplay.Core.Lot();Check(host.CanBePushedCancel(customer)==BePushedCanCancelResult.Disallow,"foreign lot push refused");
  Setup();host=Duty<RestaurantHostDuty>();Check(host.CanBePushedCancel(null)==BePushedCanCancelResult.Allow,"engine-owned footprint clearing may have no pusher");FinishPush(host);EmployeeRouting.Maintain();Check(worker.InteractionQueue.InteractionList.Count==0,"failed native insertion cannot create a return task");
  foreach(string stop in new[]{"player_order","current_action","cancel","script_cancel","closed","reassigned","generation","timeout","removal","destroyed","shutdown","cancelled_original","stopped"}){
   Setup();host=Duty<RestaurantHostDuty>();Check(Push(),"return setup "+stop);host.Poll();FinishPush(host);
   if(stop=="player_order")worker.InteractionQueue.InteractionList.Add(new InteractionInstance());else if(stop=="current_action")worker.CurrentInteraction=new InteractionInstance();else if(stop=="cancel")worker.Exit=ExitReason.UserCanceled;else if(stop=="script_cancel")worker.Exit=ExitReason.CanceledByScript;else if(stop=="closed"||stop=="reassigned")host.Working=false;else if(stop=="generation")Bootstrap.Generation++;else if(stop=="timeout")Bootstrap.Now=16;else if(stop=="removal")ModRemoval.InProgress=true;else if(stop=="destroyed")worker.HasBeenDestroyed=true;else if(stop=="shutdown")Bootstrap.Ready=false;else if(stop=="cancelled_original"){host.Cancelled=true;host.CancelledReason=ExitReason.UserCanceled;}else EmployeeRouting.Stop();
   EmployeeRouting.Maintain();Check(worker.InteractionQueue.InteractionList.Count==(stop=="player_order"?1:0),"return respects "+stop);
  }
  Setup();worker.InteractionQueue.InteractionList.Add(new Sims3.Gameplay.Core.Terrain.RouteAway{Autonomous=true,Priority=new InteractionPriority(InteractionPriorityLevel.Zero)});worker.InteractionQueue.InteractionList.Add(new SimRoutingComponent.BePushed{Autonomous=false,Priority=new InteractionPriority(InteractionPriorityLevel.Zero)});worker.InteractionQueue.InteractionList.Add(new Native.OrdinaryAction{Autonomous=true,Priority=new InteractionPriority(InteractionPriorityLevel.Autonomous)});EmployeeDuty.CancelDistractions(worker);Check(worker.InteractionQueue.InteractionList.Count==2&&worker.InteractionQueue.Cancelled.Count==1,"typed exemption preserves native movement while still cancelling distractions");
  EmployeeRouting.Permit(null,null,null,false,null);EmployeeRouting.Pending(null);EmployeeRouting.YieldIdle(null,null);EmployeeRouting.Stop();
  Console.WriteLine(checks+" employee yield checks passed (production controllers and native push dispatcher; simulated route execution)");
 }
}
namespace Sims3.SimIFace{
 [AttributeUsage(AttributeTargets.All)]public class PersistableAttribute:Attribute{public PersistableAttribute(){}public PersistableAttribute(bool value){}}
 [Flags]public enum ExitReason{None=0,StageComplete=1,UserCanceled=2,CanceledByScript=4,InterruptionRequested=8,Canceled=16,TimedOut=32,HigherPriorityNext=64,Default=255,Finished=128}
 public class StateMachineClient{}public class LoopData{}public struct DateAndTime{}public enum TimeUnit{Minutes}
 public static class Simulator{public static void Sleep(uint n){Elanvr.OpenForBusiness.Bootstrap.Now+=.1;}}
}
namespace Sims3.Gameplay{public static class SimClock{public static DateAndTime CurrentTime(){return new DateAndTime();}public static float ConvertFromTicks(uint n,TimeUnit u){return .1f;}public static float ElapsedTime(TimeUnit u,DateAndTime d){return .1f;}}}
namespace Sims3.Gameplay.Interfaces{public enum BePushedCanCancelResult{Disallow,AllowForHigherPriority,Allow}public interface IBePushedCanCancel{BePushedCanCancelResult CanBePushedCancel(Sim pusher);}}
namespace Sims3.Gameplay.Interactions{
 public enum InteractionPriorityLevel{Zero,Autonomous,UserDirected,CriticalNPCBehavior}public class InteractionPriority{public InteractionPriorityLevel Level;public InteractionPriority(InteractionPriorityLevel l){Level=l;}}
 public class InteractionInstance{public Sim Actor;public Sims3.Gameplay.Abstracts.GameObject Target;public bool Autonomous,Cancelled,CancellableByPlayer=true;public ExitReason CancelledReason;public InteractionPriority Priority=new InteractionPriority(InteractionPriorityLevel.CriticalNPCBehavior);public InteractionDefinition InteractionDefinition=new InteractionDefinition();public Sim InstanceActor{get{return Actor;}}public InteractionPriority GetPriority(){return Priority;}}
 public class InteractionDefinition{public virtual InteractionInstance CreateInstance(Sims3.Gameplay.Abstracts.GameObject target,Sim actor,InteractionPriority priority,bool auto,bool cancel){return new InteractionInstance{Actor=actor,Target=target,Priority=priority};}}
 public class DutyFactory<T>:InteractionDefinition where T:InteractionInstance,new(){public override InteractionInstance CreateInstance(Sims3.Gameplay.Abstracts.GameObject target,Sim actor,InteractionPriority priority,bool auto,bool cancel){return new T{Actor=actor,Target=target,Priority=priority,InteractionDefinition=this};}}
 public class InteractionQueue{public List<InteractionInstance> InteractionList=new List<InteractionInstance>(),Cancelled=new List<InteractionInstance>();public InteractionInstance TransitionInteraction;public bool HasInteractionOfType(object def){return InteractionList.Exists(delegate(InteractionInstance i){return i is SimRoutingComponent.BePushed;});}public bool Add(InteractionInstance action){InteractionList.Add(action);return true;}public bool AddNext(InteractionInstance action){InteractionList.Add(action);return true;}public bool AddNextIfPossible(InteractionInstance action){return AddNext(action);}public void CancelInteraction(InteractionInstance action,bool force){Cancelled.Add(action);InteractionList.Remove(action);}}
}
namespace Sims3.Gameplay.Actors{
 public class Description{public ulong SimDescriptionId=123;public bool ToddlerOrAbove=true;}
 public class Autonomy{public bool AllowedToRunMetaAutonomy;public void IncrementAutonomyDisabled(){}public void DecrementAutonomyDisabled(){}}
 public class Motives{public float GetValue(Sims3.Gameplay.Autonomy.CommodityKind k){return 0;}}
 public class Sim:Sims3.Gameplay.Abstracts.GameObject{public Sim(){LotCurrent=new Sims3.Gameplay.Core.Lot();}public object Conversation;public bool IsRouting,HasBeenDestroyed;public Description SimDescription=new Description();public Autonomy Autonomy=new Autonomy();public Motives Motives=new Motives();public InteractionInstance CurrentInteraction;public InteractionQueue InteractionQueue=new InteractionQueue();public SimRoutingComponent SimRoutingComponent=new SimRoutingComponent();public ExitReason Exit;public bool HasExitReason(ExitReason e){return (Exit&e)!=0;}public void AddExitReason(ExitReason e){Exit|=e;}public bool RouteToObjectRadius(object o,float r){return true;}public bool WaitForExitReason(float t,ExitReason e){return true;}public void LoopIdle(){}}
}
namespace Sims3.Gameplay.Routing{public class SimRoutingComponent{public bool CanBePushed=true,IsInvolvedInPush;public int MidRouteRequests;public static float TotalSimMinutesToWaitForSimsToBePushed=10;public bool RequestMidRoutePush(Sim s,float min,float max){MidRouteRequests++;return true;}public class BePushed:InteractionInstance{public static Factory Singleton=new Factory();public bool Hidden;public float PushAwayDistanceMin,PushAwayDistanceMax;public Sim Pusher;public class Factory{public InteractionInstance CreateInstance(Sim a,Sim b,InteractionPriority p,bool auto,bool cancel){return new BePushed{Actor=a,Priority=p};}}}}}
namespace Sims3.Gameplay.Socializing{public class SocialInteraction:InteractionInstance{}}
namespace Sims3.Gameplay.Core{public class Terrain{public class RouteAway:InteractionInstance{}}public class Lot{public List<Sim> GetSims(){return new List<Sim>();}}}
namespace Sims3.Gameplay.Autonomy{public enum CommodityKind{Energy,Hunger,Bladder,Hygiene}}
namespace Sims3.Gameplay.Objects.ElanvrBusiness{public class SalonChair:Sims3.Gameplay.Abstracts.GameObject{}public class BusinessRegister{public bool HasBeenDestroyed;}}
namespace Elanvr.OpenForBusiness{
 public class BusinessData{public bool Open=true,Assigned=true,CheckoutReserved;}
 public class BusinessSession{public bool CheckoutReserved(ulong id){return Registry.Business.CheckoutReserved;}}
 public static class Registry{public static BusinessData Business;public static BusinessData At(object lot){return Business;}}
 public static class Market{public static BusinessSession Session(BusinessData b,bool create){return new BusinessSession();}}
 public static class Bootstrap{public static bool Ready;public static int Generation;public static double Now;public static void Trace(string s){}}
 public static class ModRemoval{public static bool InProgress;}
 public static class SalonService{public static bool Reserved;public static bool ReservedWorker(ulong id){return Reserved;}}
 public class SalonCycle{public Sim Stylist;public int Generation;public bool Released;}
 public enum RestaurantTask{Host,Seat,Cook,Serve,Eat}
 public class RestaurantParty{public bool ReceptionFlow,EscortArrived,EscortFailed,EscortStarted,ReceptionComplete,AllSeated;public BusinessData Business=new BusinessData();public object Table;}
 public class ActionData{public RestaurantTask Task;public RestaurantParty Party;}
 public enum StaffJob{Host}
 public static class RestaurantFlow{public static bool Assigned;public static bool AssignedTo(BusinessData b,ulong id,StaffJob job){return Assigned;}}
 public static class RestaurantService{public static bool Handles(RestaurantParty p){return false;}}
 public class RestaurantScene:IDisposable{public RestaurantScene(Sim s,RestaurantParty p,RestaurantReception.Validator v){}public bool Welcome(){return true;}public void Dispose(){}}
 public static class RestaurantDiagnostics{public static void NativeStep(RestaurantParty p,object d,Sim s,string step){}}
}
namespace Native{public class OrdinaryAction:InteractionInstance{}}

namespace Sims3.Gameplay.Abstracts{public class GameObject{public Sims3.Gameplay.Core.Lot LotCurrent;public bool InUse;public SalonCycle Cycle;}}
