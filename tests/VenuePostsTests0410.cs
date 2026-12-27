// 0.40.10: VenueRules, VenuePosts and WorkbenchWholesale are the production files; the native game is simulated.
using System;using System.Collections.Generic;
using Sims3.Gameplay.Abstracts;using Sims3.Gameplay.Actors;using Sims3.Gameplay.ActorSystems;using Sims3.Gameplay.Autonomy;using Sims3.Gameplay.CAS;using Sims3.Gameplay.Core;using Sims3.Gameplay.Interactions;using Sims3.Gameplay.Interfaces;
using Sims3.Gameplay.Objects.Appliances;using Sims3.Gameplay.Objects.Counters;using Sims3.Gameplay.Objects.ElanvrBusiness;using Sims3.Gameplay.Objects.PerformanceObjects;using Sims3.Gameplay.Roles;using Sims3.Gameplay.Skills;using Sims3.Gameplay.Utilities;using Sims3.SimIFace;using Elanvr.OpenForBusiness;
namespace Sims3.SimIFace{
 public class ResetException:Exception{}public struct ObjectGuid{public ulong Value;public ObjectGuid(ulong v){Value=v;}}public class DoesntRequireTuning:Attribute{}
 public class DateAndTime{public double M;}public enum TimeUnit{Minutes}public static class SimClock{public static double Now;public static DateAndTime CurrentTime(){return new DateAndTime{M=Now};}public static float ElapsedTime(TimeUnit u,DateAndTime s){return(float)(Now-s.M);}}
 public static class Simulator{public static Action OnSleep;public static void Sleep(uint t){SimClock.Now+=.25;if(OnSleep!=null)OnSleep();}}
}
namespace Sims3.UI{public static class UIUtils{public static string FormatMoney(int v){return "$"+v;}}}
namespace Sims3.Gameplay.Utilities{}
namespace Sims3.Gameplay.Interfaces{public interface IRoleGiver{Role CurrentRole{get;set;}}public interface ITendingPosture{}}
namespace Sims3.Gameplay.Roles{public class Role{public static int Removed;public IRoleGiver Giver;public void RemoveSimFromRole(){Removed++;Giver.CurrentRole=null;}}}
namespace Sims3.Gameplay.Interactions{
 public enum InteractionPriorityLevel{Zero,Autonomous,NonCriticalNPCBehavior,UserDirected,High}public struct InteractionPriority{public InteractionPriorityLevel Level;public float Value;public InteractionPriority(InteractionPriorityLevel l){Level=l;Value=0;}public InteractionPriority(InteractionPriorityLevel l,float v){Level=l;Value=v;}}
 public delegate string GreyedOutTooltipCallback();public enum ExitReason{Default}
 public class InteractionDefinition{public Func<GameObject,Sim,InteractionInstance> Make;public virtual InteractionInstance CreateInstance(GameObject t,Sim a,InteractionPriority p,bool auto,bool c){InteractionInstance i=Make(t,a);i.Target=t;i.Autonomous=auto;i.Priority=p;return i;}}
 public class InteractionInstance{public bool Hidden;public GameObject Target;public bool Autonomous;public InteractionPriority Priority;}
 public abstract class InteractionDefinition<A,T,I>:InteractionDefinition{protected abstract string GetInteractionName(A a,T t,InteractionObjectPair p);protected abstract bool Test(A a,T t,bool auto,ref GreyedOutTooltipCallback tip);public bool Ask(A a,T t,bool auto){GreyedOutTooltipCallback tip=null;return Test(a,t,auto,ref tip);}public string Name(A a,T t){return GetInteractionName(a,t,null);}}
 public abstract class Interaction<A,T>{public A Actor;public T Target;protected abstract bool Run();public bool Go(){return Run();}public int Entered;protected void StandardEntry(){Entered++;}protected void StandardExit(){Entered--;}}
}
namespace Sims3.Gameplay.Autonomy{public class InteractionObjectPair{public object InteractionDefinition,Target;public InteractionObjectPair(object d,object t){InteractionDefinition=d;Target=t;}}}
namespace Sims3.Gameplay.CAS{
 public class SimDescription{public static Dictionary<ulong,SimDescription> All=new Dictionary<ulong,SimDescription>();public static SimDescription Find(ulong id){SimDescription d;return All.TryGetValue(id,out d)?d:null;}public ulong SimDescriptionId;public Sim CreatedSim;public bool IsHuman=true,TeenOrAbove=true,YoungAdultOrAbove=true;}
 public class Household{public int FamilyFunds=1000;public void ModifyFamilyFunds(int v){FamilyFunds+=v;}}
}
namespace Sims3.Gameplay.Abstracts{public class GameObject{public static Dictionary<ulong,GameObject> All=new Dictionary<ulong,GameObject>();static ulong next=100;public ObjectGuid ObjectId;public bool HasBeenDestroyed,InWorld=true,IsOnHandTool;public Lot LotCurrent;public object Parent;public List<object> Added=new List<object>();public int Faded;
 public GameObject(){ObjectId=new ObjectGuid(next++);All[ObjectId.Value]=this;}public static GameObject GetObject(ObjectGuid id){GameObject o;return All.TryGetValue(id.Value,out o)?o:null;}
 public void AddInteraction(object d){Added.Add(d);}public void RemoveInteractionByType(object d){Added.Remove(d);}public void FadeOut(bool wait,bool destroy){Faded++;HasBeenDestroyed=destroy;}public void Destroy(){HasBeenDestroyed=true;}}}
