"""Reproduce observed 028 failures against exact released source."""
from pathlib import Path
import sys,json,subprocess,hashlib
ROOT=Path(__file__).resolve().parents[1];sys.path[:0]=[str(ROOT/'tools'),str(ROOT)]
S=Path('D:/TS3_Modding_Build/OFB/servo_fix_0_35_29');OLD=Path('D:/TS3_Modding_Build/OFB/servo_water_0_35_28/checkpoint/sources')
def sha(p):return hashlib.sha256(Path(p).read_bytes()).hexdigest()
def run(paths,name):
 exe=S/(name+'.exe');r=subprocess.run(['C:/Windows/Microsoft.NET/Framework/v3.5/csc.exe','/nologo','/out:'+str(exe),*map(str,paths)],capture_output=True,text=True);assert r.returncode==0,r.stdout+r.stderr
 return subprocess.run([str(exe)],capture_output=True,text=True,timeout=25)
def main():
 import verify_secondary_scene_0352 as secondary
 secondary.OUT=S/'secondary';secondary.main()
 generated=(secondary.OUT/'Boundary.cs').read_text(encoding='utf8').split('class SecondarySceneTests')[0]
 runner=S/'CleanupReplay.cs';runner.write_text(generated+'''class Replay{static int Main(){Native.Reset();var owner=new InteractionInstance();var actor=new Sim{CurrentInteraction=owner};var scene=new WorkbenchSecondaryScene(owner,actor,null,"ServoFault",delegate{return true;});scene.Start();scene.Phase("Flail");SecondaryNative.InCleanup=true;try{scene.Dispose();System.Console.WriteLine("Non-yielding cleanup PASS");return 0;}catch(System.Exception e){System.Console.WriteLine(e.Message);return 1;}}}''',encoding='utf8')
 oldscene=OLD/'modules/services/crafting/WorkbenchSecondaryScene.cs';oldneeds=OLD/'modules/services/crafting/WorkbenchServoNeeds.cs'
 released=json.loads(Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.35.28/Elanvr_OpenForBusiness_TS3.manifest.json').read_text())
 for p in [oldscene,oldneeds]:assert sha(p)==released['production_source_hashes'][p.relative_to(OLD).as_posix()]
 r=run([oldscene,runner],'OldCleanup');assert r.returncode!=0 and 'FAIL: yielding idle from cleanup'in r.stdout+r.stderr
 r=run([ROOT/'modules/services/crafting/WorkbenchSecondaryScene.cs',runner],'FixedCleanup');assert r.returncode==0,r.stdout+r.stderr;print('Exact released 028 cleanup failure reproduced; 029 passes')
 paths=[oldneeds,ROOT/'modules/services/crafting/WorkbenchServoRules.cs',ROOT/'tests/WorkbenchServo0350Boundary.cs',ROOT/'tests/WorkbenchServo0350Tests.cs'];r=run(paths,'OldRecharge');assert r.returncode!=0 and 'pending amok never freezes an active recharge'in r.stdout+r.stderr;print('Exact released 028 pending/recharge deadlock reproduced')
 import verify_servo_water_03529 as water
 water.main()
 report=json.loads((S/'verification.json').read_text());report['observed_regressions_reproduced']=['non-yielding Dispose reset loop','pending malfunction blocks charging'];report['secondary']=json.loads((secondary.OUT/'report.json').read_text())
 for p in [Path(__file__),ROOT/'tools/verify_servo_water_03529.py',ROOT/'tools/verify_secondary_scene_0352.py',ROOT/'tests/SecondaryScene0352Tests.cs',ROOT/'tests/OriginalToyScene0351Tests.cs',ROOT/'modules/services/crafting/WorkbenchSecondaryScene.cs',ROOT/'modules/services/crafting/WorkbenchRobotDiagnostics.cs']:
  report['sources'][p.relative_to(ROOT).as_posix()]=sha(p)
 (S/'verification.json').write_text(json.dumps(report,indent=2)+'\n',encoding='utf8');print('Servo 029 release gate PASS')
if __name__=='__main__':main()
