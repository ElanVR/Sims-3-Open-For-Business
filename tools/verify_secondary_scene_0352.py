"""Execute the production paired scene against simulated native failures."""
import hashlib
import json
from pathlib import Path
import subprocess

ROOT=Path(__file__).resolve().parents[1]
OUT=Path('D:/TS3_Modding_Build/OFB/workbenches_0_35_0/tests/secondary_scene_0352')

def main():
    OUT.mkdir(exist_ok=True)
    boundary=ROOT/'tests/OriginalToyScene0351Tests.cs'
    test=ROOT/'tests/SecondaryScene0352Tests.cs'
    source=ROOT/'modules/services/crafting/WorkbenchSecondaryScene.cs'
    prefix=boundary.read_text(encoding='utf8').split('class OriginalToySceneTests')[0]
    prefix=prefix.replace('Native.States.Add(state);','if(SecondaryNative.InCleanup)throw new System.Exception("FAIL: yielding request from cleanup");SecondaryNative.RequestedActor=actor;Native.States.Add(state);')
    prefix=prefix.replace('IsOnStateMachine(StateMachineClient driver){return true;}',
        'IsOnStateMachine(StateMachineClient driver){if(SecondaryNative.ThrowForget)throw new System.Exception("native bridge failure");return true;}')
    prefix=prefix.replace('public static bool Idle(Sim actor,int generation){return true;}', 'public static bool Idle(Sim actor,int generation){if(SecondaryNative.InCleanup)throw new System.Exception("FAIL: yielding idle from cleanup");return true;}')
    generated=OUT/'Boundary.cs';generated.write_text(prefix+test.read_text(encoding='utf8'),encoding='utf8')
    csc='C:/Windows/Microsoft.NET/Framework/v3.5/csc.exe'
    def run(path,name):
        exe=OUT/(name+'.exe')
        r=subprocess.run([csc,'/nologo','/out:'+str(exe),str(path),str(generated)],capture_output=True,text=True)
        assert r.returncode==0,r.stdout+r.stderr
        return subprocess.run([str(exe)],capture_output=True,text=True,timeout=20)
    r=run(source,'Production');assert r.returncode==0,r.stdout+r.stderr
    print(r.stdout.strip())
    original=source.read_text(encoding='utf8');negative=[]
    for name,old,new in [
        ('local_actor_request','RequestState(true,null,state','RequestState(true,"x",state'),
        ('wrong_tool_hand','tool.ParentToSlot(actor,Sim.ContainmentSlots.RightHand)','tool.ParentToSlot(actor,Sim.ContainmentSlots.LeftHand)'),
        ('lost_external_release','if(external)WorkbenchServoCommand.GiveBackExternalPose(servo,this);',''),
        ('inherited_actor_origins','driver.UseActorBridgeOrigins=false','driver.UseActorBridgeOrigins=true'),
        ('double_paired_exit','finished=true;driver.RequestState(true,null,"Exit",DriverRequestFlags.kRequestEmulateEdith,15);','finished=true;driver.RequestState(true,null,"Exit",DriverRequestFlags.kRequestEmulateEdith,15);driver.RequestState(true,null,"Exit",DriverRequestFlags.kRequestEmulateEdith,15);'),
    ]:
        assert original.count(old)==1,name
        mutant=OUT/(name+'.cs');mutant.write_text(original.replace(old,new),encoding='utf8')
        result=run(mutant,name);assert result.returncode!=0 and 'FAIL:' in result.stdout+result.stderr,name
        negative.append(name)
    report=dict(status='PASS',result=r.stdout.strip(),negative_controls=negative,native_game_executed=False,
        sources={str(p.relative_to(ROOT)):hashlib.sha256(p.read_bytes()).hexdigest() for p in [source,boundary,test]},
        limits='Actual scene with simulated native drivers, factory, slot parenting and Servo reservation boundary')
    (OUT/'report.json').write_text(json.dumps(report,indent=2)+'\n',encoding='utf8')
    print(len(negative),'negative controls rejected')
if __name__=='__main__':main()
