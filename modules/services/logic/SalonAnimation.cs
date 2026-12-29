using System;
using System.Collections.Generic;
using Sims3.Gameplay;
using Sims3.Gameplay.Abstracts;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.Interactions;
using Sims3.Gameplay.Objects.ElanvrBusiness;
using Sims3.SimIFace;
using Sims3.SimIFace.SACS;

namespace Elanvr.OpenForBusiness
{
 // Object and two-Sim clips share the original salon choreography. All Sim
 // roots are baked into their routing frames; the seated actor is never
 // visibly teleported or unparented between animation requests.
 [Persistable(false)]internal sealed class SalonAnimation:IDisposable
 {
  private readonly Sim Customer,Stylist;
  private readonly SalonChair Chair;
  private readonly int Generation=Bootstrap.Generation;
  private readonly List<SalonProp> Props=new List<SalonProp>();
#if GAME
   private readonly SceneEffects Effects=new SceneEffects();
#endif
  private StateMachineClient Driver;private InteractionInstance Owner;
  // Native StateMachineClient.DefaultTimeout (SimIFace .cctor) is 60 sim minutes.
  // The TS2 stop-bad clip lasts 12.6 s, about 10 sim minutes, so the former
  // 10-minute limit timed out the bad result and aborted the whole service.
  private const int PhaseTimeout=60;
  private bool Failed,Disposed;private int WorkCycle,RequestSerial,EntrySerial,CompletionSerial;private string RequestedState="none";
  internal SalonAnimation(Sim customer,Sim stylist,SalonChair chair){Customer=customer;Stylist=stylist;Chair=chair;}
  internal bool Ready{get{return !Disposed&&!Failed&&Driver!=null&&Bootstrap.Ready&&Generation==Bootstrap.Generation&&!Customer.HasBeenDestroyed&&!Stylist.HasBeenDestroyed&&!Chair.HasBeenDestroyed&&!Customer.HasExitReason(ExitReason.Canceled|ExitReason.RouteFailed|ExitReason.InterruptionRequested|ExitReason.SynchronizationFailed)&&!Stylist.HasExitReason(ExitReason.Canceled|ExitReason.RouteFailed|ExitReason.InterruptionRequested|ExitReason.SynchronizationFailed);}}
  private SalonProp Prop(string name,Sim actor,Slot slot)
  {
   SalonProp prop=GlobalFunctions.CreateObjectOutOfWorld("OFB_Salon"+name,ProductVersion.BaseGame)as SalonProp;
   if(prop==null)throw new InvalidOperationException("Falta el accesorio de peluquería "+name);
   if(Disposed||!Bootstrap.Ready||Generation!=Bootstrap.Generation){prop.Destroy();throw new ObjectDisposedException("SalonAnimation");}
   Props.Add(prop);prop.SetHiddenFlags(HiddenFlags.Everything);prop.AddToWorld();
   if(Slots.AttachToSlot(prop.ObjectId,actor.ObjectId,(uint)slot,false)!=TransformParentingReturnCode.Success)throw new InvalidOperationException("No se pudo preparar el accesorio "+name+" en la mano.");return prop;
  }
  private void Visibility(SalonProp prop,bool visible)
  {if(!Ready||prop==null||prop.HasBeenDestroyed){Failed=true;return;}prop.SetHiddenFlags(visible?HiddenFlags.Nothing:HiddenFlags.Everything);}
  internal void Initialize(InteractionInstance owner)
  {
   if(Disposed||!Bootstrap.Ready||Generation!=Bootstrap.Generation)throw new ObjectDisposedException("SalonAnimation");
   if(Driver!=null)throw new InvalidOperationException("La escena del salón ya se inició.");Owner=owner;
   // Props are prepared before actors are bound. Reparenting a live animated
   // accessory invalidates its bind frame and can move it across the room.
   SalonProp scissors=Prop("Scissors",Stylist,Sim.ContainmentSlots.RightHand);
   SalonProp powder=Prop("PowderPuff",Stylist,Sim.ContainmentSlots.LeftHand);
   SalonProp mirror=Prop("HandMirror",Stylist,Sim.ContainmentSlots.RightHand);
   // Match native TattooChair: both bodies outrank their standing idles.
   // The graph body plays inherit this priority instead of forcing Normal.
   owner.AcquireStateMachine("ElanvrOFBSalonMakeover"+(Customer.SimDescription.Child?"Child":""),AnimationPriority.kAPNormalPlus);
   StateMachineClient acquired=owner.mCurrentStateMachine;
   if(Disposed||!Bootstrap.Ready||Generation!=Bootstrap.Generation){if(owner.mCurrentStateMachine==acquired)owner.mCurrentStateMachine=null;if(acquired!=null){try{acquired.Reset();}finally{acquired.Dispose();}}throw new ObjectDisposedException("SalonAnimation");}
   Driver=acquired;if(Driver==null)throw new InvalidOperationException("No se pudo iniciar la escena de peluqueria.");
   // Native TattooChair advances its unilateral graph through x alone.
   // Isolate standing bridges before binding instead of dispatching globally.
   Driver.UseActorBridgeOrigins=false;
   Driver.SetActor("x",Customer);Driver.SetActor("y",Stylist);Driver.SetActor("chair",Chair);Driver.SetActor("scissors",scissors);Driver.SetActor("powder",powder);Driver.SetActor("mirror",mirror);
   // Event IDs are authored from the original snap/show/hide choreography.
   foreach(uint id in new uint[]{201,202,203})Driver.AddPersistentSynchronousScriptEventHandler(id,delegate(StateMachineClient d,IEvent e){Visibility(scissors,true);});
   Driver.AddPersistentSynchronousScriptEventHandler(200,delegate(StateMachineClient d,IEvent e){Visibility(scissors,false);});
   Driver.AddPersistentSynchronousScriptEventHandler(401,delegate(StateMachineClient d,IEvent e){Visibility(powder,true);});
   Driver.AddPersistentSynchronousScriptEventHandler(400,delegate(StateMachineClient d,IEvent e){Visibility(powder,false);});
   Driver.AddPersistentSynchronousScriptEventHandler(501,delegate(StateMachineClient d,IEvent e){Visibility(mirror,true);});
   Driver.AddPersistentSynchronousScriptEventHandler(500,delegate(StateMachineClient d,IEvent e){Visibility(mirror,false);});
   // Original particles at the original clip times: hair brushed off the seat, then
   // the cloud that hides the customer's head until the result is shown.
#if GAME
   Effects.Bind(Driver,"x,chair",delegate(string actor){return !Ready?null:actor=="x"?(GameObject)Customer:Chair;});
#endif
   // State-entered callbacks come from the native driver. IEvent exposes no
   // participant identity here; the counters report literal events, not actors.
   foreach(string phase in new[]{"Enter","Start1","Start2","Loop","Work1","Work2","Work3","Work4","Good","Bad","Exit"}){
    string entered=phase;Driver.AddPersistentStateEnteredEventHandler(entered,delegate(StateMachineClient d,IEvent e){if(!Disposed)Bootstrap.Trace("SALON_STATE_ENTER; request="+RequestSerial+"; requested="+RequestedState+"; entered="+entered+"; sequence="+(++EntrySerial)+"; event=0x"+e.EventId.ToString("x8"));});
   }
   Driver.AddPersistentSynchronousScriptEventHandler(49000,delegate(StateMachineClient d,IEvent e){if(!Disposed)Bootstrap.Trace("SALON_CLIP_END; request="+RequestSerial+"; requested="+RequestedState+"; sequence="+(++CompletionSerial)+"; event="+e.EventId);});
   Snapshot("before-enter");Driver.EnterState("x","Enter");Driver.EnterState("y","Enter");
  }
  internal bool Phase(string phase)
  {
   if(!Ready)return false;
   string state=phase=="Loop"?(WorkCycle++==0?"Loop":"Work"+(WorkCycle-1)):phase;
   RequestedState=state;RequestSerial++;Bootstrap.Trace("SALON_PHASE_BEGIN; request=owner-x; serial="+RequestSerial+"; state="+state);
   try{Driver.RequestState(true,"x",state,DriverRequestFlags.kRequestEmulateEdith,PhaseTimeout);Driver.FlushEventQueue();}
   catch(Exception ex){Bootstrap.Trace("SALON_PHASE_ERROR; state="+state+"; "+ex);throw;}
   Snapshot("after-"+state);Bootstrap.Trace("SALON_PHASE_END; state="+state+"; ready="+Ready);return Ready;
  }
  private void Snapshot(string phase)
  {
   if(!OFBDebug.Enabled)return;
#if GAME
   // Observe the actual native origins without moving either participant.
   foreach(Sim actor in new[]{Customer,Stylist})try{
    if(actor==null||actor.HasBeenDestroyed)continue;
    bool customer=actor==Customer;Slot route=Slots.Hash(customer?"RoutingSlot_0":"RoutingSlot_1");
    Sim.StandingPosture standing=actor.Standing as Sim.StandingPosture;
    string debug=StateMachineClient.GetDebugString(actor.ObjectId)??"";
    if(debug.Length>2048)debug=debug.Substring(0,2048);
    Bootstrap.Trace("SALON_POSE; phase="+phase+"; role="+(customer?"customer":"stylist")+"; sim="+actor.SimDescription.SimDescriptionId+"; position="+actor.Position+"; forward="+actor.ForwardVector+"; routePosition="+Chair.GetPositionOfSlot(route)+"; routeForward="+Chair.GetForwardOfSlot(route)+"; standing="+(actor.Posture==actor.Standing)+"; standingDriver="+(standing!=null&&standing.CurrentStateMachine!=null)+"; bridge="+(actor.BridgeOrigin!=null)+"; exit="+actor.ExitReason+"; native="+debug.Replace("\r"," ").Replace("\n"," / "));
   }catch(ResetException){throw;}catch(Exception ex){Bootstrap.Trace("SALON_POSE_ERROR; phase="+phase+"; "+ex.Message);}
#endif
  }
  private bool Bridge(Sim actor,string name)
  {
   if(!Ready)return false;Sim.StandingPosture standing=actor.Standing as Sim.StandingPosture;
   if(actor.Posture!=actor.Standing||standing==null)return false;
   if(standing.CurrentStateMachine==null){standing.StartHighLODIdle();if(!Ready||actor.Posture!=standing)return false;}
   // The shared unilateral scene has already exited for all six actors.
   // Neither standing controller may request a second Exit on that scene.
   if(actor.BridgeOrigin!=null&&actor.BridgeOrigin.IsOnStateMachine(Driver))actor.BridgeOrigin=null;
   BridgeOrigin idle=standing.Idle();if(!Ready||actor.Posture!=standing)return false;actor.SetPostureIdleBridgeOrigin(idle);return true;
  }
  internal void Stop()
  {if(!Ready)return;RequestedState="Exit";RequestSerial++;Bootstrap.Trace("SALON_EXIT_BEGIN; request=owner-x; serial="+RequestSerial);Driver.RequestState(true,"x","Exit",DriverRequestFlags.kRequestEmulateEdith,PhaseTimeout);Driver.FlushEventQueue();if(!Ready)return;Bootstrap.Trace("SALON_EXIT_SCENE_COMPLETE");Bridge(Customer,"x");Bridge(Stylist,"y");Bootstrap.Trace("SALON_EXIT_STANDING_COMPLETE");}
  public void Dispose()
  {
   if(Disposed)return;Disposed=true;
#if GAME
   Effects.Dispose();
#endif
   StateMachineClient driver=Driver;Driver=null;
   if(Owner!=null&&Owner.mCurrentStateMachine==driver)Owner.mCurrentStateMachine=null;Owner=null;
   foreach(Sim actor in new[]{Customer,Stylist})if(actor!=null&&!actor.HasBeenDestroyed&&driver!=null&&actor.BridgeOrigin!=null&&actor.BridgeOrigin.IsOnStateMachine(driver))actor.BridgeOrigin=null;
   try{if(driver!=null){driver.RemoveAllEventHandlers();driver.Reset();}}
   finally{try{if(driver!=null)driver.Dispose();}finally{foreach(SalonProp prop in Props)if(prop!=null&&!prop.HasBeenDestroyed){if(prop.Parent!=null)prop.UnParent();prop.Destroy();}Props.Clear();}}
  }
 }
}

namespace Sims3.Gameplay.Objects.ElanvrBusiness
{
 [Persistable]public sealed class SalonProp:GameObject
 {
  public override void OnStartup(){base.OnStartup();Sims3.SimIFace.Objects.EnableDropShadow(ObjectId,false);foreach(uint footprint in GetFootprintNameHashes())DisableFootprint(footprint);}
 }
}
