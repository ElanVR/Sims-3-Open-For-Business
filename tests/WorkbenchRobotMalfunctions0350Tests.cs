using System;
using Elanvr.OpenForBusiness;
using Sims3.Gameplay.Abstracts;
using Sims3.Gameplay.Core;
using Sims3.Gameplay.Objects.ElanvrBusiness;
using Sims3.Gameplay.Objects.Miscellaneous;
using Sims3.SimIFace;
static class MalfunctionTests
{
 static int Count;static string Fault;
 static void Check(bool ok,string text){Count++;if(!ok){Fault=text;throw new Exception("FAIL: "+text);}}
 static WorkbenchRobotDock Fresh(int recipe){return Fresh(recipe,true);}
 static WorkbenchRobotDock Fresh(int recipe,bool powered)
 {
  WorkbenchRobotWorker.Stop();Bootstrap.Ready=true;Bootstrap.Generation++;Bootstrap.Now=0;Bootstrap.Tasks.Clear();ModRemoval.InProgress=false;GameStates.IsLiveState=true;Registry.Stock.Clear();Market.Sessions.Clear();
  RobotWorkNative.RouteHook=RobotWorkNative.AcquireHook=RobotWorkNative.HomeHook=RobotWorkNative.ParentHook=RobotWorkNative.FactoryHook=RobotWorkNative.FindHook=RobotWorkNative.AddHook=null;RobotWorkNative.PhaseHook=null;RobotWorkNative.RouteOK=RobotWorkNative.HomeOK=RobotWorkNative.PhaseOK=RobotWorkNative.ParentOK=RobotWorkNative.FindOK=true;RobotWorkNative.WrongFactory=false;RobotWorkNative.Sample=199;RobotWorkNative.BadSample=34;RobotWorkNative.Routes=RobotWorkNative.Homes=RobotWorkNative.Puddles=RobotWorkNative.BadDraws=0;RobotWorkNative.PointLevel=0;RobotWorkNative.PointRoom=7;RobotWorkNative.Point=new Vector3(2,0);RobotWorkNative.Created.Clear();RobotWorkNative.Phases.Clear();
  var dock=new WorkbenchRobotDock{RecipeId=recipe,Defective=true,Powered=powered,LotCurrent=new Lot()};WorkbenchRobots.EnsureBody(dock);WorkbenchRobotWorker.Bind(dock);RobotWorkNative.PointLot=dock.LotCurrent.LotId;RobotWorkNative.PlacementLot=dock.LotCurrent;return dock;
 }
 static bool Step(WorkbenchRobotDock dock){int generation=Bootstrap.Generation;return WorkbenchRobotMalfunctions.Step(dock,delegate{return Bootstrap.Ready&&generation==Bootstrap.Generation&&!ModRemoval.InProgress;});}
 static void Drain(){int n=0;while(Bootstrap.Tasks.Count>0){if(++n>40)throw new Exception("FAIL: runaway broken worker");Bootstrap.Tasks.Dequeue()();}Check(Fault==null,"boundary assertion escaped production exception handler: "+Fault);}
 static void Discarded(){foreach(GameObject obj in RobotWorkNative.Created)Check(obj.Destroyed==1,"uncommitted object destroyed exactly once");}
 static void Main()
 {
  try{
   var d=Fresh(15);Check(Step(d),"broken cleanup bot drops trash");var trash=RobotWorkNative.Created[0]as TrashPile;Check(trash!=null&&trash.InWorld&&trash.Hidden==HiddenFlags.Nothing&&trash.Destroyed==0&&trash.OverrideHidden&&trash.TrashUnits==TrashPile.kTrashUnitsMedium,"native visible cleanup-compatible pile committed once");Check(RobotWorkNative.Phases.Count==2&&RobotWorkNative.Phases[0]=="LoopWalkBad"&&RobotWorkNative.Phases[1]=="WorkBad"&&RobotWorkNative.Routes==1,"original bad movement then bad work");Check((RobotWorkNative.SearchFlags&FindGoodLocationBooleans.AllowOnSlopes)==0&&RobotWorkNative.RoutedRoom==7,"trash requires flat location and fresh room");
   d=Fresh(14);Check(Step(d)&&RobotWorkNative.Puddles==1&&RobotWorkNative.Created.Count==0,"broken Hydro bot creates native puddle without dummy object");Check((RobotWorkNative.SearchFlags&FindGoodLocationBooleans.AllowOnSlopes)!=0,"water retains original slope allowance");
   d=Fresh(15);RobotWorkNative.BadSample=35;Check(!Step(d)&&RobotWorkNative.Created.Count==0&&RobotWorkNative.Routes==0,"original 35 threshold is strict");d.Defective=false;RobotWorkNative.BadDraws=0;Check(!Step(d)&&RobotWorkNative.BadDraws==0,"healthy unit never enters bad work");
   for(int invalid=0;invalid<3;invalid++){
    d=Fresh(15);if(invalid==0)RobotWorkNative.PointLot=999;if(invalid==1)RobotWorkNative.PointLevel=1;if(invalid==2)RobotWorkNative.Point=new Vector3(2,0){y=3};Check(!Step(d)&&RobotWorkNative.Routes==0,"reject foreign lot/floor/surface "+invalid);Discarded();
   }
   d=Fresh(15);RobotWorkNative.FindOK=false;Check(!Step(d)&&RobotWorkNative.Routes==0,"no route after failed placement query");Discarded();
   d=Fresh(15);RobotWorkNative.RouteOK=false;Check(!Step(d)&&!RobotWorkNative.Phases.Contains("WorkBad"),"failed route does not emit trash");Discarded();
   d=Fresh(15);RobotWorkNative.WrongFactory=true;Check(!Step(d)&&RobotWorkNative.Routes==0,"wrong factory type does not leak its returned object");Discarded();
   foreach(string stage in new[]{"factory","find","route","work","add"}){
    d=Fresh(15);Action change=delegate{Bootstrap.Generation++;};if(stage=="factory")RobotWorkNative.FactoryHook=change;if(stage=="find")RobotWorkNative.FindHook=change;if(stage=="route")RobotWorkNative.RouteHook=change;if(stage=="work")RobotWorkNative.PhaseHook=delegate(string s){if(s=="WorkBad")change();};if(stage=="add")RobotWorkNative.AddHook=change;
    Check(!Step(d),"world change prevents commit "+stage);Discarded();
   }
   d=Fresh(14);RobotWorkNative.PhaseHook=delegate(string s){if(s=="WorkBad")d.Powered=false;};Check(!Step(d)&&RobotWorkNative.Puddles==0,"off during water animation prevents puddle");
   d=Fresh(15);RobotWorkNative.RouteHook=delegate{d.Powered=false;};Check(!Step(d),"off during route prevents trash");Discarded();
   d=Fresh(15);RobotWorkNative.PhaseHook=delegate(string s){if(s=="WorkBad")Registry.Stock[d]=new StockData();};Check(!Step(d),"new sale marking prevents late native spawn");Discarded();
   d=Fresh(15);RobotWorkNative.RouteHook=delegate{WorkbenchRobotMalfunctions.Stop();};Check(!Step(d),"lifecycle stop cancels reserved point while native route yields");Discarded();
   d=Fresh(15);RobotWorkNative.PhaseHook=delegate(string s){if(s=="WorkBad")RobotWorkNative.PhaseOK=false;};Check(!Step(d),"failed work animation never adds a pile");Discarded();
   d=Fresh(15);var other=new WorkbenchRobotDock{RecipeId=15,Defective=true,Powered=true,LotCurrent=d.LotCurrent};WorkbenchRobots.EnsureBody(other);bool joined=false,secondResult=true;RobotWorkNative.PhaseHook=delegate(string s){if(s=="LoopWalkBad"&&!joined){joined=true;secondResult=Step(other);}};Check(Step(d)&&joined&&!secondResult&&RobotWorkNative.Created.Count==2&&RobotWorkNative.Created[1].Destroyed==1,"one location lease across two yielding robots");
   d=Fresh(15);RobotWorkNative.PhaseHook=delegate(string s){if(s=="WorkBad")throw new Sims3.Gameplay.ResetException();};bool reset=false;try{Step(d);}catch(Sims3.Gameplay.ResetException){reset=true;}Check(reset,"native reset propagates");Discarded();RobotWorkNative.PhaseHook=null;Check(Step(d)&&RobotWorkNative.Created[1].Destroyed==0,"reset releases point for later work");
   d=Fresh(15);d.Powered=false;RobotWorkNative.BadSample=9;for(int minute=1;minute<30;minute++){Bootstrap.Now=minute;Check(!WorkbenchRobotMalfunctions.Wake(d)&&!WorkbenchRobotMalfunctions.Wake(d),"no early or duplicate wake cycle "+minute);}Check(d.BrokenIdleCycles==29&&RobotWorkNative.BadDraws==0,"29 completed idle minutes consume no random draws");Bootstrap.Now=30;Check(WorkbenchRobotMalfunctions.Wake(d)&&d.Powered&&d.BrokenIdleCycles==0&&RobotWorkNative.BadDraws==1,"ten-percent auto wake after thirtieth idle cycle");
   d=Fresh(15);d.Powered=false;RobotWorkNative.BadSample=10;for(int minute=1;minute<=30;minute++){Bootstrap.Now=minute;WorkbenchRobotMalfunctions.Wake(d);}Check(!d.Powered&&d.BrokenIdleCycles==0&&RobotWorkNative.BadDraws==1,"wake threshold is strict and resets failed interval");
   d=Fresh(15);d.Powered=false;Bootstrap.Now=1;WorkbenchRobotMalfunctions.Wake(d);Bootstrap.Now=-5;Check(!WorkbenchRobotMalfunctions.Wake(d)&&d.BrokenIdleCycles==1,"clock rollback does not invent an idle cycle");Bootstrap.Now=double.NaN;Check(!WorkbenchRobotMalfunctions.Wake(d)&&d.BrokenIdleCycles==1,"invalid clock cannot advance idle cycles");
   d=Fresh(15,false);RobotWorkNative.BadSample=9;RobotWorkNative.AddHook=delegate{RobotWorkNative.BadSample=99;};for(int minute=1;minute<30;minute++){Bootstrap.Now=minute;WorkbenchRobotWorker.Pulse();WorkbenchRobotWorker.Pulse();if(minute==15)WorkbenchRobotWorker.Bind(d);Drain();}Check(!d.Powered&&RobotWorkNative.Created.Count==0,"scheduler waits original interval and rebinding does not reset it");Bootstrap.Now=30;WorkbenchRobotWorker.Pulse();Drain();Check(d.Powered&&d.Robot.Parent==null&&RobotWorkNative.Created.Count==1&&!d.RobotBusy,"auto wake launches and performs original broken work; on="+d.Powered+"; created="+RobotWorkNative.Created.Count+"; busy="+d.RobotBusy+"; idle="+d.BrokenIdleCycles+"; phases="+string.Join(",",RobotWorkNative.Phases.ToArray()));Check(RobotWorkNative.BadDraws==3&&d.NextBrokenWorkAt==32,"after a bad action, reroll immediately; only the idle draw waits sixty original ticks");
   WorkbenchRobotWorker.Pulse();Drain();Bootstrap.Now=31;WorkbenchRobotWorker.Pulse();Drain();Check(RobotWorkNative.Created.Count==1,"one bad cycle per two-minute interval");Bootstrap.Now=32;RobotWorkNative.BadSample=35;WorkbenchRobotWorker.Pulse();Drain();Check(RobotWorkNative.Created.Count==1&&d.Powered&&d.Robot.Parent==null,"failed bad-work draw keeps broken robot roaming on");
   Check(WorkbenchRobotWorker.Request(d,false),"broken off accepted by shared controller");Drain();Check(!d.Powered&&d.Robot.Parent==d&&RobotWorkNative.Phases.Contains("LoopWalkBad"),"off returns broken robot to base with original bad movement");WorkbenchRobotWorker.Pulse();Drain();Check(d.BrokenIdleCycles==0&&!d.Powered,"return does not count an instant new idle cycle");RobotWorkNative.BadSample=9;for(int minute=33;minute<=62;minute++){Bootstrap.Now=minute;WorkbenchRobotWorker.Pulse();Drain();}Check(d.Powered,"broken auto wake continues after manual off and return");
   Console.WriteLine("Robot malfunction production PASS: "+Count+" checks");
  }catch(Exception ex){Console.WriteLine("FAIL: "+ex);Environment.Exit(1);}
 }
}
