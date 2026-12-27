using System;
using System.Collections.Generic;
using Elanvr.OpenForBusiness;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.Autonomy;
using Sims3.Gameplay.Core;
using Sims3.Gameplay.Interactions;
using Sims3.Gameplay.Objects.ElanvrBusiness;
class TicketFlow0312Tests
{
 static int checks;
 static void Check(bool value,string why){if(!value)throw new Exception(why);checks++;}
 static BusinessSession Setup(){Bootstrap.Ready=true;Bootstrap.Generation++;Bootstrap.Now=0;Registry.Owner=new Wallet();Registry.Business=new BusinessData();Registry.LotValue=new Lot();Market.Current=new BusinessSession{Business=Registry.Business,Lot=Registry.LotValue};return Market.Current;}
 static Sim Guest(BusinessSession s){Sim sim=new Sim();sim.LotCurrent=s.Lot;s.Lot.Sims.Add(sim);return sim;}
 static TicketMachine Machine(BusinessSession s){var m=new TicketMachine{Enabled=true,LotCurrent=s.Lot};s.Lot.Machines.Add(m);return m;}
 static VisitData Found(BusinessSession s,Sim sim){TicketVisitors.Observe(s);return Market.Visit(sim,s.Business);}
 static bool Run(Sim sim,TicketUse action){sim.CurrentInteraction=action;bool result=action.Execute();sim.InteractionQueue.InteractionList.Remove(action);sim.CurrentInteraction=null;return result;}
 static void Main(){
  var s=Setup();var sim=Guest(s);var m=Machine(s);s.Business.AdmissionEnabled=false;TicketVisitors.Observe(s);Check(s.Customers.Count==0,"powered-off machine never captures visitors");s.Business.AdmissionEnabled=true;
  VisitData v=Found(s,sim);Check(v!=null&&s.Customers.Count==1,"independent on-lot guest becomes an admission customer");TicketVisitors.Observe(s);Check(s.Customers.Count==1,"same physical visitor admitted once");
  Check(!TicketAdmission.Tick(s,v,0)&&v.AdmissionPending&&sim.InteractionQueue.InteractionList.Count==1,"first ticket tick queues entry instead of permitting free use");TicketUse use=v.AdmissionAction;TicketAdmission.Tick(s,v,1);Check(v.AdmissionAction==use&&sim.InteractionQueue.InteractionList.Count==1,"pending ticket has a single queue owner");
  Check(Run(sim,use),"queued admission can route, decide, print and commit");Check(sim.Routes==2&&sim.FirstRouteBeforeDecision,"browse approaches machine before the interest meter, then routes to printing slot");Check(v.AdmissionTicket==m.ObjectId.Value&&v.AdmissionAccepted&&sim.Household.Funds==990&&s.Business.Revenue==10,"animation completion charges one full hour");Check(m.AvailableTo(null)&&!v.AdmissionPending,"printing releases reservation and pending state");
  double paid=v.AdmissionPaidUntil;Check(TicketAdmission.Tick(s,v,paid-0.01)&&s.Business.Revenue==10,"no fractional charges before first hour expires");sim.IsSelectable=true;s.Business.AdmissionHourly=99;Check(TicketAdmission.Tick(s,v,paid)&&s.Business.Revenue==20&&v.AdmissionRate==10,"renewal retains the accepted quote after tariff change");TicketAdmission.Tick(s,v,paid);Check(s.Business.Revenue==20,"same renewal tick is idempotent");
  s.Business.AdmissionEnabled=false;Check(TicketAdmission.Tick(s,v,v.AdmissionPaidUntil-1)&&v.AdmissionTicket!=0,"off retains already paid period");TicketAdmission.Tick(s,v,v.AdmissionPaidUntil);Check(v.AdmissionTicket==0&&s.Business.Revenue==20,"off stops renewal at paid boundary");
  s=Setup();m=Machine(s);sim=Guest(s);sim.CurrentInteraction=new Sims3.Gameplay.NativeActions.Chat{Autonomous=true};sim.InteractionQueue.Add(sim.CurrentInteraction);v=Found(s,sim);Check(v!=null,"autonomous chat does not hide a visitor from machine");TicketAdmission.Tick(s,v,0);Check(v.AdmissionPending&&sim.InteractionQueue.Cancelled==1,"ordinary autonomy yields to ticket acquisition");
  s=Setup();m=Machine(s);sim=Guest(s);sim.CurrentInteraction=new Sims3.Gameplay.NativeActions.Chat{Autonomous=false};sim.InteractionQueue.Add(sim.CurrentInteraction);Check(Found(s,sim)==null&&sim.InteractionQueue.Cancelled==0,"directed social is preserved");
  sim.CurrentInteraction=null;sim.InteractionQueue.InteractionList.Clear();sim.InteractionQueue.Add(new VisitCommunityLot{Target=s.Lot});v=Found(s,sim);TicketAdmission.Tick(s,v,0);Check(v.AdmissionPending&&sim.InteractionQueue.Cancelled==1,"arrived native lot visit cannot starve entry forever");
  s=Setup();m=Machine(s);sim=Guest(s);sim.InteractionQueue.Add(new Sims3.Gameplay.NativeActions.FireEscape{Autonomous=true});Check(Found(s,sim)==null,"emergency wins over admission");sim.InteractionQueue.InteractionList.Clear();sim.InteractionQueue.Add(new Sims3.Gameplay.NativeActions.Eat{Autonomous=true});Check(Found(s,sim)==null,"critical need interaction is preserved");sim.InteractionQueue.InteractionList.Clear();sim.InteractionQueue.Add(new GoToLot{Target=new Lot()});Check(Found(s,sim)==null,"directed travel to a different lot is preserved");
  s=Setup();m=Machine(s);sim=Guest(s);sim.IsSelectable=true;Check(Found(s,sim)==null,"player controls admission explicitly");sim.IsSelectable=false;sim.IsHuman=false;Check(Found(s,sim)==null,"animals are never customers");sim.IsHuman=true;sim.SimDescription.AssignedRole=new object();Check(Found(s,sim)==null,"native service roles are exempt");sim.SimDescription.AssignedRole=null;sim.SimDescription.CareerManager.School=new School{IsAtWork=true};Check(Found(s,sim)==null,"school cannot be replaced by a ticket visit");sim.SimDescription.CareerManager.School=null;s.Business.AdmissionFreeList.Add(sim.SimDescription.SimDescriptionId);Check(Found(s,sim)==null,"free guest is not forced to buy");s.Business.AdmissionFreeList.Clear();s.Business.EmployeeId=sim.SimDescription.SimDescriptionId;Check(Found(s,sim)==null,"employee not charged as customer");s.Business.EmployeeId=0;sim.Owns=true;Check(Found(s,sim)==null,"owner household not charged");
  s=Setup();m=Machine(s);sim=Guest(s);v=Found(s,sim);sim.RouteOK=false;TicketAdmission.Tick(s,v,0);Check(!Run(sim,v.AdmissionAction)&&v.AdmissionTicket==0&&sim.Household.Funds==1000&&m.AvailableTo(null),"blocked approach neither prints nor charges nor retains reservation");
  sim.RouteOK=true;Bootstrap.Now=3;TicketAdmission.Tick(s,v,3);use=v.AdmissionAction;sim.IsSelectable=true;sim.Holding=true;Check(!Run(sim,use)&&sim.Household.Funds==1000,"holding another object cannot commit a ticket");
  s=Setup();m=Machine(s);sim=Guest(s);v=Found(s,sim);sim.InteractionQueue.Fail=true;TicketAdmission.Tick(s,v,0);Check(!v.AdmissionPending&&m.AvailableTo(null),"rejected queue leaves no ticket or machine reservation");
  s=Setup();m=Machine(s);sim=Guest(s);v=Found(s,sim);TicketAdmission.Tick(s,v,0);use=v.AdmissionAction;sim.CurrentInteraction=use;Check(TicketBrowsing.Begin(v,m,use)&&TicketAdmission.Considering(v),"ticket is a visible positioned sales offer");CustomerBrain brain=CustomerBehaviour.Brain(v);brain.Interest=40;sim.InteractionQueue.DelayedCancel=true;TicketUse suspended=use;var clerk=Guest(s);var seller=new BusinessSocial{Actor=clerk,Target=sim};var receiver=seller.Receive();Check(receiver!=null,"sales takes ownership of the same decision");TicketBrowsing.End(v,use);Check(TicketBrowsing.Selling(v)&&brain.Interest==40,"late old browse cleanup cannot reset sales bar");sim.CurrentInteraction=receiver;Check(seller.Begin(),"native social synchronization returns");Check(TicketAdmission.Considering(v),"sales meter appears after synchronized social begins");clerk.MoodManager.MoodValue=100;sim.MoodManager.MoodValue=100;Registry.Talent.BadgeLevel=3;Check(TicketBrowsing.ApplySales(clerk,sim,v,BusinessSocial.Mode.Discount,seller)&&brain.BargainPrice>0,"sales discount applies to ticket quote");int quote=brain.BargainPrice;TicketBrowsing.Continue(v,seller);use=v.AdmissionAction;Check(use!=suspended&&v.AdmissionPending,"delayed native cancellation permits a new owned ticket");suspended.Cleanup();Check(v.AdmissionAction==use&&v.AdmissionPending,"old late Cleanup cannot release successor admission");sim.InteractionQueue.DelayedCancel=false;sim.CurrentInteraction=use;Check(use!=null&&TicketBrowsing.Begin(v,m,use)&&brain.BargainPrice==quote&&brain.Interest>40,"resume preserves negotiated ticket and interest");brain.Interest=99;sim.CurrentInteraction=null;Check(Run(sim,use)&&v.AdmissionRate==quote&&sim.Household.Funds==1000-quote,"printing and renewals use negotiated rate");
  s=Setup();m=Machine(s);sim=Guest(s);v=Found(s,sim);sim.IsSelectable=true;var partner=Guest(s);var group=new Sims3.Gameplay.Situations.GroupingSituation{RomanticGrouping=true};group.List.Add(sim);group.List.Add(partner);sim.Group=group;Check(TicketAdmission.Queue(v,m)&&Run(sim,v.AdmissionAction),"player can buy a ticket without autonomous decision");VisitData date=Market.Visit(partner,s.Business);Check(date!=null&&date.AdmissionAccepted&&partner.Household.Funds==990&&s.Business.Revenue==20,"date subscribes once using own budget without second printing");TicketDates.Subscribe(v,m,10);Check(s.Business.Revenue==20,"repeated date handoff does not double charge");
  s=Setup();m=Machine(s);sim=Guest(s);v=Found(s,sim);s.Business.AdmissionHourly=999999;TicketAdmission.Tick(s,v,0);Check(!Run(sim,v.AdmissionAction)&&v.AdmissionLeaving&&s.Business.Revenue==0&&s.Business.Customer(v.SimId).Loyalty==-50,"declining initial offer leaves and applies original -50 once");
  Console.WriteLine(checks+" ticket flow checks passed; real production entry/browse/sales/date/accounting with native boundaries simulated");
 }
}
namespace Sims3.SimIFace
{
 [AttributeUsage(AttributeTargets.All)]public class PersistableAttribute:Attribute{public PersistableAttribute(){}public PersistableAttribute(bool b){}}
 public struct ObjectGuid{public ulong Value;public ObjectGuid(ulong n){Value=n;}public override string ToString(){return Value.ToString();}}
 public struct ResourceKey{public ulong InstanceId;}
 public enum ProductVersion{BaseGame}public enum HiddenFlags{Everything,Nothing}public enum Slot{RoutingSlot_0,ContainmentSlot_0}
 [Flags]public enum ExitReason{None=0,Canceled=1,RouteFailed=2,InterruptionRequested=4,Default=7,Finished=8}
 public enum RouteDistancePreference{PreferNearestToRouteOrigin}public class ResetException:Exception{}
 public struct Vector3{public static Vector3 operator -(Vector3 a,Vector3 b){return a;}public float LengthSqr(){return 0;}}
 public interface IEvent{}public class StateMachineClient:IDisposable{public void SetActor(string s,object o){}public void AddPersistentSynchronousScriptEventHandler(int id,Action<StateMachineClient,IEvent> h){}public void EnterState(string a,string b){}public void RequestState(bool wait,string a,string b){}public void RemoveAllEventHandlers(){}public void Dispose(){}}
}
namespace Sims3.UI{public delegate string GreyedOutTooltipCallback();public static class TwoButtonDialog{public static bool Show(params string[] v){return true;}}}
namespace Sims3.Gameplay
{
 public static class GlobalFunctions{public static object CreateObjectOutOfWorld(string n,Sims3.SimIFace.ProductVersion p){return new Sims3.Gameplay.Abstracts.GameObject();}}
 public static class Queries{public static T[] GetObjects<T>(){return new T[0];}}
}
namespace Sims3.Gameplay.Utilities{}
namespace Sims3.Gameplay.ActorSystems{public enum TraitNames{Frugal}}
namespace Sims3.Gameplay.Autonomy
{
 public enum CommodityKind{Hunger,Comfort,Bladder,Energy,Fun,Social,Hygiene}
 [Flags]public enum LookAtJointFilter{TorsoBones=1,HeadBones=2}
 public class Autonomy{public bool AllowedToRunMetaAutonomy=true;public int Locks;public void IncrementAutonomyDisabled(){Locks++;}public void DecrementAutonomyDisabled(){Locks--;}}
}
namespace Sims3.Gameplay.Abstracts
{
 using Sims3.SimIFace;
 public class GameObject{static ulong next;static Dictionary<ulong,GameObject> objects=new Dictionary<ulong,GameObject>();public ObjectGuid ObjectId=new ObjectGuid(++next);public GameObject(){objects[ObjectId.Value]=this;}public bool HasBeenDestroyed,InWorld=true,InUse;public object Parent;public Sims3.Gameplay.Core.Lot LotCurrent;public Vector3 Position;public static GameObject GetObject(ObjectGuid id){GameObject o;objects.TryGetValue(id.Value,out o);return o;}public ResourceKey GetResourceKey(){return new ResourceKey{InstanceId=77};}public void Destroy(){HasBeenDestroyed=true;}public void UnParent(){Parent=null;}public bool ParentToSlot(object o,object slot){Parent=o;return true;}public void AddToWorld(){}public void SetHiddenFlags(HiddenFlags f){} }
}
namespace Sims3.Gameplay.Core
{
 public static class RandomUtil{public static int GetInt(int a,int b){return a;}public static bool RandomChance(float p){return false;}}
 public class Lot{public ulong LotId=1;public List<Sim> Sims=new List<Sim>();public List<TicketMachine> Machines=new List<TicketMachine>();public List<Sim> GetSims(){return Sims;}public List<T> GetObjects<T>(){var r=new List<T>();foreach(var m in Machines)if(m is T)r.Add((T)(object)m);return r;}}
 public class VisitCommunityLot:InteractionInstance{}public class GoToLot:InteractionInstance{}
}
namespace Sims3.Gameplay.Actors
{
 using Sims3.SimIFace;using Sims3.Gameplay.Abstracts;
 public class School{public bool IsAtWork;}public class Career{public School School;}
 public class Description{public string FullName="Test Sim";public ulong SimDescriptionId;public bool Child,ChildOrAbove=true,IsDead;public object AssignedRole;public Career CareerManager=new Career();}
 public class Occupation{public bool IsAtWork;}public class Mood{public int MoodValue=100;}public class Motives{public double[] Values=new double[7];public float GetValue(CommodityKind k){return(float)Values[(int)k];}public void SetValue(CommodityKind k,float n){Values[(int)k]=n;}}
 public class Look{public void SetInteractionLookAt(object o,int n,LookAtJointFilter f){}public void ClearInteractionLookAt(){}}
 public class Traits{public bool HasElement(Sims3.Gameplay.ActorSystems.TraitNames t){return false;}}
 public class Sim:GameObject{public string FullName{get{return SimDescription.FullName;}}static ulong next;public Sims3.Gameplay.Core.Lot LotHome;public Func<bool> OnTimedLoop;public Action OnStandardExit;public Sim(){SimDescription.SimDescriptionId=++next;}public static class ContainmentSlots{public static int RightHand;}public Description SimDescription=new Description();public Wallet Household=new Wallet{Funds=1000};public bool IsSelectable,IsHuman=true,IsSleeping,Owns,Holding,RouteOK=true,FirstRouteBeforeDecision;public int Routes;public Occupation Occupation;public Sims3.Gameplay.Autonomy.Autonomy Autonomy=new Sims3.Gameplay.Autonomy.Autonomy();public NativeQueue InteractionQueue=new NativeQueue();public InteractionInstance CurrentInteraction;public Motives Motives=new Motives();public Mood MoodManager=new Mood();public Look LookAtManager=new Look();public Traits TraitManager=new Traits();public Sims3.Gameplay.Situations.GroupingSituation Group;
 public void AddExitReason(Sims3.SimIFace.ExitReason r){}public bool IsHoldingAnything(){return Holding;}public bool HasExitReason(ExitReason reason){return false;}public bool RouteToObjectRadius(GameObject o,float r){Routes++;VisitData v=Market.Visit(this,Registry.Business);FirstRouteBeforeDecision=v!=null&&!v.AdmissionDeciding&&CustomerBehaviour.Brain(v).Interest<0;return RouteOK;}public bool RouteToSlotAndCheckInUse(GameObject o,Slot slot){Routes++;return RouteOK;}public void LoopIdle(){}public void RouteAway(float a,float b,bool c,InteractionPriority d,bool e,bool f,bool g,RouteDistancePreference p){}public T GetSituationOfType<T>()where T:class{return Group as T;}}
 public class NativeQueue{public List<InteractionInstance> InteractionList=new List<InteractionInstance>();public bool Fail,DelayedCancel;public int Cancelled;public bool Add(InteractionInstance i){if(Fail)return false;InteractionList.Add(i);return true;}public void CancelInteraction(InteractionInstance i,bool force){if(InteractionList.Contains(i)){Cancelled++;if(!DelayedCancel)InteractionList.Remove(i);}}}
}
namespace Sims3.Gameplay.Interactions
{
 using Sims3.SimIFace;using Sims3.UI;using Sims3.Gameplay.Abstracts;
 public enum InteractionPriorityLevel{Autonomous,UserDirected,CriticalNPCBehavior}
 public class InteractionPriority{public InteractionPriorityLevel Level;public InteractionPriority(InteractionPriorityLevel n){Level=n;}}
 public class InteractionObjectPair{}public class DoesntRequireTuningAttribute:Attribute{}
 public struct InteractionInstanceParameters{public Sim Actor;public GameObject Target;public object Definition;}
 public class InteractionInstance{public object Target;public bool Autonomous;public InteractionPriority Priority=new InteractionPriority(InteractionPriorityLevel.UserDirected);public InteractionPriority GetPriority(){return Priority;}public virtual void Init(ref InteractionInstanceParameters p){}public virtual void Cleanup(){} }
 public class Interaction<A,T>:InteractionInstance where A:Sim where T:GameObject
 {public A Actor;public new T Target;public object InteractionDefinition;protected StateMachineClient mCurrentStateMachine;public override void Init(ref InteractionInstanceParameters p){Actor=(A)p.Actor;Target=(T)p.Target;InteractionDefinition=p.Definition;}protected virtual bool Run(){return false;}public bool Execute(){return Run();}protected bool DoTimedLoop(int n,ExitReason reason){Bootstrap.Now+=n;return Actor.OnTimedLoop==null||Actor.OnTimedLoop();}protected void StandardEntry(){}protected void StandardExit(){if(Actor.OnStandardExit!=null)Actor.OnStandardExit();}protected void AcquireStateMachine(string n){mCurrentStateMachine=new StateMachineClient();}}
 public class InteractionDefinition<A,T,I>where A:Sim where T:GameObject where I:Interaction<A,T>,new()
 {protected virtual string GetInteractionName(A a,T t,InteractionObjectPair p){return "";}protected virtual bool Test(A a,T t,bool auto,ref GreyedOutTooltipCallback tip){return true;}public I CreateInstance(T target,A actor,InteractionPriority priority,bool auto,bool cancel){I i=new I();var p=new InteractionInstanceParameters{Actor=actor,Target=target,Definition=this};i.Init(ref p);i.Priority=priority;i.Autonomous=auto;return i;}}
}
namespace Sims3.Gameplay.NativeActions{public class Chat:InteractionInstance{}public class FireEscape:InteractionInstance{}public class Eat:InteractionInstance{}}
namespace Sims3.Gameplay.Socializing
{
 public class LongTerm{public double Liking=40;public void UpdateLiking(float p){Liking+=p;}}public class ShortTerm{public bool InNegativeContext;}public class Relationship{public LongTerm LTR=new LongTerm();public ShortTerm STC=new ShortTerm();public static Relationship Get(Sim a,Sim b,bool create){return new Relationship();}}
}
namespace Sims3.Gameplay.Situations{public class GroupingSituation{public bool RomanticGrouping;public List<Sim> List=new List<Sim>();public int Count{get{return List.Count;}}public IEnumerable<Sim> Participants{get{return List;}}}}
namespace Sims3.Gameplay.Objects.ElanvrBusiness
{
 using Sims3.Gameplay.Abstracts;
 public class AdmissionTicketProp:GameObject{}
 public class TicketMachine:GameObject{public bool Enabled,Configured;private ulong User;private TicketUse UserAction;public bool AvailableTo(Sim sim){return User==0||sim!=null&&User==sim.SimDescription.SimDescriptionId;}public bool ClaimUse(Sim sim,TicketUse action){if(UserAction!=null&&UserAction!=action||!AvailableTo(sim))return false;User=sim.SimDescription.SimDescriptionId;UserAction=action;return true;}public void ReleaseUse(TicketUse action){if(UserAction==action){User=0;UserAction=null;}}public void ShowScreen(int n){} }
}
namespace Elanvr.OpenForBusiness
{
 public class Wallet{public int Funds;public void ModifyFamilyFunds(int n){Funds+=n;}}
 public class CustomerData{public int Loyalty;}
 public class BusinessData{public string Name;public BusinessKind Kind;public int PriceBand;public ulong OwnerSimId;public ulong LotId=1,EmployeeId;public bool Open=true,AdmissionEnabled=true,TicketAdmissionEnabled=true,PublicCommunity,BestOfTheBest;public int Rank,Revenue,AdmissionHourly=10,AdmissionBaseRate=10;public List<ulong> AdmissionFreeList=new List<ulong>();public List<ulong> AdmissionRefusals=new List<ulong>();public Dictionary<ulong,CustomerData> People=new Dictionary<ulong,CustomerData>();public object Employee(ulong id){return id==EmployeeId?new object():null;}public CustomerData Customer(ulong id){if(!People.ContainsKey(id))People[id]=new CustomerData();return People[id];}public void Record(double t,object s,int n){} }
 public enum VisitPhase{Arriving,Browsing,Leaving}
 public class VisitData{public BusinessData Business;public Sim Sim;public ulong SimId,AdmissionTicket;public bool Held=true,AutonomyLocked,Completed,AdmissionAccepted,AdmissionPending,AdmissionDeciding,AdmissionLeaving;public TicketUse AdmissionAction;public int AdmissionRate,BasketCount;public object DiningParty;public double NextAction,AdmissionPaidUntil,AdmissionChargeUntil;public double[] AdmissionMotives;public Receipt Receipt=new Receipt(),AdmissionChargeReceipt=new Receipt();public VisitPhase Phase;public CustomerBrain Brain=new CustomerBrain{Initialized=true,Shopping=-80};}
 public class BusinessSession{public BusinessData Business;public Lot Lot;public List<VisitData> Customers=new List<VisitData>();public VisitData Admit(Sim sim){if(sim.IsSelectable)return null;return AdmitPlayer(sim);}public VisitData AdmitPlayer(Sim sim){var v=new VisitData{Sim=sim,SimId=sim.SimDescription.SimDescriptionId,Business=Business};Customers.Add(v);return v;}public void Remove(VisitData v,bool leave){Customers.Remove(v);}public static bool HasPendingInteraction(Sim sim){return sim.InteractionQueue.InteractionList.Count>0;}}
 public static partial class Market{public static BusinessSession Current;public static BusinessSession Session(BusinessData b,bool create){return Current;}public static bool OwnsBusinessProperty(BusinessData b){return true;}public static VisitData Visit(Sim sim){return Visit(sim,Registry.Business);}public static VisitData Visit(Sim sim,BusinessData b){foreach(var v in Current.Customers)if(v.Sim==sim&&v.Business==b)return v;return null;}public static bool IsEmployeeAnywhere(ulong id){return Registry.Business.Employee(id)!=null;}}
 public enum BadgeKind{Sales}public enum PerkTrack{Perception}public class TalentData{public int[] Perks=new int[5];public int BadgeLevel;public int Badge(BadgeKind k){return BadgeLevel;}}
 public static partial class Registry{public static BusinessData Business;public static Lot LotValue;public static Wallet Owner;public static TalentData Talent=new TalentData();public static TalentData Talents(ulong id){return Talent;}public static Lot Lot(BusinessData b){return LotValue;}public static Wallet Household(BusinessData b){return Owner;}public static bool Owns(Sim sim,BusinessData b){return sim.Owns;}}
 public static class Bootstrap{public static bool Ready;public static int Generation;public static double Now;public static void Trace(string s){}public static void Error(string s,Exception ex){throw new Exception(s,ex);}public static void Notify(Sim s,string t,bool e){} }
 public static class CustomerBehaviour{public static CustomerBrain Brain(VisitData v){return v.Brain;}public static bool ResumeShopping(VisitData v){return false;}public static ulong HelpDesired(VisitData v){return 0;}public static int Budget(VisitData v){return v.Sim.Household.Funds;}}
 public static class CustomerDuty{public static void Acquire(VisitData v){if(!v.AutonomyLocked){v.AutonomyLocked=true;v.Sim.Autonomy.IncrementAutonomyDisabled();}}}
 public static class CustomerIndicators{public static void Hide(VisitData v){}public static void Refresh(VisitData v){}}
 public static class CustomerReview{public static void Change(VisitData v,int n){v.Business.Customer(v.SimId).Loyalty+=n;}}
 public static class TicketVenueValue{public static void Refresh(BusinessData b,bool force){}public static double Environment(Sim sim){return 0;}}
 public static class ClothingAnimationHandoff{public static bool Idle(Sim sim,int generation){return true;}public static void Forget(Sim sim,object graph){}}
 public static class RestaurantAnimationBridge{public static bool Exit(Sim sim,object graph,int generation){return true;}}
 public class LedgerText{public LedgerText(string s){}}public static class OFBLocalization{public static string Text(string s,params object[] args){return args.Length==0?s:string.Format(s,args);}}
 public partial class BusinessSocial:Sims3.Gameplay.Socializing.SocialInteractionA{public enum Mode{Help,Sell,Discount,HardSell,Dazzle,Manipulate,Show}public class Definition{public Mode Action=Mode.Sell;}private VisitData mRetailVisit,mTicketVisit;private Receipt mRetailReceipt;private ulong mRetailWanted;private Sims3.SimIFace.AlarmHandle mAttentionAlarm=Sims3.SimIFace.AlarmHandle.kInvalidHandle;public Sims3.Gameplay.Socializing.SocialInteractionB Receive(){return CreateSocialB(new Sims3.Gameplay.Socializing.SocialInteractionB.Definition());}public bool Begin(){return OnBeginSocialInteractionDone();}}
 public static class CustomerAttention{public static void Relate(Sim a,Sim b,Sims3.Gameplay.Socializing.Relationship r,SalesTechnique t,bool ok){if(r!=null)r.LTR.UpdateLiking(CustomerSalesRules.Relationship(t,ok));}public static SalesTechnique Technique(BusinessSocial.Mode m){return m==BusinessSocial.Mode.Discount?SalesTechnique.Discount:m==BusinessSocial.Mode.Dazzle?SalesTechnique.Dazzle:SalesTechnique.Basic;}public static int Personality(Sim s,bool nice){return 800;}}
 public static class TalentBadges{public static void Sale(Sim s,int t,bool a){}}
}

