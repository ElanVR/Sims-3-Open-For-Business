using System;
using System.Collections.Generic;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.Interactions;
using Sims3.Gameplay.Core;
using Sims3.Gameplay.Autonomy;
using Sims3.Gameplay.Socializing;
using Sims3.SimIFace;
namespace Elanvr.OpenForBusiness
{
 [Persistable]
 public sealed class WorkerHold
 {public ulong SimId;public bool OriginalMeta,WasGreeted,Held,AutonomyLocked,BreakActive;}
 public static class EmployeeDuty
 {
  public static void Acquire(Sim sim,WorkerHold hold)
  {
   if(sim==null||sim.Autonomy==null||hold==null||hold.AutonomyLocked)return;
   if(!hold.Held&&!hold.BreakActive)hold.OriginalMeta=sim.Autonomy.AllowedToRunMetaAutonomy;
   sim.Autonomy.IncrementAutonomyDisabled();hold.AutonomyLocked=true;sim.Autonomy.AllowedToRunMetaAutonomy=false;
  }
  public static void Release(Sim sim,WorkerHold hold)
  {
   if(sim==null||sim.Autonomy==null||hold==null)return;
   if(hold.AutonomyLocked){sim.Autonomy.DecrementAutonomyDisabled();hold.AutonomyLocked=false;}
   if(hold.Held||hold.BreakActive)sim.Autonomy.AllowedToRunMetaAutonomy=hold.OriginalMeta;
  }
  public static bool UrgentNeed(Sim sim){return sim!=null&&sim.Motives!=null&&(sim.Motives.GetValue(CommodityKind.Energy)<-60||sim.Motives.GetValue(CommodityKind.Hunger)<-60||sim.Motives.GetValue(CommodityKind.Bladder)<-70||sim.Motives.GetValue(CommodityKind.Hygiene)<-75);}
  public static void CancelBreakSocials(Sim sim){if(sim==null||sim.InteractionQueue==null)return;foreach(InteractionInstance i in new List<InteractionInstance>(sim.InteractionQueue.InteractionList))if(i is SocialInteraction&&i.GetType().Namespace!=typeof(EmployeeDuty).Namespace){string name=i.GetType().FullName;if(!name.Contains("Fire")&&!name.Contains("ReactTo")&&!name.Contains("Hospital"))sim.InteractionQueue.CancelInteraction(i,false);}CancelIncomingSocials(sim);}
  // 0.40.10: a guest carrying a baby puts it down with the native autonomous action before anything else.
  // Cancelling it as a distraction left the parent at the entrance, trying again for hours.
  public static bool ChildCare(InteractionInstance action)
  {string name=action==null?"":action.GetType().FullName;return name.Contains("PutDownChild")||name.Contains("PushPutDownOnParent")||name.Contains("CarriedChildInteraction");}
  // 0.40.10: after a shared car trip the carried child can keep the native "wait to be put down" loop although
  // the trip is over. The parent's put-down then never starts and the guest stays at the entrance.
  public static void ReleaseCarried(Sim parent)
  {
#if GAME
   if(parent==null||parent.HasBeenDestroyed||parent.CarryingChildPosture==null)return;
   InteractionInstance now=parent.CurrentInteraction;string running=now==null?"":now.GetType().FullName;
   if(running.StartsWith("Sims3.Gameplay.Objects.Vehicles.")||running.Contains("GoHereWith"))return;
   Sim child=parent.CarryingChildPosture.Child;InteractionInstance wait=child==null?null:child.CurrentInteraction;
   if(!(wait is Sims3.Gameplay.Objects.Vehicles.FollowerWaitForPickUpPutDown)||child.HasExitReason(ExitReason.Default))return;
   child.AddExitReason(ExitReason.Finished);
   Bootstrap.Trace("CARRIED_CHILD_RELEASED; parent="+parent.SimDescription.SimDescriptionId+"; child="+child.SimDescription.SimDescriptionId+"; parentAction="+running);
#endif
  }
  public static void CancelDistractions(Sim sim)
  {
   if(sim==null||sim.InteractionQueue==null)return;
   foreach(InteractionInstance i in new List<InteractionInstance>(sim.InteractionQueue.InteractionList)){
    if(i==null||i.GetType().Namespace==typeof(EmployeeDuty).Namespace||EmployeeRouting.IsYield(i)||VenuePosts.Duty(sim,i)||ChildCare(i))continue;
    if(!i.Autonomous&&i.GetPriority().Level>InteractionPriorityLevel.Autonomous&&!(i is SocialInteraction))continue;
    string name=i.GetType().FullName;
    // Emergencies continue; needs are handled by explicit breaks before this call.
    if(name.Contains("Fire")||name.Contains("Escape")||name.Contains("Hospital")||name.Contains("Die")||name.Contains("ReactTo")||name.Contains("Eat")||name.Contains("Sleep")||name.Contains("Toilet")||name.Contains("Shower")||name.Contains("Bath"))continue;
    sim.InteractionQueue.CancelInteraction(i,false);
   }
  }
  public static void CancelIncomingSocials(Sim worker)
  {
   if(worker==null||worker.LotCurrent==null)return;
   foreach(Sim other in worker.LotCurrent.GetSims())if(other!=worker&&other.InteractionQueue!=null)foreach(InteractionInstance action in new List<InteractionInstance>(other.InteractionQueue.InteractionList))if(action is SocialInteraction&&action.Target==worker&&action.GetType().Namespace!=typeof(EmployeeDuty).Namespace&&!ChildCare(action)){string name=action.GetType().FullName;if(!name.Contains("Fire")&&!name.Contains("ReactTo")&&!name.Contains("Hospital"))other.InteractionQueue.CancelInteraction(action,false);}
  }
 }
}
