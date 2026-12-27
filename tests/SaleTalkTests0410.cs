using System;using System.Collections.Generic;using Elanvr.OpenForBusiness;using Sims3.Gameplay.Actors;using Sims3.Gameplay.Socializing;using Sims3.Gameplay.Abstracts;using Sims3.SimIFace;
class SaleTalkTests0410{
 static int checks;static void Check(bool yes,string why){if(!yes)throw new Exception(why);checks++;}
 static void Money()
 {
  for(int badge=0;badge<=3;badge++)Check(CustomerCantAffordRules.Accepted(badge)==(badge>=2),"silver badge "+badge);
  VisitData v=new VisitData();StockData s=new StockData{CatalogKey=7};CustomerBehaviour.Price=200;CustomerBehaviour.Funds=199;
  Check(CustomerAttention.CannotPay(v,s),"one simoleon short");CustomerBehaviour.Funds=200;Check(!CustomerAttention.CannotPay(v,s),"exact money is enough");CustomerBehaviour.Funds=0;
  Check(!CustomerAttention.CannotPay(null,s)&&!CustomerAttention.CannotPay(v,null),"nothing to buy");s.Available=false;Check(!CustomerAttention.CannotPay(v,s),"sold out");s.Available=true;
  v.Completed=true;Check(!CustomerAttention.CannotPay(v,s),"already paid");v.Completed=false;v.Business.PublicClothing=true;Check(!CustomerAttention.CannotPay(v,s),"public clothing");v.Business.PublicClothing=false;
  RestaurantCustomers.Table=new object();Check(!CustomerAttention.CannotPay(v,s),"dining keeps its own rules");RestaurantCustomers.Table=null;
  foreach(bool good in new bool[]{true,false}){
   Sim seller=new Sim(),customer=new Sim();v.Stock=good?s:null;CustomerBehaviour.Current=new CustomerBrain{NeedsHelp=true,HelpStarted=9};CustomerReview.Total=0;CustomerBehaviour.Refused=null;Bootstrap.Notices=0;seller.IsSelectable=good;
   CustomerAttention.ApplyCantAfford(seller,customer,v,s,good);CustomerBrain b=CustomerBehaviour.Current;
   Check(CustomerReview.Total==(good?25:-50),"loyalty");Check(Relationship.Get(seller,customer,true).LTR.Liking==(good?4:-7),"relationship");
   Check(!b.NeedsHelp&&b.HelpStarted==0&&v.Stock==null&&CustomerBehaviour.Refused==s,"the product is dropped");Check(good||b.ProductKey==7,"a suggested product is the one refused");Check(Bootstrap.Notices==(good?1:0),"only the player's Sims notify");
  }
 }
 static void Tune()
 {
  foreach(double like in new double[]{-100,0,29.9,30,100})foreach(double mood in new double[]{-50,9.9,10,80}){
   Sim actor=new Sim(),servo=new Sim();WorkbenchServoNeeds.States.Clear();WorkbenchServoNeeds.States[servo]=new WorkbenchServoState();servo.MoodManager.MoodValue=(float)mood;Relationship.Get(servo,actor,true).LTR.Liking=(float)like;
   bool good=like>=30&&mood>=10;WorkbenchServoTuneUp a=new WorkbenchServoTuneUp{Actor=actor,Target=servo};Check(a.Execute(),"runs");
   Check(OriginalBusinessSocial.Label=="TuneUp"+(good?"Accept":"Reject"),"scene "+like+" "+mood);Check(Math.Abs(Relationship.Get(actor,servo,true).LTR.Liking-(float)like-(good?4:-6))<.001,"relationship result");
   Check(OriginalBusinessSocial.Held&&!OriginalBusinessSocial.After&&GameObject.Last.HasBeenDestroyed&&GameObject.Last.Parent==null,"screwdriver only between events and then gone");
  }
  Sim x=new Sim(),y=new Sim();WorkbenchServoState st=new WorkbenchServoState();Check(!WorkbenchServoTuneUp.Eligible(x,y),"only a Servo");WorkbenchServoNeeds.States[y]=st;Check(WorkbenchServoTuneUp.Eligible(x,y),"free Servo");
  WorkbenchServoNeeds.States[x]=st;Check(!WorkbenchServoTuneUp.Eligible(x,x),"not itself");
  st.Broken=true;Check(!WorkbenchServoTuneUp.Eligible(x,y),"broken");st.Broken=false;st.PoweredDown=true;Check(!WorkbenchServoTuneUp.Eligible(x,y),"off");st.PoweredDown=false;
  x.SimDescription.YoungAdultOrAbove=false;Check(!WorkbenchServoTuneUp.Eligible(x,y),"teens never flirt with adults");x.SimDescription.YoungAdultOrAbove=true;y.SimDescription.YoungAdultOrAbove=false;Check(!WorkbenchServoTuneUp.Eligible(x,y),"nor adults with teens");y.SimDescription.YoungAdultOrAbove=true;
  x.SimDescription.IsHuman=false;Check(!WorkbenchServoTuneUp.Eligible(x,y),"pets");x.SimDescription.IsHuman=true;x.Genealogy.Related=true;Check(!WorkbenchServoTuneUp.Eligible(x,y),"family");x.Genealogy.Related=false;
  y.LotCurrent=new object();Check(!WorkbenchServoTuneUp.Eligible(x,y),"another lot");y.LotCurrent=x.LotCurrent;Bootstrap.Ready=false;Check(!WorkbenchServoTuneUp.Eligible(x,y),"mod stopped");Bootstrap.Ready=true;
  float before=Relationship.Get(x,y,true).LTR.Liking;OriginalBusinessSocial.Fail=true;Check(!new WorkbenchServoTuneUp{Actor=x,Target=y}.Execute()&&Relationship.Get(x,y,true).LTR.Liking==before&&GameObject.Last.HasBeenDestroyed,"a cancelled scene changes nothing");OriginalBusinessSocial.Fail=false;
  x.Hand=new GameObject();Check(new WorkbenchServoTuneUp{Actor=x,Target=y}.Execute()&&!OriginalBusinessSocial.Held,"an occupied hand keeps its object");
 }
 static int Main(){try{Money();Tune();Console.WriteLine("Can't afford and tune-up PASS; checks="+checks+"; native_game_executed=false");return 0;}catch(Exception e){Console.Error.WriteLine(e);return 1;}}
}
namespace Elanvr.OpenForBusiness{
 public static class Bootstrap{public static bool Ready=true;public static int Generation,Notices;public static void Trace(string t){}public static void Notify(Sim s,string t,bool e){Notices++;}}
 public static class OFBLocalization{public static string Text(string s,params object[] a){return s;}}public static class ModRemoval{public static bool InProgress;}
 public static class BusinessRules{public static int[] CustomerCaps=new int[11];} public class BusinessData{public bool PublicClothing;}public class StockData{public bool Available=true;public ulong CatalogKey;}public class VisitData{public BusinessData Business=new BusinessData();public bool Completed;public StockData Stock;public ulong SimId;}
 public static class CustomerBehaviour{public static int Price,Funds;public static CustomerBrain Current=new CustomerBrain();public static StockData Refused;public static CustomerBrain Brain(VisitData v){return Current;}public static int OfferedPrice(VisitData v,StockData s){return Price;}public static int Budget(VisitData v){return Funds;}public static bool Afford(VisitData v,StockData s){return Price<=Funds;}public static void Decision(VisitData v,StockData s,bool bought){Refused=bought?null:s;}}
 public static class RestaurantCustomers{public static object Table;public static object Considering(VisitData v){return Table;}}public static class CustomerProductSelection{public static void Describe(StockData s){}}
 public static class CustomerReview{public static int Total;public static void Change(VisitData v,int n){Total+=n;}}
 public class WorkbenchServoState{public bool Broken,PoweredDown;}public static class WorkbenchServoNeeds{public static Dictionary<Sim,WorkbenchServoState> States=new Dictionary<Sim,WorkbenchServoState>();public static WorkbenchServoState Find(Sim s){WorkbenchServoState r;return States.TryGetValue(s,out r)?r:null;}}
 public abstract class OriginalBusinessSocial:SocialInteractionA{public static bool Fail,Held,After;public static string Label;protected virtual bool OriginalProps(StateMachineClient d){return true;}
  protected bool OriginalScene(Func<string> choose,string follow){Label=choose();if(Label==null)return false;StateMachineClient d=new StateMachineClient();if(!OriginalProps(d)||d.Actors!=1)return false;GameObject t=GameObject.Last;if(Fail)return false;d.Fire(101);Held=t.Parent==Actor&&t.Flags==HiddenFlags.Nothing;d.Fire(102);After=t.Parent!=null||t.Flags==HiddenFlags.Nothing;return true;}}
}
namespace Sims3.SimIFace{public class PersistableAttribute:Attribute{public PersistableAttribute(bool v){}}[Flags]public enum HiddenFlags{Nothing=0,Everything=1}public enum ProductVersion{BaseGame}public interface IEvent{}
 public delegate void Handler(StateMachineClient s,IEvent e);public class StateMachineClient{public int Actors;Dictionary<uint,Handler> on=new Dictionary<uint,Handler>();public void SetActor(string n,object o){if(n=="tool"&&o!=null)Actors++;}public void AddPersistentSynchronousScriptEventHandler(uint id,Handler h){on[id]=h;}public void Fire(uint id){on[id](this,null);}}}
