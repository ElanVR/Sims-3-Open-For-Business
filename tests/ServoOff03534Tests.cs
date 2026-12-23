using System;using System.Collections.Generic;using Elanvr.OpenForBusiness;using Sims3.Gameplay.Actors;using Sims3.Gameplay.Interactions;using Sims3.SimIFace;
namespace Sims3.SimIFace{
 public enum AnimationPriority{kAPNormalPlus} public enum HiddenFlags{Nothing,Model} public enum ExitReason{Default=3,Canceled=1,RouteFailed=2}
 public enum FindGoodLocationBooleans{Routable}
 public sealed class ResetException:Exception{}
 public struct Vector3{public float x,y,z;public Vector3(float x,float y,float z){this.x=x;this.y=y;this.z=z;}public static Vector3 operator+(Vector3 a,Vector3 b){return new Vector3(a.x+b.x,a.y+b.y,a.z+b.z);}}
 public static class World{public class FindGoodLocationParams{public FindGoodLocationParams(Vector3 v){}public float MaximumSearchRadius;public int RequiredRoomID;public FindGoodLocationBooleans BooleanConstraints;}public static int GetRoomId(Vector3 p){return 0;}}
 public static class Simulator{public static long TicksElapsed(){return ServoNative.Sleeps;}public static void Sleep(uint ticks){ServoNative.Sleeps++;if(ServoNative.Driver!=null)ServoNative.Driver.DeliverReady();if(ServoNative.RepairMode!=0){if(ServoNative.Sleeps==10){ServoNative.Borrowed=ServoNative.Driver;if(!WorkbenchServoCommand.TakeExternalPose(ServoNative.Active,ServoNative.Token,new InteractionInstance(),true)||ServoNative.Borrowed.Disposals!=0||!ServoNative.Borrowed.LoopActive)throw new Exception("FAIL: retained pose lost before replacement");if(WorkbenchServoCommand.ReleaseExternalPose(ServoNative.Active,new object())||WorkbenchServoCommand.CompleteRepair(ServoNative.Active,new object()))throw new Exception("FAIL: foreign repair lease accepted");}if(ServoNative.Sleeps==12){if(ServoNative.RepairMode==2){WorkbenchServoCommand.GiveBackExternalPose(ServoNative.Active,ServoNative.Token);ServoNative.RepairMode=0;}else if(!WorkbenchServoCommand.ReleaseExternalPose(ServoNative.Active,ServoNative.Token)||ServoNative.Borrowed.Disposals!=1)throw new Exception("FAIL: replacement did not retire exact pose");}if(ServoNative.Sleeps==14&&ServoNative.RepairMode!=4){if(ServoNative.RepairMode==1){if(!WorkbenchServoCommand.CompleteRepair(ServoNative.Active,ServoNative.Token))throw new Exception("FAIL: owned repair commit rejected");var state=WorkbenchServoNeeds.Find(ServoNative.Active);state.Broken=state.PoweredDown=false;}WorkbenchServoCommand.GiveBackExternalPose(ServoNative.Active,ServoNative.Token);ServoNative.RepairMode=0;}if(ServoNative.RepairMode==4&&ServoNative.Sleeps==14){if(!WorkbenchServoCommand.RequestBrokenPoseReturn(ServoNative.Active,ServoNative.Token))throw new Exception("FAIL: broken return request rejected");ServoNative.Returning=true;}if(ServoNative.RepairMode==4&&ServoNative.Sleeps>=15&&ServoNative.Sleeps<19&&WorkbenchServoCommand.BrokenPoseReturned(ServoNative.Active,ServoNative.Token))throw new Exception("FAIL: acknowledged before native pose blend");if(ServoNative.RepairMode==4&&ServoNative.Sleeps==19){if(!WorkbenchServoCommand.BrokenPoseReturned(ServoNative.Active,ServoNative.Token))throw new Exception("FAIL: broken return not acknowledged");WorkbenchServoCommand.GiveBackExternalPose(ServoNative.Active,ServoNative.Token);ServoNative.RepairMode=0;ServoNative.Returning=false;}if(ServoNative.Sleeps>=10&&ServoNative.Sleeps<=14)return;}if(ServoNative.Borrow){if(ServoNative.Sleeps==10)WorkbenchServoCommand.TakeExternalPose(ServoNative.Active,ServoNative.Token,new Sims3.Gameplay.Interactions.InteractionInstance());if(ServoNative.Sleeps==12)WorkbenchServoCommand.GiveBackExternalPose(ServoNative.Active,ServoNative.Token);if(ServoNative.Sleeps>=10&&ServoNative.Sleeps<=12)return;}if(ServoNative.Driver==null||!ServoNative.Driver.LoopActive)throw new Exception("FAIL: idle replaced inactive loop");if(ServoNative.Sleeps>=180){if(ServoNative.CancelWait)ServoNative.Active.Exit=true;else foreach(var s in WorkbenchServoNeeds.States.Values){s.PoweredDown=false;s.Power=100;}}}}
 public interface IEvent{}
 public sealed class StateMachineClient:IDisposable{
  private Action<StateMachineClient,IEvent> Ready;public void AddSynchronousOneShotScriptEventHandler(uint id,Action<StateMachineClient,IEvent> cb){if(id==59990)Ready=cb;}private int ReadyAt;public void DeliverReady(){if(Ready!=null&&ServoNative.Sleeps>=ReadyAt){var cb=Ready;Ready=null;cb(this,null);}}public string Name;public int Resets,Disposals;public bool UseActorBridgeOrigins,LoopActive;
  public static StateMachineClient Acquire(Sim sim,string name){ServoNative.Driver=new StateMachineClient{Name=name};return ServoNative.Driver;}
  public static StateMachineClient Acquire(Sim s,string n,AnimationPriority p){return Acquire(s,n);}
  public void SetActor(string role,Sim sim){}public void EnterState(string a,string s){}
  public void RequestState(bool wait,string actor,string state,Sims3.SimIFace.SACS.DriverRequestFlags f,int timeout){if(ServoNative.ExpectBoot&&((state=="Start"&&ServoNative.Active.Hidden!=HiddenFlags.Model)||(state=="PowerOn"&&(ServoNative.Active.Hidden!=HiddenFlags.Nothing||ServoNative.Shell))))throw new Exception("FAIL: boot reveal order");if(state=="LoopOff"||state=="LoopBroken"){if(wait)throw new Exception("FAIL: synchronous request to an indefinite pose");LoopActive=true;ServoNative.LoopRequests++;if(state=="LoopBroken"&&Ready!=null)ReadyAt=ServoNative.Sleeps+1;}else LoopActive=false;ServoNative.Phases.Add(state);if(ServoNative.PhaseFailure==state)throw new Exception("native phase failure");}
  public void FlushEventQueue(){}public void Reset(){Resets++;if(ServoNative.ResetFailure)throw new Exception("native reset failure");}public void Dispose(){Disposals++;}
 }
}
namespace Sims3.SimIFace.SACS{public enum DriverRequestFlags{kRequestEmulateEdith}}
namespace Sims3.Gameplay.ActorSystems{}
namespace Sims3.Gameplay.Autonomy{public enum CommodityKind{Standing}}
namespace Sims3.Gameplay.Core{public class Lot{}public static class LotManager{public static Lot GetLotAtPoint(Vector3 p){return ServoNative.Lot;}}}
namespace Sims3.Gameplay{public static class GlobalFunctions{public static bool FindGoodLocation(Sim s,World.FindGoodLocationParams p,out Vector3 v,out Vector3 f){v=f=new Vector3();return false;}}}
namespace Sims3.Gameplay.Interactions{
 public delegate string GreyedOutTooltipCallback();public sealed class DoesntRequireTuningAttribute:Attribute{}
 public class InteractionObjectPair{public object InteractionDefinition;}
 public struct InteractionInstanceParameters{}
 public enum InteractionPriorityLevel{CriticalNPCBehavior}public class InteractionPriority{public InteractionPriority(InteractionPriorityLevel x){}}
 public class PreconditionOptions{public PreconditionOptions(object d){}}public class PosturePreconditionOptionsData{public void AddOption(object o){}}public class PosturePreconditionSetData{public PosturePreconditionSetData(object c,int v){}}
 public class InteractionInstance{public object InteractionDefinition;}
 public class Interaction<A,T>:InteractionInstance{
  public A Actor;public T Target;public object PosturePreconditions;
  public virtual void Init(ref InteractionInstanceParameters p){}protected virtual bool Run(){return false;}public bool Execute(){return Run();}
  protected void StandardEntry(){}protected void StandardExit(){ServoNative.Exits++;}
 }
 public class ImmediateInteraction<A,T>:Interaction<A,T>{}
 public class InteractionDefinition<A,T,R> where R:Interaction<A,T>,new(){
  protected virtual string GetInteractionName(A a,T t,InteractionObjectPair p){return "";}
  protected virtual bool Test(A a,T t,bool auto,ref GreyedOutTooltipCallback tip){return true;}
  public InteractionInstance CreateInstance(T t,A a,InteractionPriority p,bool auto,bool cancel){return new R{Actor=a,Target=t,InteractionDefinition=this};}
 }
 public class ImmediateInteractionDefinition<A,T,R>:InteractionDefinition<A,T,R> where R:Interaction<A,T>,new(){}
 public class Queue{public readonly List<InteractionInstance> InteractionList=new List<InteractionInstance>();public bool AddNext(InteractionInstance action){InteractionList.Add(action);return true;}public void CancelAllInteractions(){InteractionList.Clear();}}
}
namespace Sims3.Gameplay.Actors{
 public class Bridge{public bool IsOnStateMachine(StateMachineClient sm){return true;}}
 public class Sim{
  public object Posture,Standing=new object();public bool HasBeenDestroyed,InWorld=true,IsOutside=true,Exit;
  public Description SimDescription=new Description();public class Description{public ulong SimDescriptionId=1;}public Vector3 Position;public Sims3.Gameplay.Core.Lot LotCurrent=ServoNative.Lot;
  public HiddenFlags Hidden;public InteractionInstance CurrentInteraction;public Queue InteractionQueue=new Queue();public Bridge BridgeOrigin;
  public readonly List<InteractionObjectPair> Interactions=new List<InteractionObjectPair>();
  public Sim(){Posture=Standing;}public bool HasExitReason(ExitReason x){return Exit;}public void SetHiddenFlags(HiddenFlags f){Hidden=f;}
  public bool RouteToPointRadius(Vector3 p,float r){return true;}public bool RouteToObjectRadialRange(Sim t,float a,float b){return true;}public bool RouteTurnToFace(Vector3 p){return true;}
  public void AddInteraction(object definition){Interactions.Add(new InteractionObjectPair{InteractionDefinition=definition});}public void RemoveInteractionByType(object definition){Interactions.RemoveAll(delegate(InteractionObjectPair p){return p.InteractionDefinition==definition;});}
 }
}
namespace Elanvr.OpenForBusiness{
 public static class Bootstrap{public static bool Ready=true;public static int Generation=1;public static void Trace(string s){}public static void Error(string s,Exception ex){ServoNative.Errors++;}}
 public static class ModRemoval{public static bool InProgress;}
 public class WorkbenchServoState{public bool Broken,PoweredDown,Recharging,BootPending;public float Power;public ulong SimId;}
 public static class WorkbenchServoNeeds{public static readonly Dictionary<Sim,WorkbenchServoState> States=new Dictionary<Sim,WorkbenchServoState>();public static WorkbenchServoState Find(Sim s){WorkbenchServoState state;return s!=null&&States.TryGetValue(s,out state)?state:null;}public static bool IsServo(Sim s){return Find(s)!=null;}}
 public static class WorkbenchServoCreation{public static void Consume(WorkbenchServoState s){Consume(s,false);}public static void Consume(WorkbenchServoState s,bool ready){if(s.BootPending&&!ready)return;if(ready&&ServoNative.Shell&&(!ServoNative.Phases.Contains("Start")||ServoNative.Active.Hidden!=HiddenFlags.Model))throw new Exception("FAIL: swap before hidden Start pose");ServoNative.Shell=false;}}
 public static class WorkbenchUseCatalog{public const int Recharge=1,PowerUp=2,PowerDown=3;public static string Text(int id){return "";}}
 public sealed class WorkbenchServoFault:Interaction<Sim,Sim>{public class Definition:InteractionDefinition<Sim,Sim,WorkbenchServoFault>{public Definition(bool b){}}}
 public static class WorkbenchServoChoreSwitch{public class Definition{}}
 public static class WorkbenchRemoteScene{public static bool Play(InteractionInstance a,Sim s){return true;}}
 public static class BusinessAnimationHandoff{
  public static bool Idle(Sim sim,int gen){if(ServoNative.Returning)throw new Exception("FAIL: return went through idle");return true;}
  public static bool Exit(Sim sim,StateMachineClient driver,int gen){ServoNative.Handoffs++;if(ServoNative.ExitFailure)throw new NotSupportedException("Attempting to yield in a non-yielding context!");return true;}
 }
}
public static class ServoNative{
 public static readonly Sims3.Gameplay.Core.Lot Lot=new Sims3.Gameplay.Core.Lot();public static StateMachineClient Driver;
 public static bool ExitFailure,ResetFailure,ExpectBoot,Shell;public static Sim Active;public static string PhaseFailure;public static int Errors,Exits,Handoffs,Sleeps,LoopRequests;public static bool CancelWait;public static bool Returning;public static bool Borrow;public static int RepairMode;public static StateMachineClient Borrowed;public static readonly object Token=new object();
 public static readonly List<string> Phases=new List<string>();
}
class ServoVisibilityTests{
 static int checks;static Sim sim;static WorkbenchServoState state;
 static void Check(bool value,string label){checks++;if(!value)throw new Exception("FAIL: "+label);}
 static WorkbenchServoCommand Seed(WorkbenchServoCommand.Command action){
  ServoNative.ResetFailure=ServoNative.ExitFailure=false;WorkbenchServoCommand.Stop();WorkbenchServoNeeds.States.Clear();ServoNative.Phases.Clear();ServoNative.PhaseFailure=null;ServoNative.Driver=null;ServoNative.Errors=ServoNative.Exits=ServoNative.Handoffs=0;
  ServoNative.Returning=false;ServoNative.Borrow=false;ServoNative.RepairMode=0;ServoNative.Borrowed=null;ServoNative.CancelWait=false;ServoNative.Sleeps=ServoNative.LoopRequests=0;Bootstrap.Ready=true;Bootstrap.Generation++;ModRemoval.InProgress=false;
  sim=new Sim{Hidden=HiddenFlags.Model};state=new WorkbenchServoState{BootPending=action==WorkbenchServoCommand.Command.Boot};WorkbenchServoNeeds.States.Add(sim,state);
  var run=new WorkbenchServoCommand{Actor=sim,Target=sim,InteractionDefinition=new WorkbenchServoCommand.Definition(action)};sim.CurrentInteraction=run;ServoNative.Active=sim;ServoNative.ExpectBoot=action==WorkbenchServoCommand.Command.Boot;ServoNative.Shell=ServoNative.ExpectBoot;return run;
 }
 static void Cleared(){Check(sim.Hidden==HiddenFlags.Nothing,"committed Servo revealed");Check(!state.BootPending&&!state.Recharging,"boot and recharge flags released");Check(ServoNative.Driver!=null&&ServoNative.Driver.Resets==1&&ServoNative.Driver.Disposals==1,"owned driver released exactly once");Check(ServoNative.Exits==1,"standard exit runs even on cleanup error");}
 static void Main(){try{Execute();}catch(Exception ex){Console.WriteLine(ex);Environment.Exit(1);}}static void Execute(){
  var run=Seed(WorkbenchServoCommand.Command.Boot);Check(run.Execute(),"normal boot completes");Cleared();Check(ServoNative.Handoffs==1,"one successful handoff");
  foreach(string phase in new[]{"Start","PowerOn"}){run=Seed(WorkbenchServoCommand.Command.Boot);ServoNative.PhaseFailure=phase;Check(!run.Execute(),"native phase failure contained");Cleared();Check(ServoNative.Handoffs==0,"failed phase never yields from finally");}
  run=Seed(WorkbenchServoCommand.Command.Boot);ServoNative.ExitFailure=true;Check(!run.Execute(),"trace's handoff failure contained");Cleared();Check(ServoNative.Errors==1,"native failure logged");
  run=Seed(WorkbenchServoCommand.Command.Boot);ServoNative.ResetFailure=true;try{run.Execute();Check(false,"native reset failure propagated");}catch(Exception ex){Check(ex.Message=="native reset failure","original cleanup failure retained");}Cleared();
  run=Seed(WorkbenchServoCommand.Command.Boot);WorkbenchServoCommand.CheckBoot(sim,state);Check(sim.Hidden==HiddenFlags.Model&&state.BootPending&&ServoNative.Shell,"queued/running boot keeps folded shell and hidden Sim");
  run=Seed(WorkbenchServoCommand.Command.Boot);sim.CurrentInteraction=null;WorkbenchServoCommand.CheckBoot(sim,state);Check(sim.Hidden==HiddenFlags.Nothing&&!state.BootPending,"orphaned boot recovers visibility");
  run=Seed(WorkbenchServoCommand.Command.Boot);sim.CurrentInteraction=null;Bootstrap.Ready=false;WorkbenchServoCommand.CheckBoot(sim,state);Check(sim.Hidden==HiddenFlags.Model&&state.BootPending,"world teardown does not mutate resident");Bootstrap.Ready=true;
  run=Seed(WorkbenchServoCommand.Command.Recharge);state.Power=100;Check(run.Execute(),"recharge completes");Cleared();
  Check(!ServoNative.Shell,"fallback consumes source shell");run=Seed(WorkbenchServoCommand.Command.PowerDown);Check(run.Execute(),"power down waits until wake");Check(ServoNative.Sleeps==180&&ServoNative.LoopRequests==1,"one indefinite pose across 180 scheduler ticks");Check(ServoNative.Phases.Contains("PowerOff")&&ServoNative.Phases.Contains("PowerOn"),"shutdown and wake retain original clips");Cleared();
  run=Seed(WorkbenchServoCommand.Command.Recharge);state.Power=0;Check(run.Execute(),"recharge waits until full");Check(ServoNative.Sleeps==180&&ServoNative.LoopRequests==1,"recharge shares sustained off pose");Cleared();
  run=Seed(WorkbenchServoCommand.Command.PowerDown);ServoNative.CancelWait=true;Check(!run.Execute(),"cancelled command ends");Check(state.PoweredDown&&ServoNative.Driver.LoopActive&&ServoNative.Driver.Disposals==0,"cancel does not wake powered-down Servo");
  var wake=new WorkbenchServoCommand{Actor=sim,Target=sim,InteractionDefinition=new WorkbenchServoCommand.Definition(WorkbenchServoCommand.Command.Boot)};sim.Exit=false;sim.CurrentInteraction=wake;ServoNative.ExpectBoot=false;ServoNative.Phases.Clear();Check(wake.Execute(),"wake reuses held controller");Check(!ServoNative.Phases.Contains("Start")&&ServoNative.Phases.Contains("PowerOn"),"ordinary wake does not replay initialization pose");WorkbenchServoCommand.Stop();Check(ServoNative.Driver.Disposals==1,"held driver released exactly once");
  run=Seed((WorkbenchServoCommand.Command)Enum.Parse(typeof(WorkbenchServoCommand.Command),"RemoteShutdown"));state.PoweredDown=true;var remoteDefinition=(WorkbenchServoCommand.Definition)run.InteractionDefinition;
  var test=typeof(WorkbenchServoCommand.Definition).GetMethod("Test",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic);Check((bool)test.Invoke(remoteDefinition,new object[]{sim,sim,false,null}),"internal remote shutdown accepted after switch off");
  Check(run.Execute()&&ServoNative.Phases.Contains("PowerOff"),"remote shutdown plays powerOff before held pose");Cleared();
  run=Seed(WorkbenchServoCommand.Command.Wait);state.Broken=true;state.PoweredDown=true;ServoNative.CancelWait=true;Check(!run.Execute(),"cancelled broken wait ends");Check(ServoNative.Driver.Disposals==0&&ServoNative.Driver.LoopActive,"broken pose remains held until repair scene takes ownership");WorkbenchServoCommand.Stop();Check(ServoNative.Driver.Disposals==1,"broken held pose releases on world shutdown");
  run=Seed(WorkbenchServoCommand.Command.Wait);state.PoweredDown=false;sim.InteractionQueue.InteractionList.Add(run);Check(WorkbenchServoCommand.Queue(sim,WorkbenchServoCommand.Command.Boot),"repair wake accepts current wait kept at native queue head");Check(sim.InteractionQueue.InteractionList.Count==2,"current wait and one wake retained");Check(!WorkbenchServoCommand.Queue(sim,WorkbenchServoCommand.Command.Boot),"pending repair wake is never duplicated");
  run=Seed(WorkbenchServoCommand.Command.Boot);state.BootPending=false;sim.InteractionQueue.InteractionList.Add(run);Check(!WorkbenchServoCommand.Queue(sim,WorkbenchServoCommand.Command.Boot),"running boot cannot enqueue another boot");
  run=Seed(WorkbenchServoCommand.Command.Wait);state.Broken=true;ServoNative.Borrow=true;Check(run.Execute(),"wait resumes after external repair pose returns");Check(ServoNative.LoopRequests==2,"broken/off pose is reacquired exactly once on Servo own task");Cleared();
  run=Seed(WorkbenchServoCommand.Command.Wait);state.Broken=state.PoweredDown=true;ServoNative.RepairMode=1;Check(run.Execute(),"completed repair releases active wait successfully");Check(!state.Broken&&!state.PoweredDown,"completed repair leaves Servo on");Check(!ServoNative.Phases.Contains("PowerOn")&&ServoNative.Handoffs==0,"repair does not replay power-on");Check(ServoNative.Driver.Disposals==1&&ServoNative.LoopRequests==1,"one retained pose retired, no replacement wait or wake");
  foreach(int mode in new[]{2,3}){run=Seed(WorkbenchServoCommand.Command.Wait);state.Broken=state.PoweredDown=true;ServoNative.CancelWait=true;ServoNative.RepairMode=mode;Check(!run.Execute(),"interrupted repair keeps broken wait");Check(state.Broken&&state.PoweredDown&&!ServoNative.Phases.Contains("PowerOn"),"interrupted repair cannot turn Servo on");Check(ServoNative.LoopRequests==(mode==2?1:2),"abort preserves or reacquires exact pose");WorkbenchServoCommand.Stop();}
  run=Seed(WorkbenchServoCommand.Command.Wait);state.Broken=state.PoweredDown=true;ServoNative.CancelWait=true;ServoNative.RepairMode=4;Check(!run.Execute(),"returned pose remains in interrupted broken wait");Check(state.Broken&&state.PoweredDown&&!ServoNative.Phases.Contains("PowerOn"),"cancelled repair stays broken and off");Check(ServoNative.LoopRequests==2&&ServoNative.Driver.Disposals==0&&ServoNative.Driver.Name=="ElanvrOFB03534ServoReturn","returned private driver survives paired-scene release");WorkbenchServoCommand.Stop();
  run=Seed(WorkbenchServoCommand.Command.Wait);state.Broken=state.PoweredDown=true;sim.CurrentInteraction=null;Check(WorkbenchServoCommand.TakeExternalPose(sim,ServoNative.Token,new InteractionInstance(),true)&&WorkbenchServoCommand.RequestBrokenPoseReturn(sim,ServoNative.Token),"missing wait queued on Servo own task");Check(sim.InteractionQueue.InteractionList.Count==1,"one deferred own-task wait");Check(!WorkbenchServoCommand.RequestBrokenPoseReturn(sim,new object()),"foreign return owner rejected");WorkbenchServoCommand.Stop();
  Console.WriteLine(checks+" production Servo shutdown/charge/initialization assertions passed");
 }
}
