using System;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.Autonomy;
using Sims3.Gameplay.Socializing;
using Sims3.Gameplay.Utilities;
using Sims3.Gameplay.Core;
using Sims3.SimIFace;
namespace Elanvr.OpenForBusiness
{
 public static class EmployeeNeeds
 {
  private static readonly CommodityKind[] Kinds={CommodityKind.Hunger,CommodityKind.Energy,CommodityKind.Bladder,CommodityKind.Hygiene,CommodityKind.Social,CommodityKind.Fun};
  public static bool OwnerPresent(BusinessData b,Sim worker)
  {if(worker==null||worker.LotCurrent==null)return false;foreach(Sim sim in worker.LotCurrent.GetSims())if(sim.IsSelectable&&sim.SimDescription.TeenOrAbove&&Registry.Owns(sim,b))return true;return false;}
  public static int JobBadge(StaffData e)
  {return JobBadge(e,e.Job);}
  public static int JobBadge(StaffData e,StaffJob job)
  {TalentData talent=Registry.Talents(e.SimId);switch(job){case StaffJob.Sales:return talent.Badge(BadgeKind.Sales);case StaffJob.Cashier:return talent.Badge(BadgeKind.Cashier);case StaffJob.Restock:return talent.Badge(BadgeKind.Restock);case StaffJob.Stylist:return talent.Badge(BadgeKind.Cosmetology);default:return 0;}}
  private static bool MustStopWithJob(Sim sim,BusinessData b,StaffData e,double pressure,StaffJob job)
  {if(sim==null||sim.Motives==null)return true;float[] motives=new float[7];for(int n=0;n<6;n++)motives[n]=sim.Motives.GetValue(Kinds[n]);motives[6]=sim.MoodManager==null?0:sim.MoodManager.MoodValue;int wage=SignRules.WageLevel(e.HourlyWage,b.PublicCommunity?e.HourlyWage:Market.FairWage(sim.SimDescription));return EmployeeNeedsRules.MustStop(motives,EmployeeNeedsRules.Modifier(wage,JobBadge(e,job),OwnerPresent(b,sim),pressure));}
  public static bool MustStop(Sim sim,BusinessData b,StaffData e,double now,double pressure)
  {if(sim==null||sim.Motives==null)return true;return MustStopWithJob(sim,b,e,pressure,e.Job);}
  public static bool MustStop(Sim sim,BusinessData b,StaffData e,double now)
  {return MustStop(sim,b,e,now,Math.Max(0,e.WorkPressureUntil-now));}
  // Evaluate a proposed duty without temporarily changing persisted work, break or reservation state.
  public static bool MustStopForJob(Sim sim,BusinessData b,StaffData e,double now,StaffJob job)
  {return MustStopWithJob(sim,b,e,Math.Max(0,e.WorkPressureUntil-now),job);}
  public static double RecoveryScore(Sim sim,BusinessData b,StaffData e,double now)
  {if(sim==null||sim.Motives==null)return double.NaN;float[] motives=new float[7];for(int n=0;n<6;n++)motives[n]=sim.Motives.GetValue(Kinds[n]);motives[6]=sim.MoodManager==null?0:sim.MoodManager.MoodValue;int wage=SignRules.WageLevel(e.HourlyWage,Market.FairWage(sim.SimDescription));int modifier=EmployeeNeedsRules.Modifier(wage,JobBadge(e),OwnerPresent(b,sim),Math.Max(0,e.WorkPressureUntil-now));return EmployeeNeedsRules.Deficit(motives,modifier);}
  public static bool Resume(Sim sim,BusinessData b,StaffData e,double now)
  {double pressure=EmployeeNeedsRules.Pressure(e.WorkPressureUntil-now);if(MustStop(sim,b,e,now,pressure))return false;e.WorkPressureUntil=now+pressure;e.OnBreak=false;e.AutomaticNeedBreak=false;return true;}
  public static bool Review(Sim sim,BusinessData b,StaffData e,double now)
  {if(e.NextConditionsReview<=0||e.NextConditionsReview>now+60)e.NextConditionsReview=(Math.Floor(now/60)+1)*60;if(now<e.NextConditionsReview)return false;e.NextConditionsReview=(Math.Floor(now/60)+1)*60;
   e.Satisfaction=EmployeeNeedsRules.MoodPercent(sim.MoodManager==null?0:sim.MoodManager.MoodValue);if(b.PublicCommunity||!OwnerPresent(b,sim))return false;
   Sim owner=Registry.Owner(b);Relationship relation=owner==null?null:Relationship.Get(sim,owner,false);double liking=relation==null?0:relation.LTR.Liking;double shortTerm=relation!=null&&relation.STC!=null&&relation.STC.InNegativeContext?Math.Min(-30,liking):liking;
   int wage=SignRules.WageLevel(e.HourlyWage,Market.FairWage(sim.SimDescription));double chance=EmployeeNeedsRules.QuitChance(sim.MoodManager==null?0:sim.MoodManager.MoodValue,shortTerm,liking,wage,e.PaymentShortfall);if(RandomUtil.GetInt(0,99)>=(int)chance)return false;
   Bootstrap.Trace("EMPLOYEE_QUITS; employee="+e.SimId+"; chance="+(int)chance+"; mood="+(sim.MoodManager==null?0:sim.MoodManager.MoodValue)+"; liking="+liking+"; shortTerm="+shortTerm+"; wageLevel="+wage+"; unpaid="+e.PaymentShortfall);return true;
  }
  public static void StartBreak(StaffData e,double now,bool automatic)
  {e.OnBreak=true;e.AutomaticNeedBreak=automatic;e.BreakUntil=automatic?now:now+60;}
 }
}
