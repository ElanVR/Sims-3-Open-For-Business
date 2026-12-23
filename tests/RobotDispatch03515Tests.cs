using System;using Elanvr.OpenForBusiness;using Sims3.Gameplay.Objects.ElanvrBusiness;using Sims3.Gameplay.Objects.Gardening;using Sims3.Gameplay.Core;using Sims3.SimIFace;
class DispatchTests{static int Checks;static void Check(bool b,string m){Checks++;if(!b)throw new Exception("FAIL: "+m);}static void Main(){
 Bootstrap.Ready=true;ModRemoval.InProgress=false;GameStates.IsLiveState=true;var dock=new WorkbenchRobotDock{RecipeId=14,LotCurrent=new Lot()};WorkbenchRobots.EnsureBody(dock);WorkbenchRobotWorker.Bind(dock);var plant=new Plant{LotCurrent=dock.LotCurrent};dock.LotCurrent.Objects.Add(plant);RobotWorkNative.AutoPump=false;
 Check(WorkbenchRobotWorker.Request(dock,true)&&Bootstrap.Tasks.Count==1,"request reserves one prepare task");Bootstrap.Tasks.Dequeue()();Check(RobotWorkNative.Routes==0&&plant.WaterLevel==0&&dock.RobotBusy,"helper prepares but cannot execute work");
 Simulator.CurrentTask=0;WorkbenchRobotWorker.BodyTick(dock.Robot);Check(RobotWorkNative.Routes==0&&plant.WaterLevel==0,"foreign task cannot animate/route the body");
 Simulator.CurrentTask=dock.Robot.ObjectId;WorkbenchRobotWorker.BodyTick(dock.Robot);Check(RobotWorkNative.Routes==1&&plant.WaterLevel==100&&!dock.RobotBusy,"own body task executes reserved production job");
 WorkbenchRobotWorker.BodyTick(dock.Robot);Check(RobotWorkNative.Routes==1,"same prepared request executes once");
 WorkbenchRobotWorker.Request(dock,true);Bootstrap.Tasks.Dequeue()();WorkbenchRobotWorker.Release(dock);WorkbenchRobotWorker.BodyTick(dock.Robot);Check(!dock.RobotBusy&&RobotWorkNative.Routes==1,"released work never starts on later body tick");
 Console.WriteLine("PASS: "+Checks+" actual worker dispatch checks; native scheduler/route/animation boundaries simulated");}}
