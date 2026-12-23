namespace Elanvr.OpenForBusiness
{
    public static class WorkbenchServoCommand
    {
        public static readonly System.Collections.Generic.Dictionary<Sim,object> Leases=new System.Collections.Generic.Dictionary<Sim,object>();
        public static bool TakeExternalPose(Sim sim,object token,InteractionInstance owner)
        {if(Leases.ContainsKey(sim))return false;Leases.Add(sim,token);return true;}
        public static void GiveBackExternalPose(Sim sim,object owner)
        {object token;if(Leases.TryGetValue(sim,out token)&&token==owner)Leases.Remove(sim);}
    }
}
public static class SecondaryNative
{
    public static string RequestedActor;
    public static bool ThrowForget,InCleanup;
}
class SecondarySceneTests
{
    static int checks;
    static void Check(bool value,string label){checks++;if(!value)throw new System.Exception("FAIL: "+label);}
    static Sim actor,servo;
    static InteractionInstance owner;
    static bool valid;
    static WorkbenchSecondaryScene Make(string kind,bool paired)
    {
        Native.Reset();WorkbenchServoCommand.Leases.Clear();valid=true;
        owner=new InteractionInstance();actor=new Sim{CurrentInteraction=owner};servo=new Sim();
        SecondaryNative.RequestedActor="unrequested";
        SecondaryNative.ThrowForget=false;
        return new WorkbenchSecondaryScene(owner,actor,paired?servo:null,kind,delegate{return valid;});
    }
    static void Dispose(WorkbenchSecondaryScene scene){SecondaryNative.InCleanup=true;try{scene.Dispose();}finally{SecondaryNative.InCleanup=false;}}
    static void Cleared(StateMachineClient driver)
    {
        Check(!actor.HasBeenDestroyed&&!servo.HasBeenDestroyed,"both original Sims retained");
        Check(WorkbenchServoCommand.Leases.Count==0,"external pose reservation released");
        foreach(var prop in Native.Props)Check(prop.HasBeenDestroyed&&prop.Parent==null,"own tool removed");
        if(driver!=null)Check(driver.Resets==1&&driver.Disposals==1,"one reset and disposal");
    }
    static void Main()
    {
        foreach(string kind in new[]{"Watcha","Watchc","ServoFault","ServoRepair"}){
            var scene=Make(kind,kind=="ServoRepair");Check(scene.Start(),kind+" started");var driver=Native.Driver;
            Check(driver.Name=="ElanvrOFB0352"+kind,"private graph");Check(!driver.UseActorBridgeOrigins,"isolated origins");
            Check(driver.Actors["x"]==actor,"original actor bound");
            string phase=kind=="ServoFault"?"Flail":kind.StartsWith("Watch")?"Clap":"Loop";
            Check(scene.Phase(phase)&&scene.Phase(phase)&&scene.Phase(phase),"repeat finite phase");
            Check(Native.States[0]==phase&&Native.States[1]==phase+"2"&&Native.States[2]==phase,"finite aliases alternate");
            Check(SecondaryNative.RequestedActor==null,"request advances paired actors globally");
            if(kind=="ServoRepair"){
                Check(driver.Actors["y"]==servo,"original Servo bound");Check(WorkbenchServoCommand.Leases.ContainsKey(servo),"Servo waiting pose reserved");
                driver.Emit(101);Check(actor.GetContainedObject(Sim.ContainmentSlots.RightHand)==Native.Props[0],"tool in original right hand");
                Check(Native.Props[0].Hidden==HiddenFlags.Nothing,"event reveals tool");
                driver.Emit(102);Check(Native.Props[0].Parent==null&&Native.Props[0].Hidden==HiddenFlags.Everything,"tool hidden and released on event");
            }
            Check(scene.Finish()&&scene.Finish(),"explicit finish runs once before cleanup");Dispose(scene);Dispose(scene);Cleared(driver);
            Check(Native.States.FindAll(delegate(string state){return state=="Exit";}).Count==1,"paired driver exits exactly once");
        }
        {
            var scene=Make("ServoRepair",true);actor.Slots[Sim.ContainmentSlots.RightHand]=new Sims3.Gameplay.Abstracts.GameObject();
            Check(!scene.Start(),"occupied hand rejected");Dispose(scene);Cleared(null);
        }
        {
            var scene=Make("ServoRepair",true);WorkbenchServoCommand.Leases[servo]=new object();
            Check(!scene.Start(),"other scene reservation retained");Dispose(scene);Check(WorkbenchServoCommand.Leases.Count==1,"foreign reservation survives");
        }
        {
            var scene=Make("ServoRepair",true);Native.FactoryNull=true;
            Check(!scene.Start(),"missing tool factory rejected");Dispose(scene);Cleared(null);
        }
        {
            var scene=Make("ServoRepair",true);Native.AddHook=delegate{throw new System.Exception("native add failure");};
            try{scene.Start();Check(false,"add failure propagated");}catch(System.Exception ex){Check(ex.Message=="native add failure","expected native fault");}
            Dispose(scene);Cleared(null);
        }
        {
            var scene=Make("ServoRepair",true);Native.AcquireHook=delegate{Bootstrap.Generation++;};
            Check(!scene.Start(),"world change while acquiring rejected");var driver=Native.Driver;Dispose(scene);Cleared(driver);
        }
        {
            var scene=Make("ServoRepair",true);Check(scene.Start(),"cancellable scene started");var driver=Native.Driver;
            Native.PhaseHook=delegate{actor.Exit=true;};Check(!scene.Phase("Loop"),"cancellation during native request rejected");Dispose(scene);Cleared(driver);
        }
        {
            var scene=Make("ServoRepair",true);Check(scene.Start(),"context scene started");var driver=Native.Driver;
            valid=false;Check(!scene.Phase("Stop"),"ownership invalidation prevents more animation");Dispose(scene);Cleared(driver);
        }
        {
            var scene=Make("ServoFault",false);Check(scene.Start(),"self fault scene started");var driver=Native.Driver;
            actor.CurrentInteraction=new InteractionInstance();Check(!scene.Phase("Break"),"new order prevents stale pose");Dispose(scene);Cleared(driver);
        }
        {
            var scene=Make("ServoRepair",true);Check(scene.Start(),"native failure scene started");var driver=Native.Driver;
            actor.BridgeOrigin=new Bridge();SecondaryNative.ThrowForget=true;
            try{Dispose(scene);Check(false,"native cleanup failure propagated");}
            catch(System.Exception ex){Check(ex.Message=="native bridge failure","expected native cleanup error");}
            Cleared(driver);
        }
        System.Console.WriteLine(checks+" secondary scene checks passed");
    }
}
