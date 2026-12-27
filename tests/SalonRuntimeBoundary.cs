using System;
using System.Collections.Generic;
using Elanvr.OpenForBusiness;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.Abstracts;
using Sims3.Gameplay.Core;
using Sims3.Gameplay.CAS;
using Sims3.Gameplay.Interactions;
namespace Sims3.Gameplay{}
namespace Sims3.Gameplay.Utilities{public static class RandomUtil{public static int Draw=99;public static Queue<int> Draws=new Queue<int>();public static int GetInt(int min,int max){return Draws.Count>0?Draws.Dequeue():Math.Max(min,Math.Min(max,Draw));}}}
namespace Sims3.Gameplay.Autonomy{}
namespace Sims3.SimIFace{
 [AttributeUsage(AttributeTargets.All)]public class PersistableAttribute:Attribute{public PersistableAttribute(){}public PersistableAttribute(bool b){}}
 public class ResetException:Exception{}public class SacsErrorException:Exception{}
 [Flags]public enum ExitReason{None=0,Canceled=1,RouteFailed=2,InterruptionRequested=4,SynchronizationFailed=8,Finished=16,UserCanceled=32,CanceledByScript=64,StageComplete=128,Default=111}
 public static class Simulator{public static long Time;public static Action OnSleep;public static long TicksElapsed(){return Time;}public static void Sleep(uint n){Time++;if(OnSleep!=null)OnSleep();}}
 public static class Objects{public static void EnableDropShadow(ulong id,bool v){}}
}
namespace Sims3.UI{
 public delegate string GreyedOutTooltipCallback();public static class StringInputDialog{public static string Show(string a,string b,string c,bool d){return null;}}
 public static class ObjectPicker{public class RowInfo{}}
}
namespace Sims3.Gameplay.Core{
 public class Lot{public bool IsCommunityLot;public List<GameObject> Objects=new List<GameObject>();public List<Sim> Sims=new List<Sim>();public IEnumerable<T> GetObjects<T>()where T:GameObject{foreach(var o in Objects)if(o is T)yield return(T)o;}public IEnumerable<Sim> GetSims(){return Sims;}}
 public class Household{public int FamilyFunds;public bool FailCreditOnce;public void ModifyFamilyFunds(int amount){if(amount>0&&FailCreditOnce){FailCreditOnce=false;throw new Exception("injected recipient credit failure");}FamilyFunds+=amount;}}
}
namespace Sims3.Gameplay.CAS{
 public class SimDescription{public static Dictionary<ulong,SimDescription> All=new Dictionary<ulong,SimDescription>();public string FullName="Test Sim";public ulong SimDescriptionId;public bool IsHuman=true,ChildOrAbove=true,TeenOrAbove=true,IsDead,IsEP11Bot,IsServicePerson;public object AssignedRole;public Sim CreatedSim;public static SimDescription Find(ulong id){SimDescription s;return All.TryGetValue(id,out s)?s:null;}}
}
namespace Sims3.Gameplay.Abstracts{
 public struct ObjectGuid{public ulong Value;public static implicit operator ObjectGuid(ulong n){return new ObjectGuid{Value=n};}public static implicit operator ulong(ObjectGuid n){return n.Value;}public override string ToString(){return Value.ToString();}}public class GameObject{public ObjectGuid ObjectId;public bool HasBeenDestroyed,InWorld=true,IsOnHandTool;public Lot LotCurrent;public List<Sim> Uses=new List<Sim>();public bool InUse{get{return Uses.Count>0;}}public void ClearUseList(){Uses.Clear();}public void AddToUseList(Sim actor){Uses.Add(actor);}public bool IsActorUsingMe(Sim s){return Uses.Contains(s);}public void RemoveFromUseList(Sim s){Uses.Remove(s);}public List<InteractionObjectPair> Interactions=new List<InteractionObjectPair>();public void RemoveInteractionByType(InteractionDefinition d){for(int n=0;n<Interactions.Count;n++)if(Interactions[n].InteractionDefinition.GetType()==d.GetType()){Interactions.RemoveAt(n);break;}}public void AddInteraction(InteractionDefinition d){Interactions.Add(new InteractionObjectPair(d,this));}public virtual void OnStartup(){}public virtual bool HandToolAllowUserPickup(){return true;}public virtual bool CanBeSold(){return true;}public virtual string GetLocalizedName(){return"";}public virtual void Dispose(){HasBeenDestroyed=true;}}
}
namespace Sims3.Gameplay.Actors{
 public class Occupation{public bool IsAtWork;}
 public class Sim:GameObject{public static Sim ActiveActor;public Sims3.Gameplay.ActorSystems.BuffManager BuffManager=new Sims3.Gameplay.ActorSystems.BuffManager();
  public SimDescription SimDescription;public Household Household;public bool IsSelectable,IsSleeping,RouteResult=true;public Occupation Occupation;public Queue InteractionQueue=new Queue();public Sims3.SimIFace.ExitReason Reasons;public InteractionInstance CurrentInteraction{get{return InteractionQueue.Running;}}public int FamilyFunds{get{return Household==null?0:Household.FamilyFunds;}}public bool RouteToSlot(GameObject target,uint slot){Routes.Add(slot);return RouteResult;}public bool RouteToObjectRadialRange(GameObject target,float minimum,float maximum){return RouteResult;}public List<uint> Routes=new List<uint>();public void LoopIdle(){}public void AddExitReason(Sims3.SimIFace.ExitReason r){Reasons|=r;}public bool HasExitReason(Sims3.SimIFace.ExitReason r){return(Reasons&r)!=0;}
 }
 public class Queue{
  public List<InteractionInstance> InteractionList=new List<InteractionInstance>();public InteractionInstance Running;public bool AllowAdd=true;public int Adds,Cancels;
  public bool Add(InteractionInstance action){return AddNext(action);}public bool AddNext(InteractionInstance action){Adds++;if(!AllowAdd||action.InteractionDefinition!=null&&!action.InteractionDefinition.Allowed(action))return false;InteractionList.Add(action);return true;}
  public void CancelInteraction(InteractionInstance action,bool success){Cancels++;if(InteractionList.Remove(action)){action.Cancelled=true;action.Cleanup();}}
 }
}
namespace Sims3.Gameplay.Interactions{
 [AttributeUsage(AttributeTargets.All)]public class DoesntRequireTuningAttribute:Attribute{}
 public enum InteractionPriorityLevel{UserDirected,CriticalNPCBehavior}public class InteractionPriority{public InteractionPriority(InteractionPriorityLevel p){}}
 public class InteractionObjectPair{public InteractionDefinition InteractionDefinition;public GameObject Target;public InteractionObjectPair(){}public InteractionObjectPair(InteractionDefinition d,GameObject t){InteractionDefinition=d;Target=t;}}
 public class InteractionDefinition{public virtual bool Allowed(InteractionInstance i){return true;}}
 public abstract class InteractionDefinition<A,T,I>:InteractionDefinition where A:Sim where T:GameObject where I:Interaction<A,T>,new(){public virtual string[] GetPath(bool female){return new string[0];}protected virtual void AddInteractions(InteractionObjectPair p,A a,T t,List<InteractionObjectPair> results){results.Add(p);}protected virtual bool Test(A a,T t,bool au,ref Sims3.UI.GreyedOutTooltipCallback cb){return true;}protected virtual string GetInteractionName(A a,T t,InteractionObjectPair p){return"";}public override bool Allowed(InteractionInstance instance){I i=(I)instance;Sims3.UI.GreyedOutTooltipCallback cb=null;return Test(i.Actor,i.Target,false,ref cb);}public I CreateInstance(T t,A a,InteractionPriority p,bool au,bool cp){I i=new I();i.Actor=a;i.Target=t;i.InstanceActor=a;i.InteractionDefinition=this;return i;}}
 public abstract class ImmediateInteractionDefinition<A,T,I>:InteractionDefinition<A,T,I>where A:Sim where T:GameObject where I:Interaction<A,T>,new(){}
 public class InteractionInstance{
  public Sim InstanceActor;public object TargetObject;public InteractionDefinition InteractionDefinition;public bool Cancelled;public Sims3.SimIFace.ExitReason CancelledReason;private InteractionInstance linked;
  // Actual native setter is bidirectional (InteractionInstance.cs335..351).
  public InteractionInstance LinkedInteractionInstance{get{return linked;}set{if(value!=null)value.linked=this;else if(linked!=null)linked.linked=null;linked=value;}}
  public static Action<InteractionInstance> OnTimedLoop;public static int TimedLoops;public bool DoTimedLoop(float minutes,Sims3.SimIFace.ExitReason reason){TimedLoops++;Elanvr.OpenForBusiness.Bootstrap.Now+=minutes;if(OnTimedLoop!=null)OnTimedLoop(this);return InstanceActor==null||!InstanceActor.HasExitReason(reason);}public virtual void Cleanup(){}public bool SafeToSync(){return true;}public bool StartSync(bool master,bool ignore,object cb,float n,bool social){return LinkedInteractionInstance!=null&&!LinkedInteractionInstance.Cancelled;}
  public void FinishLinkedInteraction(bool master){}public void WaitForSyncComplete(){}public void CopyExitReasonToLinkedInteraction(){}public void StandardEntry(bool use){}public void StandardExit(bool a,bool b){}public void BeginCommodityUpdates(){}public void EndCommodityUpdates(bool b){}
 }
 public class Interaction<A,T>:InteractionInstance where A:Sim where T:GameObject{public bool Autonomous;public A Actor;public T Target;protected virtual bool Run(){return false;}public bool Execute(){Actor.InteractionQueue.Running=this;try{return Run();}finally{Actor.InteractionQueue.Running=null;Actor.InteractionQueue.InteractionList.Remove(this);Cleanup();}}}
 public class ImmediateInteraction<A,T>:Interaction<A,T>where A:Sim where T:GameObject{}
}
namespace Sims3.Gameplay.ActorSystems{public enum BuffNames{Embarrassed}public enum Origin{None}public class BuffManager{public bool AddElement(BuffNames n,Origin o){return true;}}}
namespace Sims3.Gameplay.Socializing{
 public interface IPreventSocialization{bool SocializationAllowed(Sim a,Sim b);string GreyedOutTooltipText(Sim a,Sim b);}
 public class Relationship{public static bool Fail;public static Relationship Last;public LTR LTR=new LTR();public static Relationship Get(Sim a,Sim b,bool create){if(Fail)throw new Exception("injected relationship failure");return Last=new Relationship();}}
 public class LTR{public static float Total;public int Changes;public void UpdateLiking(float v){Changes++;Total+=v;}}
}
namespace Elanvr.OpenForBusiness{
 public enum BadgeKind{Cosmetology}public enum StaffJob{Stylist,Manager,Cashier}public enum BusinessKind{Retail,Restaurant,Salon,Venue}public enum VisitPhase{Browsing,WaitingForCheckout,Served}
 public class StaffData{public ulong SimId;public StaffJob Job;public bool Quit,SentHome,OnBreak,Unassigned;}
 public class TalentData{public int Level;public int Badge(BadgeKind kind){return Level;}}
 public class CustomerData{public int Purchases,Loyalty;public void Change(int value){Loyalty+=value;}}
 public class BusinessData{public bool Open=true,StaffOnDuty=true,AdmissionEnabled;public int MixedServicesVersion;public BusinessKind Kind;public Household Owner;public Sim OwnerActor;public Lot Lot;public ulong OwnerSimId;public bool PublicSalon;public bool PublicCommunity{get{return PublicSalon;}}public int Revenue,Sales;public List<StaffData> Employees=new List<StaffData>();private Dictionary<ulong,CustomerData> customers=new Dictionary<ulong,CustomerData>();public StaffData Employee(ulong id){return Employees.Find(delegate(StaffData s){return s.SimId==id;});}public CustomerData Customer(ulong id){if(!customers.ContainsKey(id))customers[id]=new CustomerData();return customers[id];}public void Record(double a,string b,int c){}public void AwardRank(TalentData t){} }
 public class BasketItem{public bool Paid,Returned;}public class VisitData{public List<BasketItem> BasketItems=new List<BasketItem>();public List<object> Basket=new List<object>();public CustomerBrain Shopping=new CustomerBrain();public ulong RegisterId,CashierSimId;public Sim Sim;public ulong SimId{get{return Sim.SimDescription.SimDescriptionId;}}public BusinessData Business;public Receipt SalonTipForService,SalonTipReceipt;public Receipt Receipt=new Receipt();public bool Pending,PaidService;public bool Completed{get{return Receipt.Completed;}set{Receipt.Completed=value;}}public int Unpaid;public VisitPhase Phase;public object NativeAction,Stock,DiningParty,CheckoutCycle;public CustomerActivity Activity,CompletedActivities;public double NextAction;}
 public class BusinessSession{public BusinessData Business;public List<VisitData> Customers=new List<VisitData>();public VisitData Find(ulong id){return Customers.Find(delegate(VisitData v){return v.SimId==id;});}public VisitData Admit(Sim s){return AdmitPlayer(s);}public VisitData AdmitPlayer(Sim s){VisitData v=Find(s.SimDescription.SimDescriptionId);if(v==null){v=new VisitData{Sim=s,Business=Business};Customers.Add(v);}return v;}}
 public static class Bootstrap{public static bool Ready=true;public static int Generation=1;public static double Now;public static List<string> Errors=new List<string>();public static List<string> Traces=new List<string>();public static void Error(string a,Exception b){Errors.Add(a+":"+b.Message);}public static void Trace(string text){Traces.Add(text);}public static void Notify(Sim s,string t,bool bad){}}
 public static class ModRemoval{public static bool InProgress;}
 public static class Registry{public static BusinessData Current;public static Dictionary<ulong,TalentData> Badges=new Dictionary<ulong,TalentData>();public static TalentData Talents(ulong id){if(!Badges.ContainsKey(id))Badges[id]=new TalentData();return Badges[id];}public static Lot Lot(BusinessData b){return b.Lot;}public static BusinessData At(Lot l){return Current!=null&&Current.Lot==l?Current:null;}public static bool Owns(Sim s,BusinessData b){return b!=null&&s.Household==b.Owner;}public static Sim Owner(BusinessData b){return b.OwnerActor;}public static Household Household(BusinessData b){return b.Owner;}}
 public static partial class Market{public static BusinessSession Live;public static bool Property=true;public static BusinessSession Session(BusinessData b,bool create){return Live;}public static VisitData Visit(Sim s,BusinessData b){return Live==null?null:Live.Find(s.SimDescription.SimDescriptionId);}public static bool OwnsBusinessProperty(BusinessData b){return Property;}}
 public static class MixedBusiness{public static bool Busy(Sim a,BusinessData b,bool basket,ref Sims3.UI.GreyedOutTooltipCallback tip){return false;}public static int UnpaidItems(VisitData v){return v.Unpaid;}public static bool CanStartService(VisitData v){return v==null||v.DiningParty==null&&!v.Pending&&v.Phase!=VisitPhase.WaitingForCheckout&&!v.Completed&&v.Unpaid==0;}}
 public static class CustomerIndicators{public static void Hide(VisitData v){}}
 public static class RestaurantFlow{public static ulong ReservedId;public static bool ReservedWorker(ulong id){return id==ReservedId;}}
 public static class BusinessTravel{sealed class None:IDisposable{public void Dispose(){}}public static IDisposable Assume(Sim a,GameObject t,bool auto){return new None();}public static bool Defer(Sim a,GameObject t,Sims3.Gameplay.Interactions.InteractionDefinition d,bool auto){return false;}}
 public static class BusinessUI{public delegate bool Eligible(SimDescription s);public delegate bool Current(ulong id);public static readonly object ClearAssignment=new object();public static object AssignStaff(Sim a,string t,BusinessData b,Eligible e,Current c,string x,string y,bool z){return null;}public static void ReleasePosts(BusinessData b,ulong id,GameObject o){}public static Sims3.UI.ObjectPicker.RowInfo Person(object a,SimDescription b,string c){return new Sims3.UI.ObjectPicker.RowInfo();}public static Sims3.UI.ObjectPicker.RowInfo Row(object a,string b,string c){return new Sims3.UI.ObjectPicker.RowInfo();}public static object Pick(string title,List<Sims3.UI.ObjectPicker.RowInfo> rows){return null;}}
 public static class Slots{public static uint Hash(string name){return name=="RoutingSlot_0"?100u:name=="RoutingSlot_2"?102u:101u;}}
 public static class TalentBadges{public static int Awards;public static void Cosmetology(Sim s,int b){Awards++;}}
 internal sealed class SalonAnimation:IDisposable{public static List<string> Phases=new List<string>();public static string FailPhase;public bool Ready=true;internal SalonAnimation(Sim a,Sim b,Sims3.Gameplay.Objects.ElanvrBusiness.SalonChair c){}internal void Initialize(InteractionInstance i){}internal bool Phase(string s){Phases.Add(s);return s!=FailPhase;}internal void Stop(){}public void Dispose(){Ready=false;}}
 public static class SalonAppearance{public static bool Accept=true;public static int Commits,Rollbacks;public static AppearanceChange Begin(Sim s,bool choose,bool failed){return new AppearanceChange();}public sealed class AppearanceChange:IDisposable{public bool Accepted{get{return Accept;}}private bool committed;public void Commit(){committed=true;Commits++;}public void Dispose(){if(!committed)Rollbacks++;}}}
 public class GameTrade:ITrade{private Household Seller,Buyer;private int Amount;public GameTrade(VisitData v,Household s,Household b,int p,object x,object y,object z){Seller=s;Buyer=b;Amount=p;}public int Price{get{return Amount;}}public bool Validate(){return Buyer.FamilyFunds>=Amount;}public bool MoveItem(){return true;}public void UndoItemMove(){}public void ChangeBuyerFunds(int amount){Buyer.ModifyFamilyFunds(amount);}public void ChangeSellerFunds(int amount){Seller.ModifyFamilyFunds(amount);}}
}

