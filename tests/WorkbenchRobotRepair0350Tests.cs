using System;
using System.IO;
using Elanvr.OpenForBusiness;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.Objects.ElanvrBusiness;
using Sims3.Gameplay.Interactions;
using Sims3.Gameplay.Utilities;
static class RepairTests
{
 static int Count;static string Fault;static WorkbenchRobotDock Dock;static Sim Actor;static WorkbenchRobotRepair Action;
 static void Check(bool value,string message){Count++;if(!value){Fault=message;throw new Exception("FAIL: "+message);}}
 static void Fresh()
 {
  WorkbenchRobotRepair.Stop();Bootstrap.Ready=true;Bootstrap.Generation++;ModRemoval.InProgress=false;RepairNative.Stock=RepairNative.ResetFail=RepairNative.DisposeFail=RepairNative.UnparentFail=RepairNative.LearningFail=false;
  RepairNative.Pulse=RepairNative.RouteOK=RepairNative.ParentOK=true;RepairNative.Hook=null;RepairNative.Drivers.Clear();RepairNative.Props.Clear();RepairNative.Phases.Clear();RepairNative.Entries=RepairNative.Exits=RepairNative.Events=RepairNative.Ticks=0;AlarmManager.Global=new AlarmManager();
  Dock=new WorkbenchRobotDock();Actor=new Sim{LotCurrent=Dock.LotCurrent};Action=new WorkbenchRobotRepair{Actor=Actor,Target=Dock};Actor.CurrentInteraction=Action;
 }
 static bool Run(){return Action.Execute();}
 static void Clean(bool sameWorld)
 {
  Check(Fault==null,"boundary assertion escaped production exception handler: "+Fault);
  Check(Dock.User==null,"base reservation released");Check(AlarmManager.Global.Alarms.Count==0,"repair timer released");if(sameWorld)Check(RepairNative.Entries==RepairNative.Exits&&Dock.UseCount==0,"balanced native use list");
  foreach(var d in RepairNative.Drivers)Check(d.Resets==1&&d.Disposals==1,"one release per owned driver");
  foreach(var p in RepairNative.Props)Check(p.Destroyed==1&&p.Parent==null,"one release per owned tool");
 }
 static bool Allowed(bool auto){return new WorkbenchRobotRepair.Definition().IsAllowed(Actor,Dock,auto);}
 static void Main(string[] args)
 {
  try{
   RepairNative.Edges.AddRange(File.ReadAllLines(args[0]));
   for(int recipe=14;recipe<=17;recipe++){
    Fresh();Dock.RecipeId=recipe;Check(Allowed(false)&&!Allowed(true),"manual visitor repair for every original base");Check(Run(),"repair completes "+recipe);
    Check(!Dock.Broken&&!Dock.Defective&&Dock.RepairRemaining==0&&Dock.Wear==0&&Dock.BreakProtection==1,"original completion state");
    Check(RepairNative.Ticks==7,"zero-skill 1000-point repair completes in seven original ticks");Check(Math.Abs(Actor.SkillManager.Skill.Points-5)<.0001,"native full-repair learning amount");
    Check(Actor.SkillManager.Skill.Repairs==1&&RepairNative.Events==1,"one native completion notification");Check(RepairNative.Min==1&&RepairNative.Max==3,"radial route instead of launch slot");Check(Math.Abs(RepairNative.Interval-200f/30)<.0001,"original tracker cadence");
    Check(RepairNative.Drivers[0].Graph=="ElanvrOFB0350RobotRepair"+(recipe<=15?"Rover":"Hover"),"correct base animation graph");Check(Actor.Held==null&&Actor.BridgeOrigin==null,"tool and own bridge cleared");Clean(true);
   }
   Fresh();Actor.SkillManager.Skill.SkillLevel=10;Actor.SkillManager.Skill.Modifier=2;Check(Run()&&RepairNative.Ticks==4,"maximum Handiness uses equivalent raw score");Check(Math.Abs(Actor.SkillManager.Skill.Points-10)<.0001,"native learning multiplier applies");Clean(true);
   Fresh();Actor.SkillManager.Skill.SkillLevel=2;Actor.SkillManager.Skill.Progress=.75f;Check(Run()&&RepairNative.Ticks==6,"fractional native skill progress affects original repair speed");Clean(true);
   Fresh();Actor.SkillManager.Skill.SkillLevel=2;Actor.SkillManager.Skill.Progress=.75f;RepairNative.Hook=delegate(string stage){if(stage=="Loop")Actor.Cancelled=true;};Check(!Run()&&Dock.RepairRemaining==804,"fractional skill enters the original integer formula before truncation");Clean(true);
   for(int invalid=0;invalid<11;invalid++){
    Fresh();if(invalid==0)Actor.SimDescription.TeenOrAbove=false;if(invalid==1)Dock.Powered=true;if(invalid==2)Dock.RobotBusy=true;if(invalid==3)Dock.Defective=false;if(invalid==4)Dock.InInventory=true;if(invalid==5)Dock.IsOnHandTool=true;if(invalid==6)RepairNative.Stock=true;if(invalid==7)Actor.LotCurrent=new object();if(invalid==8)Actor.Level=1;if(invalid==9)Dock.UseCount=1;if(invalid==10)Dock.Robot=new WorkbenchRobotBody();
    Check(!Allowed(false),"ineligible repair hidden "+invalid);Check(!Run()&&RepairNative.Props.Count==0,"ineligible repair does not start "+invalid);
   }
   Fresh();Actor.Held=new object();Check(!Run()&&RepairNative.Props.Count==0,"never overwrite an existing held object");Clean(true);
   Fresh();RepairNative.RouteOK=false;Check(!Run()&&Dock.RepairRemaining==0&&RepairNative.Props.Count==0,"failed route does not begin repair");Clean(true);
   Fresh();RepairNative.Hook=delegate(string stage){if(stage=="Loop2")Actor.Cancelled=true;};Check(!Run()&&Dock.RepairRemaining==700&&Dock.Defective&&Dock.Wear==700,"interruption preserves exact remaining work");
   Check(RepairNative.Phases.Contains("Stop")&&RepairNative.Events==0&&Actor.SkillManager.Skill.Repairs==0,"cancel exits scene without claiming success");Clean(true);
   Actor.Cancelled=false;RepairNative.Hook=null;Action=new WorkbenchRobotRepair{Actor=Actor,Target=Dock};Actor.CurrentInteraction=Action;Check(Run(),"resume partially repaired unit");Check(Math.Abs(Actor.SkillManager.Skill.Points-5)<.0001,"resuming never duplicates learning");Clean(true);
   foreach(string stop in new[]{"body","route","face","idle","factory","add","acquire","enter","Start","Loop","Stop"}){
    Fresh();RepairNative.Hook=delegate(string stage){if(stage==stop){WorkbenchRobotRepair.Stop();Check(AlarmManager.Global.Alarms.Count==0,"Stop immediately removes its timer");foreach(var d in RepairNative.Drivers)Check(d.Disposals==0,"native call owns its driver until it returns");}};
    Check(!Run(),"stopped service cannot report success "+stop);Clean(true);
   }
   foreach(string stop in new[]{"body","route","idle","factory","add","acquire","enter","Start","Loop","exit"}){
    Fresh();RepairNative.Hook=delegate(string stage){if(stage==stop)Bootstrap.Generation++;};Check(!Run(),"foreign world never continues service "+stop);Clean(false);
   }
   Fresh();RepairNative.Hook=delegate(string stage){if(stage=="acquire")Actor.CurrentInteraction=new InteractionInstance();};Check(!Run()&&RepairNative.Drivers[0].Requests==0,"do not animate a successor interaction");Clean(true);
   Fresh();RepairNative.Hook=delegate(string stage){if(stage=="factory")RepairNative.Stock=true;};Check(!Run()&&Dock.RepairRemaining==0,"new sale stock invalidates repair before animation");Clean(true);
   Fresh();RepairNative.ParentOK=false;Check(!Run()&&Dock.RepairRemaining==1000&&RepairNative.Events==0,"failed screwdriver attachment aborts without work");Clean(true);
   Fresh();RepairNative.Hook=delegate(string stage){if(stage=="Start"){var other=new Sim{LotCurrent=Dock.LotCurrent};var second=new WorkbenchRobotRepair{Actor=other,Target=Dock};other.CurrentInteraction=second;Check(!second.Execute(),"no second actor can steal an executing repair");}};Check(Run(),"original scene survives attempted replacement");Clean(true);
   Fresh();RepairNative.LearningFail=true;Check(!Run()&&Dock.RepairRemaining==850&&RepairNative.Events==0,"learning failure preserves progress and cleans scene");Clean(true);
   Fresh();RepairNative.Hook=delegate(string stage){if(stage=="Loop")throw new Sims3.Gameplay.ResetException();};bool reset=false;try{Run();}catch(Sims3.Gameplay.ResetException){reset=true;}Check(reset&&!RepairNative.Phases.Contains("Stop"),"native reset propagates without requesting a new closing animation");Clean(true);
   Fresh();RepairNative.Hook=delegate(string stage){if(stage=="parent")throw new Sims3.Gameplay.ResetException();};reset=false;try{Run();}catch(Sims3.Gameplay.ResetException){reset=true;}Check(reset&&!RepairNative.Phases.Contains("Stop"),"reset from a synchronous tool event also propagates without another body request");Clean(true);
   for(int fault=0;fault<3;fault++){
    Fresh();RepairNative.ResetFail=fault==0;RepairNative.DisposeFail=fault==1;RepairNative.UnparentFail=fault==2;bool thrown=false;try{Run();}catch(InvalidOperationException){thrown=true;}Check(thrown,"cleanup fault remains visible "+fault);Clean(true);
   }
   Fresh();var foreign=new Sims3.SimIFace.BridgeOrigin{Owner=new Sims3.SimIFace.SACS.StateMachineClient()};RepairNative.Hook=delegate(string stage){if(stage=="exit")Actor.BridgeOrigin=foreign;};Check(Run()&&Actor.BridgeOrigin==foreign,"preserve a foreign successor bridge");Clean(true);
   Fresh();for(int n=0;n<3;n++)Dock.AddInteraction(new WorkbenchRobotRepair.Definition());Dock.AddInteraction("foreign");WorkbenchRobotRepair.Bind(Dock);WorkbenchRobotRepair.Bind(Dock);Check(Dock.Interactions.Count==2&&Dock.Interactions[0].InteractionDefinition is string,"binding removes all own duplicates and keeps foreign definitions");
   Console.WriteLine("Robot repair lifecycle PASS: "+Count+" checks");
  }catch(Exception ex){Console.WriteLine("FAIL: "+ex);Environment.Exit(1);}
 }
}
