using System;
using System.Collections.Generic;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.Core;
using Sims3.Gameplay.Interactions;
using Sims3.Gameplay.Interfaces;
using Sims3.Gameplay.Routing;
using Sims3.SimIFace;
namespace Elanvr.OpenForBusiness
{
 // Cooperate with the engine's BePushed protocol, including the Zero-priority
 // pushes used by dining-chair footprints. Permission does not cancel work:
 // the idle finishes only after the engine actually queues its movement.
 public static class EmployeeRouting
 {
  public delegate bool ResumeCheck();
  [Persistable(false)]private sealed class ReturnIntent
  {public Sim Worker;public InteractionInstance Duty;public ResumeCheck Allowed;public int Generation;public double Deadline;public bool Movement;}
  private static readonly Dictionary<Sim,ReturnIntent> Returns=new Dictionary<Sim,ReturnIntent>();
  public static bool IsYield(InteractionInstance action)
  {return action is SimRoutingComponent.BePushed||action is Terrain.RouteAway;}
  public static bool Pending(Sim worker)
  {
   if(worker==null||worker.InteractionQueue==null)return false;
   if(IsYield(worker.CurrentInteraction))return true;
   foreach(InteractionInstance action in worker.InteractionQueue.InteractionList)if(IsYield(action))return true;
   return false;
  }
  public static BePushedCanCancelResult Permit(InteractionInstance duty,Sim worker,Sim pusher,bool safe,ResumeCheck resume)
  {
   if(!safe||!Bootstrap.Ready||ModRemoval.InProgress||worker==null||worker.HasBeenDestroyed||worker.InteractionQueue==null||worker.CurrentInteraction!=duty||worker.IsRouting||pusher==worker||(pusher!=null&&(pusher.HasBeenDestroyed||pusher.LotCurrent!=worker.LotCurrent)))return BePushedCanCancelResult.Disallow;
   if(resume!=null){ReturnIntent intent;if(!Returns.TryGetValue(worker,out intent)||intent.Duty!=duty)Returns[worker]=new ReturnIntent{Worker=worker,Duty=duty,Allowed=resume,Generation=Bootstrap.Generation,Deadline=Bootstrap.Now+15};}
   Bootstrap.Trace("EMPLOYEE_YIELD_ALLOW; worker="+worker.SimDescription.SimDescriptionId+"; pusher="+(pusher==null?"none":pusher.SimDescription.SimDescriptionId.ToString())+"; duty="+duty.GetType().FullName);
   return BePushedCanCancelResult.Allow;
  }
  public static bool YieldIdle(Sim worker,InteractionInstance duty)
  {
   if(worker==null||worker.CurrentInteraction!=duty||!Pending(worker))return false;
   ReturnIntent intent;if(Returns.TryGetValue(worker,out intent)&&intent.Duty==duty)intent.Movement=true;
   Bootstrap.Trace("EMPLOYEE_YIELD_IDLE; worker="+worker.SimDescription.SimDescriptionId+"; duty="+duty.GetType().FullName);
   worker.AddExitReason(ExitReason.StageComplete);return true;
  }
  // The regular simulator tick resumes a voluntary station duty only after
  // the native queue has fully released its move. Assigned staff may already
  // have resumed through their scheduler; any queued action takes precedence.
  public static void Maintain()
  {
   foreach(ReturnIntent intent in new List<ReturnIntent>(Returns.Values)){
    Sim worker=intent.Worker;
    if(!Bootstrap.Ready||ModRemoval.InProgress||intent.Generation!=Bootstrap.Generation||worker==null||worker.HasBeenDestroyed||worker.InteractionQueue==null||Bootstrap.Now>intent.Deadline){Returns.Remove(worker);continue;}
    List<InteractionInstance> queued=new List<InteractionInstance>(worker.InteractionQueue.InteractionList);
    if(Pending(worker)){intent.Movement=true;continue;}
    if(worker.CurrentInteraction==intent.Duty||queued.Contains(intent.Duty))continue;
    Returns.Remove(worker);
    if(!intent.Movement||worker.CurrentInteraction!=null||worker.IsRouting||queued.Count!=0||worker.HasExitReason(ExitReason.UserCanceled|ExitReason.CanceledByScript|ExitReason.InterruptionRequested)||(intent.Duty.Cancelled&&(intent.Duty.CancelledReason&ExitReason.UserCanceled)!=0)||!intent.Allowed())continue;
    InteractionInstance next=intent.Duty.InteractionDefinition.CreateInstance(intent.Duty.Target,worker,intent.Duty.GetPriority(),false,intent.Duty.CancellableByPlayer);
    if(next!=null&&worker.InteractionQueue.Add(next))Bootstrap.Trace("EMPLOYEE_YIELD_RESUME; worker="+worker.SimDescription.SimDescriptionId+"; duty="+next.GetType().FullName);
   }
  }
  public static void Stop(){Returns.Clear();}
 }
}
