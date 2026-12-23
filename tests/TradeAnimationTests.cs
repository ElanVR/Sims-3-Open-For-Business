// Execute production animation ownership, accessory callbacks and checkout
// settlement gates against simulated native calls. Does not render TS3.
using System;using System.Collections.Generic;
using Elanvr.OpenForBusiness;using Sims3.Gameplay;using Sims3.Gameplay.Actors;using Sims3.Gameplay.Abstracts;using Sims3.Gameplay.Objects.ElanvrBusiness;using Sims3.SimIFace;
class TradeAnimationTests
{
 static int checks;static void Check(bool v,string message){if(!v)throw new Exception(message);checks++;}
 static CheckoutAnimationHost New(){Fake.Reset();return new CheckoutAnimationHost();}
 static bool RequestFailed(CheckoutAnimationHost host){try{host.PostAnimation();return false;}catch(SacsErrorException){return true;}}
 static void Clean(){Check(Fake.Props.TrueForAll(p=>p.HasBeenDestroyed&&p.Parent==null),"every temporary prop destroyed and unparented");Check(Fake.Drivers.TrueForAll(d=>d.Disposed&&d.Resets==1),"driver explicitly stopped and released exactly once");}
 static void Main(){
  CheckoutAnimationHost host=New();host.PostAnimation();Check(Market.Payments==1&&host.CurrentVisit.Completed,"successful original money sequence settles once");Check(host.Loops==2&&Fake.States.Contains("Loop1")&&Fake.States.Contains("Loop2"),"all basket articles processed before opening drawer");Check(Fake.Attachments.Contains("Cash:L")&&Fake.Attachments.Contains("Cash:R"),"original customer/cashier cash hand events");Clean();
  Check(Fake.Entries.Count==2&&Fake.Entries.Contains("x")&&Fake.Entries.Contains("y"),"native paired sequence enters only its two Sim participants");
  Check(Fake.ActorStates.Contains("$all:Money")&&Fake.Bindings.Contains("register")&&Fake.Bindings.Contains("customerCash")&&Fake.Bindings.Contains("cashierCash"),"payment requests all actors together and binds the three animated props");
  Check(Fake.ActorStates.TrueForAll(s=>s.StartsWith("$all:")),"one global request per phase; Sims and props never issue independent transitions");
  Check(Fake.ActorStates.Count==5&&Fake.ActorStates.FindAll(s=>s=="$all:Money").Count==1,"Start, two item loops, Money and Exit are each requested once");
  Check(Fake.ActorStates.Contains("$all:Exit"),"successful checkout executes global Stop state before disposal");
  Check(Fake.CashEvents=="301,302,201,202"&&Fake.NativeDoneIds.Contains(0x42207261u),"captured Esther cash event order plus literal native 0x42207261 completion settles without x/y end events");
  host=New();host.Target.SimDescription.Badge=2;host.Actor.SimDescription.Child=true;host.PostAnimation();Check(Fake.Graph=="ElanvrOFBCheckoutHighChild"&&Market.Payments==1,"child shopper selects original high-skill child sequence");Clean();
  host=New();host.Cancel=true;host.PostAnimation();Check(Market.Payments==0&&!host.CurrentVisit.Completed,"cancelled processing retains unpaid basket");Clean();
  Check(Fake.ActorStates.Contains("$all:Exit"),"failed item processing also stops every participant before retry");
  host.Cancel=false;host.PostAnimation();Check(Market.Payments==1&&host.CurrentVisit.Completed,"the same unpaid visit can retry using a fresh animation session");Clean();
  host=New();Fake.MissingEvent=302;host.PostAnimation();Check(Market.Payments==0,"missing money removal event cannot report a completed payment");Clean();
  host=New();Fake.MoneyPattern=1;host.PostAnimation();Check(Market.Payments==1&&Fake.Clock>=6,"cashier 301/302 may arrive first; wait for late customer 201/202 and its actual clip end");Clean();
  host=New();Fake.MoneyPattern=2;host.PostAnimation();Check(Market.Payments==1&&Fake.Clock>=6,"mixed 301/201 callbacks do not truncate either pending removal animation");Clean();
  host=New();Fake.DoneDelay=6;host.PostAnimation();Check(Market.Payments==1&&Fake.Clock>=6,"all cash markers alone cannot stop an unfinished body clip");Clean();
  host=New();Fake.MoneyPattern=2;Fake.MissingDone="$all";Check(RequestFailed(host)&&Market.Payments==0&&Fake.Clock>=60,"mock blocking native request throws when cash events lack timing completion");Clean();
  host=New();Fake.MoneyPattern=3;Check(RequestFailed(host)&&Market.Payments==0&&Fake.Clock>=60,"old loop completion before native Money entry cannot satisfy Money request");Clean();
  host=New();Fake.MoneyPattern=4;host.PostAnimation();Check(Market.Payments==1&&Fake.Clock==4,"native completion and late original cash removal are independent evidence");Clean();
  host=New();Fake.MoneyPattern=5;Check(RequestFailed(host)&&Market.Payments==0&&Fake.Clock>=60,"mock shared native request waits for its actual combined terminal");Clean();
  host=New();Fake.PendingLoopDone=true;Fake.MissingDone="$all";Check(RequestFailed(host)&&Market.Payments==0&&Fake.FlushedLoopDone&&Fake.Clock>=60,"pre-Money Flush drains old group completion before arming Money");Clean();
  host=New();Fake.MoneyPattern=1;Fake.CancelDuringWait=true;host.PostAnimation();Check(Market.Payments==0&&Fake.Clock==1,"cancelled event wait releases props and retains basket");Clean();
  host=New();Fake.MoneyPattern=1;Fake.QuitDuringWait=true;host.PostAnimation();Check(Market.Payments==0&&Fake.Clock==1,"world change during delayed callback wait cannot settle");Clean();
  host=New();Fake.CancelAt="Money";host.PostAnimation();Check(Market.Payments==0,"cancellation during final money animation cannot charge");Clean();
  host=New();Fake.QuitAt="Money";host.PostAnimation();Check(Market.Payments==0,"world change during final animation cannot charge");Clean();
  host=New();Fake.ThrowAt="Money";bool failed=false;try{host.PostAnimation();}catch(SacsErrorException){failed=true;}Check(failed&&Market.Payments==0,"animation abort preserves transaction");Clean();
  host=New();host.Actor.Left=new GameObject();failed=false;try{host.PostAnimation();}catch(InvalidOperationException){failed=true;}Check(failed&&Fake.Props.Count==0&&Market.Payments==0,"unrelated occupied hand is not replaced");
  host=New();Fake.FailFactoryAt=2;failed=false;try{host.PostAnimation();}catch(InvalidOperationException){failed=true;}Check(failed&&Market.Payments==0&&Fake.Props.Count==1,"second accessory factory failure rolls back first accessory");Clean();
  host=New();Fake.FailParent=true;host.PostAnimation();Check(Market.Payments==0,"failed hand attachment cannot settle");Clean();
  New();using(TradeAnimationSession idle=TradeAnimationSession.CashierIdle(new Sim())){Check(idle.Phase("Loop",false)&&Fake.Props.Count==0,"original cashier idle owns only its driver");}Clean();
  New();Sim worker=new Sim();using(TradeAnimationSession restock=TradeAnimationSession.Restock(worker)){Check(restock.Phase("Start",true)&&worker.Left!=null&&worker.Right!=null,"restock starts with both original accessories");Check(worker.Left.Label=="Clipboard"&&worker.Right.Label=="Pen","ANIM events 103/101 attach pad left and pen right");Check(!restock.RestockEventsComplete,"stock cannot appear before closing animation");Check(restock.Phase("Loop2",false)&&restock.Phase("End",true)&&restock.RestockEventsComplete,"end events close both accessories before stock commit");Check(worker.Left==null&&worker.Right==null,"end animation removes both hand props");}Clean();
  New();TradeAnimationSession interrupted=TradeAnimationSession.Restock(new Sim());interrupted.Phase("Start",true);interrupted.Dispose();interrupted.Dispose();Clean();
  New();BusinessAnimationProp stale=new BusinessAnimationProp{Label="Cash"};Fake.Props.Add(stale);Sim saved=new Sim();stale.ParentToSlot(saved,Slot.L);TradeAnimationSession.RecoverProps();Check(stale.HasBeenDestroyed&&saved.Left==null,"save recovery removes accessories from interrupted payment hands");
  Console.WriteLine(checks+" trade animation assertions passed (production ownership, events and settlement; native calls simulated)");
 }
}
public partial class CheckoutAnimationHost
{
 public bool IsMaster=true,Cancel;public Sim Actor=new Sim(),Target=new Sim();public BusinessRegister mRegister=new BusinessRegister();public VisitData CurrentVisit=new VisitData();public int Loops;
 bool DoTimedLoop(float minutes,ExitReason reason){Loops++;return !Cancel;}
}
public static class Fake
{
 public static List<BusinessAnimationProp>Props=new List<BusinessAnimationProp>();public static List<StateMachineClient>Drivers=new List<StateMachineClient>();public static List<string>States=new List<string>(),Attachments=new List<string>(),Entries=new List<string>(),ActorStates=new List<string>(),Bindings=new List<string>();public static List<uint>NativeDoneIds=new List<uint>();public static string Graph,ThrowAt,QuitAt,CancelAt,MissingDone,CashEvents;public static uint MissingEvent;public static int FailFactoryAt,MoneyPattern,DoneDelay;public static double Clock;public static bool FailParent,CancelDuringWait,QuitDuringWait,PendingLoopDone,FlushedLoopDone;
 public static void Reset(){Props.Clear();Drivers.Clear();States.Clear();Attachments.Clear();Entries.Clear();ActorStates.Clear();Bindings.Clear();NativeDoneIds.Clear();Graph=ThrowAt=QuitAt=CancelAt=MissingDone=null;CashEvents="";MissingEvent=0;FailFactoryAt=MoneyPattern=DoneDelay=0;Clock=0;FailParent=CancelDuringWait=QuitDuringWait=PendingLoopDone=FlushedLoopDone=false;Market.Payments=0;Bootstrap.Ready=true;}
}
namespace Elanvr.OpenForBusiness
{
 public static class Bootstrap{public static int Generation;public static bool Ready=true;public static double Now{get{return Fake.Clock;}}public static void Error(string s,Exception e){}public static void Trace(string s){}}
 public enum BadgeKind{Cashier}public class Talent{public int Level;public int Badge(BadgeKind k){return Level;}}public static class Registry{public static Talent Talents(ulong id){return new Talent{Level=SimDescription.ById[id].Badge};}}
 public class VisitData{public int BasketCount=2;public bool Completed;}
 public static class Market{public static int Payments;public static bool CanCheckout(VisitData v){return !v.Completed;}public static bool Sell(VisitData v,Sim cashier){if(!Fake.Drivers.TrueForAll(d=>d.Disposed))throw new Exception("payment driver must be released before settlement/bag cleanup");Payments++;v.Completed=true;return true;}}
}
namespace Sims3.SimIFace
{
 public interface IHasScriptProxy{}public class PersistableAttribute:Attribute{}public enum ProductVersion{BaseGame}public enum Slot{L,R}[Flags]public enum ExitReason{Default=0,Canceled=1,RouteFailed=2,SynchronizationFailed=4,InterruptionRequested=8}public enum HiddenFlags{Everything,Nothing}public class SacsErrorException:Exception{}public interface IEvent{uint EventId{get;}}public class SacsEvent:IEvent{public uint Id;public uint EventId{get{return Id;}}}public delegate void Handler(StateMachineClient sm,IEvent e);
 public static class ResourceUtils{public static uint HashString32(string s){uint h=2166136261u;foreach(char c in s)h=h*16777619u^(byte)c;return h;}}
 public static class Simulator{public static void Sleep(uint ticks){Fake.Clock++;if(Fake.QuitDuringWait)Bootstrap.Generation++;if(Fake.CancelDuringWait)foreach(var d in Fake.Drivers)d.CancelOwner();}}
 public class StateMachineClient:IDisposable
 {
  class Pending{public double At;public Action Callback;}
  Sim Owner;bool MoneyEnded;Dictionary<uint,Handler>Events=new Dictionary<uint,Handler>();Dictionary<uint,Handler>SacsEvents=new Dictionary<uint,Handler>();List<Pending>PendingEvents=new List<Pending>();public bool Disposed;public int Resets;
  public static StateMachineClient Acquire(Sim sim,string graph){Fake.Graph=graph;var driver=new StateMachineClient{Owner=sim};Fake.Drivers.Add(driver);return driver;}
  public void SetActor(string name,IHasScriptProxy obj){if(obj==null)throw new Exception("null actor");Fake.Bindings.Add(name);}
  public void AddPersistentSynchronousScriptEventHandler(uint id,Handler handler){Events[id]=handler;}public void EnterState(string name,string state){Fake.Entries.Add(name);}
  public void AddPersistentSacsEventHandler(uint subtype,Handler handler){SacsEvents[subtype]=handler;}
  void Schedule(double at,Action callback){PendingEvents.Add(new Pending{At=at,Callback=callback});}
  void Script(uint id){if(!Disposed&&id!=Fake.MissingEvent){Events[id](this,null);Fake.CashEvents+=(Fake.CashEvents==""?"":",")+id;}}
  void Done(string actor){if(!Disposed&&actor!=Fake.MissingDone){uint id=actor=="$all"?0x42207261u:ResourceUtils.HashString32(actor);Fake.NativeDoneIds.Add(id);SacsEvents[5](this,new SacsEvent{Id=id});if(actor=="$all"&&Fake.MoneyPattern!=3)MoneyEnded=true;}}
  void CompleteMoney(bool wait){int generation=Bootstrap.Generation;if(!wait)return;double began=Fake.Clock;while(!MoneyEnded&&!Owner.Cancelled&&generation==Bootstrap.Generation&&Fake.Clock-began<60){Simulator.Sleep(0);FlushEventQueue();}if(!MoneyEnded&&!Owner.Cancelled&&generation==Bootstrap.Generation)throw new SacsErrorException();}
  public void CancelOwner(){Owner.Cancelled=true;}
  public void FlushEventQueue(){foreach(Pending p in new List<Pending>(PendingEvents))if(p.At<=Fake.Clock){PendingEvents.Remove(p);p.Callback();}}
  public void RequestState(bool wait,string actor,string state){if(actor==null?(!Fake.Entries.Contains("x")||!Fake.Entries.Contains("y")):!Fake.Entries.Contains(actor))throw new Exception("actor did not enter graph");Fake.States.Add(state);Fake.ActorStates.Add((actor??"$all")+":"+state);if(state==Fake.CancelAt)Owner.Cancelled=true;if(state==Fake.ThrowAt)throw new SacsErrorException();if(state==Fake.QuitAt){Bootstrap.Generation++;return;}
   if(Fake.Graph=="ElanvrOFBRestock"&&actor=="x"){foreach(uint id in state=="Start"?new uint[]{103,101}:state=="End"?new uint[]{102,104}:new uint[0])Script(id);return;}
   if(Fake.PendingLoopDone&&state=="Loop2"){Schedule(Fake.Clock,delegate{Fake.FlushedLoopDone=true;if(!Disposed)SacsEvents[5](this,new SacsEvent{Id=0x42207261u});});}
   if(state!="Money")return;if(actor!=null)throw new Exception("paired Money must be a single global native request");
   // One shared graph dispatches all actor clips. "$all" is only this
   // fixture's display label for a null actor request; the native terminal
   // is the captured literal 0x42207261, not the hash of that label.
   // No invented per-x/y completion events are supplied by default.
   if(Fake.MoneyPattern==1){Script(301);Script(302);Schedule(2,delegate{Script(201);});Schedule(4,delegate{Script(202);});Schedule(6,delegate{Done("$all");});CompleteMoney(wait);return;}
   if(Fake.MoneyPattern==2){Script(301);Script(201);Schedule(3,delegate{Script(302);Script(202);});Schedule(6,delegate{Done("$all");});CompleteMoney(wait);return;}
   if(Fake.MoneyPattern==3){Done("$all");Schedule(2,delegate{Script(301);Script(201);});Schedule(4,delegate{Script(302);Script(202);});CompleteMoney(wait);return;}
   if(Fake.MoneyPattern==4){Script(301);Script(302);Done("$all");Schedule(2,delegate{Script(201);});Schedule(4,delegate{Script(202);});CompleteMoney(wait);return;}
   Script(301);Script(302);Script(201);Script(202);
   if(Fake.MoneyPattern==5){Done("x");Done("y");CompleteMoney(wait);return;}
   if(Fake.DoneDelay>0)Schedule(Fake.DoneDelay,delegate{Done("$all");});else Done("$all");
   CompleteMoney(wait);
  }
  public void Reset(){Resets++;}public void Dispose(){Disposed=true;}
 }
 public static class Objects{public static void EnableDropShadow(object id,bool value){}}
}
namespace Sims3.Gameplay.Interfaces{public interface IActor{}}
namespace Sims3.Gameplay.Autonomy{public class InteractionObjectPair{public string Name;}}
namespace Sims3.Gameplay.Abstracts
{
 public class GameObject:IHasScriptProxy{public string Label;public object ObjectId;public bool HasBeenDestroyed;public GameObject Parent;public HiddenFlags Hidden;public virtual void OnStartup(){}public virtual bool HandToolAllowUserPickup(){return true;}public virtual bool IsLiveDraggingEnabled(){return true;}public virtual bool CanBeSold(){return true;}public virtual List<Sims3.Gameplay.Autonomy.InteractionObjectPair> GetAllInteractionsForActor(Sims3.Gameplay.Interfaces.IActor a){return new List<Sims3.Gameplay.Autonomy.InteractionObjectPair>{new Sims3.Gameplay.Autonomy.InteractionObjectPair{Name="native"}};}public virtual string GetLocalizedName(){return "Object";}public uint[] GetFootprintNameHashes(){return new uint[0];}public void DisableFootprint(uint hash){}public void SetHiddenFlags(HiddenFlags flags){Hidden=flags;}public void AddToWorld(){}public void Destroy(){HasBeenDestroyed=true;}public bool ParentToSlot(Sim sim,Slot slot){if(Fake.FailParent)return false;Parent=sim;if(slot==Slot.L){if(sim.Left!=null)return false;sim.Left=this;}else{if(sim.Right!=null)return false;sim.Right=this;}Fake.Attachments.Add(Label+":"+slot);return true;}public void UnParent(){Sim sim=Parent as Sim;if(sim!=null){if(sim.Left==this)sim.Left=null;if(sim.Right==this)sim.Right=null;}Parent=null;}}
}
namespace Sims3.Gameplay.Actors
{
 public class SimDescription{static ulong Last;public static Dictionary<ulong,SimDescription>ById=new Dictionary<ulong,SimDescription>();public bool Child;public int Badge;public ulong SimDescriptionId;public string FullName="Cliente de prueba";public SimDescription(){SimDescriptionId=++Last;ById.Add(SimDescriptionId,this);}}
 public class Sim:GameObject{public SimDescription SimDescription=new SimDescription();public bool Cancelled;public ExitReason ExitReason{get{return Cancelled?ExitReason.Canceled:ExitReason.Default;}}public bool HasExitReason(ExitReason reason){return Cancelled;}public GameObject Left,Right;public GameObject GetObjectInLeftHand(){return Left;}public GameObject GetObjectInRightHand(){return Right;}public static class ContainmentSlots{public const Slot LeftHand=Slot.L,RightHand=Slot.R;}}
}
namespace Sims3.Gameplay
{
 public static class Queries{public static T[]GetObjects<T>()where T:GameObject{var result=new List<T>();foreach(var p in Fake.Props)if(p is T)result.Add(p as T);return result.ToArray();}}
 public static class GlobalFunctions{public static GameObject CreateObjectOutOfWorld(string name,ProductVersion product){if(Fake.FailFactoryAt==Fake.Props.Count+1)return null;BusinessAnimationProp prop=new BusinessAnimationProp{Label=name.Replace("ElanvrOFBProp","")};Fake.Props.Add(prop);return prop;}}
}
namespace Sims3.Gameplay.Objects.ElanvrBusiness{public class BusinessRegister:GameObject{}}

namespace Sims3.Gameplay.Objects.ElanvrBusiness{public class WorkbenchRobotBody:Sims3.Gameplay.Abstracts.GameObject{public override string GetLocalizedName(){return "robot";}public override List<Sims3.Gameplay.Autonomy.InteractionObjectPair> GetAllInteractionsForActor(Sims3.Gameplay.Interfaces.IActor a){return new List<Sims3.Gameplay.Autonomy.InteractionObjectPair>{new Sims3.Gameplay.Autonomy.InteractionObjectPair{Name="robot"}};}}}
