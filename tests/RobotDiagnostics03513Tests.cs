// Actual diagnostics class with read-only native object/query/export boundaries.
using System;using System.Collections.Generic;using System.Globalization;using System.Reflection;
using Elanvr.OpenForBusiness;using Sims3.Gameplay.Abstracts;using Sims3.Gameplay.Objects.ElanvrBusiness;
namespace Sims3.Gameplay.Core{public class Lot{public ulong LotId=99;}}
namespace Sims3.Gameplay.Abstracts{public class GameObject{
 public ulong ObjectId;public bool HasBeenDestroyed,InWorld=true,InInventory,IsOnHandTool,ThrowPosition;public int Level,RoomId,UseCount;public GameObject Parent;public Sims3.Gameplay.Core.Lot LotCurrent=new Sims3.Gameplay.Core.Lot();public string ForwardVector="(0,0,1)";
 public string Position{get{Reads++;if(ThrowPosition)throw new InvalidOperationException("native getter unavailable");return "(1,0,2)";}}public static int Reads;
}}
namespace Sims3.Gameplay.Actors{public class Sim:GameObject{public Sims3.Gameplay.CAS.SimDescription SimDescription;public object CurrentInteraction;}}
namespace Sims3.Gameplay.CAS{public class SimDescription{public ulong SimDescriptionId;public Sims3.Gameplay.Actors.Sim CreatedSim;public static Dictionary<ulong,SimDescription> All=new Dictionary<ulong,SimDescription>();public static SimDescription Find(ulong id){SimDescription s;return All.TryGetValue(id,out s)?s:null;}}}
namespace Sims3.Gameplay.Objects.ElanvrBusiness{
 public class WorkbenchRobotDock:GameObject{public int RecipeId=14,Wear,RepairRemaining;public bool Powered,Broken,RobotBusy,InProgress;public double BreakProtectionUntil;public Sims3.Gameplay.Actors.Sim User;public WorkbenchRobotBody Robot;}
 public class WorkbenchRobotBody:GameObject{public WorkbenchRobotDock Home;public bool Returning;public object RoutingComponent;}
}
namespace Sims3.Gameplay{public static class Queries{public static object[] Objects=new object[0];public static int Calls;public static T[] GetObjects<T>(){Calls++;var l=new List<T>();foreach(object o in Objects)if(o is T)l.Add((T)o);return l.ToArray();}}}
namespace Elanvr.OpenForBusiness{
 public static class Bootstrap{public static int Generation=1;public static double Now;}
 public static class OFBDebug{public static bool Enabled;public static List<string> Rows=new List<string>();public static void Write(string source,string value){if(Enabled)Rows.Add(source+"; "+value);}}
 public class WorkbenchServoState{public ulong SimId;public int World,RepairRemaining;public float Power;public bool Committed,PoweredDown,Broken,BootPending,Recharging,DoChores;public double NextChoresAt;}
 public class Data{public List<WorkbenchServoState> Servos;}
 public static class Registry{public static Data Data=new Data();}
 public static class WorkbenchRobotWorker{public static string DiagnosticStatus(WorkbenchRobotDock dock){return "reason=waiting-for-task; registered=True";}}
}
class Tests{
 static int Checks;static void Check(bool b,string m){Checks++;if(!b)throw new Exception("FAIL: "+m);}
 static int MemoryCount(){return ((System.Collections.IDictionary)typeof(WorkbenchRobotDiagnostics).GetField("Previous",BindingFlags.NonPublic|BindingFlags.Static).GetValue(null)).Count;}
 static void Main(){
  var bad=new WorkbenchRobotDock{ObjectId=1,ThrowPosition=true};OFBDebug.Enabled=false;
  WorkbenchRobotDiagnostics.Event(bad,"OFF","");WorkbenchRobotDiagnostics.State(bad,"OFF","");WorkbenchRobotDiagnostics.Snapshot(true);WorkbenchRobotDiagnostics.Servo(null,"OFF","");
  Check(GameObject.Reads==0&&Sims3.Gameplay.Queries.Calls==0&&OFBDebug.Rows.Count==0&&MemoryCount()==0,"off does not read native objects, query, cache or export");
  OFBDebug.Enabled=true;WorkbenchRobotDiagnostics.Event(bad,"BAD","");Check(OFBDebug.Rows.Count==1&&OFBDebug.Rows[0].Contains("ROBOT_DIAGNOSTIC_ERROR"),"invalid native getter cannot break caller");
  OFBDebug.Rows.Clear();var dock=new WorkbenchRobotDock{ObjectId=7,Powered=true,BreakProtectionUntil=123.5};dock.Robot=new WorkbenchRobotBody{ObjectId=8,Home=dock,Parent=dock,RoutingComponent=new object()};var target=new GameObject{ObjectId=9};
  System.Threading.Thread.CurrentThread.CurrentCulture=new CultureInfo("fr-FR");WorkbenchRobotDiagnostics.Event(dock,"TEST","run=101; result=False",target);string row=OFBDebug.Rows[0];
  foreach(string part in new[]{"ROBOT_DIAG","event=TEST","run=101","result=False","dock={7:","body={8:","bodyHome=7","target={9:","powered=True","parent=7","routing=System.Object","protectionUntil=123.5","level=0","room=0","lot=99"})Check(row.Contains(part),"context field: "+part);
  Check(dock.Powered&&dock.Robot.Parent==dock&&dock.Wear==0&&dock.RepairRemaining==0,"format preserves robot state");
  OFBDebug.Rows.Clear();WorkbenchRobotDiagnostics.State(dock,"WAIT","reason=no-task");WorkbenchRobotDiagnostics.State(dock,"WAIT","reason=no-task");Check(OFBDebug.Rows.Count==1,"identical state deduplicated");
  Bootstrap.Now=10;WorkbenchRobotDiagnostics.State(dock,"WAIT","reason=no-task");Check(OFBDebug.Rows.Count==2,"ten-minute heartbeat");
  Bootstrap.Now=1;WorkbenchRobotDiagnostics.State(dock,"WAIT","reason=no-task");Check(OFBDebug.Rows.Count==3,"clock rewind does not suppress state");
  Bootstrap.Generation++;WorkbenchRobotDiagnostics.State(dock,"WAIT","reason=no-task");Check(OFBDebug.Rows.Count==4,"new world generation emits state");
  WorkbenchRobotDiagnostics.State(dock,"WAIT","reason=running");Check(OFBDebug.Rows.Count==5,"changed state immediate");
  long a=WorkbenchRobotDiagnostics.NextId();WorkbenchRobotDiagnostics.Reset();Check(MemoryCount()==0&&WorkbenchRobotDiagnostics.NextId()>a,"reset clears cache, preserves run identity uniqueness");
  for(int i=0;i<2200;i++)WorkbenchRobotDiagnostics.State(new WorkbenchRobotDock{ObjectId=(ulong)i},"WAIT","");Check(MemoryCount()<=2048,"bounded cache");
  WorkbenchRobotDiagnostics.Reset();OFBDebug.Rows.Clear();Registry.Data.Servos=null;Sims3.Gameplay.Queries.Objects=new object[]{dock};WorkbenchRobotDiagnostics.Snapshot(true);Check(Registry.Data.Servos==null,"snapshot never creates persistent servo list");Check(OFBDebug.Rows.Count==1&&OFBDebug.Rows[0].Contains("event=SNAPSHOT"),"snapshot includes pre-existing dock even without command");
  var sim=new Sims3.Gameplay.Actors.Sim{ObjectId=10,SimDescription=new Sims3.Gameplay.CAS.SimDescription{SimDescriptionId=55},CurrentInteraction=new object()};sim.SimDescription.CreatedSim=sim;Sims3.Gameplay.CAS.SimDescription.All[55]=sim.SimDescription;
  Registry.Data.Servos=new List<WorkbenchServoState>{new WorkbenchServoState{SimId=55,Committed=true,PoweredDown=true,BootPending=true,Power=44}};OFBDebug.Rows.Clear();WorkbenchRobotDiagnostics.Snapshot(true);
  Check(OFBDebug.Rows.Count==2&&OFBDebug.Rows[1].Contains("SERVO_DIAG")&&OFBDebug.Rows[1].Contains("down=True")&&OFBDebug.Rows[1].Contains("boot=True"),"Servo snapshot links identity, power and command state");
  Check(Registry.Data.Servos[0].Power==44&&Registry.Data.Servos[0].BootPending,"Servo observer never changes power or boot");
  OFBDebug.Enabled=false;int n=OFBDebug.Rows.Count;WorkbenchRobotDiagnostics.Event(dock,"OFF","");Check(OFBDebug.Rows.Count==n,"off stops export after prior enabled session");WorkbenchRobotDiagnostics.Reset();Check(MemoryCount()==0,"off reset releases cache");
  Console.WriteLine("PASS: "+Checks+" actual robot diagnostic checks; native/export boundaries simulated");
 }
}
