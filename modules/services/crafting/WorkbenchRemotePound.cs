using System;
using System.Collections.Generic;
using Sims3.Gameplay;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.Core;
using Sims3.Gameplay.Interactions;
using Sims3.Gameplay.Objects.ElanvrBusiness;
using Sims3.SimIFace;
using Sims3.SimIFace.SACS;
namespace Elanvr.OpenForBusiness
{
 // Global 0529/052D, RobotGlobals 200D/2031. A completed batch can still
 // leave the robot on: the caller must check the switch, not the scene result.
 internal static class WorkbenchRemotePound
 {
  private sealed class Lease
  {
   public Sim Actor;public WorkbenchRobotDock Dock;public InteractionInstance Owner;public StateMachineClient Driver;public BusinessAnimationProp Remote;
   public int Generation=Bootstrap.Generation;public bool Cancelled,Failed,Started,Stopped,AttemptEnabled,Attempted;
  }
  private static readonly Dictionary<Sim,Lease> Active=new Dictionary<Sim,Lease>();
  private static bool Context(Lease l)
  {return !l.Cancelled&&Bootstrap.Ready&&!ModRemoval.InProgress&&l.Generation==Bootstrap.Generation&&l.Actor!=null&&!l.Actor.HasBeenDestroyed&&l.Actor.InWorld&&l.Actor.CurrentInteraction==l.Owner&&WorkbenchRobotWorker.Available(l.Dock)&&l.Dock.User==l.Actor;}
  private static bool Live(Lease l){return Context(l)&&!l.Failed&&!l.Actor.HasExitReason(ExitReason.Default);}
  private static void Event(Lease l,int id)
  {
   if(!Context(l)||l.Remote==null||l.Remote.HasBeenDestroyed)return;
   try{
    if(id==101){var held=l.Actor.GetContainedObject(Sim.ContainmentSlots.LeftHand);if(held!=null&&held!=l.Remote||l.Remote.Parent!=l.Actor&&!l.Remote.ParentToSlot(l.Actor,Sim.ContainmentSlots.LeftHand)){l.Failed=true;return;}l.Remote.SetHiddenFlags(HiddenFlags.Nothing);}
    else if(id==102){l.Remote.SetHiddenFlags(HiddenFlags.Everything);if(l.Remote.Parent==l.Actor)l.Remote.UnParent();}
    else if(id==200&&l.AttemptEnabled&&!l.Attempted&&Live(l)){
     l.Attempted=true;
     // This callback changes only the saved switch. Route/task scheduling
     // happens after returning from SACS, never inside the synchronous event.
     if(l.Dock.Powered&&RandomUtil.GetInt(0,99)<50)l.Dock.Powered=false;
     Bootstrap.Trace("ROBOT_REMOTE_POUND; dock="+l.Dock.ObjectId+"; off="+!l.Dock.Powered);
    }
   }catch(ResetException){l.Cancelled=true;throw;}catch(Exception ex){l.Failed=true;Bootstrap.Error("Robot.RemotePoundEvent",ex);}
  }
  private static bool Phase(Lease l,string phase,bool closing)
  {
   if(l.Driver==null||l.Remote==null||l.Remote.HasBeenDestroyed||!(closing?Context(l):Live(l)))return false;
   bool holding=phase=="Start"||phase=="Loop"||phase=="Loop2";
   if(phase!="Start"&&holding&&l.Remote.Parent!=l.Actor)return false;
   l.AttemptEnabled=phase=="Loop"||phase=="Loop2";l.Attempted=false;
   try{l.Driver.RequestState(true,"x",phase,DriverRequestFlags.kRequestEmulateEdith,15);if(!(closing?Context(l):Live(l)))return false;l.Driver.FlushEventQueue();return (closing?Context(l):Live(l))&&(!holding||!l.Remote.HasBeenDestroyed&&l.Remote.Parent==l.Actor);}
   finally{l.AttemptEnabled=false;}
  }
  public static bool Play(InteractionInstance owner,Sim actor,WorkbenchRobotDock dock)
  {
   if(actor==null||actor.SimDescription==null||!actor.SimDescription.ChildOrAbove||Active.ContainsKey(actor)||!WorkbenchRobotWorker.Available(dock)||!dock.Powered||!dock.Broken||dock.User!=actor||actor.GetContainedObject(Sim.ContainmentSlots.LeftHand)!=null||actor.GetContainedObject(Sim.ContainmentSlots.RightHand)!=null)return false;
   Lease l=new Lease{Actor=actor,Dock=dock,Owner=owner};Active.Add(actor,l);
   try{
    if(!Live(l)||!BusinessAnimationHandoff.Idle(actor,l.Generation)||!Live(l))return false;
    l.Remote=GlobalFunctions.CreateObjectOutOfWorld("OFB_WorkbenchRemote",ProductVersion.BaseGame)as BusinessAnimationProp;if(l.Remote==null||!Live(l))return false;l.Remote.SetHiddenFlags(HiddenFlags.Everything);l.Remote.AddToWorld();if(!Live(l))return false;
    l.Driver=StateMachineClient.Acquire(actor,actor.SimDescription.Child?"ElanvrOFB0350RemotePoundChild":"ElanvrOFB0350RemotePoundAdult");if(l.Driver==null||!Live(l))return false;l.Driver.UseActorBridgeOrigins=false;l.Driver.SetActor("x",actor);l.Driver.SetActor("remote",l.Remote);
    foreach(int value in new[]{101,102,200}){int id=value;l.Driver.AddPersistentSynchronousScriptEventHandler((uint)id,delegate(StateMachineClient sm,IEvent e){Event(l,id);});}
    l.Driver.EnterState("x","Enter");if(!Live(l))return false;l.Started=true;if(!Phase(l,"Start",false))return false;
    for(int n=0;n<20;n++){if(!Phase(l,n%2==0?"Loop":"Loop2",false))return false;if(!dock.Powered)break;}
    l.Stopped=true;if(!Phase(l,"Stop",true))return false;return Live(l)&&BusinessAnimationHandoff.Exit(actor,l.Driver,l.Generation)&&Live(l);
   }catch(ResetException){l.Cancelled=true;throw;}catch(Exception ex){Bootstrap.Error("Robot.RemotePound",ex);return false;}
   finally{
    try{if(l.Started&&!l.Stopped&&Context(l)&&l.Driver!=null){l.Stopped=true;Phase(l,"Stop",true);if(Context(l))BusinessAnimationHandoff.Exit(actor,l.Driver,l.Generation);}}
    finally{try{Dispose(l);}finally{Lease current;if(Active.TryGetValue(actor,out current)&&current==l)Active.Remove(actor);}}
   }
  }
  private static void Dispose(Lease l)
  {
   StateMachineClient driver=l.Driver;l.Driver=null;BusinessAnimationProp remote=l.Remote;l.Remote=null;
   try{if(driver!=null){try{ClothingAnimationHandoff.Forget(l.Actor,driver);}finally{try{driver.Reset();}finally{driver.Dispose();}}}}
   finally{if(remote!=null&&!remote.HasBeenDestroyed){try{if(remote.Parent!=null)remote.UnParent();}finally{if(!remote.HasBeenDestroyed)remote.Destroy();}}}
  }
  public static void Stop(){foreach(Lease l in new List<Lease>(Active.Values))l.Cancelled=true;}
 }
}
