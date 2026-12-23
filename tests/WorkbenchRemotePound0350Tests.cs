using System;
using System.IO;
using Elanvr.OpenForBusiness;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.Interactions;
using Sims3.Gameplay.Objects.ElanvrBusiness;
using Sims3.Gameplay.Utilities;
static class PoundTests
{
 static int Count;static string Fault;static Sim Actor;static WorkbenchRobotDock Dock;static InteractionInstance Owner;
 static void Check(bool ok,string message){Count++;if(!ok){Fault=message;throw new Exception("FAIL: "+message);}}
 static void Fresh()
 {
  WorkbenchRemotePound.Stop();Bootstrap.Ready=true;Bootstrap.Generation++;ModRemoval.InProgress=false;RepairNative.Stock=RepairNative.ResetFail=RepairNative.DisposeFail=RepairNative.UnparentFail=RepairNative.LearningFail=RepairNative.DoubleAttempt=RepairNative.MissingShow=false;RepairNative.ParentOK=true;RepairNative.Pulse=false;RepairNative.Samples.Clear();RepairNative.Draws=0;RepairNative.Hook=null;RepairNative.Drivers.Clear();RepairNative.Props.Clear();RepairNative.Phases.Clear();AlarmManager.Global=new AlarmManager();
  Actor=new Sim();Dock=new WorkbenchRobotDock{Powered=true,User=Actor};Actor.LotCurrent=Dock.LotCurrent;Owner=new InteractionInstance();Actor.CurrentInteraction=Owner;
 }
 static bool Play(){return WorkbenchRemotePound.Play(Owner,Actor,Dock);}
 static int Loops(){int n=0;foreach(string state in RepairNative.Phases)if(state=="Loop"||state=="Loop2")n++;return n;}
 static void Clean()
 {
  Check(Fault==null,"boundary assertion escaped production handler: "+Fault);Check(Dock.User==Actor,"scene preserves the caller's base reservation");Check(Actor.Held==null,"does not attach remote to the right hand");
  foreach(var p in RepairNative.Props)Check(p.Destroyed==1&&p.Parent==null,"one destruction per owned remote");foreach(var d in RepairNative.Drivers)Check(d.Resets==1&&d.Disposals==1,"one release per owned driver");
 }
 static void Main(string[] args)
 {
  try{
   RepairNative.Edges.AddRange(File.ReadAllLines(args[0]));
   for(int age=0;age<2;age++){
    Fresh();Actor.SimDescription.Child=age==1;RepairNative.Samples.Enqueue(49);RepairNative.Hook=delegate(string stage){if(stage=="Start")Check(Actor.HeldLeft==RepairNative.Props[0],"source event puts remote in left hand");};
    Check(Play()&&!Dock.Powered&&RepairNative.Draws==1&&Loops()==1,"first successful attempt stops after one loop");Check(RepairNative.Drivers[0].Graph=="ElanvrOFB0350RemotePound"+(age==0?"Adult":"Child"),"native age-specific graph");Check(Actor.HeldLeft==null&&Actor.BridgeOrigin==null,"stop event and cleanup release left hand and own bridge");Clean();
   }
   Fresh();RepairNative.Samples.Enqueue(50);RepairNative.Samples.Enqueue(99);RepairNative.Samples.Enqueue(49);Check(Play()&&!Dock.Powered&&Loops()==3&&RepairNative.Draws==3,"strict fifty-percent draw retries once per original loop event");Clean();
   Fresh();RepairNative.DoubleAttempt=true;RepairNative.Samples.Enqueue(99);RepairNative.Samples.Enqueue(49);Check(Play()&&!Dock.Powered&&RepairNative.Draws==2&&Loops()==2,"duplicate event callback is not a second random draw");Clean();
   Fresh();Check(Play()&&Dock.Powered&&Loops()==20&&RepairNative.Draws==20,"one exhausted batch stops at original cap and does not claim switch-off");Clean();
   for(int invalid=0;invalid<7;invalid++){
    Fresh();if(invalid==0)Actor.SimDescription.ChildOrAbove=false;if(invalid==1)Dock.Defective=false;if(invalid==2)Dock.Powered=false;if(invalid==3)Dock.User=null;if(invalid==4)Dock.InInventory=true;if(invalid==5)RepairNative.Stock=true;if(invalid==6)Actor.HeldLeft=new object();
    Check(!Play()&&RepairNative.Props.Count==0,"ineligible remote scene creates nothing "+invalid);
   }
   Fresh();Actor.Held=new object();Check(!Play()&&RepairNative.Props.Count==0,"do not animate over a carried object in the other hand");
   foreach(string point in new[]{"idle","factory","add","acquire","enter","Start","Loop","Stop","exit"}){
    Fresh();RepairNative.Hook=delegate(string stage){if(stage==point)Bootstrap.Generation++;};Check(!Play(),"world switch aborts at "+point);Clean();
   }
   foreach(string point in new[]{"factory","acquire","Start","Loop"}){
    Fresh();RepairNative.Hook=delegate(string stage){if(stage==point){WorkbenchRemotePound.Stop();foreach(var d in RepairNative.Drivers)Check(d.Disposals==0,"pending native call owns driver until return");}};Check(!Play(),"stop aborts pending stage "+point);Clean();
   }
   Fresh();RepairNative.Hook=delegate(string stage){if(stage=="Start")Actor.Cancelled=true;};Check(!Play()&&Loops()==0&&RepairNative.Phases.Contains("Stop"),"manual cancel closes once before any retry");Clean();
   Fresh();RepairNative.MissingShow=true;Check(!Play()&&RepairNative.Draws==0,"missing appearance event does not pound an empty hand");Clean();
   Fresh();RepairNative.ParentOK=false;Check(!Play()&&RepairNative.Draws==0,"failed attach cannot toggle switch");Clean();
   Fresh();var held=new object();RepairNative.Hook=delegate(string stage){if(stage=="acquire")Actor.HeldLeft=held;};Check(!Play()&&Actor.HeldLeft==held,"preserve a newly occupied hand");Clean();
   Fresh();RepairNative.Hook=delegate(string stage){if(stage=="factory")Actor.CurrentInteraction=new InteractionInstance();};Check(!Play()&&RepairNative.Drivers.Count==0,"do not animate successor interaction");Clean();
   Fresh();RepairNative.Samples.Enqueue(49);RepairNative.Hook=delegate(string stage){if(stage=="factory")Check(!Play(),"reentrant factory cannot start a duplicate scene");};Check(Play()&&RepairNative.Props.Count==1,"published scene lease survives reentrant creation");Clean();
   foreach(string point in new[]{"parent","Loop"}){
    Fresh();RepairNative.Hook=delegate(string stage){if(stage==point)throw new Sims3.Gameplay.ResetException();};bool reset=false;try{Play();}catch(Sims3.Gameplay.ResetException){reset=true;}Check(reset&&!RepairNative.Phases.Contains("Stop"),"reset propagates without requesting another pose "+point);Clean();
   }
   for(int fault=0;fault<3;fault++){
    Fresh();RepairNative.Samples.Enqueue(49);RepairNative.ResetFail=fault==0;RepairNative.DisposeFail=fault==1;RepairNative.UnparentFail=fault==2;bool thrown=false;try{Play();}catch(InvalidOperationException){thrown=true;}Check(thrown,"cleanup error remains observable "+fault);Clean();
   }
   Fresh();RepairNative.Samples.Enqueue(49);var foreign=new Sims3.SimIFace.BridgeOrigin{Owner=new Sims3.SimIFace.SACS.StateMachineClient()};RepairNative.Hook=delegate(string stage){if(stage=="exit")Actor.BridgeOrigin=foreign;};Check(Play()&&Actor.BridgeOrigin==foreign,"foreign successor bridge remains intact");Clean();
   Console.WriteLine("Remote pound lifecycle PASS: "+Count+" checks");
  }catch(Exception ex){Console.WriteLine("FAIL: "+ex);Environment.Exit(1);}
 }
}
