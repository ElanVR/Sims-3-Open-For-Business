using System;using Elanvr.OpenForBusiness;using Sims3.Gameplay.Abstracts;using Sims3.Gameplay.Objects.ElanvrBusiness;using Sims3.SimIFace;
class RobotVisual03519Tests{
 static int Checks;static void Check(bool v,string s){Checks++;if(!v)throw new Exception("FAIL: "+s);}
 static bool Ready(WorkbenchRobotDock d){if(!WorkbenchRobots.EnsureBody(d))return false;var previous=Simulator.CurrentTask;Simulator.CurrentTask=d.Robot.ObjectId;try{return WorkbenchRobots.EnsureBody(d);}finally{Simulator.CurrentTask=previous;}}
 static WorkbenchRobotDock Seed(int recipe){WorkbenchRobots.Stop();Bootstrap.Generation++;Bootstrap.Ready=true;ModRemoval.InProgress=false;Bootstrap.Errors.Clear();RobotNative.FactoryHook=RobotNative.AcquireHook=null;RobotNative.RequestHook=null;RobotNative.Drivers.Clear();RobotNative.Created=0;RobotNative.Acquires=0;RobotNative.EmitEvent=true;VisualNative.FactoryHook=VisualNative.RigHook=null;VisualNative.AttachOK=VisualNative.RigOK=true;VisualNative.FailAcquire=VisualNative.WrongType=false;VisualNative.Created.Clear();VisualNative.Attachments=0;return new WorkbenchRobotDock{RecipeId=recipe};}
 static void Restored(WorkbenchRobotDock d){Check(d.Robot.Hidden==HiddenFlags.Nothing,"original mover visible after release");ulong rig=d.RecipeId==16?12592106132765383862UL:16650866307438779612UL;Check(VisualNative.Rigs[d.Robot.ObjectId].Instance==rig,"original rig restored after release");foreach(var v in VisualNative.Created)Check(v.HasBeenDestroyed,"visual helpers destroyed, no orphan");}
 static void Main(){try{Run();Console.WriteLine("PASS: "+Checks+" split presentation/controller checks; native interfaces simulated");}catch(Exception e){Console.Error.WriteLine(e);Environment.ExitCode=1;}}
 static void Run(){AppDomain.CurrentDomain.SetData("Slots",new FakeSlots());
  foreach(int recipe in new[]{16,17}){
   var d=Seed(recipe);Check(Ready(d),"flyer prepared on own task");var actor=WorkbenchRobots.AnimationActor(d);var prop=actor as BusinessAnimationProp;
   Check(prop!=null&&actor!=d.Robot&&actor.Parent==d.Robot,"original visual is an independent attached object");
   Check(VisualNative.Rigs[d.Robot.ObjectId].Instance==(recipe==16?17870995277931664102UL:8342486597516899526UL),"matching native Walk skeleton belongs to mover");
   Check(VisualNative.Init!=null&&!VisualNative.Init.AddToObjectManager,"technical visual not registered as gameplay object");
   Check(RobotNative.Drivers[0].Owner==d.Robot&&RobotNative.Drivers[0].BoundActor==actor,"original SACS actor is child, owner task is mover");
   Check(d.Robot.Hidden==HiddenFlags.Model&&actor.Hidden==HiddenFlags.Nothing&&actor.ParentVisibilityResets>0,"only mover mesh hidden, child parent visibility reset");
   Check(WorkbenchRobots.Packaged(d),"visual bone attachment does not occupy dock containment slot");
   Check(Ready(d)&&VisualNative.Created.Count==1&&RobotNative.Acquires==1,"no duplicate visual or scene on repeated ticks");
   Check(WorkbenchRobots.Reframe(d,"PowerOn",Slot.ContainmentSlot_0,false),"power phase");
   Check(d.Robot.Parent==null&&actor.Parent==d.Robot&&d.Robot.Hidden==HiddenFlags.Model&&actor.Hidden==HiddenFlags.Nothing,"reframe moves only native parent");
   Check(WorkbenchRobots.Reframe(d,"Undock",Slot.RoutingSlot_0,false)&&WorkbenchRobots.Reframe(d,"On",Slot.RoutingSlot_0,true),"original takeoff phase ordering retained");
   Check(WorkbenchRobots.Phase(d,"LoopWalk",false)&&RobotNative.Drivers[0].BoundActor==actor,"travel clips remain on visual");
   WorkbenchRobots.Visibility(d,HiddenFlags.Model);Check(actor.Hidden==HiddenFlags.Model&&d.Robot.Hidden==HiddenFlags.Model,"docking visibility addresses child");
   WorkbenchRobots.Visibility(d,HiddenFlags.Nothing);Check(actor.Hidden==HiddenFlags.Nothing&&d.Robot.Hidden==HiddenFlags.Model,"docking never reveals mover");
   WorkbenchRobots.Suspend(d);Restored(d);Check(WorkbenchRobots.AnimationActor(d)==null,"released actor not exposed for food attachment");
   d.InInventory=true;Check(WorkbenchRobots.EnsureBody(d)&&VisualNative.Created.Count==1,"inventory does not instantiate presentation");
   d.InInventory=false;Check(Ready(d)&&VisualNative.Created.Count==2,"unpacking recreates exactly one visual");WorkbenchRobots.Stop();Restored(d);
  }
  foreach(int recipe in new[]{14,15}){var d=Seed(recipe);Check(Ready(d),"rover remains valid");Check(VisualNative.Created.Count==0&&VisualNative.Attachments==0&&WorkbenchRobots.AnimationActor(d)==d.Robot,"rover uses original body without presentation split");WorkbenchRobots.Stop();}
  var target=Seed(16);VisualNative.AttachOK=false;Check(!Ready(target),"failed native attachment rejects scene");Restored(target);VisualNative.AttachOK=true;Check(Ready(target),"retry succeeds without stale owner");WorkbenchRobots.Stop();Restored(target);
  target=Seed(17);VisualNative.FailAcquire=true;Check(!Ready(target),"failed graph acquisition");Restored(target);VisualNative.FailAcquire=false;Check(Ready(target),"graph retry clean");WorkbenchRobots.Stop();Restored(target);
  target=Seed(17);VisualNative.WrongType=true;Check(!Ready(target),"wrong native factory script rejected");Restored(target);
  target=Seed(16);VisualNative.FactoryHook=delegate{WorkbenchRobots.Stop();};Check(!Ready(target),"cancel while factory yields");Restored(target);
  target=Seed(17);VisualNative.FactoryHook=delegate{Bootstrap.Generation++;};Check(!Ready(target),"world changes while factory yields");Restored(target);
  target=Seed(16);VisualNative.RigHook=delegate{Bootstrap.Generation++;};Check(!Ready(target)&&VisualNative.Created.Count==0,"world changes while mover rig switches: no visual factory");VisualNative.RigHook=null;Restored(target);
  target=Seed(17);VisualNative.RigHook=delegate{WorkbenchRobots.Stop();};Check(!Ready(target)&&VisualNative.Created.Count==0,"stop while mover rig switches: no visual factory");VisualNative.RigHook=null;Restored(target);
  target=Seed(16);Check(Ready(target),"event fallback fixture");var visual=WorkbenchRobots.AnimationActor(target);RobotNative.EmitEvent=false;Check(WorkbenchRobots.Reframe(target,"PowerOn",Slot.ContainmentSlot_0,false),"missing native event completes");Check(visual.Hidden==HiddenFlags.Nothing&&target.Robot.Hidden==HiddenFlags.Model,"fallback reveals only original model");WorkbenchRobots.Stop();Restored(target);
  target=Seed(17);Check(Ready(target),"destroyed child fixture");visual=WorkbenchRobots.AnimationActor(target);visual.Destroy();Check(!Ready(target),"missing visual invalidates ready lease");Check(Ready(target)&&VisualNative.Created.Count==2,"visual loss recovers next tick");WorkbenchRobots.Stop();Restored(target);
  target=Seed(16);Check(Ready(target),"pending phase cancellation fixture");RobotNative.RequestHook=delegate(string phase){if(phase=="PowerOn")WorkbenchRobots.Stop();};Check(!WorkbenchRobots.Reframe(target,"PowerOn",Slot.ContainmentSlot_0,false),"phase cancelled while native request yields");Check(Bootstrap.Errors.Count==0,"scene not disposed while request pending");Restored(target);
 }
}
