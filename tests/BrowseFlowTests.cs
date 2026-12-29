using System;using System.Collections.Generic;using Elanvr.OpenForBusiness;using Sims3.Gameplay.Abstracts;using Sims3.Gameplay.Actors;using Sims3.Gameplay.Interactions;using Sims3.Gameplay.Interfaces;using Sims3.SimIFace;
class BrowseFlowTests
{
 static int checks;static void Check(bool value,string why){if(!value)throw new Exception(why);checks++;}
 static void Reset(){Bootstrap.Ready=true;Bootstrap.Generation=4;World.Business=new BusinessData{Open=true};World.Target=new GameObject();World.Stock=new StockData{Available=true,Display=World.Target};World.Actor=new Sim();World.Visit=new VisitData{Sim=World.Actor,Business=World.Business,Phase=VisitPhase.Browsing,Stock=World.Stock,Shopping=new CustomerBrain{Initialized=true,Interest=98}};World.Session=new BusinessSession();World.Route=World.View=World.Loop=World.Dialog=null;World.Takes=World.Decisions=World.InterestUpdates=World.Hides=0;World.Affordable=World.TakeSucceeds=true;World.ViewSucceeds=World.LoopSucceeds=true;World.FindVisit=true;World.Auto=false;World.Queues=World.Carries=World.Dialogs=0;World.Carry=null;}
 static bool Run(){return new Browse().RunTest(World.Actor,World.Target,new Browse.Definition{Stock=World.Stock});}
 static void Main(){Reset();Check(Run()&&World.Takes==1&&World.Decisions==1,"completed production browse transfers once after interest reaches threshold");
 Reset();World.Route=delegate{Bootstrap.Generation++;};Check(!Run()&&World.Takes==0&&World.InterestUpdates==0&&World.Hides==0,"world switch during routing cannot mutate interest or buy goods");
 Reset();World.Target=new Viewable();World.Stock.Display=World.Target;World.View=delegate{Bootstrap.Generation++;};Check(!Run()&&World.InterestUpdates==0&&World.Takes==0,"world switch during original browse Start cannot advance stale interest");
 Reset();World.Loop=delegate{Bootstrap.Generation++;};Check(!Run()&&World.Takes==0&&World.Decisions==0,"world switch during a browsing yield cannot take or decide");
 Reset();World.Loop=delegate{World.Visit.Stock=new StockData{Available=true};};Check(!Run()&&World.Takes==0&&World.Decisions==0,"suggested replacement cannot cause purchase of the old product");
 Reset();World.Loop=delegate{World.Business.Open=false;};Check(!Run()&&World.Takes==0,"closure during browsing cancels purchase");
 Reset();World.Loop=delegate{World.Stock.Available=false;};Check(!Run()&&World.Takes==0,"another buyer removing the product cancels purchase");
 Reset();World.Actor.IsSelectable=true;World.Auto=true;World.Dialog=delegate{Bootstrap.Generation++;};Check(!Run()&&World.Takes==0,"world switch while confirmation is displayed cannot commit a stale purchase");
 Reset();World.Actor.IsSelectable=true;World.Auto=true;World.Dialog=delegate{World.FindVisit=false;};Check(!Run()&&World.Takes==0,"visit removed while confirming cannot take stock");
 Reset();World.Affordable=false;Check(Run()&&World.Takes==0&&World.Decisions==1,"unaffordable purchase becomes a rejection instead of removing stock");
 Reset();World.TakeSucceeds=false;Check(!Run()&&World.Takes==1&&World.Decisions==0,"failed escrow creation cannot record a successful purchase");
 Reset();World.LoopSucceeds=false;Check(!Run()&&World.Takes==0,"cancelled animation never commits a purchase");
 Reset();World.Stock.Clothing=true;Check(!Run()&&World.Takes==0,"Generic browse never sells clothing stock as a physical object");Reset();World.Target=new PermanentClothingFixture();World.Stock.Display=World.Target;World.Stock.Clothing=false;Check(!Run()&&World.Takes==0,"Stale generic browse cannot sell a permanent clothing fixture");
 Reset();World.Actor.IsSelectable=true;World.Visit.Shopping.Interest=-40;Check(Run()&&World.Takes==1&&World.Queues==1&&World.Carries==1&&World.InterestUpdates==0&&World.Dialogs==0&&World.Visit.Phase==VisitPhase.WaitingForCheckout,"directed active purchase skips interest and confirmation and enters checkout");
 Reset();World.Actor.IsSelectable=true;World.Affordable=false;Check(!Run()&&World.Takes==0&&World.Queues==0,"directed purchase without funds cannot reserve or queue");
 Reset();World.Actor.IsSelectable=true;World.TakeSucceeds=false;Check(!Run()&&World.Queues==0,"failed directed escrow cannot queue payment");
 Reset();World.Actor.IsSelectable=true;World.Route=delegate{World.FindVisit=false;};Check(!Run()&&World.Takes==0&&World.Queues==0,"directed purchase revalidates session after routing");
 Reset();World.Actor.IsSelectable=true;World.Carry=delegate{Bootstrap.Generation++;};Check(Run()&&World.Queues==0,"world switch while preparing bag cannot enqueue stale payment");
 Reset();Check(Run()&&World.InterestUpdates>0&&World.Queues==0,"NPC consideration remains in its original interest flow");
 Console.WriteLine(checks+" browse interruption assertions passed (production interaction, simulated native yields and dialogs)");}
}
namespace Sims3.SimIFace{public enum ExitReason{Default}public class ResetException:Exception{}}
namespace Sims3.Gameplay.Interfaces{public interface IViewable{}}
namespace Sims3.Gameplay.Abstracts{public class GameObject{}}
namespace Sims3.Gameplay.Actors{public class Sim{public bool IsSelectable;public bool RouteToObjectRadius(GameObject target,float radius){if(World.Route!=null)World.Route();return true;}}}
namespace Sims3.Gameplay.Interactions{public class InteractionInstance{public bool RunInteraction(){if(World.View!=null)World.View();return World.ViewSucceeds;}}public class DummyDefinition{public InteractionInstance CreateInstance(object target,object actor,object priority,bool a,bool b){return new InteractionInstance();}}}
namespace Sims3.UI{public static class TwoButtonDialog{public static bool Show(string title,string yes,string no){World.Dialogs++;if(World.Dialog!=null)World.Dialog();return true;}}}
namespace Elanvr.OpenForBusiness{
 public class Viewable:GameObject,IViewable{}public static class ViewObjects{public static DummyDefinition Singleton=new DummyDefinition();}
 public static class World{public static BusinessData Business;public static StockData Stock;public static GameObject Target;public static Sim Actor;public static VisitData Visit;public static BusinessSession Session;public static Action Route,View,Loop,Dialog,Carry;public static bool Auto;public static int Queues,Carries,Dialogs;public static int Takes,Decisions,InterestUpdates,Hides;public static int Recoveries;public static bool Affordable,TakeSucceeds,ViewSucceeds,LoopSucceeds,FindVisit;}
 public class BusinessData{public bool Open;}public class StockData{public GameObject Shown{get{return Display;}}public bool Pets;public bool Available,Clothing;public GameObject Display;public string Name="Product";public int Value=100;}public enum VisitPhase{Browsing,WaitingForCheckout}
 public class VisitData{public CustomerActivity Activity;public Sim Sim;public ulong SimId=1;public BusinessData Business;public VisitPhase Phase;public StockData Stock;public CustomerBrain Shopping;public bool Completed;public double NextAction;public int BasketCount;public Sims3.Gameplay.Abstracts.GameObject ShoppingBag;}
 public static class Bootstrap{public static bool Ready;public static int Generation;public static double Now;public static void Notify(Sim s,string t,bool bad){}public static void Error(string name,Exception e){throw e;}}
 public static class Registry{public static StockData StockFor(GameObject o){return World.Stock;}public static BusinessData ForStock(StockData s){return World.Business;}public static bool Owns(Sim s,BusinessData b){return false;}}
 public class BusinessSession{public VisitData AdmitPlayer(Sim s){return World.Visit;}public VisitData Admit(Sim s){return World.Visit;}public bool IsReserved(StockData s,VisitData v){return false;}public VisitData Find(ulong id){return World.FindVisit?World.Visit:null;}public void BeginCheckout(VisitData v){World.Queues++;v.Phase=VisitPhase.WaitingForCheckout;}}
 public static class Market{public static BusinessSession Session(BusinessData b,bool create){return World.Session;}public static bool TakeForBasket(VisitData v,StockData s){World.Takes++;if(World.TakeSucceeds)v.BasketCount++;return World.TakeSucceeds;}}
 public static class CustomerBehaviour{public static CustomerBrain Brain(VisitData v){return v.Shopping;}public static int OfferedPrice(VisitData v,StockData s){return 100;}public static void Interest(VisitData v,StockData s,bool advance){World.InterestUpdates++;if(advance)v.Shopping.Interest=99;}public static bool Afford(VisitData v,StockData s){return World.Affordable;}public static void Decision(VisitData v,StockData s,bool buy){World.Decisions++;}public static bool WantsToLeave(VisitData v){return false;}}
 public static class CustomerIndicators{public static void Refresh(VisitData v){}public static void Hide(VisitData v){World.Hides++;}}public static class CustomerBasket{public static void EnsureCarry(VisitData v){World.Carries++;if(World.Carry!=null)World.Carry();}public static void DeferCarryRecovery(VisitData v){World.Recoveries++;}}
 public static class BusinessRules{public static int[] CustomerCaps=new int[11];}
 public partial class Browse{public class Definition{public StockData Stock;}Sim Actor;GameObject Target;object InteractionDefinition;bool Autonomous{get{return World.Auto;}}object GetPriority(){return null;}void StandardEntry(bool add){}void BeginCommodityUpdates(){}void StandardExit(bool remove){}void EndCommodityUpdates(bool b){}bool DoTimedLoop(float time,ExitReason reason){if(World.Loop!=null)World.Loop();return World.LoopSucceeds;}public bool RunTest(Sim actor,GameObject target,Definition d){Actor=actor;Target=target;InteractionDefinition=d;return Run();}}
}

namespace Elanvr.OpenForBusiness{public static class ClothingRetail{public static bool IsFixture(Sims3.Gameplay.Abstracts.GameObject o){return o is PermanentClothingFixture;}}public class PermanentClothingFixture:Sims3.Gameplay.Abstracts.GameObject{}}

// The scene boundary yields at source Start / each finite browse loop. The
// asset reader and production protocol are verified by the versioned gate.
namespace Elanvr.OpenForBusiness{public static class BusinessSoloScene{
 public static string Height(Sims3.Gameplay.Actors.Sim actor,Sims3.Gameplay.Abstracts.GameObject obj){return "med";}
 public static bool Play(object owner,Sims3.Gameplay.Actors.Sim actor,string label){if(label.EndsWith("start")){if(World.View!=null)World.View();return World.ViewSucceeds;}if(label.Contains("loop")){if(World.Loop!=null)World.Loop();return World.LoopSucceeds;}return true;}
}}
