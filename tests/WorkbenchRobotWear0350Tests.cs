using System;
using Elanvr.OpenForBusiness;
using Sims3.Gameplay.Core;
using Sims3.Gameplay.Objects.ElanvrBusiness;
using Sims3.Gameplay.Objects.Miscellaneous;
using Sims3.Gameplay.Objects.Gardening;
using Sims3.SimIFace;
static class WearTests
{
 static int Count;static void Check(bool value,string message){Count++;if(!value)throw new Exception("FAIL: "+message);}
 static WorkbenchRobotDock Fresh(int recipe)
 {
  WorkbenchRobotWorker.Stop();Bootstrap.Ready=true;Bootstrap.Generation++;Bootstrap.Now=0;ModRemoval.InProgress=false;GameStates.IsLiveState=true;Bootstrap.Tasks.Clear();Registry.Stock.Clear();Market.Sessions.Clear();
  RobotWorkNative.Sample=199;RobotWorkNative.World=1;RobotWorkNative.Draws=RobotWorkNative.Routes=RobotWorkNative.Homes=0;RobotWorkNative.RouteHook=RobotWorkNative.AcquireHook=RobotWorkNative.HomeHook=RobotWorkNative.ParentHook=null;RobotWorkNative.PhaseHook=null;RobotWorkNative.RouteOK=RobotWorkNative.HomeOK=RobotWorkNative.PhaseOK=RobotWorkNative.ParentOK=true;RobotWorkNative.Phases.Clear();
  var d=new WorkbenchRobotDock{RecipeId=recipe,LotCurrent=new Lot()};WorkbenchRobots.EnsureBody(d);WorkbenchRobotWorker.Bind(d);return d;
 }
 static void Run(WorkbenchRobotDock d){WorkbenchRobotWorker.Request(d,true);int n=0;while(Bootstrap.Tasks.Count>0){if(n++>30)throw new Exception("FAIL: infinite worker retry");Bootstrap.Tasks.Dequeue()();}}
 static void Main()
 {
  try{
   var d=Fresh(15);var a=new TrashPile{LotCurrent=d.LotCurrent};var b=new TrashPile{LotCurrent=d.LotCurrent};d.LotCurrent.Objects.Add(a);d.LotCurrent.Objects.Add(b);Run(d);Check(a.Destroyed==1&&b.Destroyed==1&&d.Wear==100,"wear only after each completed normal job");Check(RobotWorkNative.Draws==2&&!d.Broken,"one original break draw per completed job");
   d=Fresh(15);a=new TrashPile{LotCurrent=d.LotCurrent};b=new TrashPile{LotCurrent=d.LotCurrent};d.LotCurrent.Objects.Add(a);d.LotCurrent.Objects.Add(b);RobotWorkNative.Sample=1;Run(d);
   Check(a.Destroyed==1&&b.Destroyed==0&&d.Wear==50,"a break stops the next job without undoing the completed one");Check(d.Broken&&d.RepairRemaining==1000&&d.Powered&&d.Robot.Parent==null&&!d.RobotBusy,"newly broken unit enters original malfunction branch while still on");Check(!WorkbenchRobotWorker.Request(d,true),"broken unit cannot be turned on normally");
   d=Fresh(14);var p=new Plant{LotCurrent=d.LotCurrent};var q=new Plant{LotCurrent=d.LotCurrent};d.LotCurrent.Objects.Add(p);d.LotCurrent.Objects.Add(q);RobotWorkNative.Sample=1;Run(d);Check(p.WaterLevel==100&&q.WaterLevel==100&&d.Wear==100&&d.Broken,"Hydro threshold uses original strict comparison and own base rate");
   d=Fresh(15);a=new TrashPile{LotCurrent=d.LotCurrent};d.LotCurrent.Objects.Add(a);RobotWorkNative.RouteOK=false;Run(d);Check(d.Wear==0&&RobotWorkNative.Draws==0,"unreachable jobs cause no wear or random draw");
   d=Fresh(15);d.LotCurrent.CommercialLotSubType=CommercialLotSubType.kEP9_Dormitory;RobotWorkNative.Sample=1;Check(!WorkbenchRobotWear.AfterWork(d)&&d.Wear==50&&RobotWorkNative.Draws==0,"dormitory exemption retains original wear, skips failure draw");
   d=Fresh(15);Bootstrap.Now=500;WorkbenchRobotWear.Protect(d);Check(d.BreakProtection==1&&d.BreakProtectionUntil==1940,"one full simulated day from repair completion");RobotWorkNative.Sample=1;Bootstrap.Now=1939.99;Check(!WorkbenchRobotWear.AfterWork(d)&&d.Wear==50&&RobotWorkNative.Draws==0,"protected work ages normally without a failure draw");Bootstrap.Now=1940;Check(WorkbenchRobotWear.AfterWork(d)&&d.Broken&&d.BreakProtection==0,"exact deadline ends protection before the next job");
   d=Fresh(15);Bootstrap.Now=1000;WorkbenchRobotWear.Protect(d);Bootstrap.Now=2440;WorkbenchRobotWorker.Pulse();Check(d.BreakProtection==0&&d.Wear==0,"off/idle bases expire protection without producing work or needing the household present");
   d=Fresh(15);Bootstrap.Now=100;WorkbenchRobotWear.Protect(d);Bootstrap.Now=300;WorkbenchRobotWear.Protection(d);
   var reloaded=new WorkbenchRobotDock{LotCurrent=d.LotCurrent,BreakProtection=d.BreakProtection,BreakProtectionUntil=d.BreakProtectionUntil,BreakProtectionClock=d.BreakProtectionClock,BreakProtectionWorld=d.BreakProtectionWorld};
   Bootstrap.Now=1000;Check(WorkbenchRobotWear.Protection(reloaded)==1&&reloaded.BreakProtectionUntil==1540,"saved deadline is not restarted on reload");Bootstrap.Now=1540;Check(WorkbenchRobotWear.Protection(reloaded)==0,"reloaded protection expires at original deadline");
   d=Fresh(15);Bootstrap.Now=5000;WorkbenchRobotWear.Protect(d);Bootstrap.Now=5300;WorkbenchRobotWear.Protection(d);Bootstrap.Now=50;Check(WorkbenchRobotWear.Protection(d)==1&&d.BreakProtectionUntil==1190,"clock rollback preserves remaining duration");Bootstrap.Now=1190;Check(WorkbenchRobotWear.Protection(d)==0,"clock rollback does not grant permanent immunity");
   d=Fresh(15);Bootstrap.Now=100;WorkbenchRobotWear.Protect(d);Bootstrap.Now=400;WorkbenchRobotWear.Protection(d);RobotWorkNative.World=2;Bootstrap.Now=10000;Check(WorkbenchRobotWear.Protection(d)==1&&d.BreakProtectionUntil==11140,"different world clock preserves carried unit's remaining duration");Bootstrap.Now=11140;Check(WorkbenchRobotWear.Protection(d)==0,"travel does not renew a full day");
   d=Fresh(15);d.BreakProtection=1;Bootstrap.Now=700;Check(WorkbenchRobotWear.Protection(d)==1&&d.BreakProtectionUntil==2140,"legacy saved protection initializes a finite deadline");Bootstrap.Now=100000;Check(WorkbenchRobotWear.Protection(d)==0,"legacy protection cannot be immortal");
   d=Fresh(15);Bootstrap.Now=double.NaN;WorkbenchRobotWear.Protect(d);Bootstrap.Now=30;Check(WorkbenchRobotWear.Protection(d)==1&&d.BreakProtectionUntil==1470,"invalid saved clock recovers on the first valid pulse");
   d=Fresh(15);d.InInventory=true;Check(!WorkbenchRobotWear.AfterWork(d)&&d.Wear==0&&RobotWorkNative.Draws==0,"inventory items never gain work wear");
   Console.WriteLine("Robot wear lifecycle PASS: "+Count+" checks");
  }catch(Exception ex){Console.WriteLine("FAIL: "+ex);Environment.Exit(1);}
 }
}
