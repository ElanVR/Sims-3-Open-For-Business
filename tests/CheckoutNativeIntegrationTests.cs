// Production Session/PostAnimation + extracted installed managed RequestState,
// handler dispatcher and ScriptCore.EventQueue. Only native CPP calls, the
// scheduler and world objects are doubles. No synthetic payment is performed.
using System;using System.Collections.Generic;
using Elanvr.OpenForBusiness;using Sims3.SimIFace;using ScriptCore;
using Sims3.Gameplay.Actors;

class CheckoutNativeIntegrationTests
{
 static int checks;static void Check(bool ok,string message){if(!ok)throw new Exception(message);checks++;}
 static CheckoutAnimationHost New(int pattern){Fake.Reset();NativeEngine.Reset(pattern);return new CheckoutAnimationHost();}
 static void Clean(){Check(Fake.Drivers.TrueForAll(d=>d.Disposed&&d.Resets==1),"native driver released once");Check(Fake.Props.TrueForAll(p=>p.HasBeenDestroyed&&p.Parent==null),"hand props unparented and destroyed");}
 static bool Attempt(CheckoutAnimationHost host){try{host.PostAnimation();return true;}catch(SacsErrorException){return false;}}
 static void Main(string[] args){
  bool baseline=args[0]=="baseline";
  CheckoutAnimationHost host=New(NativeEngine.DoneBeforeHide);bool returned=Attempt(host);
  Check(returned,"captured cash order/native completion returns without request error");
  Check(NativeEngine.MoneyReturnedAt==3,"actual RequestState returns at timing completion, before final synchronous hide callbacks");
  Check(NativeEngine.ScriptOrder=="201,301,202,302","reproduce captured 0.10.5 cash order independently of native terminal");
  Check(NativeEngine.DoneBeforeLastHide,"normal SACS completion delivered before last synchronous hide");
  Check(Fake.ActorStates.TrueForAll(s=>s.StartsWith("$all:")),"single global state per paired phase");
  Check(Fake.ActorStates.FindAll(s=>s=="$all:Money").Count==1,"Money not replayed to finish later cash callbacks");
  Check(NativeEngine.SyncCalls==4&&NativeEngine.Wakes>0,"actual native queue permissive channel dispatches cash and wakes native waiter");
  Check(NativeEngine.NativeWaitFlags==DriverRequestFlags.kRequestEmulateEdith,"real default flags preserve native timing wait");
  if(baseline){
   Check(Market.Payments==0&&!host.CurrentVisit.Completed&&Fake.Clock>=63,"unchanged released 0.10.5 fails reproduced late-callback sequence");Clean();
   Console.WriteLine(checks+" native checkout baseline assertions passed: released 0.10.5 reproduces blocked checkout");return;
  }
  Check(Market.Payments==1&&host.CurrentVisit.Completed&&Fake.Clock==5,"corrected production settles after native wait and all actual cash callbacks");
  Check(NativeEngine.Traces.Exists(t=>t.StartsWith("Checkout settled:")&&t.Contains("return:Money@3[Money;returned=True]")&&t.Contains("sync-script:302@5[Money;returned=True]")),"successful receipt is emitted only after settlement with chronological completion evidence");
  Check(NativeEngine.Traces.FindAll(t=>t.Contains("original cash events incomplete")).Count==0,"successful later callbacks cause no false failure log");Clean();

  host=New(NativeEngine.IdleMoney);returned=Attempt(host);
  Check(returned&&Market.Payments==1&&Fake.Clock==5,"native BecameIdle at Money is a valid completion without any subtype5 callback");
  Check(NativeEngine.MoneyDoneCount==0&&NativeEngine.MoneyReturnedAt==3,"actual idle pair satisfies native request contract");Clean();

  host=New(NativeEngine.MissingTerminal);returned=Attempt(host);
  Check(!returned&&Market.Payments==0&&!host.CurrentVisit.Completed,"cash callbacks without actual native completion throw and preserve unpaid basket");
  Check(Fake.Clock==61&&NativeEngine.MoneyReturnedAt<0,"native heartbeat triggers existing sixty-minute timeout");Clean();
  Check(Fake.Drivers[0].HandleEventsAsynchronously,"native timeout restores asynchronous dispatch before cleanup");
  NativeEngine.Pattern=NativeEngine.DoneBeforeHide;NativeEngine.Pending.Clear();returned=Attempt(host);
  Check(returned&&Market.Payments==1&&host.CurrentVisit.Completed,"same unpaid visit can retry through fresh driver after native timeout");Clean();

  host=New(NativeEngine.OldLoopNoMoney);returned=Attempt(host);
  Check(!returned&&Market.Payments==0&&NativeEngine.MoneyReturnedAt<0,"old Loop terminal before Money entry cannot satisfy Money wait");
  Check(NativeEngine.OldDoneDispatched,"old terminal actually passed normal native handler before destination entry");Clean();

  host=New(NativeEngine.WrongDestination);returned=Attempt(host);
  Check(!returned&&Market.Payments==0&&!host.CurrentVisit.Completed,"native interrupted destination cannot authorize checkout");Clean();
  NativeEngine.Pattern=NativeEngine.DoneBeforeHide;NativeEngine.Pending.Clear();returned=Attempt(host);
  Check(returned&&Market.Payments==1,"fresh retry clears prior AbortRequested and all native queue/callback state");Clean();

  host=New(NativeEngine.RequestFailure);returned=Attempt(host);
  Check(!returned&&Market.Payments==0&&NativeEngine.MoneyReturnedAt<0,"native CPP request failure cannot mark Money completed");Clean();

  host=New(NativeEngine.MissingCashHide);returned=Attempt(host);
  Check(returned&&Market.Payments==0&&Fake.Clock>=63,"native completed request cannot substitute for a missing original cash marker");
  Check(NativeEngine.Traces.Exists(t=>t.Contains("nativeMoneyCompleted=True")&&t.Contains("sync-script:201")&&t.Contains("normalSacs:42207261")&&t.Contains("return:Money")),"failure summary preserves ordered channels, phases and native return evidence");Clean();

  host=New(NativeEngine.CancelLate);returned=Attempt(host);
  Check(returned&&Market.Payments==0&&Fake.Clock==4,"cancellation after native completion but before last cash event cannot charge");Clean();
  host=New(NativeEngine.QuitLate);returned=Attempt(host);
  Check(returned&&Market.Payments==0&&Fake.Clock==4,"world generation change during late callbacks cannot charge");Clean();

  host=New(NativeEngine.DoneBeforeHide);host.CurrentVisit.BasketCount=48;returned=Attempt(host);
  Check(returned&&Market.Payments==1&&NativeEngine.Traces.Exists(t=>t.Contains("return:Money")&&t.Contains("sync-script:302")),"bounded timeline retains final Money evidence after a large basket");Clean();
  host=New(NativeEngine.DoneBeforeHide);NativeEngine.RefuseSettlement=true;returned=Attempt(host);
  Check(returned&&Market.Payments==0&&!NativeEngine.Traces.Exists(t=>t.StartsWith("Checkout settled:"))&&NativeEngine.Traces.Exists(t=>t.Contains("settlement refused")),"completed animation cannot emit successful receipt when actual settlement rejects transaction");Clean();

  // Native EventQueue's actual OnEvent setter drains queued events after
  // permissive callbacks; it does not reorder or repeat synchronous handlers.
  New(NativeEngine.DoneBeforeHide);StateMachineClient driver=StateMachineClient.Acquire(new Sim(),"fixture");int sync=0,normal=0;
  driver.AddPersistentSynchronousScriptEventHandler(201,delegate{sync++;});
  driver.AddPersistentSacsEventHandler(6,delegate{normal++;});
  driver.HandleEventsAsynchronously=false;driver.Queue.Emit(80,6,201,"queued");
  Check(sync==1&&normal==0,"permissive handler runs while native request owns ordinary queue");
  driver.HandleEventsAsynchronously=true;Check(sync==1&&normal==1,"restoring asynchronous delivery drains pending ordinary event once");
  driver.Reset();driver.Dispose();Clean();
  Console.WriteLine(checks+" native checkout integration assertions passed (production Session/PostAnimation and installed managed RequestState/EventQueue; CPP/world simulated)");
 }
}

