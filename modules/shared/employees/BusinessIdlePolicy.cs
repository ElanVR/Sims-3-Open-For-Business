using System.Collections.Generic;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.CAS;
using Sims3.SimIFace;
namespace Elanvr.OpenForBusiness
{
 // Same native switch used by elevators. Preserve the incoming value and
 // restore it when the Sim leaves the role; explicit service clips still run.
 public static class BusinessIdlePolicy
 {
  [Persistable(false)]private static readonly Dictionary<Sim,bool> Held=new Dictionary<Sim,bool>();
  public static void Hold(Sim sim)
  {if(sim==null||sim.HasBeenDestroyed||sim.IsSelectable||sim.IdleManager==null)return;if(!Held.ContainsKey(sim))Held.Add(sim,sim.IdleManager.DisallowUniqueIdleAnimations);sim.IdleManager.DisallowUniqueIdleAnimations=true;}
  private static void Release(Sim sim)
  {bool original;if(!Held.TryGetValue(sim,out original))return;Held.Remove(sim);if(sim!=null&&!sim.HasBeenDestroyed&&sim.IdleManager!=null)sim.IdleManager.DisallowUniqueIdleAnimations=original;}
  public static void Tick()
  {
   List<Sim> wanted=new List<Sim>();
   foreach(BusinessSession session in Market.Sessions)if(!session.SituationExited&&session.Business!=null&&session.Business.Open){
    BusinessData b=session.Business;
    if(b.StaffOnDuty)foreach(StaffData staff in b.Employees)if(!staff.Quit&&!staff.SentHome&&!staff.OnBreak&&!staff.Unassigned){SimDescription d=SimDescription.Find(staff.SimId);Sim sim=d==null?null:d.CreatedSim;if(sim!=null&&(sim.LotCurrent==session.Lot||b.PublicCommunity))wanted.Add(sim);}
    foreach(VisitData visit in session.Customers)if(visit.Held&&visit.Sim!=null&&visit.Sim.LotCurrent==session.Lot)wanted.Add(visit.Sim);
   }
   foreach(Sim sim in new List<Sim>(Held.Keys))if(!wanted.Contains(sim)||sim.IsSelectable)Release(sim);
   foreach(Sim sim in wanted)Hold(sim);
  }
  public static void Stop(){foreach(Sim sim in new List<Sim>(Held.Keys))Release(sim);}
 }
}
