using System;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.CAS;
using Sims3.Gameplay.Core;
namespace Elanvr.OpenForBusiness
{
 // 0.38.36 (user, 12/12/2026: «quiero que por defecto estén abiertos siempre, pero que se pueda establecer mediante
 // el menú de horario a que horas abren al igual que los negocios con dueño»): a community business is open whenever
 // its week (BusinessScheduleRules.Week; 24 hours every day until hours are set from Edit Town) has a window now.
 // Outside the window it closes to customers, finishes the sales and meals in progress, then its NPC staff leave the lot;
 // the next window brings them back (BusinessSession.TickWorkers re-creates them on the lot).
 internal static class CommunityHours
 {
  internal static bool ShouldOpen(BusinessData b,double now){return b.WeekSchedule==null||BusinessScheduleRules.Active(b,now)!=0;}
  // True: open, the caller runs the business. False: closed (and already handled here).
  internal static bool Apply(BusinessData b,Lot lot,double now,double elapsed)
  {
   if(ShouldOpen(b,now))
   {
    if(!b.Open){Market.SetOpen(b,true);Bootstrap.Trace("COMMUNITY_HOURS; lot="+b.LotId+"; open=True");}
    b.Open=true;
    if(!b.StaffOnDuty){foreach(StaffData e in b.Employees)if(!e.Quit){Sims3.Gameplay.CAS.SimDescription d=Sims3.Gameplay.CAS.SimDescription.Find(e.SimId);e.Arriving=d!=null&&ArrivalNeeds.Comes(d.CreatedSim,lot);e.SentHome=false;e.OnBreak=false;e.AutomaticNeedBreak=false;e.ShiftWorkedMinutes=0;}b.StaffOnDuty=true;BusinessSession s=Market.Session(b,true);if(s!=null)s.WakeStaff();}
    return true;
   }
   if(b.Open){Market.SetOpen(b,false);Bootstrap.Trace("COMMUNITY_HOURS; lot="+b.LotId+"; open=False");}
   BusinessSession session=Market.Session(b,false);
   // Purchases and meals already under way finish first, as for an owned business closing on its hours.
   if(session!=null&&(session.PendingCheckouts>0||session.DiningParties.Count>0)){session.Tick(now,elapsed);return false;}
   if(b.StaffOnDuty)
   {
    foreach(StaffData e in b.Employees)
    {
     if(e.Quit)continue;Market.SendEmployeeHome(b,e);
     SimDescription d=SimDescription.Find(e.SimId);Sim sim=d==null?null:d.CreatedSim;
     // Generated staff have no home lot: the native "go to virtual home" walks them off the lot.
     if(sim!=null&&!sim.HasBeenDestroyed&&!sim.IsSelectable&&sim.LotHome==null&&sim.LotCurrent==lot)Sim.MakeSimGoHome(sim,false);
    }
    b.StaffOnDuty=false;if(session!=null)session.Exit();Bootstrap.Trace("COMMUNITY_HOURS; lot="+b.LotId+"; staff=left");
   }
   return false;
  }
 }
}
