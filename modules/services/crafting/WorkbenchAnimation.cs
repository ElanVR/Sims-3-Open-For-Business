using System;
using System.Collections.Generic;
using Sims3.Gameplay;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.Interactions;
using Sims3.Gameplay.Objects.ElanvrBusiness;
using Sims3.SimIFace;
using Sims3.SimIFace.SACS;
namespace Elanvr.OpenForBusiness
{
 internal sealed class WorkbenchAnimation:IDisposable
 {
  private readonly Sim Actor;private readonly OFBWorkbench Station;private readonly InteractionInstance Owner;private readonly int Generation=Bootstrap.Generation;
  private StateMachineClient Driver;private WorkbenchSceneProps Props;private bool Disposed,Stopped,Exited,Entered;
#if GAME
  private readonly SceneEffects Effects=new SceneEffects();
#endif
  public WorkbenchAnimation(InteractionInstance owner,Sim actor,OFBWorkbench station){Actor=actor;Station=station;Owner=owner;}
  private bool Live{get{return !Disposed&&Bootstrap.Ready&&Generation==Bootstrap.Generation&&Actor!=null&&!Actor.HasBeenDestroyed&&Station!=null&&!Station.HasBeenDestroyed&&Station.Worker==Actor;}}
  public void Start(bool resume)
  {
   if(!Live||Driver!=null)throw new InvalidOperationException("Crafting scene unavailable");if(!BusinessAnimationHandoff.Idle(Actor,Generation))throw new InvalidOperationException("Crafting idle unavailable");
   Owner.AcquireStateMachine(Station.Graph,AnimationPriority.kAPNormalPlus);Driver=Owner.mCurrentStateMachine;if(!Live||Driver==null)throw new InvalidOperationException("Crafting graph unavailable");Driver.UseActorBridgeOrigins=false;Driver.SetActor("x",Actor);Driver.SetActor("station",Station);Props=new WorkbenchSceneProps(Actor,Station);Props.Prepare(Driver,resume);
#if GAME
   Effects.Bind(Driver,"station",delegate(string actor){return Live?Station:null;});
#endif
   Driver.EnterState("x","Enter");Entered=true;
  }
  public bool Phase(string state)
  {if(!Live||Driver==null||Actor.HasExitReason(ExitReason.Default)||Props.Failed)return false;if(state=="Supply")Props.Next();Props.RefreshMaterial();Bootstrap.Trace("CRAFT_PHASE; station="+Station.ObjectId+"; sim="+Actor.SimDescription.SimDescriptionId+"; phase="+state);if(!WaitMotion(state))return false;Driver.FlushEventQueue();if(state=="Leave")Exited=true;Props.RefreshMaterial();return Live&&!Props.Failed&&!Actor.HasExitReason(ExitReason.Default);}
  private bool PhaseValid{get{return Live&&!ModRemoval.InProgress&&GameStates.IsLiveState&&Actor.CurrentInteraction==Owner&&!Actor.HasExitReason(ExitReason.Default)&&!Props.Failed;}}
  private int Completion;private uint ActiveEnd;private readonly Dictionary<uint,bool> EndHandlers=new Dictionary<uint,bool>();
  private bool WaitMotion(string phase)
  {
   Driver.FlushEventQueue();Completion=0;uint id=WorkbenchSecondaryScene.EndMarker(phase,0);
   ActiveEnd=id;if(!EndHandlers.ContainsKey(id)){EndHandlers.Add(id,true);Driver.AddPersistentSynchronousScriptEventHandler(id,delegate(StateMachineClient sm,IEvent ev){if(ActiveEnd==id)Completion=1;});}
   long deadline=Simulator.TicksElapsed()+22500;
   Driver.RequestState(false,"x",phase,DriverRequestFlags.kRequestEmulateEdith,60);
   while(PhaseValid&&Completion==0&&Simulator.TicksElapsed()<deadline){Driver.FlushEventQueue();if(Completion==0)Simulator.Sleep(0u);}
   if(!PhaseValid)return false;Driver.FlushEventQueue();return PhaseValid&&Completion==1;
  }
  public void CompleteProduct()
  {
   if(Props!=null)Props.Complete();
#if GAME
   // 7F067AA0:201B «FX - Craft Obj Done»: burst of the material on the finished piece.
   int recipe=Station.Order==null?0:Station.Order.RecipeId;WorkbenchArtifact piece=Station.Output;
   if(piece!=null&&!piece.HasBeenDestroyed)Effects.Place("c_ep3_"+(Station.Kind==WorkbenchKind.Flowers?"flowers":Station.Kind==WorkbenchKind.Robotics?"metal":recipe==1?"brick":recipe==2||recipe==5?"wood":"plastic")+"done",piece.Position,piece.ForwardVector);
#endif
  }
  public void Stop(){if(Stopped||!Live||Driver==null||!Entered)return;Stopped=true;if(!Exited){Driver.RequestState(true,"x","Stop",DriverRequestFlags.kRequestEmulateEdith,10);Driver.RequestState(true,"x","Leave",DriverRequestFlags.kRequestEmulateEdith,10);}BusinessAnimationHandoff.Exit(Actor,Driver,Generation);}
  public void Dispose()
  {
   if(Disposed)return;Disposed=true;
#if GAME
   Effects.Dispose();
#endif
   StateMachineClient driver=Driver;Driver=null;if(Owner.mCurrentStateMachine==driver)Owner.mCurrentStateMachine=null;
   if(Actor!=null&&!Actor.HasBeenDestroyed&&driver!=null&&Actor.BridgeOrigin!=null&&Actor.BridgeOrigin.IsOnStateMachine(driver))Actor.BridgeOrigin=null;
   try{if(driver!=null){try{driver.RemoveAllEventHandlers();driver.Reset();}finally{driver.Dispose();}}}finally{if(Props!=null){Props.Dispose();Props=null;}}
  }
 }
}
