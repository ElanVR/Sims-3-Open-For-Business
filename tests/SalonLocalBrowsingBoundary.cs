// Native-only test boundary for SalonLocalBrowsingTests; production shopping/service/request sources compile unchanged.
using System;
using System.Collections.Generic;
using Elanvr.OpenForBusiness;
using Sims3.SimIFace;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.Abstracts;
using Sims3.Gameplay.Core;
using Sims3.Gameplay.CAS;
using Sims3.Gameplay.Interactions;
namespace Sims3.Gameplay{}
namespace Sims3.Gameplay.Utilities{public static class RandomUtil{public static bool RandomChance(int chance){return true;}public static int Draw=99;public static Queue<int> Draws=new Queue<int>();public static int GetInt(int min,int max){return Draws.Count>0?Draws.Dequeue():Math.Max(min,Math.Min(max,Draw));}}}
namespace Sims3.Gameplay.Autonomy{public enum CommodityKind{Hunger}public class Motives{public float Value=50;public float GetValue(CommodityKind kind){return Value;}}}
namespace Sims3.SimIFace{
 [AttributeUsage(AttributeTargets.All)]public class PersistableAttribute:Attribute{public PersistableAttribute(){}public PersistableAttribute(bool b){}}
 public class ResetException:Exception{}public class SacsErrorException:Exception{}
 // Native constants read from Sims3.Gameplay.Actors.ExitReason, Sims3GameplaySystems.dll.
 [Flags]public enum ExitReason{None=0,Canceled=2592,RouteFailed=4,InterruptionRequested=4096,SynchronizationFailed=2097152,Finished=64,UserCanceled=32,CanceledByScript=512,StageComplete=8192,Default=-5652481}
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
 public class Sim:GameObject{public static Sim ActiveActor;
  public string FullName="Test Customer";public class Mood{public double MoodValue=50;}public Mood MoodManager=new Mood();public SimDescription SimDescription;public Household Household;public bool IsSelectable,IsSleeping,RouteResult=true;public Occupation Occupation;public Queue InteractionQueue=new Queue();public Sims3.SimIFace.ExitReason Reasons;public InteractionInstance CurrentInteraction{get{return InteractionQueue.Running;}}public int FamilyFunds{get{return Household==null?0:Household.FamilyFunds;}}public static Action<Sim,GameObject,uint> OnRoute;public Sims3.Gameplay.Autonomy.Motives Motives=new Sims3.Gameplay.Autonomy.Motives();public bool RouteToSlot(GameObject target,uint slot){Routes.Add(slot);if(OnRoute!=null)OnRoute(this,target,slot);return RouteResult;}public static Action<Sim,GameObject,float,float> OnRadialRoute;public int RadialRoutes;public float RadiusMin,RadiusMax;public bool RouteToObjectRadialRange(GameObject target,float minimum,float maximum){RadialRoutes++;RadiusMin=minimum;RadiusMax=maximum;if(OnRadialRoute!=null)OnRadialRoute(this,target,minimum,maximum);return RouteResult;}public List<uint> Routes=new List<uint>();public void LoopIdle(){}public void AddExitReason(Sims3.SimIFace.ExitReason r){Reasons|=r;}public bool HasExitReason(Sims3.SimIFace.ExitReason r){return(Reasons&r)!=0;}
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
 public class Interaction<A,T>:InteractionInstance where A:Sim where T:GameObject{public A Actor;public T Target;protected virtual bool Run(){return false;}public bool Execute(){Actor.InteractionQueue.Running=this;try{return Run();}finally{Actor.InteractionQueue.Running=null;Actor.InteractionQueue.InteractionList.Remove(this);Cleanup();}}}
 public class ImmediateInteraction<A,T>:Interaction<A,T>where A:Sim where T:GameObject{}
}
namespace Sims3.Gameplay.Socializing{
 public interface IPreventSocialization{bool SocializationAllowed(Sim a,Sim b);string GreyedOutTooltipText(Sim a,Sim b);}
 public class Relationship{public static bool Fail;public static Relationship Last;public LTR LTR=new LTR();public static Relationship Get(Sim a,Sim b,bool create){if(Fail)throw new Exception("injected relationship failure");return Last=new Relationship();}}
 public class LTR{public float Liking;public int Changes;public void UpdateLiking(float v){Changes++;Liking+=v;}}
}
namespace Elanvr.OpenForBusiness{
 public enum BadgeKind{Cosmetology,Sales}public enum StaffJob{Stylist,Manager,Cashier}public enum BusinessKind{Retail,Restaurant,Salon,Venue}public enum VisitPhase{Browsing,WaitingForCheckout,Served}
 public class StaffData{public ulong SimId;public StaffJob Job;public bool Quit,SentHome,OnBreak,Unassigned;}
 public class TalentData{public int Level;public int Badge(BadgeKind kind){return Level;}}
 public class CustomerData{public int Purchases,Loyalty;public void Change(int value){Loyalty+=value;}}
 public class BusinessData{public bool BestOfTheBest;public bool Open=true,StaffOnDuty=true,AdmissionEnabled;public int MixedServicesVersion;public BusinessKind Kind;public Household Owner;public Sim OwnerActor;public Lot Lot;public ulong OwnerSimId;public bool PublicSalon;public bool PublicCommunity{get{return PublicSalon;}}public int Revenue,Sales;public List<StaffData> Employees=new List<StaffData>();private Dictionary<ulong,CustomerData> customers=new Dictionary<ulong,CustomerData>();public StaffData Employee(ulong id){return Employees.Find(delegate(StaffData s){return s.SimId==id;});}public CustomerData Customer(ulong id){if(!customers.ContainsKey(id))customers[id]=new CustomerData();return customers[id];}public void Record(double a,string b,int c){}public void AwardRank(TalentData t){} }
 public class BasketItem{public bool Paid,Returned;}public class VisitData{public List<BasketItem> BasketItems=new List<BasketItem>();public List<object> Basket=new List<object>();public CustomerBrain Shopping=new CustomerBrain();public ulong RegisterId,CashierSimId;public Sim Sim;public ulong SimId{get{return Sim.SimDescription.SimDescriptionId;}}public BusinessData Business;public Receipt SalonTipForService,SalonTipReceipt;public Receipt Receipt=new Receipt();public bool Pending,PaidService;public bool Completed{get{return Receipt.Completed;}set{Receipt.Completed=value;}}public int Unpaid;public VisitPhase Phase;public InteractionInstance NativeAction;public object Stock,DiningParty,CheckoutCycle;public CustomerActivity Activity,CompletedActivities;public double NextAction;}
 public class BusinessSession{public BusinessData Business;public List<VisitData> Customers=new List<VisitData>();public VisitData Find(ulong id){return Customers.Find(delegate(VisitData v){return v.SimId==id;});}public VisitData Admit(Sim s){return AdmitPlayer(s);}public VisitData AdmitPlayer(Sim s){VisitData v=Find(s.SimDescription.SimDescriptionId);if(v==null){v=new VisitData{Sim=s,Business=Business};Customers.Add(v);}return v;}}
 public static class Bootstrap{public static bool Ready=true;public static int Generation=1;public static double Now;public static List<string> Errors=new List<string>();public static List<string> Traces=new List<string>();public static void Error(string a,Exception b){Errors.Add(a+":"+b.Message);}public static void Trace(string text){Traces.Add(text);}public static void Notify(Sim s,string t,bool bad){}}
 public static class ModRemoval{public static bool InProgress;}
 public static class Registry{public static BusinessData Current;public static Dictionary<ulong,TalentData> Badges=new Dictionary<ulong,TalentData>();public static TalentData Talents(ulong id){if(!Badges.ContainsKey(id))Badges[id]=new TalentData();return Badges[id];}public static Lot Lot(BusinessData b){return b.Lot;}public static BusinessData At(Lot l){return Current!=null&&Current.Lot==l?Current:null;}public static bool Owns(Sim s,BusinessData b){return b!=null&&s.Household==b.Owner;}public static Sim Owner(BusinessData b){return b.OwnerActor;}public static Household Household(BusinessData b){return b.Owner;}}
 public static partial class Market{public static BusinessSession Live;public static bool Property=true;public static BusinessSession Session(BusinessData b,bool create){return Live;}public static VisitData Visit(Sim s,BusinessData b){return Live==null?null:Live.Find(s.SimDescription.SimDescriptionId);}public static bool OwnsBusinessProperty(BusinessData b){return Property;}}
 public static class MixedBusiness{public static int UnpaidItems(VisitData v){return v.Unpaid;}public static bool CanStartService(VisitData v){return v==null||v.DiningParty==null&&!v.Pending&&v.Phase!=VisitPhase.WaitingForCheckout&&!v.Completed&&v.Unpaid==0;}}
 public static class CustomerIndicators{public static int Hidden,Shown;public static void Hide(VisitData v){Hidden++;}public static void Refresh(VisitData v){Shown++;}}
 public static class RestaurantFlow{public static ulong ReservedId;public static bool ReservedWorker(ulong id){return id==ReservedId;}}
 public static class BusinessUI{public static Sims3.UI.ObjectPicker.RowInfo Person(object a,SimDescription b,string c){return new Sims3.UI.ObjectPicker.RowInfo();}public static Sims3.UI.ObjectPicker.RowInfo Row(object a,string b,string c){return new Sims3.UI.ObjectPicker.RowInfo();}public static object Pick(string title,List<Sims3.UI.ObjectPicker.RowInfo> rows){return null;}}
 public static class Slots{public static uint Hash(string name){return name=="RoutingSlot_0"?100u:name=="RoutingSlot_2"?102u:101u;}}
 public static class TalentBadges{public static int Awards;public static void Cosmetology(Sim s,int b){Awards++;}public static void Sale(Sim s,int mode,bool accepted){}}
 internal sealed class SalonAnimation:IDisposable{public static List<string> Phases=new List<string>();public static string FailPhase;public bool Ready=true;internal SalonAnimation(Sim a,Sim b,Sims3.Gameplay.Objects.ElanvrBusiness.SalonChair c){}internal void Initialize(InteractionInstance i){}internal bool Phase(string s){Phases.Add(s);return s!=FailPhase;}internal void Stop(){}public void Dispose(){Ready=false;}}
 public static class SalonAppearance{public static bool Accept=true;public static int Commits,Rollbacks;public static AppearanceChange Begin(Sim s,bool choose,bool failed){return new AppearanceChange();}public sealed class AppearanceChange:IDisposable{public bool Accepted{get{return Accept;}}private bool committed;public void Commit(){committed=true;Commits++;}public void Dispose(){if(!committed)Rollbacks++;}}}
 public class GameTrade:ITrade{private Household Seller,Buyer;private int Amount;public GameTrade(VisitData v,Household s,Household b,int p,object x,object y,object z){Seller=s;Buyer=b;Amount=p;}public int Price{get{return Amount;}}public bool Validate(){return Buyer.FamilyFunds>=Amount;}public bool MoveItem(){return true;}public void UndoItemMove(){}public void ChangeBuyerFunds(int amount){Buyer.ModifyFamilyFunds(amount);}public void ChangeSellerFunds(int amount){Seller.ModifyFamilyFunds(amount);}}
}

namespace Elanvr.OpenForBusiness{public class Manage:Sims3.Gameplay.Interactions.InteractionInstance{}}

namespace Elanvr.OpenForBusiness{
 public sealed class SalonWork:Interaction<Sim,Sims3.Gameplay.Objects.ElanvrBusiness.SalonChair>{public bool TestReady;public sealed class Definition:InteractionDefinition<Sim,Sims3.Gameplay.Objects.ElanvrBusiness.SalonChair,SalonWork>{}public static bool Ready(Sim s,Sims3.Gameplay.Objects.ElanvrBusiness.SalonChair c){SalonWork work=s==null?null:s.CurrentInteraction as SalonWork;return work!=null&&work.Target==c&&work.TestReady;}public static bool CanWork(Sim s,Sims3.Gameplay.Objects.ElanvrBusiness.SalonChair c,BusinessData b){return Ready(s,c);}internal static void ResumeAfter(SalonCycle c){}internal static void ReleaseForService(SalonCycle c){}public static bool PrepareOffer(Sim a,Sims3.Gameplay.Objects.ElanvrBusiness.SalonChair c){return true;}public static void ResumeAfterOffer(Sim a,Sims3.Gameplay.Objects.ElanvrBusiness.SalonChair c,InteractionInstance action){}public static void Stop(){}}
#if !SALON_LOCAL_OFFERS_TESTS
 public static class SalonOffers{public static bool Owns(VisitData v){return false;}internal static bool AllowsYielded(VisitData v,Sim a,Sim b){return false;}public static bool Allowed(Sim s,Sims3.Gameplay.Objects.ElanvrBusiness.SalonChair c,bool f){return true;}public static void Choose(Sim s,Sims3.Gameplay.Objects.ElanvrBusiness.SalonChair c,bool f){}}
#endif
#if !SALON_REQUEST_TESTS
 public sealed class SalonRequest:Interaction<Sim,Sims3.Gameplay.Objects.ElanvrBusiness.SalonChair>{public sealed class Definition:InteractionDefinition<Sim,Sims3.Gameplay.Objects.ElanvrBusiness.SalonChair,SalonRequest>{public Definition(){}public Definition(ulong s,bool f){}}internal static bool Turn(Sims3.Gameplay.Objects.ElanvrBusiness.SalonChair c,Sim customer){return true;}public static bool Queue(Sim s,Sims3.Gameplay.Objects.ElanvrBusiness.SalonChair c,Sim y,bool f){return false;}public static void Stop(){}}
#endif
}

namespace Elanvr.OpenForBusiness{
#if !SALON_BROWSE_TESTS
 public static class SalonBrowsing{public static bool Considering(VisitData v){return false;}public static bool Ready(VisitData v,Sims3.Gameplay.Objects.ElanvrBusiness.SalonChair c){return true;}public static bool Ready(VisitData v,Sims3.Gameplay.Objects.ElanvrBusiness.SalonChair c,double minutes){return true;}}
#endif
}

namespace Elanvr.OpenForBusiness{
 public static partial class CustomerBehaviour{public static CustomerBrain Brain(VisitData v){if(v.Shopping==null)v.Shopping=new CustomerBrain();if(!v.Shopping.Initialized){v.Shopping.Shopping=-60;v.Shopping.Initialized=true;}return v.Shopping;}}
}

namespace Elanvr.OpenForBusiness{public static class BusinessRules{public static int[] CustomerCaps=new int[11];}}

namespace Elanvr.OpenForBusiness{public static class CustomerDuty{public static int Refreshes;public static void Refresh(VisitData v){Refreshes++;}}}

namespace Sims3.Gameplay.Socializing{
 public class SocialInteractionA:InteractionInstance{
  public Sim Actor,Target;public static bool Success=true,Sync=true;public static Action During;public static int Runs;public static Exception Throw;
  public void Init(ref InteractionInstanceParameters p){Actor=p.Actor;Target=p.Target;InteractionDefinition=p.Definition;}
  protected virtual bool Run(){Runs++;if(!OnBeginSocialInteractionDone())return false;if(During!=null)During();if(Throw!=null)throw Throw;return Success;}protected virtual bool OnBeginSocialInteractionDone(){return Sync;}protected virtual SocialInteractionB CreateSocialB(InteractionDefinition d){var def=d as SocialInteractionB.Definition;return def==null?new SocialInteractionB():def.Create();}protected string GetInteractionName(){return "Ofrecer cambio de imagen";}public bool Execute(){Actor.InteractionQueue.Running=this;try{return Run();}finally{Actor.InteractionQueue.Running=null;Actor.InteractionQueue.InteractionList.Remove(this);Cleanup();}}public SocialInteractionB Receive(InteractionDefinition d){return CreateSocialB(d);}public bool Begin(){return OnBeginSocialInteractionDone();}
  public class Definition:InteractionDefinition{public Definition(string key,string[] path,object commodity,bool carry){}protected virtual InteractionInstance CreateInstance(ref InteractionInstanceParameters p){return null;}public InteractionInstance CreateInstance(Sim target,Sim actor,InteractionPriority priority,bool auto,bool cancellable){var p=new InteractionInstanceParameters{Actor=actor,Target=target,Definition=this};return CreateInstance(ref p);}protected virtual string GetInteractionName(Sim actor,Sim target,InteractionObjectPair pair){return "";}protected virtual bool Test(Sim actor,Sim target,bool auto,ref Sims3.UI.GreyedOutTooltipCallback tooltip){return true;}}
 }
 public class SocialInteractionB:InteractionInstance{public void Init(ref InteractionInstanceParameters p){InteractionDefinition=p.Definition;}public class Definition:InteractionDefinition{public string Key,Name;public bool AllowCarryChild;public Definition(){}public Definition(string k,string n,bool c){Key=k;Name=n;AllowCarryChild=c;}protected virtual InteractionInstance CreateInstance(ref InteractionInstanceParameters p){return new SocialInteractionB{InteractionDefinition=this};}public SocialInteractionB Create(){var p=new InteractionInstanceParameters{Definition=this};return(SocialInteractionB)CreateInstance(ref p);}}}
}

namespace Sims3.Gameplay.Utilities{public enum TimeUnit{Minutes}public class AlarmManager{public static AlarmManager Global=new AlarmManager();public int Adds,Removes;public float Minutes;public Action Callback;public AlarmHandle AddAlarm(float minutes,TimeUnit unit,Action callback,string name,AlarmType type,object owner){Adds++;Minutes=minutes;Callback=callback;return new AlarmHandle{Id=Adds};}public void RemoveAlarm(AlarmHandle h){Removes++;}}}

namespace Sims3.SimIFace{public enum AlarmType{NeverPersisted}public struct AlarmHandle{public int Id;public static AlarmHandle kInvalidHandle=new AlarmHandle();public static bool operator==(AlarmHandle a,AlarmHandle b){return a.Id==b.Id;}public static bool operator!=(AlarmHandle a,AlarmHandle b){return a.Id!=b.Id;}public override bool Equals(object o){return o is AlarmHandle&&this==(AlarmHandle)o;}public override int GetHashCode(){return Id;}}}
namespace Sims3.Gameplay.Interactions{public struct InteractionInstanceParameters{public Sim Actor,Target;public InteractionDefinition Definition;}}
namespace Elanvr.OpenForBusiness{public static class CustomerAttention{public static int Personality(Sim s,bool fortune){return 500;}}}
