using System;
using System.Collections.Generic;
using Elanvr.OpenForBusiness;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.Autonomy;
using Sims3.Gameplay.CAS;
using Sims3.Gameplay.Core;
using Sims3.Gameplay.Interactions;
using Sims3.Gameplay.Objects.ElanvrBusiness;
using Sims3.Gameplay.Socializing;
// 0.40.10, TS2 differences 5 to 8. Production EmployeeFeelings and CustomerComplaint with simulator doubles.
class EmployeeFeelingsTests
{
 static int checks;static void Check(bool ok,string label){if(!ok)throw new Exception(label);checks++;}
 static Sim owner,worker,customer;static BusinessData b;static StaffData staff;static BusinessSession session;static VisitData visit;
 static float Like(Sim a,Sim c){return Relationship.Get(a.SimDescription,c.SimDescription,true).LTR.Liking;}
 static void Reset()
 {
  Relationship.All.Clear();SimDescription.All.Clear();Registry.Badges.Clear();Bootstrap.Generation++;Bootstrap.Now=600;RandomUtil.Roll=0;RestaurantFlow.Reserved=SalonService.Reserved=0;OriginalBusinessSocial.Result=true;OriginalBusinessSocial.Label=null;
  Lot lot=new Lot();owner=new Sim(1,lot){IsSelectable=true};worker=new Sim(2,lot);customer=new Sim(3,lot);
  b=new BusinessData{LotId=9,OwnerSimId=1,Open=true};staff=new StaffData{SimId=2,HourlyWage=20};b.Employees.Add(staff);Registry.OwnerSim=owner;
  session=new BusinessSession{Business=b,Lot=lot};visit=new VisitData{Business=b,SimId=3,Sim=customer,Phase=VisitPhase.Browsing};
 }
 static void Orders()
 {
  string[] names={"Promote","Demote","LayOff","Fire","Break","Resume","Assign","Unassign","Uniform","RemoveUniform","Home","MindStore","StopMindStore","Wage"};
  int[] well={8,-8,8,-7,1,-2,2,1,4,4,0,0,0,0},badly={8,-8,-10,-10,1,-4,2,1,4,4,0,0,0,0};
  for(int n=0;n<names.Length;n++)foreach(bool accepted in new[]{true,false}){
   Reset();EmployeeFeelings.Order(b,owner.SimDescription,worker.SimDescription,names[n],accepted);
   Check(Like(owner,worker)==(accepted?well:badly)[n],names[n]+" relationship "+accepted);Check(b.Customer(2).Loyalty==(names[n]=="Fire"?-500:0),names[n]+" loyalty");
  }
  Check(!EmployeeRelationRules.TakesItWell(true,0,800)&&!EmployeeRelationRules.TakesItWell(false,-5,800),"nobody takes it well without a positive relationship");
  Check(EmployeeRelationRules.TakesItWell(true,51,200)&&!EmployeeRelationRules.TakesItWell(true,50,600)&&EmployeeRelationRules.TakesItWell(true,1,800),"furious dismissal thresholds");
  Check(EmployeeRelationRules.TakesItWell(false,36,200)&&!EmployeeRelationRules.TakesItWell(false,35,500)&&EmployeeRelationRules.TakesItWell(false,1,800),"friendly dismissal thresholds");
 }
 static void StayHome()
 {
  int[] minimum={75,50,30,0,-10,-20,-50};for(int w=0;w<7;w++){Check(EmployeeRelationRules.Happy(w,minimum[w],minimum[w]),"content at level "+w);Check(!EmployeeRelationRules.Happy(w,minimum[w]-1,minimum[w])&&!EmployeeRelationRules.Happy(w,minimum[w],minimum[w]-1),"both terms count at level "+w);}
  Reset();Check(!EmployeeFeelings.StaysHome(b,staff,worker.SimDescription),"fair wage and neutral relationship come");
  staff.HourlyWage=5;RandomUtil.Roll=49;Check(EmployeeFeelings.StaysHome(b,staff,worker.SimDescription),"poor wage may stay home");
  RandomUtil.Roll=50;Check(EmployeeFeelings.StaysHome(b,staff,worker.SimDescription),"same day keeps the same answer");
  staff.HourlyWage=20;Check(!EmployeeFeelings.StaysHome(b,staff,worker.SimDescription),"raising the wage brings the employee back the same day");
  staff.HourlyWage=5;Bootstrap.Now+=1440;Check(!EmployeeFeelings.StaysHome(b,staff,worker.SimDescription),"next day rolls again");
  RandomUtil.Roll=0;Check(!EmployeeFeelings.StaysHome(b,staff,worker.SimDescription),"decided to come: no second roll that day");
  Bootstrap.Now+=1440;Relationship.Get(worker.SimDescription,owner.SimDescription,true).LTR.Liking=80;Check(!EmployeeFeelings.StaysHome(b,staff,worker.SimDescription),"a good friend comes even if badly paid");
  Reset();staff.HourlyWage=5;Registry.OwnerSim=null;Check(!EmployeeFeelings.StaysHome(b,staff,worker.SimDescription),"no owner in town");Registry.OwnerSim=owner;b.PublicRetail=true;Check(!EmployeeFeelings.StaysHome(b,staff,worker.SimDescription),"public businesses are not affected");
 }
 static void Complaints()
 {
  int complain=0;for(int roll=0;roll<100;roll++)if(CustomerComplaintRules.Complains(roll))complain++;Check(complain==10,"one in ten");
  foreach(int badge in new[]{0,1,2,3})foreach(bool child in new[]{false,true}){
   Reset();customer.SimDescription.Child=child;Registry.Badges[1]=badge;CustomerComplaint.Consider(visit,worker.SimDescription);Check(customer.Queue.Count==0,"it waits for a free moment");
   Check(CustomerComplaint.Launch(session,visit,Bootstrap.Now)&&customer.Queue.Count==1&&CustomerComplaint.Waiting(visit),"free owner hears it");Check(CustomerComplaint.Launch(session,visit,Bootstrap.Now)&&customer.Queue.Count==1,"never queued twice");
   bool good=badge>=2;Check(customer.RunNext(),"scene ends");Check(OriginalBusinessSocial.Label==(child?"ComplainChild":"Complain")+(good?"Accept":"Reject"),"scene for badge "+badge);
   Check(b.Customer(3).Loyalty==(good?-25:-100)&&Like(customer,owner)==(good?4:-4),"result for badge "+badge);Check(!CustomerComplaint.Waiting(visit)&&!CustomerComplaint.Launch(session,visit,Bootstrap.Now),"told once");
  }
  Action[] silent={delegate{RandomUtil.Roll=10;},delegate{customer.IsSelectable=true;},delegate{worker.IsSelectable=true;},delegate{b.Employees.Clear();},delegate{b.Open=false;},delegate{Relationship.Get(customer.SimDescription,worker.SimDescription,true).LTR.Liking=25;}};
  foreach(Action a in silent){Reset();a();CustomerComplaint.Consider(visit,worker.SimDescription);Check(!CustomerComplaint.Launch(session,visit,Bootstrap.Now),"no complaint "+Array.IndexOf(silent,a));}
  Reset();CustomerComplaint.Consider(visit,owner.SimDescription);Check(!CustomerComplaint.Launch(session,visit,Bootstrap.Now),"never about the owner");
  Action[] wait={delegate{owner.Queue.Add(new InteractionInstance());},delegate{owner.LotCurrent=new Lot();},delegate{owner.IsSleeping=true;},delegate{session.Reserved=1;},delegate{RestaurantFlow.Reserved=1;},delegate{SalonService.Reserved=1;},delegate{owner.Posture=new Sims3.Gameplay.ActorSystems.SittingPosture();},delegate{Registry.OwnerSim=null;},
   delegate{customer.Queue.Add(new InteractionInstance());},delegate{visit.DiningParty=new object();},delegate{visit.Phase=VisitPhase.WaitingForCheckout;},delegate{visit.Pending=true;},delegate{visit.AdmissionPending=true;},delegate{Relationship.Get(customer.SimDescription,owner.SimDescription,true).LTR.Liking=25;}};
  foreach(Action a in wait){Reset();CustomerComplaint.Consider(visit,worker.SimDescription);a();Check(!CustomerComplaint.Launch(session,visit,Bootstrap.Now),"must not interrupt "+Array.IndexOf(wait,a));}
  Reset();CustomerComplaint.Consider(visit,worker.SimDescription);owner.Queue.Add(new InteractionInstance());Check(!CustomerComplaint.Launch(session,visit,Bootstrap.Now+59),"still waiting");owner.Queue.Clear();Check(!CustomerComplaint.Launch(session,visit,Bootstrap.Now+60)&&!CustomerComplaint.Launch(session,visit,Bootstrap.Now),"forgotten after an hour");
  Reset();CustomerComplaint.Consider(visit,worker.SimDescription);owner.Queue.Add(new InteractionInstance{Autonomous=true});Check(CustomerComplaint.Launch(session,visit,Bootstrap.Now),"autonomous leisure can be left");
  Reset();CustomerComplaint.Consider(visit,worker.SimDescription);CustomerComplaint.Launch(session,visit,Bootstrap.Now);OriginalBusinessSocial.Result=false;Check(!customer.RunNext()&&b.Customer(3).Loyalty==0&&Like(customer,owner)==0&&!CustomerComplaint.Waiting(visit),"an interrupted complaint changes nothing");
  Reset();CustomerComplaint.Consider(visit,worker.SimDescription);CustomerComplaint.Launch(session,visit,Bootstrap.Now);customer.Queue.Clear();Check(!CustomerComplaint.Waiting(visit),"a cancelled complaint never holds the customer");
  Reset();CustomerComplaint.Consider(visit,worker.SimDescription);Bootstrap.Generation++;Check(!CustomerComplaint.Launch(session,visit,Bootstrap.Now),"another world forgets it");
  // Register: the customer who gave up, with the bag already on the floor.
  Reset();visit.Phase=VisitPhase.WaitingForCheckout;BusinessRegister register=new BusinessRegister();register.ObjectId.Value=70;register.HasCashier=true;register.CashierSimId=2;session.Lot.Registers.Add(register);CustomerBehaviour.Current=new CustomerBrain{QueueRegister=70};
  Check(CustomerComplaint.AfterQueue(session,visit)&&CustomerComplaint.Waiting(visit)&&customer.RunNext()&&b.Customer(3).Loyalty==-100&&!CustomerComplaint.Waiting(visit),"complaint after the queue");
  register.HasCashier=false;Check(!CustomerComplaint.AfterQueue(session,visit),"nobody at the register to complain about");register.HasCashier=true;owner.Queue.Add(new InteractionInstance());Check(!CustomerComplaint.AfterQueue(session,visit)&&!CustomerComplaint.Waiting(visit),"busy owner: the customer just leaves");owner.Queue.Clear();RandomUtil.Roll=50;Check(!CustomerComplaint.AfterQueue(session,visit),"the other nine just leave");
 }
 static float Need(Sim s,CommodityKind k){return s.Motives.GetValue(k);}
 static void Wages()
 {
  // Fair wage 20: level 3 from 20, level 6 from 35.
  int[,] cases={{20,35,0},{20,34,1},{20,20,1},{5,20,1},{5,19,2},{35,20,3},{35,34,3},{20,19,4},{10,5,4}};int[] points={10,8,-3,-5,-10},social={15,10,-10,-10,-15};
  for(int n=0;n<cases.GetLength(0);n++){Reset();WageReaction got=EmployeeFeelings.React(worker,cases[n,0],cases[n,1]);Check((int)got==cases[n,2],"reaction "+cases[n,0]+" to "+cases[n,1]);
   EmployeeFeelings.Bond(owner,worker,WageReactionRules.Relationship(got),WageReactionRules.Social(got));Check(Like(owner,worker)==points[(int)got]&&Need(owner,CommodityKind.Social)==social[(int)got]&&Need(worker,CommodityKind.Social)==social[(int)got],"wage effect "+got);}
  Reset();worker.Motives.SetValue(CommodityKind.Social,95);EmployeeFeelings.Bond(owner,worker,0,20);Check(Need(worker,CommodityKind.Social)==100&&Relationship.All.Count==0,"clamped, and no relationship is created for nothing");EmployeeFeelings.Bond(owner,owner,5,5);EmployeeFeelings.Bond(null,owner,5,5);Check(Need(owner,CommodityKind.Social)==20,"never with oneself");
  Check(OriginalPerkRules.TalkRelationship(false,true)==5&&OriginalPerkRules.TalkRelationship(false,false)==-7&&OriginalPerkRules.TalkRelationship(true,true)==3&&OriginalPerkRules.TalkRelationship(true,false)==-5,"perk talks");
 }
 static void Arrival()
 {
  CommodityKind[] kinds={CommodityKind.Hunger,CommodityKind.Energy,CommodityKind.Bladder,CommodityKind.Hygiene,CommodityKind.Social,CommodityKind.Fun};
  int[] staffLow={55,70,55,55,15,15},staffHigh={74,89,74,74,49,49},low={-30,50,0,30,-20,-20},high={49,89,79,69,19,19};
  foreach(bool isStaff in new[]{true,false})foreach(int roll in new[]{0,1000}){Reset();RandomUtil.Roll=roll;ArrivalNeeds.Set(worker,isStaff);for(int n=0;n<6;n++)Check(Need(worker,kinds[n])==(roll==0?(isStaff?staffLow:low):(isStaff?staffHigh:high))[n],"arrival "+isStaff+" "+kinds[n]);}
  for(int n=0;n<6;n++)for(int p=0;p<=1000;p+=100){int full=ArrivalNeedsRules.Value(true,n,0,p)-staffLow[n];int most=new[]{0,10,0,-20,-30,-30}[n];Check(p<=500?full==0:full==most*((p-500)/5)/100,"personality "+n+" "+p);}
  Reset();owner.Motives.SetValue(CommodityKind.Hunger,-80);ArrivalNeeds.Set(owner,true);Check(Need(owner,CommodityKind.Hunger)==-80,"never a controlled Sim");
  WorkbenchServoNeeds.Servo=worker;ArrivalNeeds.Set(worker,true);Check(Need(worker,CommodityKind.Energy)==0,"never a Servo");WorkbenchServoNeeds.Servo=null;
  worker.Motives.Missing=CommodityKind.Hunger;ArrivalNeeds.Set(worker,true);Check(Need(worker,CommodityKind.Hunger)==0&&Need(worker,CommodityKind.Energy)==70,"a missing motive is skipped");
  Check(!ArrivalNeeds.Comes(worker,worker.LotCurrent)&&ArrivalNeeds.Comes(worker,new Lot())&&ArrivalNeeds.Comes(null,worker.LotCurrent)&&!ArrivalNeeds.Comes(worker,b),"only somebody who comes from elsewhere");
 }
 static void Main(){Wages();Arrival();Orders();StayHome();Complaints();Console.WriteLine(checks+" employee feeling and complaint assertions passed (production code with simulator doubles; not an in-game test)");}
}
namespace Elanvr.OpenForBusiness
{
 public static class Bootstrap{public static bool Ready=true;public static int Generation;public static double Now;public static void Trace(string t){}}
 public static class OFBLocalization{public static string Text(string s,params object[] a){return s;}}
 public static class Registry{public static Lot Lot(BusinessData b){return OwnerSim==null?null:OwnerSim.LotCurrent;}public static Sim OwnerSim;public static Dictionary<ulong,int> Badges=new Dictionary<ulong,int>();public static Sim Owner(BusinessData b){return OwnerSim;}public class Talent{public int Level;public int Badge(BadgeKind k){return k==BadgeKind.Sales?Level:0;}}public static Talent Talents(ulong id){int n;Badges.TryGetValue(id,out n);return new Talent{Level=n};}}
 public static class Market{public static int FairWage(SimDescription d){return 20;}}
 public static class WorkbenchServoNeeds{public static Sim Servo;public static bool IsServo(Sim s){return s==Servo;}}
 public static class CustomerAttention{public static int Personality(Sim s,bool nice){return 500;}}
 public class VisitData{public BusinessData Business;public ulong SimId;public Sim Sim;public VisitPhase Phase;public object DiningParty;public bool Pending,AdmissionPending;}
 public static class CustomerBehaviour{public static CustomerBrain Current=new CustomerBrain();public static CustomerBrain Brain(VisitData v){return Current;}}
 public static class CustomerReview{public static void Change(VisitData v,int points){v.Business.Customer(v.SimId).Change(points);}}
 public class BusinessSession{public BusinessData Business;public Lot Lot;public ulong Reserved;public bool CheckoutReserved(ulong id){return Reserved==id;}public static bool HasPendingInteraction(Sim s){return s.Queue.Count>0;}}
 public static class RestaurantFlow{public static ulong Reserved;public static bool ReservedWorker(ulong id){return Reserved==id;}}
 public static class SalonService{public static ulong Reserved;public static bool ReservedWorker(ulong id){return Reserved==id;}}
 public static class SalonOffers{public static bool Owns(VisitData v){return false;}}
 public abstract class OriginalBusinessSocial:SocialInteractionA{public static bool Result=true;public static string Label;protected bool OriginalScene(string label){Label=label;return Result;}}
}
namespace Sims3.SimIFace{[AttributeUsage(AttributeTargets.All)]public class PersistableAttribute:Attribute{public PersistableAttribute(){}public PersistableAttribute(bool v){}}}
namespace Sims3.Gameplay.Autonomy{public enum CommodityKind{None,Hunger,Energy,Bladder,Hygiene,Social,Fun}public class Motives{public CommodityKind Missing;Dictionary<CommodityKind,float> values=new Dictionary<CommodityKind,float>();public bool HasMotive(CommodityKind k){return k!=Missing;}public float GetValue(CommodityKind k){float v;return values.TryGetValue(k,out v)?v:0;}public void SetValue(CommodityKind k,float v){values[k]=v;}}public class DoesntRequireTuningAttribute:Attribute{}}
namespace Sims3.Gameplay{public class Empty{}}
namespace Sims3.Gameplay.ActorSystems{public enum TraitNames{Athletic,Neat,GoodSenseOfHumor}public class TraitManager{public bool HasElement(TraitNames t){return false;}}public class Posture{}public class SittingPosture:Posture{}}
namespace Sims3.Gameplay.Objects.ElanvrBusiness{public class Id{public ulong Value;}public class BusinessRegister{public Id ObjectId=new Id();public bool HasCashier;public ulong CashierSimId;}}
namespace Sims3.Gameplay.Core{
 public class Lot{public List<BusinessRegister> Registers=new List<BusinessRegister>();public T[] GetObjects<T>(){return (T[])(object)Registers.ToArray();}}
 public static class RandomUtil{public static int Roll;public static int GetInt(int a,int z){return Roll;}}
}
namespace Sims3.Gameplay.CAS{public class SimDescription{public static Dictionary<ulong,SimDescription> All=new Dictionary<ulong,SimDescription>();public ulong SimDescriptionId;public bool Child,TeenOrAbove=true;public Sim CreatedSim;public static SimDescription Find(ulong id){SimDescription d;return All.TryGetValue(id,out d)?d:null;}}}
namespace Sims3.Gameplay.Actors{
 public class Sim{public SimDescription SimDescription=new SimDescription();public Lot LotCurrent;public bool IsSelectable,HasBeenDestroyed,IsSleeping;public Sims3.Gameplay.ActorSystems.TraitManager TraitManager=new Sims3.Gameplay.ActorSystems.TraitManager();public Motives Motives=new Motives();public Sims3.Gameplay.ActorSystems.Posture Posture;public InteractionQueue InteractionQueue=new InteractionQueue();public InteractionInstance CurrentInteraction;
  public List<InteractionInstance> Queue{get{return InteractionQueue.InteractionList;}}
  public Sim(ulong id,Lot lot){SimDescription.SimDescriptionId=id;SimDescription.CreatedSim=this;SimDescription.All[id]=SimDescription;LotCurrent=lot;}
  public bool RunNext(){CurrentInteraction=Queue[0];try{return CurrentInteraction.Invoke();}finally{Queue.Remove(CurrentInteraction);CurrentInteraction=null;}}}
}
namespace Sims3.Gameplay.Interactions{
 public class InteractionQueue{public List<InteractionInstance> InteractionList=new List<InteractionInstance>();public bool Add(InteractionInstance i){InteractionList.Add(i);return true;}}
 public class InteractionObjectPair{}public class InteractionInstanceParameters{public Sim Actor,Target;}public enum InteractionPriorityLevel{UserDirected}public class InteractionPriority{public InteractionPriority(InteractionPriorityLevel l){}}
 public class InteractionInstance{public bool Autonomous;public virtual bool Invoke(){return true;}}
}
namespace Sims3.Gameplay.Socializing{
 public class SocialInteraction:InteractionInstance{}
 public class SocialInteractionA:SocialInteraction{public Sim Actor,Target;public void Init(ref InteractionInstanceParameters p){Actor=p.Actor;Target=p.Target;}protected virtual bool Run(){return true;}public override bool Invoke(){return Run();}
  public class Definition{public Definition(string a,string[] b,object c,bool d){}protected virtual string GetInteractionName(Sim a,Sim t,InteractionObjectPair p){return null;}protected virtual InteractionInstance CreateInstance(ref InteractionInstanceParameters p){return null;}
   public InteractionInstance CreateInstance(Sim target,Sim actor,InteractionPriority p,bool auto,bool cancel){InteractionInstanceParameters q=new InteractionInstanceParameters{Actor=actor,Target=target};return CreateInstance(ref q);}}}
 public class LongTerm{public float Liking;public void UpdateLiking(float n){Liking+=n;}}public class ShortTerm{public bool InNegativeContext;}
 public class Relationship{public static Dictionary<string,Relationship> All=new Dictionary<string,Relationship>();public LongTerm LTR=new LongTerm();public ShortTerm STC=new ShortTerm();
  public static Relationship Get(Sim a,Sim b,bool create){return Get(a.SimDescription,b.SimDescription,create);}
  public static Relationship Get(SimDescription a,SimDescription b,bool create){ulong x=Math.Min(a.SimDescriptionId,b.SimDescriptionId),y=Math.Max(a.SimDescriptionId,b.SimDescriptionId);Relationship r;if(!All.TryGetValue(x+"-"+y,out r)&&create)All[x+"-"+y]=r=new Relationship();return r;}}
}