namespace Sims3.Gameplay{public static class GlobalFunctions{public static object CreateObjectOutOfWorld(string n,ProductVersion v){return n=="OFB_WorkbenchScrewdriver"?GameObject.Last=new GameObject():null;}}}
namespace Sims3.Gameplay.Abstracts{public class GameObject{public static GameObject Last;public object Parent;public bool HasBeenDestroyed;public HiddenFlags Flags;public void SetHiddenFlags(HiddenFlags f){Flags=f;}public void SetPosition(int p){}public void AddToWorld(){}public bool ParentToSlot(Sim s,Sim.ContainmentSlots c){Parent=s;s.Hand=this;return true;}public void UnParent(){Sim s=Parent as Sim;if(s!=null)s.Hand=null;Parent=null;}public void Destroy(){HasBeenDestroyed=true;}}}
namespace Sims3.Gameplay.Core{public class Empty{}}
namespace Sims3.Gameplay.Autonomy{public class DoesntRequireTuningAttribute:Attribute{}}
namespace Sims3.Gameplay.Interactions{public class InteractionInstance{public void Init(ref InteractionInstanceParameters p){}public virtual void Cleanup(){}}public struct InteractionInstanceParameters{}public class InteractionObjectPair{}public delegate string GreyedOutTooltipCallback();}
namespace Sims3.Gameplay.Actors{public class SimDesc{public ulong SimDescriptionId;public bool IsHuman=true,YoungAdultOrAbove=true;}public class Mood{public float MoodValue;}public class Genealogy{public bool Related;public bool IsSufficientlyRelatedToRuleOutRomance(Genealogy g){return Related||g.Related;}}
 public class Sim{public enum ContainmentSlots{RightHand}static object Lot=new object();public object LotCurrent=Lot;public bool HasBeenDestroyed,IsSleeping,IsSelectable;public int Position;public string FullName="";public GameObject Hand;public SimDesc SimDescription=new SimDesc();public Mood MoodManager=new Mood();public Genealogy Genealogy=new Genealogy();public object GetContainedObject(ContainmentSlots s){return Hand;}}}
