using System;using Elanvr.OpenForBusiness;using Sims3.Gameplay.Objects.ElanvrBusiness;using Sims3.SimIFace;
class SceneOwnerTests{static int Checks;static void Check(bool b,string m){Checks++;if(!b)throw new Exception("FAIL: "+m);}static void Main(){
 Simulator.CurrentTask=999;var dock=new WorkbenchRobotDock();Check(WorkbenchRobots.EnsureBody(dock)&&dock.Robot!=null,"helper creates model");Check(RobotNative.Created==1&&RobotNative.Acquires==0&&dock.Robot.Hidden==HiddenFlags.Everything,"helper never binds or reveals moving scene");
 Check(WorkbenchRobots.EnsureBody(dock)&&RobotNative.Created==1&&RobotNative.Acquires==0,"repeat helper call does not duplicate model or acquire scene");
 Simulator.CurrentTask=dock.Robot.ObjectId;Check(WorkbenchRobots.EnsureBody(dock)&&RobotNative.Acquires==1&&dock.Robot.Hidden==HiddenFlags.Nothing,"body task initializes and reveals original graph");
 Check(WorkbenchRobots.EnsureBody(dock)&&RobotNative.Acquires==1,"body scene acquired once");WorkbenchRobots.Stop();Check(RobotNative.Drivers[0].Disposals==1,"owned scene released once");
 Console.WriteLine("PASS: "+Checks+" actual scene ownership checks; native factory/SACS boundaries simulated");}}
