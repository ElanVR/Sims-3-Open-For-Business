// The runner extracts RequestState and its queue methods from the decompiled
// installed TS3 SDK. This supplies only a native proxy/event-queue fixture;
// the waiting, actor filter and completion algorithm is the game's C# code.
using System;using System.Collections.Generic;
class NativeSacsRequestContractTests
{
 static int checks;static void Check(bool value,string message){if(!value)throw new Exception(message);checks++;}
 static StateMachineClient New(){NativeScene.Reset();return new StateMachineClient();}
 static void Main(){
  StateMachineClient sm=New();NativeScene.Pattern=0;sm.RequestState(true,null,"Money",DriverRequestFlags.kRequestEmulateEdith,1,null,null,null);
  Check(NativeScene.ActorHash==0&&NativeScene.RequestCount==1,"global state is one proxy request with actor hash zero");
  Check(NativeScene.Events=="3:"+ResourceUtils.HashString32("Money").ToString("x8")+",6:0000012d,6:0000012e,6:000000c9,6:000000ca,5:42207261","native queue dispatches recorded cash order and literal combined completion");
  Check(NativeScene.Clock==6,"blocking native request waits until shared timing completion");
  Check(NativeScene.BridgeReads==0,"global request does not consume one participant's independent carry bridge");
  Check(sm.HandleEventsAsynchronously,"native request restores asynchronous callback delivery");
  Check(NativeScene.Filters.Contains("add:0:5:1109422689"),"native waiter subscribes to actual combined completion constant");
  Check(ResourceUtils.HashString32("$all")!=1109422689u,"combined completion constant must not be derived from an invented actor name");
  sm=New();NativeScene.Pattern=1;sm.RequestState(true,null,"Money",DriverRequestFlags.kRequestEmulateEdith,1,null,null,null);
  Check(NativeScene.Clock==6,"terminal before destination entry cannot complete the later requested state");
  sm=New();NativeScene.Pattern=2;bool timeout=false;try{sm.RequestState(true,null,"Money",DriverRequestFlags.kRequestEmulateEdith,1,null,null,null);}catch(SacsTimeoutException){timeout=true;}
  Check(timeout&&NativeScene.Clock>=40,"missing timing completion preserves native bounded timeout");
  Check(sm.HandleEventsAsynchronously,"timeout also restores native asynchronous callbacks");
  sm=New();NativeScene.Pattern=3;bool abort=false;try{sm.RequestState(true,null,"Money",DriverRequestFlags.kRequestEmulateEdith,1,null,null,null);}catch(SacsErrorException){abort=true;}
  Check(abort,"another destination interrupts the global request rather than completing it");
  sm=New();sm.RequestState(false,null,"Loop1",DriverRequestFlags.kRequestEmulateEdith,1,null,null,null);
  Check(NativeScene.Clock==0&&NativeScene.RequestCount==1,"nonblocking loop advances the shared graph once without waiting");
  sm.FlushEventQueue();Check(NativeScene.Events.StartsWith("3:"),"flush dispatches queued native events synchronously before returning");
  Console.WriteLine(checks+" native SACS RequestState contract assertions passed (original method; proxy calls simulated)");
 }
}
public static class NativeScene
{
 public static int Pattern,RequestCount,BridgeReads;public static uint ActorHash;public static double Clock;public static string Events;public static List<string>Filters=new List<string>();
 public static void Reset(){Pattern=RequestCount=BridgeReads=0;ActorHash=0;Clock=0;Events="";Filters.Clear();SacsProxy.Instance=new SacsProxy();}
}
public interface IEvent{uint EventSubType{get;}uint EventId{get;}string EventMessage{get;}}
public sealed class NativeEvent:IEvent{public uint Sub,Id;public double At;public uint EventSubType{get{return Sub;}}public uint EventId{get{return Id;}}public string EventMessage{get{return "native fixture";}}}
public sealed class NativeQueue
{
 public List<NativeEvent>Events=new List<NativeEvent>();public void Add(uint subtype,uint id,double at){Events.Add(new NativeEvent{Sub=subtype,Id=id,At=at});}
 public bool GetNextEvent(bool wait,out IEvent evt){foreach(NativeEvent item in new List<NativeEvent>(Events))if(item.At<=NativeScene.Clock){Events.Remove(item);evt=item;return true;}evt=null;return true;}
}
[Flags]public enum DriverRequestFlags{ kNone=0,kClearQueue=1,kInterrupt=2,kYield=16,kRequestWaitOnBridge=32,kRequestEmulateEdith=64,kRequestDoNotWaitForAnimation=1024 }
public enum EventKeyOperation{kEKOAddPersistent,kEKORemovePersistent,kEKOAddOneShot,kEKORemoveOneShot}
public enum ResultCodes{kSuccess=0,kGenericFailure=-1,kInterrupted=-2,kTimeout=-3,kProxyInvalid=-4}
public enum LogLevel{Info}
public sealed class SacsErrorException:Exception{public SacsErrorException(string text):base(text){}public SacsErrorException(string text,Exception error):base(text,error){}public SacsErrorException(ResultCodes code,string actor,string state):base(code+":"+actor+":"+state){}}
public sealed class SacsTimeoutException:Exception{public SacsTimeoutException(string actor,string state){}}
public sealed class SacsAbortException:Exception{public SacsAbortException(string actor,string state){}}
public sealed class ResetException:Exception{}
public struct ObjectGuid{public int Value;public static ObjectGuid InvalidObjectGuid{get{return new ObjectGuid();}}public static bool operator==(ObjectGuid a,ObjectGuid b){return a.Value==b.Value;}public static bool operator!=(ObjectGuid a,ObjectGuid b){return a.Value!=b.Value;}public override int GetHashCode(){return Value;}public override bool Equals(object o){return o is ObjectGuid&&((ObjectGuid)o).Value==Value;}}
public static class Objects{public static bool IsValid(ObjectGuid id){return true;}}
public static class Simulator{public static ObjectGuid CurrentTask{get{return new ObjectGuid{Value=1};}}public static void CheckYieldingContext(){}public static double TicksElapsed(){return NativeScene.Clock;}public static void Sleep(uint ticks){NativeScene.Clock++;}}
public static class ResourceUtils{public static uint HashString32(string value){uint hash=2166136261u;foreach(char c in value.ToLowerInvariant())hash=hash*16777619u^(byte)c;return hash;}public static string UnHash(uint value){return value.ToString();}}
public interface IHasBridgeOrigin{BridgeOrigin BridgeOrigin{get;set;}}
public sealed class NativeActor:IHasBridgeOrigin{public BridgeOrigin BridgeOrigin{get{NativeScene.BridgeReads++;return null;}set{}}}
public sealed class BridgeOrigin{public bool UseInterrupt;public bool ShouldBridgeTo(StateMachineClient sm){return false;}public void MakeRequest(){}public void BridgeTo(StateMachineClient sm,string actor){}}
public sealed class SacsProxy
{
 public static SacsProxy Instance=new SacsProxy();public NativeQueue Queue;
 public void UpdateEventFilter(uint handle,uint type,uint subtype,uint id,EventKeyOperation operation){NativeScene.Filters.Add((operation==EventKeyOperation.kEKOAddPersistent?"add":"remove")+":"+type+":"+subtype+":"+id);}
 public ResultCodes RequestState(bool yield,uint handle,uint actor,uint state,DriverRequestFlags flags,float timeout,uint unknown,uint bridge,uint bridgeActor){
  NativeScene.RequestCount++;NativeScene.ActorHash=actor;
  // Use the literal captured terminal id rather than the production helper.
  if(NativeScene.Pattern==1)Queue.Add(5,0x42207261u,0);
  if(NativeScene.Pattern==3){Queue.Add(10,0x42207261u,0);Queue.Add(10,ResourceUtils.HashString32("Exit"),0);return ResultCodes.kSuccess;}
  Queue.Add(3,state,0);Queue.Add(6,301,1);Queue.Add(6,302,2);Queue.Add(6,201,3);Queue.Add(6,202,4);
  if(NativeScene.Pattern!=2)Queue.Add(5,0x42207261u,6);
  else{Queue.Add(4,0,40);Queue.Add(4,0,40);}
  return ResultCodes.kSuccess;
 }
}
public partial class StateMachineClient
{
 sealed class NativeHandle{public uint mHandle=1;}
 private NativeHandle mDriver=new NativeHandle();private ObjectGuid mScriptHandle=new ObjectGuid{Value=1};private NativeQueue mEventQueue;
 private Dictionary<string,IHasBridgeOrigin>mActors=new Dictionary<string,IHasBridgeOrigin>();private Exception mPendingException;private float mTimeoutTime=-1,mTimeoutIntervalInTicks=-1;private object _;
 public bool TraceEvents,AbortRequested,UseActorBridgeOrigins=true;public bool HandleEventsAsynchronously=true;
 private SacsProxy Proxy{get{return SacsProxy.Instance;}}
 public StateMachineClient(){mEventQueue=new NativeQueue();SacsProxy.Instance.Queue=mEventQueue;mActors.Add("x",new NativeActor());mActors.Add("y",new NativeActor());}
 private uint Hash32(string text){return ResourceUtils.HashString32(text);}
 private void CheckForException(){if(mPendingException!=null)throw mPendingException;}
 private void OnEvent(IEvent evt,bool callback,bool synchronous){NativeScene.Events+=(NativeScene.Events==""?"":",")+evt.EventSubType+":"+evt.EventId.ToString("x8");}
}