namespace Elanvr.OpenForBusiness{public static class BusinessRules{public static int[] CustomerCaps=new int[11];}}

namespace Sims3.SimIFace{public struct AlarmHandle{public static AlarmHandle kInvalidHandle;}public enum AlarmType{NeverPersisted}}
namespace Sims3.Gameplay.Utilities{public enum TimeUnit{Minutes}public class AlarmManager{public static AlarmManager Global=new AlarmManager();public Sims3.SimIFace.AlarmHandle AddAlarm(float n,TimeUnit u,Action a,string s,Sims3.SimIFace.AlarmType t,object o){return new Sims3.SimIFace.AlarmHandle();}}}
namespace Sims3.Gameplay.Socializing{public class SocialInteractionB:Sims3.Gameplay.Interactions.InteractionInstance{public class Definition:Sims3.Gameplay.Interactions.InteractionDefinition{public string Key;public bool AllowCarryChild;}}public class SocialInteractionA:Sims3.Gameplay.Interactions.InteractionInstance{public Sim Actor,Target;public object InteractionDefinition=new Elanvr.OpenForBusiness.BusinessSocial.Definition();protected virtual bool OnBeginSocialInteractionDone(){return true;}protected virtual SocialInteractionB CreateSocialB(object definition){return new SocialInteractionB();}protected virtual SocialInteractionB CreateSocialB(Sims3.Gameplay.Interactions.InteractionDefinition definition){return new SocialInteractionB();}protected string GetInteractionName(){return string.Empty;}}}
namespace Sims3.Gameplay.Interactions{public class InteractionDefinition{}}
namespace Elanvr.OpenForBusiness{public class BusinessSocialReceiver:Sims3.Gameplay.Socializing.SocialInteractionB{public class Definition:Sims3.Gameplay.Interactions.InteractionDefinition{public Definition(string key,string name,bool carry){}}}public class Browse:InteractionInstance{}public class ClothingBrowse:InteractionInstance{}public class WaitForHelp:InteractionInstance{}public static class RestaurantCustomers{public static void YieldToSales(Sim sim){}}public static class RetailConsideration{public static void SalesReady(VisitData v,InteractionInstance owner){}public static void BeginSales(VisitData v,InteractionInstance owner,InteractionInstance receiver){}}}
