using System;
using System.Collections.Generic;
using Sims3.Gameplay;
using Sims3.Gameplay.Abstracts;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.Core;
using Sims3.Gameplay.EventSystem;
using Sims3.Gameplay.Interactions;
using Sims3.Gameplay.Interfaces;
using Sims3.Gameplay.Objects.ElanvrBusiness;
using Sims3.SimIFace;
using Sims3.SimIFace.SACS;
namespace Elanvr.OpenForBusiness
{
 // 0.40.10 (user, TS2 difference 44): the original 7F1F9E13:100C of the host with nobody waiting, a look around or
 // a telephone call, tools/build_host_idle_0410.py. A customer never waits for the end of a clip: the host hangs up.
 internal sealed class RestaurantHostIdle:IDisposable
 {
  internal delegate bool StopTest();
  private const int Talks=11,Listens=8;
  private readonly InteractionInstance owner;private readonly Sim actor;private readonly RestaurantHostStand podium;private readonly StopTest wanted;private readonly int generation=Bootstrap.Generation;
  private StateMachineClient driver;private GameObject handset;private string phase;private uint waiting;private bool reached,disposed;
  private readonly Dictionary<uint,bool> handlers=new Dictionary<uint,bool>();
  internal RestaurantHostIdle(InteractionInstance owner,Sim actor,RestaurantHostStand podium,StopTest wanted){this.owner=owner;this.actor=actor;this.podium=podium;this.wanted=wanted;}
  private bool Live{get{return !disposed&&Bootstrap.Ready&&!ModRemoval.InProgress&&generation==Bootstrap.Generation&&actor!=null&&!actor.HasBeenDestroyed&&podium!=null&&!podium.HasBeenDestroyed&&actor.CurrentInteraction==owner&&!actor.HasExitReason(ExitReason.Default);}}
  internal void Scan(){if(Start(false)&&Play("Scan",true))Finish();}
  internal void Call(int exchanges)
  {
   if(!Start(true)||!Play("Answer",false))return;
   for(int n=0;n<exchanges&&!wanted();n++){
    if(!Play("Listen"+RandomUtil.GetInt(0,Listens-1),true))return;
    if(!wanted()&&!Play("Talk"+RandomUtil.GetInt(0,Talks-1),true))return;
   }
   if(Play("HangUp",false))Finish();
  }
  private bool Start(bool call)
  {
   if(!Live||!BusinessAnimationHandoff.Idle(actor,generation)||!Live)return false;
   if(call){
    handset=GlobalFunctions.CreateObjectOutOfWorld("OFB_HostHandset",ProductVersion.BaseGame)as GameObject;if(handset==null||!Live)return false;
    handset.SetHiddenFlags(HiddenFlags.Everything);handset.SetPosition(actor.Position);handset.AddToWorld();
   }
   driver=StateMachineClient.Acquire(actor,"ElanvrOFB0352HostIdlea",AnimationPriority.kAPDefault);if(driver==null||!Live)return false;
   driver.UseActorBridgeOrigins=false;driver.SetActor("x",actor);
   if(call){
    driver.SetActor("handset",handset);
    // The call loops carry stray 101 events, which the original podium does not listen to.
    driver.AddPersistentSynchronousScriptEventHandler(101,delegate(StateMachineClient sm,IEvent ev){if(phase=="HangUp")Hold(false);});
    driver.AddPersistentSynchronousScriptEventHandler(102,delegate(StateMachineClient sm,IEvent ev){if(phase=="Answer")Hold(true);});
   }
   driver.EnterState("x","Enter");return Live;
  }
  private void Hold(bool held)
  {
   if(handset==null||handset.HasBeenDestroyed)return;
   if(held){if(!Live||handset.Parent!=actor&&(actor.GetContainedObject(Sim.ContainmentSlots.RightHand)!=null||!handset.ParentToSlot(actor,Sim.ContainmentSlots.RightHand)))return;}
   handset.SetHiddenFlags(held?HiddenFlags.Nothing:HiddenFlags.Everything);if(!held&&handset.Parent==actor)handset.UnParent();
   if(podium!=null&&!podium.HasBeenDestroyed)podium.ShowHandset(!held);
  }
  // True while the scene can go on; a wanted host leaves the clip where it is.
  private bool Play(string state,bool canStop)
  {
   if(!Live||driver==null)return false;
   uint hash=17;foreach(char c in state)hash=unchecked(hash*31+(uint)c);uint marker=50000+(hash%997)*2;
   phase=state;driver.FlushEventQueue();waiting=marker;reached=false;
   if(!handlers.ContainsKey(marker)){handlers.Add(marker,true);driver.AddPersistentSynchronousScriptEventHandler(marker,delegate(StateMachineClient sm,IEvent ev){if(waiting==marker)reached=true;});}
   string request=last==state?state+"2":state;last=request;long deadline=Simulator.TicksElapsed()+22500;
   driver.RequestState(false,null,request,DriverRequestFlags.kRequestEmulateEdith,60);
   while(Live&&!reached&&Simulator.TicksElapsed()<deadline&&!(canStop&&wanted())){driver.FlushEventQueue();if(!reached)Simulator.Sleep(0u);}
   return Live;
  }
  private string last;
  private void Finish(){if(Live&&BusinessAnimationHandoff.Idle(actor,generation)&&Live)driver.RequestState(true,null,"Exit",DriverRequestFlags.kRequestEmulateEdith,15);}
  public void Dispose()
  {
   if(disposed)return;Hold(false);disposed=true;StateMachineClient owned=driver;driver=null;
   try{if(owned!=null){try{if(!actor.HasBeenDestroyed&&actor.BridgeOrigin!=null&&actor.BridgeOrigin.IsOnStateMachine(owned))actor.BridgeOrigin=null;}finally{try{owned.Reset();}finally{owned.Dispose();}}}}
   finally{if(handset!=null&&!handset.HasBeenDestroyed)handset.Destroy();handset=null;}
  }
 }
}