namespace Elanvr.OpenForBusiness{public class Manage:Sims3.Gameplay.Interactions.InteractionInstance{}}

namespace Elanvr.OpenForBusiness{
 public sealed class SalonWork:Interaction<Sim,Sims3.Gameplay.Objects.ElanvrBusiness.SalonChair>{public bool TestReady;public sealed class Definition:InteractionDefinition<Sim,Sims3.Gameplay.Objects.ElanvrBusiness.SalonChair,SalonWork>{}public static bool Ready(Sim s,Sims3.Gameplay.Objects.ElanvrBusiness.SalonChair c){SalonWork work=s==null?null:s.CurrentInteraction as SalonWork;return work!=null&&work.Target==c&&work.TestReady;}public static bool CanWork(Sim s,Sims3.Gameplay.Objects.ElanvrBusiness.SalonChair c,BusinessData b){return Ready(s,c);}internal static void ResumeAfter(SalonCycle c){}internal static void ReleaseForService(SalonCycle c){}public static void Stop(){}}
 public static class SalonOffers{public static bool Owns(VisitData v){return false;}internal static bool AllowsYielded(VisitData v,Sim a,Sim b){return false;}public static bool Allowed(Sim s,Sims3.Gameplay.Objects.ElanvrBusiness.SalonChair c,bool f){return true;}public static void Choose(Sim s,Sims3.Gameplay.Objects.ElanvrBusiness.SalonChair c,bool f){}}
#if !SALON_REQUEST_TESTS
 public sealed class SalonRequest:Interaction<Sim,Sims3.Gameplay.Objects.ElanvrBusiness.SalonChair>{public sealed class Definition:InteractionDefinition<Sim,Sims3.Gameplay.Objects.ElanvrBusiness.SalonChair,SalonRequest>{public Definition(){}public Definition(ulong s,bool f){}}internal static bool Turn(Sims3.Gameplay.Objects.ElanvrBusiness.SalonChair c,Sim customer){return true;}public static bool Queue(Sim s,Sims3.Gameplay.Objects.ElanvrBusiness.SalonChair c,Sim y,bool f){return false;}public static bool QueueBrowse(VisitData v,Sims3.Gameplay.Objects.ElanvrBusiness.SalonChair c){if(v==null||v.Pending)return false;SalonRequest q=new SalonRequest{Actor=v.Sim,Target=c,Visit=v};v.Pending=true;v.NativeAction=q;if(!q.Actor.InteractionQueue.Add(q)){q.Cleanup();return false;}return true;}private VisitData Visit;public override void Cleanup(){if(Visit!=null&&Visit.NativeAction==this){Visit.NativeAction=null;Visit.Pending=false;}base.Cleanup();}public static void Stop(){}}
#endif
}

namespace Elanvr.OpenForBusiness{
#if !SALON_BROWSE_TESTS
 public static class SalonBrowsing{public static bool Considering(VisitData v){return false;}public static bool Ready(VisitData v,Sims3.Gameplay.Objects.ElanvrBusiness.SalonChair c){return true;}public static bool Ready(VisitData v,Sims3.Gameplay.Objects.ElanvrBusiness.SalonChair c,double minutes){return true;}}
#endif
}

namespace Elanvr.OpenForBusiness{
 public class CustomerBrain{public ulong ProductKey;public bool NeedsHelp,Abandoning;public ulong QueueRegister;public int QueuePatience,QueueStage,RouteFailures;public double QueueNext;public void NewProduct(int price,int value){}}
 public static partial class CustomerBehaviour{public static CustomerBrain Brain(VisitData v){return v.Shopping;}}
}

namespace Elanvr.OpenForBusiness{public static class CustomerDuty{public static int Refreshes;public static void Refresh(VisitData v){Refreshes++;}}}
