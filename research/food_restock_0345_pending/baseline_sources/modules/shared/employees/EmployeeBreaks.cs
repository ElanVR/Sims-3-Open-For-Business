using System;
using System.Collections.Generic;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.Interactions;
using Sims3.SimIFace;
namespace Elanvr.OpenForBusiness
{
 // Do not boost motives or weaken the original stop-work thresholds. An
 // employee unable to recover on the lot eventually rests at their own home.
 public static class EmployeeBreaks
 {
  private sealed class Recovery{public BusinessData Business;public int Generation;public double ProgressAt,Score;}
  [Persistable(false)]private static readonly Dictionary<ulong,Recovery> Recoveries=new Dictionary<ulong,Recovery>();
  public static void Clear(ulong id){Recoveries.Remove(id);}
  private static bool Recovering(Sim sim)
  {
   if(sim.IsSleeping)return true;InteractionInstance action=sim.CurrentInteraction;if(action==null)return false;
   if(action.GetInteractionParameters().UserDirected)return true;
   string type=action.GetType().FullName;
   return type.IndexOf("Eat",StringComparison.OrdinalIgnoreCase)>=0||type.IndexOf("Sleep",StringComparison.OrdinalIgnoreCase)>=0||type.IndexOf("Nap",StringComparison.OrdinalIgnoreCase)>=0||type.IndexOf("Food",StringComparison.OrdinalIgnoreCase)>=0||type.IndexOf("Toilet",StringComparison.OrdinalIgnoreCase)>=0||type.IndexOf("Shower",StringComparison.OrdinalIgnoreCase)>=0||type.IndexOf("Bath",StringComparison.OrdinalIgnoreCase)>=0;
  }
  public static bool Unrecoverable(BusinessData business,StaffData employee,Sim sim,double now)
  {
   if(business==null||business.PublicCommunity||employee==null||!employee.OnBreak||employee.Quit||employee.SentHome||sim==null||sim.IsSelectable||sim.LotCurrent!=Registry.Lot(business)){if(employee!=null)Clear(employee.SimId);return false;}
   double score=EmployeeNeeds.RecoveryScore(sim,business,employee,now);if(double.IsNaN(score)||double.IsInfinity(score))return false;
   Recovery recovery;
   if(!Recoveries.TryGetValue(employee.SimId,out recovery)||recovery.Generation!=Bootstrap.Generation||recovery.Business!=business||now<recovery.ProgressAt){Recoveries[employee.SimId]=new Recovery{Business=business,Generation=Bootstrap.Generation,ProgressAt=now,Score=score};return false;}
   if(score<=0||score<=recovery.Score-5){recovery.ProgressAt=now;recovery.Score=score;return false;}
   if(score>recovery.Score+5)recovery.Score=score;
   if(Recovering(sim)){recovery.ProgressAt=now;return false;}
   if(now<employee.BreakUntil||now-recovery.ProgressAt<60)return false;
   Bootstrap.Trace("EMPLOYEE_BREAK_HOME; lot="+business.LotId+"; sim="+employee.SimId+"; noProgressMinutes="+(now-recovery.ProgressAt)+"; deficit="+score);Clear(employee.SimId);return true;
  }
  public static void Stop(){Recoveries.Clear();}
 }
}