public static class NativeEngine
{
 public const int DoneBeforeHide=0,IdleMoney=1,MissingTerminal=2,OldLoopNoMoney=3,WrongDestination=4,RequestFailure=5,MissingCashHide=6,CancelLate=7,QuitLate=8;
 public class Scheduled{public double At;public EventQueue Queue;public uint Sub,Id;public bool Old;}
 public static int Pattern,SyncCalls,Wakes,MoneyDoneCount;public static double MoneyReturnedAt;public static bool DoneBeforeLastHide,OldDoneDispatched,RefuseSettlement;
 public static string ScriptOrder;public static DriverRequestFlags NativeWaitFlags;
 public static List<Scheduled>Pending=new List<Scheduled>();public static List<string>Traces=new List<string>();
 public static void Reset(int pattern){Pattern=pattern;SyncCalls=Wakes=MoneyDoneCount=0;MoneyReturnedAt=-1;DoneBeforeLastHide=OldDoneDispatched=RefuseSettlement=false;ScriptOrder="";Pending.Clear();Traces.Clear();}
 public static void Schedule(EventQueue queue,uint subtype,uint id,double delay,bool old){Pending.Add(new Scheduled{At=Fake.Clock+delay,Queue=queue,Sub=subtype,Id=id,Old=old});}
 public static void EmitDue(){
  for(int i=0;i<Pending.Count;){Scheduled item=Pending[i];if(item.At>Fake.Clock){i++;continue;}Pending.RemoveAt(i);
   if(item.Queue.Disposed)continue;
   if(item.Old)OldDoneDispatched=true;
   if(item.Sub==6){ScriptOrder+=(ScriptOrder==""?"":",")+item.Id;SyncCalls++;}
   if(item.Sub==5&&!item.Old){MoneyDoneCount++;DoneBeforeLastHide=!ScriptOrder.EndsWith(",302");}
   item.Queue.Emit(80,item.Sub,item.Id,"controlled native driver");
  }
 }
 public static void Sleep(uint ticks){
  if(ticks==uint.MaxValue){double at=double.MaxValue;foreach(Scheduled item in Pending)if(!item.Queue.Disposed&&item.At<at)at=item.At;if(at!=double.MaxValue)Fake.Clock=Math.Max(Fake.Clock,at);else Fake.Clock++;}
  else Fake.Clock++;
  if((Pattern==CancelLate||Pattern==QuitLate)&&MoneyReturnedAt>=0&&Fake.Clock>=MoneyReturnedAt+1){if(Pattern==QuitLate)Bootstrap.Generation++;else foreach(StateMachineClient d in Fake.Drivers)d.CancelOwner();}
  EmitDue();
 }
 public static void Request(EventQueue queue,uint actor,uint state,DriverRequestFlags flags){
  string name=ResourceUtils.UnHash(state);Fake.States.Add(name);Fake.ActorStates.Add((actor==0?"$all":ResourceUtils.UnHash(actor))+":"+name);
  if(name!="Money"){
   queue.Emit(80,3,state,"entered");
   // Native paired destination idle event comes as actor + state.
   queue.Emit(80,11,0x42207261u,"idle actor");queue.Emit(80,11,state,"idle state");return;
  }
  NativeWaitFlags=flags;
  if(Pattern==OldLoopNoMoney)queue.Emit(80,5,0x42207261u,"old Loop end");
  if(Pattern==OldLoopNoMoney)OldDoneDispatched=true;
  if(Pattern==WrongDestination){queue.Emit(80,10,0x42207261u,"interrupted actor");queue.Emit(80,10,ResourceUtils.HashString32("Exit"),"different state");return;}
  queue.Emit(80,3,state,"entered Money");
  Schedule(queue,6,201,1,false);Schedule(queue,6,301,2,false);
  Schedule(queue,6,202,4,false);if(Pattern!=MissingCashHide)Schedule(queue,6,302,5,false);
  if(Pattern==MissingTerminal||Pattern==OldLoopNoMoney){Schedule(queue,4,0,61,false);Schedule(queue,4,0,61,false);}
  else if(Pattern==IdleMoney){Schedule(queue,11,0x42207261u,3,false);Schedule(queue,11,state,3,false);}
  else Schedule(queue,5,0x42207261u,3,false);
 }
}

