using System;
using Sims3.Gameplay;
using Sims3.Gameplay.Core;
using Sims3.Gameplay.Objects.ElanvrBusiness;
using Sims3.Gameplay.Utilities;
using Sims3.SimIFace;
namespace Elanvr.OpenForBusiness
{
 internal static class WorkbenchRobotWear
 {
  // Approved open-world adaptation: one protected day is 1440 simulated
  // minutes on the current world's clock, including visits to other lots.
  public static void Protect(WorkbenchRobotDock dock)
  {
   double now=Bootstrap.Now;dock.BreakProtection=1;dock.BreakProtectionClock=now;
   dock.BreakProtectionUntil=now+1440;dock.BreakProtectionWorld=(int)GameUtils.GetCurrentWorld();
  }
  public static int Protection(WorkbenchRobotDock dock)
  {
   if(dock.BreakProtection<=0)return 0;double now=Bootstrap.Now;
   if(double.IsNaN(now)||double.IsInfinity(now))return dock.BreakProtection;
   int world=(int)GameUtils.GetCurrentWorld();
   if(dock.BreakProtectionUntil<=0||double.IsNaN(dock.BreakProtectionUntil)||double.IsInfinity(dock.BreakProtectionUntil))dock.BreakProtectionUntil=now+1440.0*dock.BreakProtection;
   else if(world!=dock.BreakProtectionWorld||now<dock.BreakProtectionClock){
    // A carried base can enter a different world's clock. Preserve only
    // its remaining time, rather than making it immune or ageing it twice.
    dock.BreakProtectionUntil=now+Math.Max(0,dock.BreakProtectionUntil-dock.BreakProtectionClock);
   }
   dock.BreakProtectionClock=now;dock.BreakProtectionWorld=world;
   if(now>=dock.BreakProtectionUntil){dock.BreakProtection=0;dock.BreakProtectionUntil=0;}
   return dock.BreakProtection;
  }
  public static bool AfterWork(WorkbenchRobotDock dock)
  {
   if(!Bootstrap.Ready||ModRemoval.InProgress||!WorkbenchRobotWorker.Available(dock)||dock.Broken)return false;
   int wear=WorkbenchRobotRules.AfterWork(dock.Wear),protection=Protection(dock);
   bool dorm=dock.LotCurrent!=null&&dock.LotCurrent.CommercialLotSubType==CommercialLotSubType.kEP9_Dormitory;
   int sample=dorm||protection>0?1:RandomUtil.GetInt(1,199);
   bool broken=WorkbenchRobotRules.Breaks(dock.RecipeId,ref wear,protection,sample,dorm,false,false);
   dock.Wear=wear;if(broken){dock.RepairRemaining=WorkbenchRobotRules.RepairPoints;dock.Defective=true;}
   Bootstrap.Trace("ROBOT_WEAR; dock="+dock.ObjectId+"; wear="+wear+"; protection="+protection+"; broken="+broken);
   return broken;
  }
 }
}
