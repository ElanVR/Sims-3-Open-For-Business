using System;
using System.Collections.Generic;
using Sims3.Gameplay;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.ActorSystems;
using Sims3.Gameplay.Autonomy;
using Sims3.Gameplay.Core;
using Sims3.Gameplay.Interactions;
using Sims3.SimIFace;
using Sims3.SimIFace.SACS;
namespace Elanvr.OpenForBusiness
{
 public sealed class WorkbenchServoCommand:Interaction<Sim,Sim>
 {
  public enum Command{PowerDown,Recharge,Boot,Wait,RemoteOff,RemoteOn,RemoteShutdown}
  private sealed class Pose
  {
#if GAME
   public readonly SceneEffects Effects=new SceneEffects();
#endif
   public Sim Sim;public StateMachineClient Driver;public InteractionInstance Owner;public int Generation=Bootstrap.Generation;public bool Pending=true,Cancelled,ReturnReady;public string Phase;public long ReturnTick;}
  private static readonly Dictionary<Sim,Pose> Poses=new Dictionary<Sim,Pose>();
  private static readonly Dictionary<Sim,object> ReturningPoses=new Dictionary<Sim,object>();
  private static readonly Dictionary<Sim,object> ExternalPoses=new Dictionary<Sim,object>();
  internal static bool TakeExternalPose(Sim sim,object owner,InteractionInstance interaction)
  {return TakeExternalPose(sim,owner,interaction,false);}
  internal static bool TakeExternalPose(Sim sim,object owner,InteractionInstance interaction,bool retain)
  {
   if(sim==null||owner==null||!Context(sim,Bootstrap.Generation)||ExternalPoses.ContainsKey(sim)
    ||sim.CurrentInteraction!=null&&!(sim.CurrentInteraction is WorkbenchServoCommand)&&sim.CurrentInteraction!=interaction)return false;
   Pose current;if(Poses.TryGetValue(sim,out current)&&current.Pending)return false;
   ExternalPoses.Add(sim,owner);
   try{if(!retain&&!ReleaseExternalPose(sim,owner)){GiveBackExternalPose(sim,owner);return false;}return true;}
   catch{GiveBackExternalPose(sim,owner);throw;}
  }
  internal static void GiveBackExternalPose(Sim sim,object owner)
  {object held;if(ExternalPoses.TryGetValue(sim,out held)&&held==owner){ExternalPoses.Remove(sim);ReturningPoses.Remove(sim);}}
  // Retaining the broken pose covers factory/acquisition yields. Only the
  // exact external lease may retire it after the replacement Start has played.
  internal static bool ReleaseExternalPose(Sim sim,object owner)
  {object held;if(!Context(sim,Bootstrap.Generation)||!ExternalPoses.TryGetValue(sim,out held)||held!=owner)return false;Pose pose;if(Poses.TryGetValue(sim,out pose))Release(pose);return true;}
  internal static bool RequestBrokenPoseReturn(Sim sim,object owner)
  {
   object held;WorkbenchServoState state=WorkbenchServoNeeds.Find(sim);
   if(!Context(sim,Bootstrap.Generation)||!ExternalPoses.TryGetValue(sim,out held)||held!=owner||state==null||!state.Broken||!state.PoweredDown)return false;
   ReturningPoses[sim]=owner;Pose pose;
   if(Poses.TryGetValue(sim,out pose)&&!pose.Pending&&!pose.Cancelled&&pose.Driver!=null&&pose.Phase=="LoopBroken"){pose.ReturnReady=true;pose.ReturnTick=Simulator.TicksElapsed()-4;return true;}
   WorkbenchServoCommand active=sim.CurrentInteraction as WorkbenchServoCommand;
   if(active!=null&&!sim.HasExitReason(ExitReason.Default))return true;
   if(sim.InteractionQueue==null)return false;
   foreach(InteractionInstance action in sim.InteractionQueue.InteractionList){WorkbenchServoCommand command=action as WorkbenchServoCommand;Definition definition=command==null?null:command.InteractionDefinition as Definition;if(definition!=null&&definition.Action==Command.Wait&&action!=active)return true;}
   return sim.InteractionQueue.AddNext(new Definition(Command.Wait).CreateInstance(sim,sim,new InteractionPriority(InteractionPriorityLevel.CriticalNPCBehavior),false,false));
  }
  internal static bool BrokenPoseReturned(Sim sim,object owner)
  {object held;Pose pose;return Context(sim,Bootstrap.Generation)&&ExternalPoses.TryGetValue(sim,out held)&&held==owner&&ReturningPoses.TryGetValue(sim,out held)&&held==owner&&Poses.TryGetValue(sim,out pose)&&!pose.Pending&&!pose.Cancelled&&pose.Driver!=null&&pose.Phase=="LoopBroken"&&pose.ReturnReady&&Simulator.TicksElapsed()-pose.ReturnTick>=4;}
  private static bool Returning(Sim sim)
  {object owner,held;return ReturningPoses.TryGetValue(sim,out owner)&&ExternalPoses.TryGetValue(sim,out held)&&held==owner;}
  private bool repairCompleted;
  internal static bool CompleteRepair(Sim sim,object owner)
  {object held;if(!Context(sim,Bootstrap.Generation)||!ExternalPoses.TryGetValue(sim,out held)||held!=owner)return false;WorkbenchServoCommand waiting=sim.CurrentInteraction as WorkbenchServoCommand;if(waiting!=null)waiting.repairCompleted=true;return true;}
  public override void Init(ref InteractionInstanceParameters parameters){base.Init(ref parameters);PosturePreconditions=Standing();}
  internal static PreconditionOptions Standing(){PosturePreconditionOptionsData data=new PosturePreconditionOptionsData();data.AddOption(new PosturePreconditionSetData(CommodityKind.Standing,1));return new PreconditionOptions(data);}
  [DoesntRequireTuning]public sealed class Definition:InteractionDefinition<Sim,Sim,WorkbenchServoCommand>
  {
   public Command Action;public Definition(){}public Definition(Command command){Action=command;}
   protected override string GetInteractionName(Sim a,Sim t,InteractionObjectPair pair){return WorkbenchUseCatalog.Text(Action==Command.Recharge?WorkbenchUseCatalog.Recharge:Action==Command.Boot||Action==Command.RemoteOn?WorkbenchUseCatalog.PowerUp:WorkbenchUseCatalog.PowerDown);}
   protected override bool Test(Sim actor,Sim target,bool auto,ref GreyedOutTooltipCallback tip)
   {WorkbenchServoState state=WorkbenchServoNeeds.Find(target);if(!Bootstrap.Ready||ModRemoval.InProgress||state==null||target.HasBeenDestroyed||actor==null||actor.HasBeenDestroyed||actor.LotCurrent!=target.LotCurrent||state.Broken&&Action!=Command.Wait)return false;if(Action==Command.Boot||Action==Command.Wait||Action==Command.RemoteShutdown)return actor==target;if(auto)return false;return actor==target?(Action==Command.PowerDown||Action==Command.Recharge)&&!state.PoweredDown:Action==Command.RemoteOn?state.PoweredDown:Action==Command.RemoteOff&&!state.PoweredDown;}
  }
  public static void Bind(Sim target)
  {
   if(target.Interactions!=null)foreach(InteractionObjectPair pair in new List<InteractionObjectPair>(target.Interactions))if(pair.InteractionDefinition is Definition||pair.InteractionDefinition is WorkbenchServoWake.Definition||pair.InteractionDefinition is WorkbenchServoFault.Definition||pair.InteractionDefinition is WorkbenchServoChoreSwitch.Definition||pair.InteractionDefinition is WorkbenchServoTuneUp.Definition)target.RemoveInteractionByType(pair.InteractionDefinition);
   if(!WorkbenchServoNeeds.IsServo(target))return;target.AddInteraction(new Definition(Command.PowerDown));target.AddInteraction(new Definition(Command.Recharge));target.AddInteraction(new WorkbenchServoWake.Definition());target.AddInteraction(new Definition(Command.RemoteOff));target.AddInteraction(new Definition(Command.RemoteOn));target.AddInteraction(new WorkbenchServoFault.Definition(true));target.AddInteraction(new WorkbenchServoChoreSwitch.Definition());target.AddInteraction(new WorkbenchServoTuneUp.Definition());
  }
  public static bool Queue(Sim sim,Command command)
  {
#if GAME
   WorkbenchRobotDiagnostics.Servo(sim,"QUEUE_REQUEST","command="+command);
#endif
   if(sim==null||sim.HasBeenDestroyed||sim.InteractionQueue==null)return false;WorkbenchServoState state=WorkbenchServoNeeds.Find(sim);if(state==null||!Bootstrap.Ready||ModRemoval.InProgress)return false;
   if(ExternalPoses.ContainsKey(sim))return false;
   WorkbenchServoCommand waiting=sim.CurrentInteraction as WorkbenchServoCommand;
   if(waiting!=null){Definition current=waiting.InteractionDefinition as Definition;if(command!=Command.Boot||state.Broken||state.PoweredDown||current==null||current.Action!=Command.Wait)return false;}
   // EA keeps the active head in InteractionList. Only this completed broken
   // wait may precede its repair wake; any other pending command still wins.
   foreach(InteractionInstance action in sim.InteractionQueue.InteractionList)if(action is WorkbenchServoCommand&&action!=waiting)return false;
   bool queued=sim.InteractionQueue.AddNext(new Definition(command).CreateInstance(sim,sim,new InteractionPriority(InteractionPriorityLevel.CriticalNPCBehavior),false,false));
#if GAME
   WorkbenchRobotDiagnostics.Servo(sim,"QUEUE_RESULT","command="+command+"; queued="+queued);
#endif
   return queued;
  }
  private static bool IsBoot(InteractionInstance action){WorkbenchServoCommand command=action as WorkbenchServoCommand;Definition definition=command==null?null:command.InteractionDefinition as Definition;return definition!=null&&definition.Action==Command.Boot;}
  public static void CheckBoot(Sim sim,WorkbenchServoState state)
  {if(!state.BootPending||sim==null||sim.HasBeenDestroyed||!Bootstrap.Ready||ModRemoval.InProgress)return;if(IsBoot(sim.CurrentInteraction))return;if(sim.InteractionQueue!=null)foreach(InteractionInstance action in sim.InteractionQueue.InteractionList)if(IsBoot(action))return;state.BootPending=false;WorkbenchServoCreation.Consume(state);sim.SetHiddenFlags(HiddenFlags.Nothing);Bootstrap.Trace("SERVO_CANCELLED_BOOT_REVEALED; sim="+state.SimId);}
  private static bool Context(Sim sim,int generation)
  {return Bootstrap.Ready&&!ModRemoval.InProgress&&generation==Bootstrap.Generation&&sim!=null&&!sim.HasBeenDestroyed&&sim.InWorld&&WorkbenchServoNeeds.IsServo(sim);}
  private static Pose Acquire(Sim sim,InteractionInstance owner)
  {
   bool returning=Returning(sim);if(ExternalPoses.ContainsKey(sim)&&!returning)return null;
   Pose pose;if(Poses.TryGetValue(sim,out pose)){if(pose.Pending||pose.Cancelled||pose.Driver==null)return null;pose.Owner=owner;return pose;}
   pose=new Pose{Sim=sim,Owner=owner};Poses.Add(sim,pose);bool keep=false;
   try{if(!returning&&!BusinessAnimationHandoff.Idle(sim,pose.Generation))return null;pose.Driver=StateMachineClient.Acquire(sim,returning?"ElanvrOFB03534ServoReturn":"ElanvrOFB0350Servo",AnimationPriority.kAPNormalPlus);if(pose.Driver==null||pose.Cancelled||!Context(sim,pose.Generation)||sim.CurrentInteraction!=owner)return null;pose.Driver.UseActorBridgeOrigins=false;pose.Driver.SetActor("x",sim);
#if GAME
   pose.Effects.Bind(pose.Driver,"x",delegate(string actor){return Context(sim,pose.Generation)?sim:null;});
#endif
   if(returning)pose.Driver.AddSynchronousOneShotScriptEventHandler(59990,delegate(StateMachineClient sm,IEvent ev){Pose current;if(!pose.Cancelled&&Context(sim,pose.Generation)&&Poses.TryGetValue(sim,out current)&&current==pose){pose.ReturnReady=true;pose.ReturnTick=Simulator.TicksElapsed();}});pose.Driver.EnterState("x","Enter");keep=true;return pose;}
   finally{pose.Pending=false;if(!keep||pose.Cancelled)Release(pose);}
  }
  private static void Release(Pose pose)
  {Pose current;if(Poses.TryGetValue(pose.Sim,out current)&&current==pose)Poses.Remove(pose.Sim);pose.Cancelled=true;if(pose.Pending)return;
#if GAME
   pose.Effects.Dispose();
#endif
   StateMachineClient driver=pose.Driver;pose.Driver=null;if(driver!=null){try{if(pose.Sim!=null&&!pose.Sim.HasBeenDestroyed&&pose.Sim.BridgeOrigin!=null&&pose.Sim.BridgeOrigin.IsOnStateMachine(driver))pose.Sim.BridgeOrigin=null;}finally{try{driver.Reset();}finally{driver.Dispose();}}}}
  public static void Stop(){foreach(Pose pose in new List<Pose>(Poses.Values))Release(pose);ExternalPoses.Clear();ReturningPoses.Clear();}
  private bool Phase(Pose pose,string phase)
  {if(pose==null||pose.Cancelled||pose.Owner!=this||!Context(Actor,pose.Generation)||Actor.CurrentInteraction!=this||Actor.HasExitReason(ExitReason.Default))return false;bool hold=phase=="LoopOff"||phase=="LoopBroken";if(hold&&pose.Phase==phase)return true;Bootstrap.Trace("SERVO_PHASE; sim="+Actor.SimDescription.SimDescriptionId+"; phase="+phase+"; sustained="+hold);pose.Driver.RequestState(!hold,"x",phase,DriverRequestFlags.kRequestEmulateEdith,10);pose.Phase=phase;pose.Driver.FlushEventQueue();
#if GAME
WorkbenchRobotDiagnostics.Servo(Actor,"PHASE_END","phase="+phase+"; cancelled="+pose.Cancelled+"; sameOwner="+(pose.Owner==this));
#endif
return !pose.Cancelled&&pose.Owner==this&&Context(Actor,pose.Generation)&&Actor.CurrentInteraction==this&&!Actor.HasExitReason(ExitReason.Default);}
  private bool Outside()
  {
   if(Actor.IsOutside)return true;Vector3 anchor=Actor.Position;Lot lot=Actor.LotCurrent;
   foreach(float radius in new[]{3f,6f,10f,15f,22f})for(int n=0;n<12;n++){
    if(!Bootstrap.Ready||Actor.HasExitReason(ExitReason.Default))return false;double angle=n*Math.PI/6;Vector3 wanted=anchor+new Vector3((float)Math.Cos(angle)*radius,0,(float)Math.Sin(angle)*radius),point,forward;
    World.FindGoodLocationParams search=new World.FindGoodLocationParams(wanted);search.MaximumSearchRadius=1;search.RequiredRoomID=0;search.BooleanConstraints|=FindGoodLocationBooleans.Routable;
    if(GlobalFunctions.FindGoodLocation(Actor,search,out point,out forward)&&LotManager.GetLotAtPoint(point)==lot&&World.GetRoomId(point)==0&&Actor.RouteToPointRadius(point,.25f)&&Actor.IsOutside)return true;
   }return false;
  }
  protected override bool Run()
  {
   Definition definition=InteractionDefinition as Definition;WorkbenchServoState state=WorkbenchServoNeeds.Find(Target);if(definition==null||state==null||!Bootstrap.Ready||ModRemoval.InProgress)return false;Command command=definition.Action;int generation=Bootstrap.Generation;bool entered=false;Pose pose=null;
   try{
    if(Actor!=Target){if(command!=Command.RemoteOff&&command!=Command.RemoteOn||state.Broken||!Actor.RouteToObjectRadialRange(Target,1,3)||!Actor.RouteTurnToFace(Target.Position))return false;StandardEntry();entered=true;if(!WorkbenchRemoteScene.Play(this,Actor)||!Context(Target,generation)||state!=WorkbenchServoNeeds.Find(Target))return false;if(command==Command.RemoteOn){state.PoweredDown=false;Queue(Target,Command.Boot);}else{state.PoweredDown=true;Target.InteractionQueue.CancelAllInteractions();Queue(Target,Command.RemoteShutdown);}return true;}
    if(state.Broken&&command!=Command.Wait||!Context(Actor,generation))return false;
    if(Actor.Posture!=Actor.Standing)return false;if(command==Command.Recharge&&!Outside())return false;
    StandardEntry();entered=true;pose=Acquire(Actor,this);if(pose==null)return false;
    if(command==Command.Boot){if(state.BootPending&&!Phase(pose,"Start"))return false;WorkbenchServoCreation.Consume(state,true);Actor.SetHiddenFlags(HiddenFlags.Nothing);return Phase(pose,"PowerOn")&&BusinessAnimationHandoff.Exit(Actor,pose.Driver,generation);}
    bool recharge=command==Command.Recharge;
    if(command!=Command.Wait&&!Phase(pose,"PowerOff"))return false;
    state.Recharging=recharge;state.PoweredDown=!recharge;if(!Phase(pose,state.Broken?"LoopBroken":"LoopOff"))return false;
    while(Context(Actor,generation)&&Actor.CurrentInteraction==this&&!Actor.HasExitReason(ExitReason.Default)&&!repairCompleted&&(recharge?state.Power<100:state.PoweredDown)){
     // The repair scene may borrow and dispose this pose. Reacquire it on
     // the Servo's own running task once that exact lease has been returned.
     if((!ExternalPoses.ContainsKey(Actor)||Returning(Actor))&&pose.Cancelled){pose=Acquire(Actor,this);if(pose==null||!Phase(pose,state.Broken?"LoopBroken":"LoopOff"))return false;}
     if(!pose.Cancelled&&pose.Driver!=null&&pose.Phase=="LoopBroken")pose.Driver.FlushEventQueue();
     Simulator.Sleep(0u);
    }
    if(!Context(Actor,generation)||Actor.CurrentInteraction!=this||Actor.HasExitReason(ExitReason.Default))return false;if(repairCompleted)return true;state.Recharging=false;state.PoweredDown=false;return Phase(pose,"PowerOn")&&BusinessAnimationHandoff.Exit(Actor,pose.Driver,generation);
   }catch(ResetException){throw;}catch(Exception ex){Bootstrap.Error("Servo.Command",ex);return false;}
   finally{
    // A finally block cannot yield in TS3. Reveal before native cleanup so
    // a driver/bridge exception can never strand a hidden committed Servo.
    try{
     state.Recharging=false;if(Actor==Target&&!Actor.HasBeenDestroyed){if(command==Command.Boot)state.BootPending=false;try{if(command==Command.Boot&&Context(Actor,generation))WorkbenchServoCreation.Consume(state);}finally{if(Context(Actor,generation))Actor.SetHiddenFlags(HiddenFlags.Nothing);}}
    }finally{
     try{if(Actor==Target&&pose!=null&&pose.Owner==this){bool hold=Context(Actor,generation)&&state.PoweredDown;if(!hold)Release(pose);}}
     finally{if(entered)StandardExit();}
    }
   }
  }
 }
 public sealed class WorkbenchServoWake:ImmediateInteraction<Sim,Sim>
 {
  [DoesntRequireTuning]public sealed class Definition:ImmediateInteractionDefinition<Sim,Sim,WorkbenchServoWake>
  {protected override string GetInteractionName(Sim a,Sim t,InteractionObjectPair pair){return WorkbenchUseCatalog.Text(WorkbenchUseCatalog.PowerUp);}protected override bool Test(Sim a,Sim t,bool auto,ref GreyedOutTooltipCallback tip){WorkbenchServoState state=WorkbenchServoNeeds.Find(t);return !auto&&Bootstrap.Ready&&!ModRemoval.InProgress&&a==t&&state!=null&&state.PoweredDown&&!state.Broken;}}
  protected override bool Run(){WorkbenchServoState state=WorkbenchServoNeeds.Find(Target);if(Actor!=Target||state==null||!state.PoweredDown||state.Broken||!Bootstrap.Ready||ModRemoval.InProgress)return false;state.PoweredDown=false;if(!(Target.CurrentInteraction is WorkbenchServoCommand))WorkbenchServoCommand.Queue(Target,WorkbenchServoCommand.Command.Boot);return true;}
 }
}
