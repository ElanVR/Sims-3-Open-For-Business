// Actual duty/resume/receiver priority and native queue policies; playback is simulated.
using System;using System.Collections.Generic;using Elanvr.OpenForBusiness;using Sims3.Gameplay.Actors;using Sims3.Gameplay.Core;using Sims3.Gameplay.Interactions;using Sims3.SimIFace;
public static class RegisterTurnTests0336
{
 static int checks;static void Check(bool ok,string s){if(!ok)throw new Exception(s);checks++;}
 static WorkRegister Make(bool these){Bootstrap.Ready=true;Registry.Business=new BusinessData();Market.SessionNow=new BusinessSession();Sim sim=new Sim();var reg=new Sims3.Gameplay.Objects.ElanvrBusiness.BusinessRegister();sim.LotCurrent=reg.LotCurrent;WorkRegister work=new WorkRegister{Actor=sim,Target=reg,InteractionDefinition=new WorkRegister.Definition(these),Ready=true};sim.CurrentInteraction=work;sim.InteractionQueue.InteractionList.Add(work);return work;}
 static Checkout Receiver(WorkRegister w){var c=new CheckoutCycle{Cashier=w.Actor,Register=w.Register};Checkout receiver=new Checkout{InteractionDefinition=new Checkout.Definition{Cycle=c},Priority=Checkout.ReceiverPriority(w.Actor)};c.ClerkAction=receiver;return receiver;}
 public static void Main(){
  WorkRegister w=Make(false);w.Step();Check(w.Ready&&w.Actor.Exit==ExitReason.None&&!w.ShouldReenque,"continuous empty register stays staffed");
  Market.SessionNow.Reserved=true;w.Step();Check(w.Actor.Exit==ExitReason.None&&!w.ShouldReenque,"reservation alone cannot finish turn before native receiver exists");
  for(int n=0;n<5;n++){
   Checkout receiver=Receiver(w);w.Actor.InteractionQueue.InteractionList.Add(receiver);w.Actor.InteractionQueue.RemoveLower();Check(!w.Cancelled&&receiver.GetPriority().CompareTo(w.GetPriority())==0,"native priority insertion preserves exact cashier turn");
   w.Step();Check(w.ShouldReenque&&(w.Actor.Exit&ExitReason.Finished)!=0,"valid linked cashier receiver yields current turn");
   w.Actor.InteractionQueue.InteractionList.Remove(w);w.Actor.InteractionQueue.Reenque(w);Check(w.Actor.InteractionQueue.InteractionList.Count==2&&Object.ReferenceEquals(w.Actor.InteractionQueue.InteractionList[1],w),"native queue resumes same original turn behind checkout");
   Check(!w.Ready&&!w.ShouldReenque&&!w.Cancelled,"Resume resets transient readiness without creating new intent");
   w.Actor.InteractionQueue.InteractionList.Remove(receiver);w.Actor.Exit=ExitReason.None;w.Ready=true;
  }
  w.Cancelled=true;w.ShouldReenque=true;w.Actor.InteractionQueue.InteractionList.Clear();w.Actor.InteractionQueue.InteractionList.Add(new Checkout());w.Actor.InteractionQueue.Reenque(w);Check(!w.Actor.InteractionQueue.InteractionList.Contains(w),"manual cancellation never restarts original cashier turn");
  w=Make(true);w.Step();Check((w.Actor.Exit&ExitReason.Finished)!=0&&!w.ShouldReenque,"ring up these customers ends when queue empty");
  w=Make(true);Market.SessionNow.Customers.Add(new VisitData{BasketCount=1,Phase=VisitPhase.WaitingForCheckout});w.Step();Check(w.Actor.Exit==ExitReason.None,"one-shot cashier remains while original queue has customers");
  Market.SessionNow.Customers[0].Completed=true;w.Step();Check((w.Actor.Exit&ExitReason.Finished)!=0,"paid final customer ends one-shot duty");
  w=Make(false);w.Actor.InteractionQueue.InteractionList.Add(new Checkout{Priority=new InteractionPriority(InteractionPriorityLevel.Fire)});w.Actor.InteractionQueue.RemoveLower();Check(w.Cancelled,"native emergency can still interrupt cashier duty");
  w=Make(false);Market.SessionNow.Reserved=true;Checkout foreign=Receiver(w);((Checkout.Definition)foreign.InteractionDefinition).Cycle.Cashier=new Sim();w.Actor.InteractionQueue.InteractionList.Add(foreign);w.Step();Check(!w.ShouldReenque&&w.Actor.Exit==ExitReason.None,"foreign receiver cannot terminate this cashier turn");
  w=Make(false);Registry.Business.Open=false;w.Step();Check((w.Actor.Exit&ExitReason.Finished)!=0&&!w.ShouldReenque,"invalidated business does not resurrect a cashier");
  Console.WriteLine(checks+" production cashier-turn/native queue assertions; routing and animation not executed.");
 }
}
namespace Sims3.SimIFace{[Flags]public enum ExitReason{None=0,Finished=1,Default=2,HigherPriorityNext=4}public class StateMachineClient{}public class LoopData{}}
namespace Sims3.Gameplay.Abstracts{public class GameObject{public Sims3.Gameplay.Core.Lot LotCurrent=new Sims3.Gameplay.Core.Lot();public bool HasBeenDestroyed;}}
namespace Sims3.Gameplay.Core{public class Lot{}}
namespace Sims3.Gameplay.Actors{public class Description{public ulong SimDescriptionId=1;}public class Motives{public float GetValue(Sims3.Gameplay.Autonomy.CommodityKind k){return 0;}}public class Sim{public Description SimDescription=new Description();public Lot LotCurrent;public InteractionInstance CurrentInteraction;public Queue InteractionQueue=new Queue();public ExitReason Exit;public Motives Motives=new Motives();public void AddExitReason(ExitReason r){Exit|=r;}}}
namespace Sims3.Gameplay.Autonomy{public enum CommodityKind{Fun}public class Tradeoff{public bool FunExit;}}
namespace Sims3.Gameplay.Interactions
{
 public enum InteractionPriorityLevel{UserDirected,CriticalNPCBehavior,Fire}public class InteractionPriority:IComparable<InteractionPriority>{public InteractionPriorityLevel Level;public InteractionPriority(InteractionPriorityLevel l){Level=l;}public int CompareTo(InteractionPriority p){return Level.CompareTo(p.Level);}}
 public class InteractionDefinition{}public class InteractionObjectPair{public Sims3.Gameplay.Autonomy.Tradeoff Tradeoff;}
 public class InteractionInstance{public static ulong Next;public ulong Id=++Next,GroupId=++Next;public bool Cancelled,ShouldReenque,MustRun,PartOfGoHereSituation;public InteractionDefinition InteractionDefinition;public InteractionObjectPair InteractionObjectPair=new InteractionObjectPair();public InteractionPriority Priority=new InteractionPriority(InteractionPriorityLevel.UserDirected);public InteractionPriority GetPriority(){return Priority;}public virtual void Resume(){Cancelled=false;}public bool ShouldReplace(InteractionInstance other){return false;}}
 public partial class Queue{private List<InteractionInstance>mInteractionList=new List<InteractionInstance>();public List<InteractionInstance>InteractionList{get{return mInteractionList;}}private Sim mActor;private const float kFunInteractionReturnThreshold=50;private InteractionInstance GetHeadInteraction(){return mInteractionList.Count==0?null:mInteractionList[0];}private int GetInsertionPointAfter(InteractionInstance i){return i==null?0:mInteractionList.IndexOf(i)+1;}private bool InsertInteraction(InteractionInstance i,int index){mInteractionList.Insert(index,i);return true;}public void CancelInteraction(ulong id,ExitReason reason){foreach(InteractionInstance i in mInteractionList)if(i.Id==id)i.Cancelled=true;}public void Reenque(InteractionInstance i){ConsiderReenqueing(i);}public void RemoveLower(){RemoveLowerPriorityInteractions();}}
}
namespace Sims3.Gameplay.Objects.ElanvrBusiness{public class Guid{public ulong Value=9;}public class BusinessRegister:Sims3.Gameplay.Abstracts.GameObject{public Guid ObjectId=new Guid();}}
namespace Elanvr.OpenForBusiness
{
 public enum StaffJob{Cashier}public enum VisitPhase{Browsing,WaitingForCheckout}public class StaffData{public bool Quit,SentHome,OnBreak;public StaffJob Job;}
 public class CustomerBrain{public ulong QueueRegister;}public class VisitData{public bool Completed;public VisitPhase Phase;public int BasketCount;public CustomerBrain Shopping;}
 public class BusinessData{public bool Open=true,StaffOnDuty=true;public StaffData Employee(ulong id){return null;}}
 public class BusinessSession{public bool Reserved;public List<VisitData>Customers=new List<VisitData>();public bool CheckoutReserved(ulong id){return Reserved;}}
 public static class Registry{public static BusinessData Business;public static BusinessData At(Lot l){return Business;}public static bool Owns(Sim s,BusinessData b){return true;}}
 public static class Market{public static BusinessSession SessionNow;public static BusinessSession Session(BusinessData b,bool create){return SessionNow;}public static bool AllowRegisterWork(BusinessData b){return b.Open;}}
 public static class Bootstrap{public static bool Ready=true;public static void Trace(string s){}}
 public static class EmployeeRouting{public static bool YieldIdle(Sim s,InteractionInstance i){return false;}}
 public partial class WorkRegister:InteractionInstance{public Sim Actor;public Sims3.Gameplay.Abstracts.GameObject Target;public bool Ready;public Sims3.Gameplay.Objects.ElanvrBusiness.BusinessRegister Register{get{return Target as Sims3.Gameplay.Objects.ElanvrBusiness.BusinessRegister;}}public class Definition:InteractionDefinition{public bool TheseCustomers;public Definition(bool b){TheseCustomers=b;}}private bool CanYieldRegister(){return !Market.SessionNow.Reserved;}public void Step(){DutyLoop(null,null);}}
 public class CheckoutCycle{public bool Released;public Checkout ClerkAction;public Sim Cashier;public Sims3.Gameplay.Objects.ElanvrBusiness.BusinessRegister Register;}
 public partial class Checkout:InteractionInstance{public class Definition:InteractionDefinition{public CheckoutCycle Cycle;}}
}
