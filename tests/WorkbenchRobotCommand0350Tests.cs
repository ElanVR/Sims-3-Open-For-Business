using System;
using System.IO;
using Elanvr.OpenForBusiness;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.Interactions;
using Sims3.Gameplay.Objects.ElanvrBusiness;
static class RobotCommandTests
{
 static int Count;static string Fault;static Sim Actor;static WorkbenchRobotDock Dock;static WorkbenchRobotCommand Action;
 static void Check(bool ok,string text){Count++;if(!ok){Fault=text;throw new Exception("FAIL: "+text);}}
 static void Fresh(bool on,bool broken)
 {
  WorkbenchRemotePound.Stop();Bootstrap.Ready=true;Bootstrap.Generation++;ModRemoval.InProgress=false;RepairNative.Stock=RepairNative.ResetFail=RepairNative.DisposeFail=RepairNative.UnparentFail=RepairNative.DoubleAttempt=RepairNative.MissingShow=false;RepairNative.ParentOK=RepairNative.RouteOK=RepairNative.NormalOK=true;RepairNative.Pulse=false;RepairNative.Samples.Clear();RepairNative.Draws=RepairNative.SwitchRequests=RepairNative.Pulses=RepairNative.NormalCalls=RepairNative.Entries=RepairNative.Exits=0;RepairNative.Hook=null;RepairNative.Drivers.Clear();RepairNative.Props.Clear();RepairNative.Phases.Clear();
  Dock=new WorkbenchRobotDock{Powered=!on,Defective=broken};Actor=new Sim{LotCurrent=Dock.LotCurrent};Action=new WorkbenchRobotCommand{Actor=Actor,Target=Dock,InteractionDefinition=new WorkbenchRobotCommand.Definition(on)};Actor.CurrentInteraction=Action;
 }
 static void Clean(bool sameWorld)
 {
  Check(Fault==null,"boundary assertion escaped handler: "+Fault);Check(Dock.User==null,"command releases its base reservation");if(sameWorld){Check(Dock.UseCount==0&&RepairNative.Entries==RepairNative.Exits,"balanced native use list");Check(RepairNative.Pulses==1,"worker reconsidered after caller releases base");}
  foreach(var p in RepairNative.Props)Check(p.Destroyed==1,"owned remote destroyed once");foreach(var d in RepairNative.Drivers)Check(d.Disposals==1,"owned driver disposed once");
 }
 static bool Run(){return Action.Execute();}
 static void Main(string[] args)
 {
  try{
   RepairNative.Edges.AddRange(File.ReadAllLines(args[0]));
   Fresh(true,false);Check(Run()&&Dock.Powered&&RepairNative.NormalCalls==1&&RepairNative.SwitchRequests==1,"healthy on uses normal remote and shared switch request");Clean(true);
   Fresh(false,false);Check(Run()&&!Dock.Powered&&RepairNative.NormalCalls==1&&RepairNative.SwitchRequests==1,"healthy off preserves normal remote flow");Clean(true);
   Fresh(false,true);RepairNative.Samples.Enqueue(49);RepairNative.Hook=delegate(string stage){if(stage=="workerPulse")Check(Dock.User==null,"scheduling occurs after reservation release");};Check(new WorkbenchRobotCommand.Definition(false).IsAllowed(Actor,Dock,false),"broken powered robot exposes off");Check(Run()&&!Dock.Powered&&RepairNative.NormalCalls==0&&RepairNative.SwitchRequests==0,"broken off changes switch from original pounding event");Clean(true);
   Fresh(false,true);for(int i=0;i<20;i++)RepairNative.Samples.Enqueue(99);RepairNative.Samples.Enqueue(49);Check(Run()&&!Dock.Powered&&RepairNative.Draws==21&&RepairNative.Drivers.Count==2,"exhausted twenty-loop batch retries until the switch actually goes off");Clean(true);
   Fresh(false,true);RepairNative.ParentOK=false;Check(!Run()&&Dock.Powered&&RepairNative.Props.Count==1,"scene failure does not retry or pretend off");Clean(true);
   Fresh(false,true);RepairNative.Hook=delegate(string stage){if(stage=="Loop")Actor.Cancelled=true;};Check(!Run()&&Dock.Powered&&RepairNative.Draws==1&&RepairNative.Props.Count==1,"manual cancel ends retry loop and keeps switch outcome");Clean(true);
   Fresh(false,false);RepairNative.Samples.Enqueue(49);RepairNative.Hook=delegate(string stage){if(stage=="remote")Dock.Defective=true;};Check(Run()&&!Dock.Powered&&RepairNative.NormalCalls==1&&RepairNative.Draws==1,"new failure during normal press falls through to pounding");Clean(true);
   Fresh(false,true);RepairNative.Hook=delegate(string stage){if(stage=="route")Dock.Powered=false;};Check(Run()&&RepairNative.Props.Count==0,"already fulfilled off command does not restart robot");Clean(true);
   Fresh(true,true);Check(!new WorkbenchRobotCommand.Definition(true).IsAllowed(Actor,Dock,false)&&!Run()&&RepairNative.Props.Count==0,"broken robot never exposes ordinary on");
   foreach(string stage in new[]{"route","face","remote"}){
    Fresh(true,false);RepairNative.Hook=delegate(string point){if(point==stage)Bootstrap.Generation++;};Check(!Run()&&RepairNative.SwitchRequests==0,"foreign world cannot receive switch request "+stage);Clean(false);
   }
   Fresh(true,false);RepairNative.Hook=delegate(string stage){if(stage=="remote")Actor.CurrentInteraction=new InteractionInstance();};Check(!Run()&&RepairNative.SwitchRequests==0,"successor action cannot receive stale switch request");Clean(true);
   Fresh(true,false);RepairNative.RouteOK=false;Check(!Run()&&RepairNative.NormalCalls==0,"failed route does not press remote");Clean(true);
   Fresh(false,true);RepairNative.Hook=delegate(string stage){if(stage=="Loop")throw new Sims3.Gameplay.ResetException();};bool reset=false;try{Run();}catch(Sims3.Gameplay.ResetException){reset=true;}Check(reset&&Dock.Powered&&!RepairNative.Phases.Contains("Stop"),"reset unwinds command without new closing animation or fake switch");Clean(true);
   Fresh(false,true);for(int n=0;n<4;n++)Dock.AddInteraction(new WorkbenchRobotCommand.Definition(n%2==0));Dock.AddInteraction("foreign");WorkbenchRobotCommand.Bind(Dock);WorkbenchRobotCommand.Bind(Dock);Check(Dock.Interactions.Count==3&&Dock.Interactions[0].InteractionDefinition is string,"bind leaves exactly on/off and preserves foreign menu entries");
   Console.WriteLine("Robot command integration PASS: "+Count+" checks");
  }catch(Exception ex){Console.WriteLine("FAIL: "+ex);Environment.Exit(1);}
 }
}
