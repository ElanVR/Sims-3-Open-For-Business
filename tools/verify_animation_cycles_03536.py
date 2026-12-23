"""Run production animation controllers with independent, delayed native body events."""
from pathlib import Path
import sys,subprocess,json,hashlib,shutil
ROOT=Path(__file__).resolve().parents[1];sys.path[:0]=[str(ROOT/'tools'),str(ROOT)]
S=Path('D:/TS3_Modding_Build/OFB/servo_running_0_35_36')
def sha(p):return hashlib.sha256(p.read_bytes()).hexdigest()
def main():
 prefix=(ROOT/'tests/OriginalToyScene0351Tests.cs').read_text().split('class OriginalToySceneTests')[0]
 prefix='using Sims3.Gameplay;\n'+prefix
 prefix=prefix.replace('public enum ExitReason { Default }','public enum ExitReason { Default=15,UserCanceled=1,Canceled=13,RouteFailed=2,CanceledByScript=4,CancelledByPosture=8 }').replace('public bool Exit;', 'public bool Exit,Fatal,ScriptExit;').replace('return Exit;','return Exit&&(reason&ExitReason.UserCanceled)!=0||Fatal&&(reason&ExitReason.RouteFailed)!=0||ScriptExit&&(reason&ExitReason.CanceledByScript)!=0;')
 prefix=prefix.replace('public enum ProductVersion','public enum AnimationPriority{kAPDefault=-1,kAPNormal=10000,kAPNormalPlus=15000} public enum ProductVersion')
 prefix=prefix.replace('public static StateMachineClient Acquire(Sim actor,string name)', 'public static StateMachineClient Acquire(Sim actor,string name){return Acquire(actor,name,AnimationPriority.kAPDefault);} public AnimationPriority DefaultPriority;public static StateMachineClient Acquire(Sim actor,string name,AnimationPriority priority)')
 prefix=prefix.replace('Name=name};return Native.Driver;', 'Name=name,DefaultPriority=priority==AnimationPriority.kAPDefault?AnimationPriority.kAPNormal:priority};return Native.Driver;')
 prefix=prefix.replace('Native.States.Add(state);','if(SecondaryNative.InCleanup)throw new Exception("FAIL: yielding cleanup");SecondaryNative.RequestedActor=actor;Native.States.Add(state);if(!wait)CycleNative.Begin(this,state);')
 prefix=prefix.replace('public void Emit(uint id){handlers[id](this,null);}','public void Emit(uint id){if(handlers.ContainsKey(id))handlers[id](this,null);} public int HandlerCount{get{return handlers.Count;}} public void RemoveAllEventHandlers(){handlers.Clear();}')
 prefix=prefix.replace('public class InteractionInstance {}','public class InteractionInstance { public StateMachineClient mCurrentStateMachine; public void AcquireStateMachine(string n,AnimationPriority p){mCurrentStateMachine=StateMachineClient.Acquire(null,n,p);} }')
 prefix=prefix.replace('public static bool Ready=true;','public static bool Ready=true;public static void Trace(string s){}')
 prefix=prefix.replace('public bool Child;','public bool Child;public ulong SimDescriptionId;')
 prefix=prefix.replace('public bool HasBeenDestroyed,','public ulong ObjectId; public bool HasBeenDestroyed,')
 prefix=prefix.replace('Driver=null;FactoryNull','CycleNative.Reset();Driver=null;FactoryNull')
 prefix=prefix.replace('public static bool Idle(Sim actor,int generation){return true;}','public static bool Idle(Sim actor,int generation){if(SecondaryNative.InCleanup)throw new Exception("FAIL: yielding cleanup");return true;}')
 prefix=prefix.replace('IsOnStateMachine(StateMachineClient driver){return true;}','IsOnStateMachine(StateMachineClient driver){if(SecondaryNative.ThrowForget)throw new Exception("native bridge failure");return true;}')
 test=(ROOT/'tests/SecondaryScene0352Tests.cs').read_text().replace('static void Main()','static void Existing()')
 test=test.replace('Check(driver.Name==', 'Check(driver.DefaultPriority==(kind=="ServoRepair"||kind=="ServoFault"?AnimationPriority.kAPNormalPlus:AnimationPriority.kAPNormal),"correct private body priority");Check(driver.Name==')
 test=test.replace('public static readonly System.Collections.Generic.Dictionary<Sim,object> Leases=', 'public static Sim Retained;public static bool Released,Committed;public static readonly System.Collections.Generic.Dictionary<Sim,object> Leases=')
 test=test.replace('public static bool TakeExternalPose(Sim sim,object token,InteractionInstance owner)', 'public static bool TakeExternalPose(Sim sim,object token,InteractionInstance owner,bool retain){bool ok=TakeExternalPose(sim,token,owner);if(ok){Retained=sim;Released=!retain;Committed=false;}return ok;}public static bool ReleaseExternalPose(Sim sim,object token){if(!Leases.ContainsKey(sim)||Leases[sim]!=token)return false;Released=true;return true;}public static bool CompleteRepair(Sim sim,object token){if(!Leases.ContainsKey(sim)||Leases[sim]!=token)return false;Committed=true;return true;}public static bool TakeExternalPose(Sim sim,object token,InteractionInstance owner)')
 prefix=prefix.replace('if(SecondaryNative.InCleanup)throw new Exception("FAIL: yielding cleanup");return true;', 'if(SecondaryNative.InCleanup)throw new Exception("FAIL: yielding cleanup");if(WorkbenchServoCommand.ReturnRequested&&CycleNative.Tick>=WorkbenchServoCommand.ReturnAt)WorkbenchServoCommand.LateIdles++;if(WorkbenchServoCommand.Retained==actor&&WorkbenchServoCommand.Leases.ContainsKey(actor))throw new Exception("FAIL: broken Servo explicitly sent to idle");return true;')
 test=test.replace('{if(Leases.ContainsKey(sim))return false;Leases.Add(sim,token);return true;}', '{if(Leases.ContainsKey(sim))return false;Leases.Add(sim,token);if(sim.CurrentInteraction!=owner)Retained=sim;return true;}')
 test=test.replace('public static Sim Retained;', 'public static int LateIdles;public static bool ReturnRequested;public static long ReturnAt;public static bool RequestBrokenPoseReturn(Sim s,object o){if(!Leases.ContainsKey(s)||Leases[s]!=o)return false;ReturnRequested=true;ReturnAt=CycleNative.Tick+5;return true;}public static bool BrokenPoseReturned(Sim s,object o){return ReturnRequested&&CycleNative.Tick>=ReturnAt&&Leases.ContainsKey(s)&&Leases[s]==o;}public static Sim Retained;')
 # Keep all 94 historical lifecycle assertions and extend the same fixture.
 extra=r'''static void Main(){try{Execute();}catch(Exception ex){Console.WriteLine(ex);Environment.Exit(1);}} static void Execute(){Existing();
 var scene=Make("ServoRepair",true);Check(scene.Start(),"paired wait start");long t=Simulator.TicksElapsed();Check(scene.Phase("Loop"),"paired body completion");Check(Simulator.TicksElapsed()-t==4,"wait for both bodies, not prop or first body");
 for(int n=0;n<100;n++)Check(scene.Phase("Loop"),"long sequence completes");Check(Native.Driver.HandlerCount==4,"bounded persistent handlers");Dispose(scene);
 scene=Make("ServoFault",false);Check(scene.Start(),"fault start");t=Simulator.TicksElapsed();Check(scene.Phase("Spin"),"full fault phase");Check(Simulator.TicksElapsed()-t==2,"fault waits for body");Dispose(scene);
 scene=Make("ServoRepair",true);Check(scene.Start(),"mode start");CycleNative.OnTick=delegate{GameStates.IsLiveState=false;};Check(!scene.Phase("Loop"),"mode change interrupts wait");Dispose(scene);GameStates.IsLiveState=true;
 Native.Reset();owner=new InteractionInstance();actor=new Sim{CurrentInteraction=owner};var station=new OFBWorkbench{Worker=actor};var craft=new WorkbenchAnimation(owner,actor,station);craft.Start(false);Check(Native.Driver.DefaultPriority==AnimationPriority.kAPNormalPlus,"workbench inherits NormalPlus");t=Simulator.TicksElapsed();Check(craft.Phase("Loop"),"workbench completes");Check(Simulator.TicksElapsed()-t==2,"workbench waits body");Check(SecondaryNative.RequestedActor=="x","workbench local actor");craft.Dispose();Check(owner.mCurrentStateMachine==null,"craft owner driver cleared");
 Native.Reset();owner=new InteractionInstance();actor=new Sim{CurrentInteraction=owner};station=new OFBWorkbench{Worker=actor};craft=new WorkbenchAnimation(owner,actor,station);craft.Start(false);CycleNative.OnTick=delegate{actor.CurrentInteraction=new InteractionInstance();};Check(!craft.Phase("Loop"),"craft owner change interrupts wait");craft.Dispose();
 scene=Make("ServoRepair",true);Check(scene.Start(),"retained repair scene starts");Check(!WorkbenchServoCommand.Released,"broken pose retained throughout setup");Check(!scene.CompleteRepair(),"cannot commit before full scene exit");Check(scene.Phase("Start")&&WorkbenchServoCommand.Released,"retire held pose only after replacement start completes");Check(scene.Phase("Stop")&&scene.Finish()&&scene.CompleteRepair()&&WorkbenchServoCommand.Committed,"full repair marks wait completion without Servo idle");Dispose(scene);
  scene=Make("ServoRepair",true);Check(scene.Start()&&scene.Phase("Start")&&scene.Phase("Loop"),"working scene before cancel");actor.Exit=true;t=Simulator.TicksElapsed();Check(scene.CancelRepair(),"user cancellation runs original exit");Check(Native.States.Contains("Cancel")&&!Native.States.Contains("Stop"),"cancel exit never uses successful Servo wake");Check(actor.Exit,"user cancellation flag preserved");Check(WorkbenchServoCommand.LateIdles==0,"no redundant idle before releasing finished mechanic");Check(WorkbenchServoCommand.BrokenPoseReturned(servo,scene)&&Simulator.TicksElapsed()-t==10,"pose handback overlaps exit instead of blocking after mechanic ends");Check(!scene.CompleteRepair(),"cancel exit cannot grant successful repair");Dispose(scene);
 scene=Make("ServoRepair",true);Check(scene.Start()&&scene.Phase("Start"),"severe-exit scene");actor.Exit=actor.Fatal=true;Check(!scene.CancelRepair()&&!Native.States.Contains("Cancel"),"severe exits still block animation");Dispose(scene);
  scene=Make("ServoRepair",true);Check(scene.Start()&&scene.Phase("Start"),"script-exit scene");actor.ScriptExit=actor.Exit=true;Check(!scene.CancelRepair()&&!Native.States.Contains("Cancel"),"script cancellation cannot be masked as a user click");Dispose(scene);
  Console.WriteLine(checks+" animation completion/lifecycle checks passed");
 }'''
 test=test.replace('static void Existing()',extra+' static void Existing()')
 boundary=prefix+test+r'''
namespace Sims3.Gameplay {public static class GameStates{public static bool IsLiveState=true;}}
namespace Sims3.SimIFace {public static class Simulator {public static long TicksElapsed(){return CycleNative.Tick;} public static void Sleep(uint n){CycleNative.Advance();}}}
namespace Sims3.Gameplay.Objects.ElanvrBusiness {public class OFBWorkbench:Sims3.Gameplay.Abstracts.GameObject{public Sim Worker;public string Graph="ElanvrOFBWorkbenchToys";}}
namespace Elanvr.OpenForBusiness {public sealed class WorkbenchSceneProps:IDisposable {public bool Failed;public WorkbenchSceneProps(Sim a,OFBWorkbench s){}public void Prepare(StateMachineClient d,bool r){}public void Next(){}public void RefreshMaterial(){}public void Complete(){}public void Dispose(){}}}
public static class CycleNative {
 public static long Tick;static StateMachineClient pending;static string state;static long started;public static Action OnTick;
 public static uint End(string p,int role){if(p.EndsWith("2"))p=p.Substring(0,p.Length-1);uint h=17;foreach(char c in p)h=unchecked(31*h+c);return 50000+(h%997)*2+(uint)role;}
 public static void Reset(){Tick=0;pending=null;OnTick=null;GameStates.IsLiveState=true;WorkbenchServoCommand.ReturnRequested=false;WorkbenchServoCommand.LateIdles=0;}
 public static void Begin(StateMachineClient d,string s){pending=d;state=s;started=Tick;}
 public static void Advance(){Tick++;if(OnTick!=null)OnTick();if(pending==null)return;long elapsed=Tick-started;if(elapsed==1)pending.Emit(101);if(elapsed==(state=="Cancel"?10:2))pending.Emit(End(state,0));if(elapsed==4)pending.Emit(End(state=="Cancel"?"Loop":state,1));}
}
'''
 out=S/'cycles';out.mkdir(exist_ok=True);generated=out/'Boundary.cs';generated.write_text(boundary)
 paths=[ROOT/'modules/services/crafting/WorkbenchSecondaryScene.cs',ROOT/'modules/services/crafting/WorkbenchAnimation.cs']
 def run(files,name):
  exe=out/(name+'.exe');r=subprocess.run(['C:/Windows/Microsoft.NET/Framework/v3.5/csc.exe','/nologo','/out:'+str(exe),*map(str,files),str(generated)],text=True,capture_output=True);assert r.returncode==0,r.stdout+r.stderr
  return subprocess.run([str(exe)],text=True,capture_output=True,timeout=25)
 r=run(paths,'Controllers');assert r.returncode==0,r.stdout+r.stderr;print(r.stdout.strip());negative=[]
 for name,idx,old,new in [('cancel_grants_success',0,'&&finished&&!draining&&Live&&','&&finished&&Live&&'),('skip_cancel_animation',0,'!WaitMotion("Cancel")','false'),('drop_retained_pose',0,'owner,true)','owner,false)'),('missing_pose_retirement',0,'phase=="Start"&&','phase=="Never"&&'),('premature_repair_commit',0,'&&finished&&!draining&&Live&&','&&!draining&&Live&&'),('normal_priority',0,'?AnimationPriority.kAPNormalPlus:', '?AnimationPriority.kAPNormal:'),('early_first_body',0,'kind=="ServoRepair"?3:1','1'),('no_body_wait',0,'completionMask!=expected&&','false&&'),('wrong_actor',0,'RequestState(false,null,state','RequestState(false,"x",state'),('craft_no_wait',1,'Completion==0&&','false&&'),('lost_craft_owner',1,'Actor.CurrentInteraction==Owner&&','')]:
  raw=paths[idx].read_text();assert raw.count(old)==1,name;p=out/(name+'.cs');p.write_text(raw.replace(old,new));bad=run([p if i==idx else path for i,path in enumerate(paths)],name);assert bad.returncode!=0 and 'FAIL:'in bad.stdout+bad.stderr,(name,bad.stdout,bad.stderr);negative.append(name)
 baseline=Path('D:/TS3_Modding_Build/OFB/servo_cancel_0_35_34/checkpoint/sources/modules/services/crafting/WorkbenchSecondaryScene.cs');bad=run([baseline,paths[1]],'Exact034');assert bad.returncode!=0 and ('overlaps exit'in bad.stdout+bad.stderr or 'redundant idle'in bad.stdout+bad.stderr);print('Exact 034 reproduces serial handback delay')
 report=dict(status='PASS',result=r.stdout.strip(),negative_controls=negative,native_game_executed=False,sources={str(p.relative_to(ROOT)):sha(p)for p in [*paths,Path(__file__)]})
 (out/'report.json').write_text(json.dumps(report,indent=2)+'\n')
if __name__=='__main__':main()