namespace Sims3.Gameplay.Core{public class Lot{public bool IsCommunityLot,Venue=true;public bool IsResidentialLot{get{return !IsCommunityLot;}}public int GetMetaAutonomyType;public bool IsOpenVenue(){return Venue;}}}
namespace Sims3.Gameplay.ActorSystems{
 public class Posture{public InteractionInstance GetStandingTransition(){return null;}public object Container;public bool HasBeenCanceled;public void CancelPosture(Sim s){HasBeenCanceled=true;}}
 public class InteractionQueue{public bool AddNext(InteractionInstance i){return Add(i);}public List<InteractionInstance> InteractionList=new List<InteractionInstance>();public int Count{get{return InteractionList.Count;}}public bool Add(InteractionInstance i){InteractionList.Add(i);return true;}public void CancelInteraction(InteractionInstance i,bool b){InteractionList.Remove(i);}}
}
namespace Sims3.Gameplay.Skills{public enum SkillNames{Bartending}public class Skill{public int SkillLevel;public void ForceSkillLevelUp(int n){SkillLevel=n;}}public class SkillManager{public Skill Bar;public Skill AddElement(SkillNames n){if(Bar==null)Bar=new Skill();return Bar;}}public static class Bartending{public class BarData{public int SkillLevelRequired;}public static bool Allowed=true;public static int Need;public static bool TryGetBarData(int type,out BarData d){d=new BarData{SkillLevelRequired=Need};return true;}public static bool IsSimAllowedToBartend(Sim s,int type){return Allowed&&s.SkillManager.Bar!=null&&s.SkillManager.Bar.SkillLevel>=Need;}}}
namespace Sims3.Gameplay.Actors{public class Sim:GameObject{public SimDescription SimDescription;public InteractionQueue InteractionQueue=new InteractionQueue();public Posture Posture=new Posture();public SkillManager SkillManager=new SkillManager();public Household Household=new Household();public bool IsSelectable,IsFemale,Exit;public Lot LotHome;public int Funds;public bool Routes=true;
 public InteractionInstance CurrentInteraction{get{return InteractionQueue.Count==0?null:InteractionQueue.InteractionList[0];}}public bool RouteToObjectRadius(GameObject o,float r){return Routes;}public void LoopIdle(){}public bool HasExitReason(ExitReason r){return Exit;}public void ModifyFunds(int v){Funds+=v;}
 public static Sim New(ulong id,Lot lot){Sim s=new Sim{LotCurrent=lot,SimDescription=new SimDescription{SimDescriptionId=id}};s.SimDescription.CreatedSim=s;SimDescription.All[id]=s.SimDescription;return s;}}}
