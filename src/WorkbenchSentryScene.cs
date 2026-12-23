using System;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.Objects.ElanvrBusiness;
using Sims3.SimIFace;
using Sims3.SimIFace.SACS;
namespace Elanvr.OpenForBusiness
{
 public static partial class WorkbenchRobots
 {
#if GAME
  internal static bool StunPhase(WorkbenchRobotDock dock,Sim victim,string phase,object owner)
  {
   Lease lease;if(dock==null||dock.RecipeId!=16||victim==null||victim.HasBeenDestroyed||!Poses.TryGetValue(dock,out lease)||!Live(lease)||!lease.Ready||lease.Pending||lease.Driver==null||lease.Body==null||lease.Body.HasBeenDestroyed||lease.Body.Home!=dock)return false;
   if(owner==null||phase!="StunStart"&&phase!="StunLoop"&&phase!="StunStop")return false;
   if(phase!="StunStart"&&(lease.StunTarget!=victim||lease.StunOwner!=owner)||phase=="StunStart"&&lease.StunTarget!=null)return false;
   lease.Pending=true;lease.Task=Simulator.CurrentTask;
   try{
    if(phase=="StunStart"){lease.StunTarget=victim;lease.StunOwner=owner;lease.Driver.SetActor("x",victim);lease.Driver.EnterState("x","Enter");}
    lease.Phase=phase;
    WorkbenchRobotDiagnostics.Event(dock,"STUN_PHASE_BEGIN","phase="+phase,victim);
    // One unilateral phase schedules the original Sim and object Play roots.
    lease.Driver.RequestState(true,null,phase,DriverRequestFlags.kRequestEmulateEdith,15);lease.Driver.FlushEventQueue();
    return Live(lease)&&!victim.HasBeenDestroyed&&lease.StunTarget==victim;
   }catch(ResetException){CancelOwned(lease);throw;}catch(Exception ex){CancelOwned(lease);Bootstrap.Error("Craft.SentryScene",ex);return false;}
   finally{lease.Pending=false;if(lease.Cancelled)Dispose(lease);}
  }
  internal static void EndStun(WorkbenchRobotDock dock,Sim victim,object owner)
  {
   Lease lease;if(dock==null||!Poses.TryGetValue(dock,out lease)||lease.StunTarget!=victim||lease.StunOwner!=owner||lease.Pending)return;
   try{
    if(lease.Driver!=null&&lease.Generation==Bootstrap.Generation&&Bootstrap.Ready){
     try{if(Live(lease)&&Sims3.Gameplay.GameStates.IsLiveState)Phase(dock,"LoopIdle",false);}
     finally{if(lease.Driver!=null)lease.Driver.RemoveActor("x");}
    }
   }finally{lease.StunTarget=null;lease.StunOwner=null;}
  }
#endif
 }
}
