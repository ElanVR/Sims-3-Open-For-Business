using System;using System.Collections.Generic;using Elanvr.OpenForBusiness;using Sims3.Gameplay.Abstracts;using Sims3.Gameplay.Actors;using Sims3.Gameplay.Objects.ElanvrBusiness;using Sims3.SimIFace;
class RestaurantServiceCycleTests{
 static int checks;static void Check(bool b,string why){if(!b)throw new Exception(why);checks++;}
 static void Main(string[] args){StateMachineClient.Load(args[0]);
  for(int age=0;age<2;age++){
   var host=new Sim();var guest=new Sim();guest.SimDescription.Child=age==1;var party=new RestaurantParty();BusinessAnimationHandoff.Calls=0;
   using(var scene=new RestaurantScene(host,party,delegate{return true;})){
    Check(scene.Greet(guest),"paired original greeting completes");var driver=StateMachineClient.Last;
    Check(driver.Name=="ElanvrOFB0340Handshake"+(age==1?"Child":"Adult"),"uses existing original age-specific handshake graph");
    Check(driver.Actors["x"]==host&&driver.Actors["y"]==guest,"greeting binds both real participants");
    Check(!driver.UseActorBridgeOrigins&&BusinessAnimationHandoff.Calls==4,"same accepted two-actor handoff before and after source clip");
    Check(driver.Phases.Count==2&&driver.Phases[0]=="Start"&&driver.Phases[1]=="Exit","greeting runs original finite scene once");
   }Check(StateMachineClient.Last.Disposed,"greeting driver cleanup is owned");
  }

  for(int v=1;v<=3;v++){var chef=new Sim();var party=new RestaurantParty();var tray=new RestaurantTray{Dome=new GameObject()};tray.Dome.ParentToSlot(tray,RestaurantTray.DomeSlot);
   using(var scene=new RestaurantScene(chef,party,delegate{return true;})){
    Check(scene.Cook(new RestaurantStove(),tray,v),"original variant "+v+" completes without occupied-hand failure");Check(!scene.PlacementFailed,"no scene error "+v);Check(!tray.Hidden&&!tray.Dome.Hidden,"original object completion events reveal real counter tray "+v);
    Check(chef.GetObjectInRightHand()==null&&chef.GetObjectInLeftHand()==null,"cooking ends with both hands free "+v);
    if(v==1)Check(StateMachineClient.Last.LeftShakerAndRightSpoon,"version one simultaneously holds original left shaker and right spoon");
   }Check(party.SceneHelpers.Count==0,"own cooking helpers cleaned "+v);
  }
  for(int child=0;child<2;child++)for(int bar=0;bar<2;bar++)for(int water=0;water<2;water++){
   var sim=new Sim();sim.SimDescription.Child=child==1;var d=new RestaurantDiner{Table=bar==1?new Sims3.Gameplay.Objects.Counters.Counter():new GameObject()};var p=new RestaurantParty();var wait=new RestaurantDiningWait(sim,p,d);string name="ElanvrOFBRestaurantSeated"+(water==1?"Water":"Menu")+(child==1?"Child":"")+(bar==1?"Bar":"");
   bool blocked=false;StateMachineClient.UseOld=true;
   try{using(var scene=new RestaurantScene(sim,p,wait.SceneCurrent)){scene.Seated(d,water==1,wait.WaitingCurrent);}}catch(WouldBlock){blocked=true;}finally{StateMachineClient.UseOld=false;}
   Check(blocked,"old blocking graph reproduced "+name);Check(!sim.IsHoldingAnything(),"old failure cleanup releases own prop "+name);
   StateMachineClient.AfterPhase=delegate(string phase){if(phase=="Loop1"){p.BatchDelivered=true;d.Served=true;wait.Released=true;}};
   using(var scene=new RestaurantScene(sim,p,wait.SceneCurrent)){
    Check(scene.Seated(d,water==1,wait.WaitingCurrent),"food delivery during first finite loop can finish scene "+name);
    Check(!StateMachineClient.Last.Phases.Contains("Loop2"),"ready food prevents another sip "+name);
    Check(StateMachineClient.Last.Phases.Contains("Exit"),"waiting graph releases before native Eat "+name);
    if(water==1){Check(StateMachineClient.Last.Phases.Contains("End"),"current sip plays original stop "+name);Check(!sim.IsHoldingAnything(),"water put-away event frees hand "+name);}
   }Check(p.SceneHelpers.Count==0&&!sim.IsHoldingAnything(),"menu and water release props "+name);
   Check(!wait.WaitingCurrent()&&wait.SceneCurrent(),"released wait ends loops while allowing put-away "+name);
   d.Removed=true;Check(!wait.SceneCurrent(),"removed diner cannot keep a scene alive "+name);d.Removed=false;Bootstrap.Generation++;Check(!wait.SceneCurrent(),"world change invalidates scene "+name);Bootstrap.Generation--;StateMachineClient.AfterPhase=null;
  }
  // 0.36.10: an interrupted seated glass finishes End+Exit before release; standing handshake refuses a seated guest.
  for(int child=0;child<2;child++){var sim=new Sim();sim.SimDescription.Child=child==1;sim.Posture=new Sims3.Gameplay.ActorSystems.SittingPosture(sim);var d=new RestaurantDiner{Table=new GameObject()};var p=new RestaurantParty();bool live=true;
   using(var scene=new RestaurantScene(sim,p,delegate{return live;})){
    Check(scene.Sip(d,2)&&scene.HoldingGlass,"seated sip holds glass "+child);var driver=StateMachineClient.Last;live=false;
    Check(!scene.PutGlassDown(),"no longer current put-down reports interruption "+child);
    int end=driver.Phases.LastIndexOf("End"),exit=driver.Phases.LastIndexOf("Exit");
    Check(end>0&&exit>end&&driver.Phases[driver.Phases.Count-1]=="Exit","interrupted seated glass plays original stop then Exit "+child);
    Check(driver.ResetCalled&&driver.Disposed&&!scene.HoldingGlass,"driver released only after Exit "+child);
   }Check(p.SceneHelpers.Count==0&&!sim.IsHoldingAnything(),"interrupted glass releases prop "+child);
   live=true;StateMachineClient.AfterPhase=delegate(string phase){if(phase=="Loop1")live=false;};
   using(var scene=new RestaurantScene(sim,p,delegate{return live;})){
    Check(!scene.ReadMenu(d,3,null),"interrupted menu read reports interruption "+child);var driver=StateMachineClient.Last;
    Check(!driver.Phases.Contains("Loop2")&&driver.Phases.IndexOf("End")>0&&driver.Phases[driver.Phases.Count-1]=="Exit","interrupted menu plays put-away then Exit "+child);
   }StateMachineClient.AfterPhase=null;Check(p.SceneHelpers.Count==0,"interrupted menu releases prop "+child);
   var host=new Sim();StateMachineClient before=StateMachineClient.Last;
   using(var scene=new RestaurantScene(host,p,delegate{return true;})){Check(!scene.Greet(sim),"standing handshake refuses seated guest "+child);}
   Check(StateMachineClient.Last==before,"seated guest never binds a standing graph "+child);
  }
  var busy=new Sim();var foreign=new GameObject();foreign.ParentToSlot(busy,Sim.ContainmentSlots.LeftHand);var busyParty=new RestaurantParty();using(var scene=new RestaurantScene(busy,busyParty,delegate{return true;})){Check(!scene.Cook(new RestaurantStove(),new RestaurantTray{Dome=new GameObject()},1),"foreign held object refuses entry");}Check(busy.GetObjectInLeftHand()==foreign&&!foreign.HasBeenDestroyed,"foreign object preserved");
  Console.WriteLine("Restaurant service cycles PASS; checks="+checks+"; native_game_executed=false");
 }
}
class WouldBlock:Exception{}
namespace Sims3.SimIFace{
 public enum ExitReason{UserCanceled=1,CanceledByScript=2,RouteFailed=4,InterruptionRequested=8,Default=15,Canceled=3}public enum ProductVersion{BaseGame}public enum HiddenFlags{Nothing,Everything}public enum TransformParentingReturnCode{Unknown}public enum Slot{Left=1,Right=2,Dome=3,ContainmentSlot_3=4}
 public delegate void EventHandler(StateMachineClient sm,IEvent evt);public interface IEvent{}
 public class ResourceKey{public ResourceKey(ulong n,uint t,uint g){}}public static class ResourceUtils{public static ulong HashString64(string s){return 0;}}public static class World{public static bool ResourceExists(ResourceKey k){return true;}}
 public class Vector3{public static implicit operator Vector3(int n){return new Vector3();}}
 public class ResetException:Exception{}
 public class StateMachineClient:IDisposable{
  static Dictionary<string,string[]> Schedule=new Dictionary<string,string[]>();public static StateMachineClient Last;public static bool UseOld;public static Action<string> AfterPhase;public string Name;public List<string> Phases=new List<string>();public bool LeftShakerAndRightSpoon;public Dictionary<string,GameObject> Actors=new Dictionary<string,GameObject>();Dictionary<uint,EventHandler> Events=new Dictionary<uint,EventHandler>();
  public static void Load(string file){foreach(string row in System.IO.File.ReadAllLines(file)){string[] a=row.Split('\t');Schedule[a[0]+"/"+a[1]]=a;}}
  public bool UseActorBridgeOrigins;public void FlushEventQueue(){}
  public bool Disposed,ResetCalled;public static Action<string> OnAcquire;public static Action<string> OnBind;
  public static StateMachineClient Acquire(Sim s,string name){if(OnAcquire!=null)OnAcquire(name);Last=new StateMachineClient{Name=(UseOld?"OLD:":"")+name};return Last;}
  public void SetActor(string a,GameObject obj){if(OnBind!=null)OnBind(a);Actors[a]=obj;}public void AddPersistentSynchronousScriptEventHandler(uint id,EventHandler h){Events[id]=h;}
  public void EnterState(string a,string s){}
  public void RequestState(bool block,string actor,string phase){Phases.Add(phase);string[] row;if(Schedule.TryGetValue(Name+"/"+phase,out row)){
   if(block&&row[2]=="1")throw new WouldBlock();foreach(string value in row[3].Split(',')){if(value.Length==0)continue;uint id=uint.Parse(value);EventHandler h;if(Events.TryGetValue(id,out h))h(this,null);
    if(id==111&&Actors.ContainsKey("shaker")){Sim s=(Sim)Actors["x"];LeftShakerAndRightSpoon=s.GetObjectInLeftHand()==Actors["shaker"]&&s.GetObjectInRightHand()==Actors["spoon"];}
   }}if(AfterPhase!=null)AfterPhase(phase);
  }public void RemoveAllEventHandlers(){Events.Clear();}public void Reset(){ResetCalled=true;}public void Dispose(){Disposed=true;}
 }
 public class BridgeOrigin{public StateMachineClient Driver;public string Actor,Exit;public Sims3.SimIFace.SACS.DriverRequestFlags Flags;public BridgeOrigin(StateMachineClient d,string a,Sims3.SimIFace.SACS.DriverRequestFlags f,params string[] states){Driver=d;Actor=a;Exit=states[0];Flags=f;}}
}
namespace Sims3.SimIFace.SACS{public enum DriverRequestFlags{kRequestEmulateEdith=1}}
namespace Sims3.Gameplay.Abstracts{
 public class GameObject{public static int Next;public int ObjectId=++Next;public GameObject Parent;public bool HasBeenDestroyed,Hidden;public Vector3 Position;public Dictionary<Slot,GameObject> Items=new Dictionary<Slot,GameObject>();
  public bool ParentToSlot(GameObject p,Slot s){if(p.Items.ContainsKey(s))return false;UnParent();Parent=p;p.Items[s]=this;return true;}public bool ParentToSlot(GameObject p,Slot s,ref TransformParentingReturnCode c){return ParentToSlot(p,s);}public void UnParent(){if(Parent==null)return;foreach(var pair in new List<KeyValuePair<Slot,GameObject>>(Parent.Items))if(pair.Value==this)Parent.Items.Remove(pair.Key);Parent=null;}public void SetHiddenFlags(HiddenFlags f){Hidden=f==HiddenFlags.Everything;}public void SetPosition(Vector3 p){}public void SetForward(Vector3 v){}public void AddToWorld(){}public void Destroy(){UnParent();HasBeenDestroyed=true;}}
 public class FailureObject:GameObject{}
}
namespace Sims3.Gameplay.Actors{public class Sim:GameObject{public class Description{public bool Child;public ulong SimDescriptionId;}public Description SimDescription=new Description();public Vector3 ForwardVector;public ExitReason Exits;public TestPosture Standing,Posture;public BridgeOrigin BridgeOrigin;public int IdleReturns;public Sim(){Standing=new TestPosture(this);Posture=Standing;}public void SetPostureIdleBridgeOrigin(BridgeOrigin b){BridgeOrigin=b;IdleReturns++;}public bool HasExitReason(ExitReason r){return(Exits&r)!=0;}public static class ContainmentSlots{public static Slot LeftHand=Slot.Left,RightHand=Slot.Right;}public GameObject GetObjectInLeftHand(){GameObject o;Items.TryGetValue(Slot.Left,out o);return o;}public GameObject GetObjectInRightHand(){GameObject o;Items.TryGetValue(Slot.Right,out o);return o;}public bool IsHoldingAnything(){return GetObjectInLeftHand()!=null||GetObjectInRightHand()!=null;}}
 public class TestPosture{Sim Owner;public StateMachineClient CurrentStateMachine=new StateMachineClient{Name="NativeIdle"};public int Calls;public bool ThrowBeforeConsume,OriginAlive;public Action DuringIdle;public TestPosture(Sim s){Owner=s;}public BridgeOrigin Idle(){Calls++;if(ThrowBeforeConsume)throw new WouldBlock();BridgeOrigin o=Owner.BridgeOrigin;if(o!=null){OriginAlive=!o.Driver.Disposed&&!o.Driver.ResetCalled;Owner.BridgeOrigin=null;o.Driver.RequestState(true,o.Actor,o.Exit);}if(DuringIdle!=null)DuringIdle();return new BridgeOrigin(CurrentStateMachine,"x",Sims3.SimIFace.SACS.DriverRequestFlags.kRequestEmulateEdith,"standing");}}
}
namespace Sims3.Gameplay.Objects.ElanvrBusiness{public class RestaurantStove:GameObject{public GameObject GetContainedObject(Sims3.SimIFace.Slot s){return null;}}public class RestaurantTray:GameObject{public GameObject Dome;public static Slot DomeSlot=Slot.Dome;}public class BusinessAnimationProp:GameObject{}}
namespace Sims3.Gameplay.Objects.Counters{public class Counter:GameObject{}}
namespace Sims3.Gameplay{public static class GlobalFunctions{public static Action<string> OnCreate;public static GameObject CreateObjectOutOfWorld(string s,ProductVersion v){if(OnCreate!=null)OnCreate(s);return s=="ElanvrOFBPropRestaurantTray"?(GameObject)new RestaurantTray():new BusinessAnimationProp();}}}
namespace Sims3.Gameplay.ActorSystems{public class SittingPosture:Sims3.Gameplay.Actors.TestPosture{public Sims3.Gameplay.Abstracts.GameObject Container;public SittingPosture(Sims3.Gameplay.Actors.Sim s):base(s){}}}namespace Sims3.Gameplay.Autonomy{}namespace Sims3.Gameplay.Core{public static class RandomUtil{public static int GetInt(int a,int b){return a;}}}namespace Sims3.Gameplay.Interactions{}namespace Sims3.Gameplay.Interfaces{}namespace Sims3.Gameplay.Objects{}
namespace Elanvr.OpenForBusiness{
 public enum RestaurantStage{WaitingFood,Eating,WaitingBill,Paid,Leaving}public class RestaurantParty{public bool BatchDelivered;public RestaurantStage Stage;public List<GameObject> SceneHelpers;public bool Live=true;public double DashStarted=-1;public int OriginalDiningState;public Receipt Receipt=new Receipt();}public class Receipt{public bool Completed;}public static class RestaurantRules{public const int CancelledState=99;}public static class RestaurantBatchRules{public static bool CanBeginEating(RestaurantParty p,RestaurantDiner d){return d.Served&&p.BatchDelivered;}}public static class RestaurantDiningSocials{public static bool IsParticipant(RestaurantParty p,Sims3.Gameplay.Actors.Sim s){return false;}}public class RestaurantDiner{public bool Removed,Served,Seated=true;public GameObject Table;}public static class RestaurantNative{public static void FoldCane(Sim s){}public static bool IsSeated(RestaurantDiner d){return d.Seated;}}public static class RestaurantFlow{public static bool IsLive(RestaurantParty p){return p.Live;}public static RestaurantDiner Member(RestaurantParty p,ulong id){return null;}}
 public static class BusinessAnimationHandoff{public static int Calls;public static bool Idle(Sim a,int generation){Calls++;return a!=null;}}
 public static class Bootstrap{public static bool Ready=true;public static int Generation=7;public static void Trace(string s){}public static void Error(string s,Exception e){}}public static class RestaurantDiagnostics{public static void NativeStep(RestaurantParty p,RestaurantDiner d,Sim s,string detail){}public static void Fault(RestaurantParty p,string stage,string reason){}}
 public static class RestaurantTrayCarry{public static int Releases,Enters;public static bool EnterResult=true;public static Action OnEnter;public static void Release(Sim s,RestaurantTray t){Releases++;}public static bool Enter(Sim s,RestaurantTray t){Enters++;if(OnEnter!=null)OnEnter();if(!EnterResult)return false;if(t.Parent!=s)t.ParentToSlot(s,Sim.ContainmentSlots.RightHand);return true;}}
 public partial class RestaurantDiningWait{public bool Released;private int mGeneration;public Sim Actor;public RestaurantParty Party;public RestaurantDiner Diner;public RestaurantDiningWait(Sim a,RestaurantParty p,RestaurantDiner d){Actor=a;Party=p;Diner=d;mGeneration=Bootstrap.Generation;}public bool SceneCurrent(){return WaitSceneCurrent();}public bool WaitingCurrent(){return SeatedCurrent();}}
}