namespace Sims3.Gameplay.Objects.Counters{public class BarAdvanced:GameObject,IRoleGiver{public Role CurrentRole{get;set;}public Sim Bartender;public class Tend:InteractionInstance{}public class IdleTend:InteractionInstance{}
 public class OrderDrink:InteractionInstance{public static InteractionDefinition Singleton=new InteractionDefinition{Make=(t,a)=>new OrderDrink()};}public class OrderDrinkOnResidentalLot:OrderDrink{public new static InteractionDefinition Singleton=new InteractionDefinition{Make=(t,a)=>new OrderDrinkOnResidentalLot()};}
 public class Tending:Posture,ITendingPosture{}public void PushRoleStartingInteraction(Sim s){s.InteractionQueue.Add(new Tend{Target=this});}public static InteractionInstance GetIdleTendInteraction(BarAdvanced b,Sim s,InteractionPriority p,bool a,bool c){return new IdleTend{Target=b,Autonomous=a,Priority=p};}}}
namespace Sims3.Gameplay.Objects.Appliances{public class BaristaBarGlass:GameObject{}public class BaristaBar:GameObject,IRoleGiver{public Role CurrentRole{get;set;}public struct DrinkInfo{public int mDrinkType;public object mDrinkRecipe,mDrinkIngredient,mDrinkCustomRecipe;public string mDrinkIngredientName;}
 protected BaristaBarGlass CreateDrink(int t,object r,object i,string n,object c){return t==7&&n=="tea"?new BaristaBarGlass():null;}}}
namespace Sims3.Gameplay.Objects.PerformanceObjects{public class DJTurntable:GameObject{public class WatchDJForTips:InteractionInstance{}public enum DoPlays{PlayTrack}public static int[] kGenreUnlockLevels={0,0,2,4,0};public int RandomGenreIndex=4,Level;public Sim DJOwnerSim;public bool Playing;public bool IsPlayingMusic(){return Playing;}public int GetDJLevel(Sim s){return Level;}
 public class DoPlay:InteractionInstance{public int Genre;public class Definition:InteractionDefinition{public Definition(string n,DoPlays p,int g){Make=(t,a)=>new DoPlay{Genre=g};}}}}}
