"""Execute production GAME water/fault/receiver and independent serialized animation checks."""
from pathlib import Path
import sys,json,subprocess,hashlib
ROOT=Path(__file__).resolve().parents[1];sys.path[:0]=[str(ROOT/'tools'),str(ROOT)]
S=Path('D:/TS3_Modding_Build/OFB/servo_running_0_35_37/water')
def sha(p):return hashlib.sha256(Path(p).read_bytes()).hexdigest()
def main():
 paths=[ROOT/p for p in ['modules/services/crafting/WorkbenchServoWater.cs','modules/services/crafting/WorkbenchServoFault.cs','modules/services/crafting/WorkbenchServoDischarge.cs','modules/services/crafting/WorkbenchServoRules.cs','tests/ServoRunning03537Boundary.cs','tests/ServoRunning03537Tests.cs','modules/services/crafting/WorkbenchServoRescue.cs','tests/ServoRescue03528Tests.cs','modules/services/crafting/WorkbenchServoRunOverlay.cs']]
 def run(files,name):
  exe=S/(name+'.exe');r=subprocess.run(['C:/Windows/Microsoft.NET/Framework/v3.5/csc.exe','/nologo','/define:GAME','/out:'+str(exe),*map(str,files)],capture_output=True,text=True);assert r.returncode==0,r.stdout+r.stderr
  return subprocess.run([str(exe)],capture_output=True,text=True,timeout=20)
 r=run(paths,'ServoWater');assert r.returncode==0,r.stdout+r.stderr;result=r.stdout.strip();print(result);negative=[]
 for name,idx,old,new in [
  ('no_native_service_request',6,'service.MakeServiceRequest(lot,true,servo.ObjectId);',';'),
  ('service_on_foreign_residence',6,'&&servo.LotCurrent==servo.LotHome',''),
  ('service_alarm_leak',6,'AlarmManager.Global.RemoveAlarm(Alarm);',';'),
  ('immediate_failed_service_retry',6,'if(waiting)break;',';'),
  ('hourly_only',1,'||minute<0||','||minute<0||minute%60!=0||'),
  ('unbound_queue_test',1,'return Bound&&Bootstrap.Ready','return false&&Bootstrap.Ready'),
  ('missing_pending_reservation',1,'state.MalfunctionPending=true;','state.MalfunctionPending=false;'),
  ('lose_interrupted_episode',1,'state.Malfunctioning=false;','state.Malfunctioning=false;state.MalfunctionPending=false;'),
  ('wrong_bather',0,'Bather.GetValue(tub)==sim','Bather.GetValue(tub)!=null'),
  ('missing_hot_tub',0,'if(sim.Posture is HotTubPosture)return "hot-tub";',''),
  ('wet_queued_bath',0,'!action.StandardEntryCalled||',''),
  ('missing_posture_handoff',2,'if(!BusinessAnimationHandoff.Idle(Actor,Generation)||!Live||!BusinessAnimationHandoff.Idle(Target,Generation)||!Live||!Phase(driver,"Exit"))return false;','if(!Phase(driver,"Exit"))return false;'),
  ('turn_from_wrong_task',2,'if(!Live||!Actor.RouteTurnToFace(Target.Position)||!Live)return false;','if(!Live||!Actor.RouteTurnToFace(Target.Position)||!Live||!Target.RouteTurnToFace(Actor.Position)||!Live)return false;'),
  ('victim_effect_leak',2,'effect.Stop();effect.Dispose();',''),
  ('stale_discharge_damage',2,'Generation==Bootstrap.Generation&&Bootstrap.Ready','Bootstrap.Ready'),
 ]:
  source=paths[idx];text=source.read_text(encoding='utf8');assert text.count(old)==1,(name,text.count(old));mutant=S/(name+'.cs');mutant.write_text(text.replace(old,new),encoding='utf8');bad=run([mutant if p==source else p for p in paths],name);assert bad.returncode!=0 and 'FAIL:'in bad.stdout+bad.stderr,(name,bad.stdout,bad.stderr);negative.append(name)
 # Existing motive clock and sustained off pose: run current production, in isolated staging.
 import verify_workbench_servo_needs_0350 as needs
 needs.O=S/'legacy';needs.main()
 source=ROOT/'modules/services/crafting/WorkbenchServoCommand.cs';test=ROOT/'tests/ServoOff03534Tests.cs';exe=S/'ServoPose.exe';r=subprocess.run(['C:/Windows/Microsoft.NET/Framework/v3.5/csc.exe','/nologo','/out:'+str(exe),str(source),str(test)],capture_output=True,text=True);assert r.returncode==0,r.stdout+r.stderr;r=subprocess.run([str(exe)],capture_output=True,text=True,timeout=20);assert r.returncode==0,r.stdout+r.stderr;pose=r.stdout.strip();print(pose)
 previous=Path('D:/TS3_Modding_Build/OFB/servo_water_0_35_28/checkpoint_before_wake_fix/sources/modules/services/crafting/WorkbenchServoCommand.cs');prior=S/'PriorWake.exe';r=subprocess.run(['C:/Windows/Microsoft.NET/Framework/v3.5/csc.exe','/nologo','/out:'+str(prior),str(previous),str(ROOT/'tests/ServoOff03531Tests.cs')],capture_output=True,text=True);assert r.returncode==0,r.stdout+r.stderr;r=subprocess.run([str(prior)],capture_output=True,text=True,timeout=20);assert r.returncode!=0 and 'FAIL:'in r.stdout+r.stderr;print('Pre-install native queue wake failure reproduced and rejected')
 from clip_verify import read_clip
 from verify_trade_synchronization import inspect
 from s3py.helpers import FNV32
 m=json.loads((S/'assets_manifest.json').read_text());resources=m['resources'];assert len(resources)==4
 clips={r['name']:read_clip((S/'assets'/r['file']).read_bytes())for r in resources if r['type']==0x6b20c4f3}
 assert sorted(c['actor']for c in clips.values())==['x','y','y']
 loop=read_clip((S/'assets/a_elanvrOFB0352_a_react_electrocuted_loopStanding_y.clip').read_bytes());repeat=next(c for c in clips.values()if 'ServoVictim3'in c['name']);assert repeat['frames']==(loop['frames']-1)*3+1
 curve_checks=0
 for key,values in repeat['curves'].items():
  original=dict(loop['curves'][key]);
  for frame,value in values:
   old=original[frame%(loop['frames']-1)if frame<repeat['frames']-1 else loop['frames']-1]
   error=min(max(abs(a-b)for a,b in zip(value,old)),max(abs(a+b)for a,b in zip(value,old)))if len(value)==4 else max(abs(a-b)for a,b in zip(value,old));assert error<.002,(key,frame,error);curve_checks+=1
 graph=next(r for r in resources if r['type']==0x02d5df13);states=inspect((S/'assets'/graph['file']).read_bytes());assert set(states)=={FNV32.hash(n)for n in ['Enter','Shock','Stop','Exit']};assert len(states[FNV32.hash('Shock')]['plays'])==2
 jazz=subprocess.check_output([str(ROOT/'build/object_tools/TradeJazzCheck.exe'),str(S/'assets'/graph['file'])],text=True).strip();print(jazz);print('Victim original repeated curve checks:',curve_checks)
 for row in resources:assert sha(S/'assets'/row['file'])==row['sha256']
 # Original code evidence: type 2 bypasses both the death and fire branches.
 original=json.loads((S/'original_electrocution.json').read_text());by={n['index']:n for n in original['nodes']};assert by[39]['true']=='56'and by[44]['true']=='TRUE';assert by[39]['operands'].startswith('01000200')and by[44]['operands'].startswith('01000200')
 probe=ROOT/'tests/ServoWater03537Probe.cs';exe=S/'ServoProbe.exe';r=subprocess.run(['C:/Windows/Microsoft.NET/Framework/v3.5/csc.exe','/nologo','/out:'+str(exe),str(probe)],capture_output=True,text=True);assert r.returncode==0,r.stdout+r.stderr;r=subprocess.run([str(exe),str(ROOT/'build/Elanvr_OpenForBusiness.dll'),str((ROOT/'local_refs').resolve())],capture_output=True,text=True);assert r.returncode==0,r.stdout+r.stderr;compiled=r.stdout.strip();print(compiled)
 allpaths=[*paths,probe,source,test,ROOT/'modules/services/crafting/WorkbenchServoNeeds.cs',ROOT/'modules/services/crafting/WorkbenchPlay.cs',ROOT/'modules/services/crafting/WorkbenchProducts.cs',ROOT/'modules/core/lifecycle/Bootstrap.cs',ROOT/'tools/build_servo_water_03528.py',Path(__file__)]
 report=dict(status='PASS',result=result,negative_controls=negative,pose_result=pose,original_curve_checks=curve_checks,independent_jazz=jazz,compiled_probe=compiled,original_electrocution_type=2,direct_death=False,native_game_executed=False,resources=4,assembly_sha256=sha(ROOT/'build/Elanvr_OpenForBusiness.dll'),sources={str(p.relative_to(ROOT)):sha(p)for p in allpaths})
 (S/'verification.json').write_text(json.dumps(report,indent=2)+'\n',encoding='utf8')
if __name__=='__main__':main()
