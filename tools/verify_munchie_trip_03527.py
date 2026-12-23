from pathlib import Path
import sys,json,subprocess,hashlib
ROOT=Path(__file__).resolve().parents[1];sys.path.insert(0,str(ROOT/'tools'))
from verify_robot_controller_03527 import run,sha,S

def main():
 files=[ROOT/'modules/services/crafting/WorkbenchMunchieTrip.cs',ROOT/'modules/services/crafting/WorkbenchRobotSpatial.cs',ROOT/'tests/MunchieTrip03527Boundary.cs',ROOT/'tests/MunchieTrip03527Tests.cs'];r=run(files,'Trip');assert r.returncode==0,r.stdout+r.stderr;result=r.stdout.strip();print(result);negative=[]
 for label,old,new in [('orphan_carry_prop','ClearCarry(body);',';'),('allow_closed_restaurant','&&r.IsOpen',''),('wrong_nearest_restaurant','distance<nearest','distance>nearest'),('missing_trip_finally_release','Active.Remove(dock);',';'),('missing_return_marker','dock.FoodTripAway=false;',';'),('missing_mode_guard','&&GameStates.IsLiveState',''),('skip_restaurant_wait','!Wait(j,5.0)','!Wait(j,0.0)')]:
  source=files[0];text=source.read_text(encoding='utf8');assert old in text,label;p=S/(label+'.cs');p.write_text(text.replace(old,new),encoding='utf8');r=run([p,*files[1:]],label);assert r.returncode!=0 and 'FAIL:'in r.stdout+r.stderr,(label,r.stdout,r.stderr);negative.append(label)
 probe=ROOT/'tests/MunchieTrip03527Probe.cs';exe=S/'TripProbe.exe';r=subprocess.run(['C:/Windows/Microsoft.NET/Framework/v3.5/csc.exe','/nologo','/out:'+str(exe),str(probe)],capture_output=True,text=True);assert r.returncode==0,r.stdout+r.stderr;r=subprocess.run([str(exe),str(ROOT/'build/Elanvr_OpenForBusiness.dll'),str((ROOT/'local_refs').resolve())],capture_output=True,text=True);assert r.returncode==0,r.stdout+r.stderr;compiled=r.stdout.strip();print(compiled)
 paths=[*files,probe,Path(__file__)];report=dict(status='PASS',result=result,compiled_probe=compiled,assembly_sha256=sha(ROOT/'build/Elanvr_OpenForBusiness.dll'),negative_controls=negative,native_game_executed=False,sources={str(p.relative_to(ROOT)):sha(p)for p in paths});(S/'trip_verification.json').write_text(json.dumps(report,indent=2)+'\n',encoding='utf8')
if __name__=='__main__':main()