namespace ScriptCore
{
 public partial class EventQueue
 {
  private OnEventDelegate mOnEvent,mPermissiveOnEvent;private Queue<Event>mEvents=new Queue<Event>();private ObjectGuid mSleepingTask=ObjectGuid.InvalidObjectGuid;
  public bool Disposed;public void Emit(uint type,uint subtype,uint id,string message){OnNativeEvent(type,subtype,id,message);}
 }
}
namespace Sims3.SimIFace
{
 public interface IHasScriptProxy{}public class PersistableAttribute:Attribute{}public enum ProductVersion{BaseGame}public enum Slot{L,R}
 [Flags]public enum ExitReason{Default=0,Canceled=1,RouteFailed=2,SynchronizationFailed=4,InterruptionRequested=8}public enum HiddenFlags{Everything,Nothing}
 public interface IEvent{uint EventType{get;}uint EventSubType{get;}uint EventId{get;}string EventMessage{get;}}
 public class Event:IEvent{private uint type,sub,id;private string message;public Event(uint t,uint s,uint i,string m){type=t;sub=s;id=i;message=m;}public uint EventType{get{return type;}}public uint EventSubType{get{return sub;}}public uint EventId{get{return id;}}public string EventMessage{get{return message;}}}
 public delegate void SacsEventHandler(StateMachineClient sm,IEvent evt);public delegate void OnEventDelegate(IEvent evt);
 [Flags]public enum DriverRequestFlags{kNone=0,kClearQueue=1,kInterrupt=2,kYield=16,kRequestWaitOnBridge=32,kRequestEmulateEdith=64,kRequestDoNotWaitForAnimation=1024}
 public enum EventKeyOperation{kEKOAddPersistent,kEKORemovePersistent,kEKOAddOneShot,kEKORemoveOneShot}public enum ResultCodes{kSuccess=0,kGenericFailure=-1,kInterrupted=-2,kTimeout=-3,kProxyInvalid=-4}public enum LogLevel{kInfo}
 public enum SacsEventSubTypes{Wildcard=0,StateEntered=3,AnimationDone=5,ScriptEvent=6,BecameIdle=11}
 public class SacsErrorException:Exception{public SacsErrorException(){}public SacsErrorException(string text):base(text){}public SacsErrorException(string text,Exception inner):base(text,inner){}public SacsErrorException(ResultCodes code,string actor,string state):base(code+":"+actor+":"+state){}}
 public class SacsTimeoutException:SacsErrorException{public SacsTimeoutException(string actor,string state):base("timeout "+state){}}
 public class SacsAbortException:SacsErrorException{public SacsAbortException(string actor,string state):base("abort "+state){}}public class ResetException:Exception{}
 public struct ObjectGuid{public int Value;public static ObjectGuid InvalidObjectGuid{get{return new ObjectGuid();}}public static bool operator==(ObjectGuid a,ObjectGuid b){return a.Value==b.Value;}public static bool operator!=(ObjectGuid a,ObjectGuid b){return a.Value!=b.Value;}public override int GetHashCode(){return Value;}public override bool Equals(object o){return o is ObjectGuid&&((ObjectGuid)o).Value==Value;}}
 public static class Objects{public static bool IsValid(ObjectGuid guid){return true;}public static void EnableDropShadow(object guid,bool enabled){}}
 public static class Simulator{public static ObjectGuid CurrentTask{get{return new ObjectGuid{Value=1};}}public static void CheckYieldingContext(){}public static double TicksElapsed(){return Fake.Clock*37.5;}public static void Sleep(uint ticks){NativeEngine.Sleep(ticks);}public static void Wake(ObjectGuid task,bool assert){NativeEngine.Wakes++;}}
 public static class ResourceUtils{static Dictionary<uint,string>names=new Dictionary<uint,string>();public static uint HashString32(string text){uint hash=2166136261u;foreach(char c in text.ToLowerInvariant())hash=hash*16777619u^(byte)c;names[hash]=text;return hash;}public static string UnHash(uint hash){return names.ContainsKey(hash)?names[hash]:hash.ToString("x8");}}
 public interface IHasBridgeOrigin{BridgeOrigin BridgeOrigin{get;set;}}public class NativeActor:IHasBridgeOrigin{public BridgeOrigin BridgeOrigin{get;set;}}
 public class BridgeOrigin{public bool UseInterrupt;public bool ShouldBridgeTo(StateMachineClient sm){return false;}public void MakeRequest(){}public void BridgeTo(StateMachineClient sm,string actor){}}
 public class SacsProxy
 {
  public static readonly SacsProxy Instance=new SacsProxy();public Dictionary<uint,EventQueue>Queues=new Dictionary<uint,EventQueue>();
  public void UpdateEventFilter(uint handle,uint type,uint subtype,uint id,EventKeyOperation operation){}
  public ResultCodes RequestState(bool yield,uint handle,uint actor,uint state,DriverRequestFlags flags,float timeout,uint unused,uint bridge,uint bridgeActor){
   if(NativeEngine.Pattern==NativeEngine.RequestFailure&&ResourceUtils.UnHash(state)=="Money")return ResultCodes.kGenericFailure;
   NativeEngine.Request(Queues[handle],actor,state,flags);return ResultCodes.kSuccess;
  }
 }
 public partial class StateMachineClient:IDisposable
 {
  private class NativeHandle{public uint mHandle;}private static uint next;private NativeHandle mDriver=new NativeHandle{mHandle=++next};private ObjectGuid mScriptHandle=new ObjectGuid{Value=1};private EventQueue mEventQueue;
  private bool mEnableSynchronousEventSupport,mHandleEventsAsynchronously;private List<HandlerRecord>mEventHandlers,mSynchronousEventHandlers;
  private Dictionary<string,IHasBridgeOrigin>mActors=new Dictionary<string,IHasBridgeOrigin>();private Exception mPendingException;private float mTimeoutTime=-1,mTimeoutIntervalInTicks=-1;private object _;
  private Sim owner;public bool Disposed;public int Resets;public bool TraceEvents,AbortRequested,UseActorBridgeOrigins=true;public string Name="native integration";public event SacsEventHandler EventFired;
  private static readonly bool DefaultYield=true;private static readonly DriverRequestFlags DefaultRequestFlags=DriverRequestFlags.kRequestEmulateEdith;private static readonly int DefaultTimeout=60;private static readonly StateMachineClient DefaultBridgeClient=null;private static readonly string DefaultBridgeActorName=null;private static readonly BridgeOrigin DefaultBridgeOrigin=null;
  public const uint kSacsEventType=80;private SacsProxy Proxy{get{return SacsProxy.Instance;}}public EventQueue Queue{get{return mEventQueue;}}
  public static StateMachineClient Acquire(Sim sim,string graph){StateMachineClient sm=new StateMachineClient();sm.owner=sim;sm.mEventQueue=new EventQueue();SacsProxy.Instance.Queues[sm.mDriver.mHandle]=sm.mEventQueue;sm.HandleEventsAsynchronously=true;Fake.Graph=graph;Fake.Drivers.Add(sm);return sm;}
  // Same installed three-argument forwarding overload, with a diagnostic
  // observation immediately AFTER the unmodified native method returns.
  public void RequestState(bool yield,string actorName,string stateName){RequestState(yield,actorName,stateName,DefaultRequestFlags,DefaultTimeout,DefaultBridgeClient,DefaultBridgeActorName,DefaultBridgeOrigin);if(stateName=="Money")NativeEngine.MoneyReturnedAt=Fake.Clock;}
  public void SetActor(string name,IHasScriptProxy actor){mActors[name]=new NativeActor();Fake.Bindings.Add(name);}public void EnterState(string actor,string state){Fake.Entries.Add(actor);ResourceUtils.HashString32(actor);}
  private uint Hash32(string name){return ResourceUtils.HashString32(name);}private void CheckForException(){if(mPendingException!=null)throw mPendingException;}
  public void CancelOwner(){owner.Cancelled=true;}
  public void Reset(){Resets++;AbortRequested=false;mPendingException=null;}
  public void Dispose(){Disposed=true;mEventQueue.Disposed=true;}
 }
}