namespace Sims3.Gameplay.Objects.ElanvrBusiness{public class OFBWorkbench{}public class WorkbenchArtifact:GameObject{public bool InProgress,HiddenForPlay,Defective;public Sim User;public int Value=100,RecipeId=1;}public class CraftServo:WorkbenchArtifact{public ulong ServoCreatedId;}public class WorkbenchRobotDock:WorkbenchArtifact{public bool Packed;}}
namespace Elanvr.OpenForBusiness{
 public enum StaffJob{Sales,Cashier,Lemonade,Masseuse,Bartender,Barista,DJ}public enum VisitPhase{Browsing,Leaving}
 public class StaffData{public ulong SimId,VenuePostId;public StaffJob Job;public bool Quit,OnBreak,SentHome,Unassigned;}
 public class CustomerData{public int Purchases;}public class LedgerText{public LedgerText(string t,params object[] a){}}
 public class BusinessData{public ulong LotId=1;public bool Open=true,StaffOnDuty=true,PublicCommunity;public List<StaffData> Employees=new List<StaffData>();public int Revenue,Sales;public CustomerData Buyer=new CustomerData();public StaffData Employee(ulong id){return Employees.Find(e=>e.SimId==id);}public void Record(double n,LedgerText t,int v){}public CustomerData Customer(ulong id){return Buyer;}}
 public class VisitData{public Sim Sim;public ulong SimId{get{return Sim.SimDescription.SimDescriptionId;}}public VisitPhase Phase;public object DiningParty;public bool Locked;}
 public class BusinessSession{public BusinessData Business;public Lot Lot;public List<VisitData> Customers=new List<VisitData>();}
 public static class CustomerDuty{public static bool Protected(VisitData v){return v.Locked;}}
 public static class Registry{public static BusinessData B;public static Lot L;public static Sim Boss;public static Household H;public static Lot Lot(BusinessData b){return L;}public static BusinessData At(Lot l){return l==L?B:null;}public static Sim Owner(BusinessData b){return Boss;}public static Household Household(BusinessData b){return H;}public static bool Owns(Sim s,BusinessData b){return s.Household==H;}}
 public static class BusinessUI{public static bool Ordered;public static bool Called(Sim s,params Type[] own){return Ordered;}}
 public static class ModRemoval{public static bool InProgress;}
 public static class Bootstrap{public static int Generation=1,Notes,Errors;public static bool Ready=true;public static double Now;public static void Trace(string s){}public static void Error(string s,Exception e){Errors++;Console.WriteLine(s+e);}public static void Notify(Sim s,string t,bool bad){Notes++;}}
 public static class OFBLocalization{public static string Text(string s){return s;}}
 public static class WorkbenchCatalog{public static int SaleValue(int v,bool d){return d?v/2:v;}}public static class WorkbenchRobots{public static bool Packaged(GameObject o){return ((WorkbenchRobotDock)o).Packed;}}
 public class VenueAssign{public static object Singleton=new object();}
 public class VenueAttend:InteractionInstance{public static InteractionDefinition Singleton=new InteractionDefinition{Make=(t,a)=>new VenueAttend()};}
 public class VenueCoffee:InteractionInstance{public static object Singleton=new object();public static VenueCoffee Order(BaristaBar b,Sim s,object p,InteractionPriority l,bool a){return new VenueCoffee{Target=b,Autonomous=a,Priority=l};}}
}
public static class Localization{public static string LocalizeString(bool f,string k){return k;}}
public static class RandomUtil{public static int Roll;public static int GetInt(int a,int b){return Roll;}public static T GetRandomObjectFromList<T>(List<T> l){return l[l.Count-1];}}
static class VenuePostsTests{
 static int n;static void Check(bool ok,string why){n++;if(!ok)throw new Exception("FAIL: "+why);}
 static Lot lot;static BusinessData b;static StaffData e;static Sim w;static BusinessSession s;
 static void Reset(GameObject post,StaffJob job){Bootstrap.Generation++;Bootstrap.Now=1000;Bootstrap.Notes=0;Role.Removed=0;Bartending.Allowed=true;Bartending.Need=0;BusinessUI.Ordered=false;RandomUtil.Roll=0;lot=new Lot{IsCommunityLot=true};post.LotCurrent=lot;b=new BusinessData();Registry.B=b;Registry.L=lot;Registry.H=new Household();Registry.Boss=Sim.New(1,lot);Registry.Boss.Household=Registry.H;
  w=Sim.New(2,lot);e=new StaffData{SimId=2,Job=job,VenuePostId=post.ObjectId.Value};b.Employees.Add(e);s=new BusinessSession{Business=b,Lot=lot};}
 static InteractionInstance Last(Sim x){return x.CurrentInteraction;}
 static Sim Guest(ulong id){Sim g=Sim.New(id,lot);s.Customers.Add(new VisitData{Sim=g});return g;}
 static int Main(){try{
  foreach(StaffJob j in Enum.GetValues(typeof(StaffJob)))Check(VenueRules.Is(j)==((int)j>=4)&&VenueRules.Serves(j)==(j==StaffJob.Bartender||j==StaffJob.Barista),"jobs "+j);
  Check(VenueRules.CoffeePrice==25&&VenueRules.Charge(false,25)==25&&VenueRules.Charge(false,24)==0&&VenueRules.Charge(true,500)==0&&VenueRules.CanBuy(true,0)&&!VenueRules.CanBuy(false,24),"price");
  Check(VenueRules.Due(0,5,60)&&!VenueRules.Due(10,69,60)&&VenueRules.Due(10,70,60)&&VenueRules.Due(100,50,60),"rest");
  // Bar
  var bar=new BarAdvanced();Reset(bar,StaffJob.Bartender);bar.CurrentRole=new Role{Giver=bar};VenuePosts.Work(b,e,w);Check(Last(w)is BarAdvanced.Tend&&Role.Removed==1&&bar.CurrentRole==null,"tends in place of the native role");
  Check(VenuePosts.Duty(w,Last(w)),"the way to the bar survives the sweep");Reset(bar,StaffJob.Bartender);Bartending.Allowed=false;VenuePosts.Work(b,e,w);VenuePosts.Work(b,e,w);Check(Last(w)==null&&Bootstrap.Notes==1,"refused by the game: one notice");Reset(bar,StaffJob.Bartender);Bartending.Need=5;VenuePosts.Work(b,e,w);Check(Last(w)!=null&&w.SkillManager.Bar.SkillLevel==5&&Bootstrap.Notes==0,"the post teaches the level of the venue");w.SkillManager.Bar.SkillLevel=8;Check(VenuePosts.Train(w,bar)&&w.SkillManager.Bar.SkillLevel==8,"a higher level is kept");
  Reset(bar,StaffJob.Bartender);bar.Bartender=Registry.Boss;VenuePosts.Work(b,e,w);Check(Last(w)==null,"occupied bar");
  bar.Bartender=w;w.Posture=new BarAdvanced.Tending{Container=bar};VenuePosts.Work(b,e,w);Check(Last(w)is BarAdvanced.IdleTend&&VenuePosts.Duty(w,Last(w))&&VenuePosts.Waiting(w),"goes on tending");
  Sim g=Guest(10);VenuePosts.Tick(s);Check(Last(g)is BarAdvanced.OrderDrink&&!(Last(g)is BarAdvanced.OrderDrinkOnResidentalLot)&&Last(g).Autonomous&&g.Household.FamilyFunds==1000,"customer orders, nothing charged by the mod");
  g.InteractionQueue.InteractionList.Clear();VenuePosts.Tick(s);Check(Last(g)==null,"one round per ten minutes");Bootstrap.Now+=10;VenuePosts.Tick(s);Check(Last(g)==null,"three hours between drinks");Bootstrap.Now+=180;lot.IsCommunityLot=false;VenuePosts.Tick(s);Check(Last(g)is BarAdvanced.OrderDrinkOnResidentalLot,"home business");
  VenuePosts.Leave(w);Check(w.InteractionQueue.Count==0&&w.Posture.HasBeenCanceled,"leaves the bar");
  foreach(string f in new[]{"leaving","dining","locked","player","away","busy","child"}){Reset(bar,StaffJob.Bartender);bar.Bartender=w;w.Posture=new BarAdvanced.Tending{Container=bar};g=Guest(11);VisitData v=s.Customers[0];int before=0;if(f=="leaving")v.Phase=VisitPhase.Leaving;if(f=="dining")v.DiningParty=f;if(f=="locked")v.Locked=true;if(f=="player")g.IsSelectable=true;if(f=="away")g.LotCurrent=new Lot();if(f=="child")g.SimDescription.TeenOrAbove=false;if(f=="busy"){g.InteractionQueue.Add(new InteractionInstance());g.InteractionQueue.Add(new InteractionInstance());before=2;}VenuePosts.Tick(s);Check(g.InteractionQueue.Count==before,"never taken: "+f);}
  foreach(string f in new[]{"closed","break","roll","community"}){Reset(bar,StaffJob.Bartender);bar.Bartender=w;w.Posture=new BarAdvanced.Tending{Container=bar};g=Guest(12);if(f=="closed")b.Open=false;if(f=="break")e.OnBreak=true;if(f=="roll")RandomUtil.Roll=40;if(f=="community")b.PublicCommunity=true;VenuePosts.Tick(s);Check(Last(g)==null,"no order: "+f);}
  bar.Bartender=null;
  foreach(string f in new[]{"gone","moved","hand","none","ordered","teen","other"}){Reset(bar,StaffJob.Bartender);if(f=="gone")bar.HasBeenDestroyed=true;if(f=="moved")bar.LotCurrent=new Lot();if(f=="hand")bar.IsOnHandTool=true;if(f=="none")e.VenuePostId=0;if(f=="ordered")BusinessUI.Ordered=true;if(f=="teen")w.SimDescription.YoungAdultOrAbove=false;if(f=="other")e.Job=StaffJob.DJ;VenuePosts.Work(b,e,w);Check(Last(w)==null,"does not go: "+f);bar.HasBeenDestroyed=bar.IsOnHandTool=false;}
  // Barista
  var cafe=new BaristaBar();Reset(cafe,StaffJob.Barista);w.SimDescription.YoungAdultOrAbove=false;VenuePosts.Work(b,e,w);Check(Last(w)is VenueAttend&&Last(w).Priority.Level==InteractionPriorityLevel.High,"teen barista attends");
  g=Guest(20);VenuePosts.Tick(s);Check(Last(g)==null,"nobody orders before the barista is in place");VenuePosts.Enter(cafe,w);Bootstrap.Now+=10;VenuePosts.Tick(s);Check(Last(g)is VenueCoffee&&Last(g).Priority.Level==InteractionPriorityLevel.Autonomous,"customer orders coffee");
  Reset(cafe,StaffJob.Barista);VenuePosts.Enter(cafe,w);w.InteractionQueue.Add(new VenueAttend{Target=cafe});g=Guest(22);g.InteractionQueue.Add(new DJTurntable.WatchDJForTips());VenuePosts.Tick(s);InteractionInstance asked=g.InteractionQueue.InteractionList[g.InteractionQueue.Count-1];Check(asked is VenueCoffee&&asked.Priority.Level==InteractionPriorityLevel.NonCriticalNPCBehavior&&asked.Priority.Value==100,"the order outranks the DJ");
  Reset(cafe,StaffJob.Barista);VenuePosts.Enter(cafe,w);w.InteractionQueue.Add(new VenueAttend{Target=cafe});g=Guest(23);g.InteractionQueue.Add(new InteractionInstance{Target=bar});VenuePosts.Tick(s);Check(g.InteractionQueue.Count==1,"never taken from the bar");
  Reset(cafe,StaffJob.Barista);VenuePosts.Enter(cafe,w);w.InteractionQueue.Add(new VenueAttend{Target=cafe});g=Guest(20);VenuePosts.Tick(s);
  Check(VenuePosts.Pay(g,cafe)&&g.Household.FamilyFunds==975&&Registry.H.FamilyFunds==1025&&b.Revenue==25&&b.Sales==1&&b.Buyer.Purchases==1,"25 to the business");
  g.Household.FamilyFunds=24;Check(!VenuePosts.Pay(g,cafe)&&b.Revenue==25,"cannot pay");Check(VenuePosts.Pay(Registry.Boss,cafe)&&b.Revenue==25&&Registry.H.FamilyFunds==1025,"the owner's family drinks free");
  g.InteractionQueue.InteractionList.Clear();Bootstrap.Now+=200;VenuePosts.Tick(s);Check(Last(g)==null,"poor customers do not order");
  Check(VenuePosts.MayAttend(cafe,w)&&VenuePosts.MayAttend(cafe,Registry.Boss)&&!VenuePosts.MayAttend(cafe,g),"who may attend");e.OnBreak=true;Check(!VenuePosts.MayAttend(cafe,w),"break");e.OnBreak=false;b.Open=b.StaffOnDuty=false;Check(!VenuePosts.MayAttend(cafe,w)&&VenuePosts.MayAttend(cafe,Registry.Boss),"shift over");
  VenuePosts.Leave(w);Check(VenuePosts.Attendant(cafe)==null&&w.InteractionQueue.Count==0,"left");
  Reset(cafe,StaffJob.Barista);Registry.Boss.InteractionQueue.Add(new VenueAttend{Target=cafe});VenuePosts.Enter(cafe,Registry.Boss);g=Guest(21);VenuePosts.Work(b,e,w);Check(Last(w)==null,"one barista");VenuePosts.Tick(s);Check(Last(g)is VenueCoffee,"the owner serves too");
  Check(VenuePosts.Glass(cafe,new BaristaBar.DrinkInfo{mDrinkType=7,mDrinkIngredientName="tea"})!=null,"native cup through the protected method");
  // DJ
  var dj=new DJTurntable();Reset(dj,StaffJob.DJ);dj.Level=2;VenuePosts.Work(b,e,w);var set=Last(w)as DJTurntable.DoPlay;Check(set!=null&&set.Genre==2&&!set.Autonomous,"best unlocked style is allowed");dj.Level=-1;Reset(dj,StaffJob.DJ);VenuePosts.Work(b,e,w);Check(((DJTurntable.DoPlay)Last(w)).Genre==1,"beginner styles");
  VenuePosts.Tick(s);Check(Last(w)!=null,"the set goes on");BusinessUI.Ordered=true;VenuePosts.Tick(s);Check(Last(w)==null,"an order stops the set");
  foreach(string f in new[]{"playing","owned","venue"}){Reset(dj,StaffJob.DJ);dj.Playing=f=="playing";dj.DJOwnerSim=f=="owned"?w:null;lot.Venue=f!="venue";VenuePosts.Work(b,e,w);Check(Last(w)==null,"no set: "+f);}dj.Playing=false;dj.DJOwnerSim=null;
  for(int t=0;t<2;t++){VenuePosts.Bind(bar);VenuePosts.Bind(cafe);VenuePosts.Bind(dj);VenuePosts.Bind(w);}Check(bar.Added.Count==1&&cafe.Added.Count==3&&dj.Added.Count==1&&w.Added.Count==0,"menus once");
  // Wholesale
  var ask=(WorkbenchWholesale.Definition)WorkbenchWholesale.Singleton;Func<string,WorkbenchArtifact> make=f=>{Reset(new GameObject(),StaffJob.Sales);Bootstrap.Ready=true;WorkbenchArtifact p=f=="dock"||f=="packed"?new WorkbenchRobotDock{Packed=f=="packed"}:f=="servo"?new CraftServo{ServoCreatedId=9}:f=="newservo"?new CraftServo():new WorkbenchArtifact();w.LotCurrent=w.LotHome=p.LotCurrent=new Lot();
   if(f=="progress")p.InProgress=true;if(f=="bench")p.Parent=new OFBWorkbench();if(f=="used")p.User=Registry.Boss;if(f=="hidden")p.HiddenForPlay=true;if(f=="pocket")p.InWorld=false;if(f=="notmine")w.LotHome=new Lot();if(f=="business"){Registry.L=p.LotCurrent;}if(f=="community")p.LotCurrent.IsCommunityLot=true;if(f=="child")w.SimDescription.TeenOrAbove=false;return p;};
  foreach(string f in new[]{"","packed","newservo"}){var p=make(f);Check(ask.Ask(w,p,false)&&!ask.Ask(w,p,true),"offered, never by itself: "+f);}
  foreach(string f in new[]{"dock","servo","progress","bench","used","hidden","pocket","notmine","business","community","child"}){var p=make(f);Check(!ask.Ask(w,p,false),"not offered: "+f);var l=new List<InteractionObjectPair>();WorkbenchWholesale.Append(w,p,l);Check(l.Count==0,"menu "+f);}
  foreach(bool bad in new[]{false,true}){var p=make("");p.Defective=bad;Check(ask.Name(w,p).EndsWith(bad?"($50)":"($100)"),"price shown");var i=new WorkbenchWholesale{Actor=w,Target=p};Check(i.Go()&&w.Funds==(bad?50:100)&&p.Faded==1&&p.HasBeenDestroyed&&i.Entered==0,"sold "+bad);Check(!i.Go()&&w.Funds==(bad?50:100),"never twice");}
  {var p=make("");w.Exit=true;var i=new WorkbenchWholesale{Actor=w,Target=p};Check(!i.Go()&&w.Funds==0&&!p.HasBeenDestroyed&&p.User==null&&i.Entered==0,"cancelled");w.Exit=false;w.Routes=false;Check(!i.Go()&&p.User==null,"no route");w.Routes=true;Simulator.OnSleep=()=>{Registry.L=p.LotCurrent;};Check(!i.Go()&&w.Funds==0&&!p.HasBeenDestroyed,"a business opened meanwhile");Simulator.OnSleep=null;}
  Check(Bootstrap.Errors==0,"no exceptions");Console.WriteLine("PASS "+n+" venue post and wholesale checks");return 0;
 }catch(Exception x){Console.WriteLine(x);return 1;}}
}