namespace Sims3.Gameplay.Socializing{public class Ltr{public float Liking;public void UpdateLiking(float f){Liking+=f;}}public class Stc{public bool InNegativeContext;}
 public class Relationship{public Ltr LTR=new Ltr();public Stc STC=new Stc();static Dictionary<string,Relationship> all=new Dictionary<string,Relationship>();public static Relationship Get(Sim a,Sim b,bool make){int x=a.GetHashCode(),y=b.GetHashCode();string k=Math.Min(x,y)+"/"+Math.Max(x,y);Relationship r;if(!all.TryGetValue(k,out r))all[k]=r=new Relationship();return r;}}
 public class SocialInteractionA:Sims3.Gameplay.Interactions.InteractionInstance{public Sim Actor,Target;protected virtual bool Run(){return false;}public bool Execute(){return Run();}
  public class Definition{public Definition(string n,string[] p,object o,bool b){}protected virtual string GetInteractionName(Sim a,Sim t,Sims3.Gameplay.Interactions.InteractionObjectPair p){return "";}protected virtual Sims3.Gameplay.Interactions.InteractionInstance CreateInstance(ref Sims3.Gameplay.Interactions.InteractionInstanceParameters p){return null;}protected virtual bool Test(Sim a,Sim t,bool auto,ref Sims3.Gameplay.Interactions.GreyedOutTooltipCallback c){return false;}}}}
