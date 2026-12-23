from pathlib import Path
import shutil
ROOT=Path(__file__).resolve().parents[1]
S=Path('D:/TS3_Modding_Build/OFB/servo_running_0_35_37')

def main():
 for name in ['verify_servo_water','verify_animation_cycles','freeze_servo_repair','package_servo_repair','install_servo_repair','finish_servo_repair']:
  old=ROOT/'tools'/(name+'_03536.py');new=ROOT/'tools'/(name+'_03537.py')
  if not new.exists():new.write_text(old.read_text(encoding='utf8').replace('03536','03537').replace('0_35_36','0_35_37').replace('0.35.36','0.35.37'),encoding='utf8')
 probe=ROOT/'tests/ServoWater03537Probe.cs'
 probe.write_text((ROOT/'tests/ServoWater03536Probe.cs').read_text(encoding='utf8').replace('0.35.36','0.35.37'),encoding='utf8')
 b=(ROOT/'tests/ServoRunning03536Boundary.cs').read_text(encoding='utf8')
 b=b.replace('public static void Sleep(uint ticks){','public static long TicksElapsed(){return Elanvr.OpenForBusiness.WaterNative.Tick;}public static void Sleep(uint ticks){Elanvr.OpenForBusiness.WaterNative.Tick++;')
 b=b.replace('public enum DriverRequestFlags{kRequestEmulateEdith}', 'public enum DriverRequestFlags{kRequestEmulateEdith,kRequestDoNotWaitForAnimation}public interface IEvent{} public delegate void SacsEventHandler(StateMachineClient sm,IEvent ev);')
 b=b.replace('public void FlushEventQueue(){}','private SacsEventHandler ExitHandler;private long ExitAt;public void AddOneShotStateEnteredEventHandler(string s,SacsEventHandler h){ExitHandler=h;}public void FlushEventQueue(){if(ExitHandler!=null&&!Elanvr.OpenForBusiness.WaterNative.NoExitSignal&&Elanvr.OpenForBusiness.WaterNative.Tick>=ExitAt){var h=ExitHandler;ExitHandler=null;h(this,null);}}')
 b=b.replace('Elanvr.OpenForBusiness.WaterNative.LastBlocking=y;','if(s=="Exit"&&Name!=null&&Name.StartsWith("ElanvrOFB035")&&y)throw new Exception("FAIL: blocking looping-overlay exit");if(s=="Exit")ExitAt=Elanvr.OpenForBusiness.WaterNative.Tick+3;Elanvr.OpenForBusiness.WaterNative.LastBlocking=y;')
 b=b.replace('public static bool LastBlocking,RouteOK=true,Puddle;', 'public static long Tick;public static bool NoExitSignal;public static bool LastBlocking,RouteOK=true,Puddle;')
 b=b.replace('public static void Servo(Sims3.Gameplay.Actors.Sim s,string e,string d){}','public static List<string> Events=new List<string>();public static void Servo(Sims3.Gameplay.Actors.Sim s,string e,string d){Events.Add(e);}')
 (ROOT/'tests/ServoRunning03537Boundary.cs').write_text(b,encoding='utf8')
 t=(ROOT/'tests/ServoRunning03536Tests.cs').read_text(encoding='utf8').replace('Bootstrap.Now=0;','Bootstrap.Now=0;WaterNative.Tick=0;WaterNative.NoExitSignal=false;WorkbenchRobotDiagnostics.Events.Clear();')
 extra=r'''static void BoundedExit(){
 Fresh();var owner=new InteractionInstance();Servo.CurrentInteraction=owner;var overlay=new WorkbenchServoRunOverlay(owner,Servo,delegate{return true;});Check(overlay.Start(true,true),"combined overlay starts");long start=WaterNative.Tick;Check(overlay.Finish()&&WaterNative.Tick-start==9,"exit waits three ticks for state and six for blend, never AnimationDone");Check(WorkbenchRobotDiagnostics.Events.Contains("AMOK_OVERLAY_EXIT_READY"),"exit acknowledgement traced");overlay.Dispose();
 Fresh();owner=new InteractionInstance();Servo.CurrentInteraction=owner;overlay=new WorkbenchServoRunOverlay(owner,Servo,delegate{return true;});Check(overlay.Start(true,false),"timeout scene starts");WaterNative.NoExitSignal=true;start=WaterNative.Tick;Check(overlay.Finish()&&WaterNative.Tick-start==75,"missing Exit signal cannot retain route indefinitely");Check(WorkbenchRobotDiagnostics.Events.Contains("AMOK_OVERLAY_EXIT_TIMEOUT"),"timeout traced");overlay.Dispose();Check(WaterNative.Drivers[0].Resets==1&&WaterNative.Drivers[0].Disposals==1,"timeout clears own driver exactly once");
 foreach(string reason in new string[]{"generation","owner","mode","cancel","valid"}){
 Fresh();owner=new InteractionInstance();Servo.CurrentInteraction=owner;bool valid=true;overlay=new WorkbenchServoRunOverlay(owner,Servo,delegate{return valid;});Check(overlay.Start(false,true),"interrupted scene starts");WaterNative.Hook=delegate(string phase){if(phase!="sleep")return;if(reason=="generation")Bootstrap.Generation++;if(reason=="owner")Servo.CurrentInteraction=new InteractionInstance();if(reason=="mode")GameStates.IsLiveState=false;if(reason=="cancel")Servo.Cancelled=true;if(reason=="valid")valid=false;};Check(!overlay.Finish()&&WaterNative.Tick==1,"exit aborts promptly after "+reason);WaterNative.Hook=delegate(string phase){throw new Exception("FAIL: cleanup yielded");};overlay.Dispose();Check(WaterNative.Drivers[0].Resets==1&&WaterNative.Drivers[0].Disposals==1,"interrupted layer disposed once");
 }
 Fresh();var fault=Queue();Servo.CurrentInteraction=fault;Servo.LotCurrent.Objects.Add(new Sims3.Gameplay.Abstracts.GameObject());foreach(int n in new int[]{99,99,0,0,0,0})WaterNative.Draws.Enqueue(n);WaterNative.Hook=delegate(string phase){if(phase=="Exit")Check(WorkbenchRobotDiagnostics.Events.Contains("AMOK_ROUTE_RETURN"),"route return recorded before entering exit");};Check(fault.Execute()&&State.Broken,"real fault episode proceeds beyond overlay exit");Check(WorkbenchRobotDiagnostics.Events.IndexOf("AMOK_ROUTE_RETURN")<WorkbenchRobotDiagnostics.Events.IndexOf("AMOK_ROUTE_END"),"route and overlay waits are independently observable");
 }
 '''
 t=t.replace('static void Main(){try{',extra+'static void Main(){try{BoundedExit();')
 (ROOT/'tests/ServoRunning03537Tests.cs').write_text(t,encoding='utf8')
 water=S/'water';water.mkdir(exist_ok=True)
 old=Path('D:/TS3_Modding_Build/OFB/servo_running_0_35_36/water')
 for name in ['assets_manifest.json','original_electrocution.json']:
  shutil.copy2(old/name,water/name)
 shutil.copytree(old/'assets',water/'assets',dirs_exist_ok=True)
 print('Versioned runtime tests and independent regression tooling prepared')
if __name__=='__main__':main()
