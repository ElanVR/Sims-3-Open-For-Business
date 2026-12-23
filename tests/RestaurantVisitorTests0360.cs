using System;using System.Collections.Generic;using Elanvr.OpenForBusiness;
using Sims3.Gameplay.Abstracts;using Sims3.Gameplay.Actors;using Sims3.SimIFace;
class RestaurantVisitorTests0360{
 static int checks;static RestaurantParty party;static RestaurantDiner guest,companion;static Sim waiter;static RestaurantNativeAction action;
 static void Check(bool b,string s){checks++;if(!b)throw new Exception(s);}
 static void Setup(bool visitor){
  party=new RestaurantParty{VisitorFlow=visitor,PlayerParty=true,WaiterId=3,Stage=RestaurantStage.WaitingOrder,Business=new BusinessData()};
  guest=new RestaurantDiner{SimId=1,Sim=new Sim(1)};companion=new RestaurantDiner{SimId=2,Sim=new Sim(2)};party.Diners.Add(guest);party.Diners.Add(companion);
  waiter=new Sim(3);action=new RestaurantNativeAction{Actor=waiter,Target=new GameObject(),Data=new Data{Party=party,Task=RestaurantTask.TakeOrder}};waiter.CurrentInteraction=action;
  RestaurantFlow.Owned=action;RestaurantFlow.Assigned=true;RestaurantOrderScene.Plays=0;RestaurantOrderScene.Result=true;RestaurantMenuDialog.Accept=true;RestaurantMenu.AutoResult=true;RestaurantCourses.Later=false;RestaurantDiagnostics.Events.Clear();
 }
 static bool Choose(RestaurantInteractions.Command c,ulong id){return RestaurantInteractions.VisitorOrder(guest.Sim,waiter,party,c,id);}
 static void Main(){
  Setup(true);Check(!RestaurantInteractions.CanVisitOrder(guest.Sim,waiter,party),"queued but not arrived server cannot expose ordering");Check(RestaurantInteractions.CanVisitDiner(party,1,0),"unbound companion menu passes expansion gate");Check(RestaurantInteractions.CanVisitDiner(party,1,2),"bound companion menu is available");companion.Removed=true;Check(!RestaurantInteractions.CanVisitDiner(party,1,0)&&!RestaurantInteractions.CanVisitDiner(party,1,2),"removed companions never leave a duplicate/empty menu template");companion.Removed=false;Check(!Choose(RestaurantInteractions.Command.Order,0),"cannot choose before server physically arrives");
  waiter.OnWait=delegate{
   Check(party.OrderTaking&&party.WaiterId==3&&RestaurantOrderScene.Plays==0,"server waits at table before taking selected order");
   Check(Choose(RestaurantInteractions.Command.Order,0),"seated customer orders from assigned waiter");Check(guest.FoodGuid==42&&companion.FoodGuid==0&&!guest.Ordered,"one order does not invent companion request or finish scene");
   Check(Choose(RestaurantInteractions.Command.OrderFor,2),"can order for a seated companion");
  };
  Check(action.TestTakeOrder(),"selected group completes real taking-order method");Check(!party.OrderTaking&&party.OrderSubmitted&&RestaurantOrderScene.Plays==1,"one scene after all choices; releases waiter flag");Check(!guest.Ordered&&!companion.Ordered,"native wrapper alone cannot commit controller order");
  Setup(true);waiter.OnWait=delegate{Check(Choose(RestaurantInteractions.Command.Water,0)&&guest.FoodGuid==1000,"free water choice uses restaurant quote");Check(Choose(RestaurantInteractions.Command.DoneOrdering,0),"finish fills unspecified diners with native automatic selection");};Check(action.TestTakeOrder()&&companion.FoodGuid==99,"partial explicit order submits remaining diners once");
  Setup(true);waiter.OnWait=delegate{Check(Choose(RestaurantInteractions.Command.WaterFor,2)&&companion.FoodGuid==1000,"can request free water for a companion");Choose(RestaurantInteractions.Command.Order,0);};Check(action.TestTakeOrder(),"water and food requests share one table order");
  Setup(true);waiter.OnWait=delegate{RestaurantFlow.Assigned=false;};Check(!action.TestTakeOrder()&&!party.OrderTaking&&RestaurantOrderScene.Plays==0,"reassigned server releases table without cooking or hanging");
  Setup(true);waiter.OnWait=delegate{waiter.LotCurrent=new object();};Check(!action.TestTakeOrder()&&!party.OrderTaking&&RestaurantOrderScene.Plays==0,"server leaving lot releases pending table");
  Setup(true);waiter.OnWait=delegate{Check(!Choose(RestaurantInteractions.Command.DoneOrdering,0),"empty order cannot submit");RestaurantMenuDialog.Accept=false;Check(!Choose(RestaurantInteractions.Command.Order,0)&&guest.FoodGuid==0,"cancelled menu keeps waiting without invented food");action.Current=false;};Check(!action.TestTakeOrder()&&!party.OrderTaking&&!party.OrderSubmitted&&RestaurantOrderScene.Plays==0,"cancelled waiter neither orders nor blocks next worker");
  action.Current=true;RestaurantMenuDialog.Accept=true;waiter.OnWait=delegate{Check(Choose(RestaurantInteractions.Command.OrderGroup,0),"group order accepted after server retry");};Check(action.TestTakeOrder()&&guest.FoodGuid==42&&companion.FoodGuid==42,"waiter retry can recover cancelled choice");
  Setup(true);waiter.OnWait=delegate{Choose(RestaurantInteractions.Command.Order,0);action.Current=false;};Check(!action.TestTakeOrder()&&guest.FoodGuid==42,"interruption preserves chosen food without dispatching cooking");action.Current=true;waiter.OnWait=delegate{Choose(RestaurantInteractions.Command.OrderFor,2);};Check(action.TestTakeOrder(),"interrupted waiter retries existing selection");
  Setup(true);guest.FoodGuid=companion.FoodGuid=42;RestaurantOrderScene.Result=false;Check(!action.TestTakeOrder()&&!party.OrderTaking&&party.OrderSubmitted&&!guest.Ordered,"animation refusal does not mark orders or leave a waiter reservation");
  Setup(false);Check(action.TestTakeOrder()&&waiter.Waits==0&&RestaurantOrderScene.Plays==1,"owner/NPC service retains existing no-player-wait taking-order method");
  Setup(true);party.OrderTaking=true;party.WaiterId=3;Check(RestaurantInteractions.CanVisitOrder(guest.Sim,waiter,party),"valid seated guest and exact native waiter wrapper");
  Check(!RestaurantInteractions.CanVisitOrder(guest.Sim,new Sim(4),party),"different worker cannot take this party's order");
  Check(!RestaurantInteractions.CanVisitOrder(guest.Sim,new GameObject(),party),"no ordering at podium/table for visitor");
  guest.Seated=false;Check(!Choose(RestaurantInteractions.Command.Order,0),"standing guest cannot order");guest.Seated=true;
  party.Stage=RestaurantStage.Reception;Check(!Choose(RestaurantInteractions.Command.Order,0),"reception cannot open ordering");party.Stage=RestaurantStage.WaitingOrder;
  party.OrderSubmitted=true;Check(!Choose(RestaurantInteractions.Command.Order,0),"submitted request cannot be changed behind waiter");party.OrderSubmitted=false;
  action.Data.Task=RestaurantTask.Host;Check(!RestaurantInteractions.CanVisitOrder(guest.Sim,waiter,party),"wrong native action cannot expose ordering even on same party");action.Data.Task=RestaurantTask.TakeOrder;
  RestaurantFlow.Owned=null;Check(!Choose(RestaurantInteractions.Command.Order,0),"stale unowned wrapper cannot order");RestaurantFlow.Owned=action;
  companion.Seated=false;party.OrderTaking=false;waiter.OnWait=delegate{};Check(!action.TestTakeOrder()&&!party.OrderTaking,"unseated group cannot begin taking order");
  Setup(true);party.OrderTaking=true;party.WaiterId=3;Check(RestaurantMenuDialog.ApplySelection(party,guest,false,true,new List<uint>{42}),"valid modal result accepted while waiting");
  guest.FoodGuid=0;party.OrderTaking=false;Check(!RestaurantMenuDialog.ApplySelection(party,guest,false,true,new List<uint>{42})&&guest.FoodGuid==0,"stale modal cannot apply after server leaves");
  party.OrderTaking=true;party.ReservationReleased=true;Check(!RestaurantMenuDialog.ApplySelection(party,guest,false,true,new List<uint>{42}),"released party cannot apply UI result");
  Console.WriteLine(checks+" visitor ordering assertions passed; actual production methods, simulated routing/SACS boundaries");
 }
}
namespace Sims3.SimIFace{[Flags]public enum ExitReason{Default=1}public class StateMachineClient{} }
namespace Sims3.Gameplay.Abstracts{public class GameObject{public object LotCurrent=Shared.Lot;public class Shared{public static object Lot=new object();}}}
namespace Sims3.Gameplay.Actors{
 public class Description{public ulong SimDescriptionId;}
 public class Sim:GameObject{public Description SimDescription;public object CurrentInteraction;public bool IsSelectable=true;public int Waits;public Action OnWait;public Sim(ulong id){SimDescription=new Description{SimDescriptionId=id};}public bool IsHoldingAnything(){return false;}public bool RouteToObjectRadius(GameObject o,float f){return true;}public void LoopIdle(){}public bool WaitForExitReason(float f,ExitReason e){if(++Waits>4)throw new Exception("unbounded test wait");if(OnWait!=null)OnWait();return false;}}
}
namespace Elanvr.OpenForBusiness{
 public enum RestaurantStage{WaitingHost,Seating,WaitingOrder,WaitingFood,ReadyToServe,Eating,WaitingBill,Paid,Leaving,Reception,ClearingCourse}
 public enum RestaurantTask{TakeOrder,Host}
 public enum StaffJob{Waiter}
 public class BusinessData{}
 public class RestaurantParty{public bool VisitorFlow,PlayerParty,OrderTaking,OrderSubmitted,ReservationReleased,ReceptionFlow=true;public ulong WaiterId;public RestaurantStage Stage;public BusinessData Business;public List<RestaurantDiner>Diners=new List<RestaurantDiner>();}
 public class RestaurantDiner{public ulong SimId;public Sim Sim;public uint FoodGuid;public bool Removed,SkipCurrentCourse,Ordered,MenuReviewed,AtPodium,Seated=true;}
 public class Data{public RestaurantParty Party;public RestaurantTask Task;}
 public static class RandomUtil{public static bool RandomChance(int n){return false;}}
 public static class RestaurantFlow{public static object Owned;public static bool Assigned=true;public static bool IsLive(RestaurantParty p){return p!=null&&!p.ReservationReleased;}public static RestaurantDiner Member(RestaurantParty p,ulong id){if(p!=null)foreach(var d in p.Diners)if(d.SimId==id&&!d.Removed)return d;return null;}public static bool AssignedTo(BusinessData b,ulong id,StaffJob role){return Assigned&&id==3;}public static bool OwnsAction(RestaurantParty p,object a){return a==Owned;}}
 public static class RestaurantNative{public static bool IsSeated(RestaurantDiner d){return d!=null&&d.Seated;}}
 public static class RestaurantMenu{public static bool AutoResult=true;public static bool Quote(RestaurantParty p,RestaurantDiner d,uint g){if(d.Ordered||d.Removed)return false;d.FoodGuid=g;return true;}public static bool QuoteWater(RestaurantParty p,RestaurantDiner d){return Quote(p,d,1000);}public static bool ChooseAutomatic(RestaurantParty p,RestaurantDiner d,int skill){return AutoResult&&Quote(p,d,99);}}
 public static class RestaurantCourses{public static bool Later;public static bool CanOrder(RestaurantParty p){return Later;}public static bool Order(Sim a,RestaurantParty p,bool group,bool water){return true;}}
 public static class RestaurantDiagnostics{public static List<string>Events=new List<string>();public static void Event(RestaurantParty p,string e,RestaurantDiner d){Events.Add(e);}}
 public class RestaurantOrderScene:IDisposable{public static int Plays;public static bool Result=true;public RestaurantOrderScene(Sim a,bool up){}public void Initialize(){}public bool Play(){Plays++;return Result;}public void Dispose(){}}
 public partial class RestaurantNativeAction{public Sim Actor;public GameObject Target;public Data Data;public bool Current=true;public bool TestTakeOrder(){return TakeOrder();}void StandardEntry(bool b){}void BeginCommodityUpdates(){}void EndCommodityUpdates(bool b){}void StandardExit(bool a,bool b){}}
 public partial class RestaurantInteractions{}
 public partial class RestaurantMenuDialog{public static bool Accept=true;public static bool Choose(Sim a,RestaurantParty p,RestaurantDiner d,bool group){return ApplySelection(p,d,group,Accept,new List<uint>{42});}}
}
