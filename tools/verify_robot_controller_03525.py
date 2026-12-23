"""Actual controllers with native boundaries simulated; never a live-game proof."""
from pathlib import Path
import sys,subprocess,json,hashlib
ROOT=Path(__file__).resolve().parents[1];S=Path('D:/TS3_Modding_Build/OFB/robot_doors_0_35_25')
def sha(p):return hashlib.sha256(Path(p).read_bytes()).hexdigest()
def run(files,name):
 exe=S/(name+'.exe');r=subprocess.run(['C:/Windows/Microsoft.NET/Framework/v3.5/csc.exe','/nologo','/out:'+str(exe),*map(str,files)],capture_output=True,text=True);assert r.returncode==0,r.stdout+r.stderr
 return subprocess.run([str(exe)],capture_output=True,text=True,timeout=30)
def main():
 S.mkdir(exist_ok=True);c=ROOT/'modules/services/crafting';routes=[c/'WorkbenchRobotRouting.cs',c/'WorkbenchAccess.cs',c/'WorkbenchToyRules.cs',ROOT/'tests/RobotDoors03525Tests.cs']
 names=['WorkbenchRobotWorker','WorkbenchRobotJobs','WorkbenchRobotWear','WorkbenchRobotRules','WorkbenchRobotMalfunctions','WorkbenchMunchieDelivery','WorkbenchMunchieDemand','WorkbenchMunchieRules','WorkbenchSentry'];delivery=[*[c/(n+'.cs')for n in names],ROOT/'tests/WorkbenchRobotWork0350Boundary.cs',ROOT/'tests/RobotDelivery03517Tests.cs'];results=[]
 for files,name in [(routes,'Route'),(delivery,'Delivery')]:
  r=run(files,name);assert r.returncode==0,r.stdout+r.stderr;print(r.stdout.strip());results.append(r.stdout.strip())
 bad=[]
 for name,source,old,new,files in [('missing_door_fallback',routes[0],'route.SetOption(Route.RouteOption.CreateSubPaths,true)','route.SetOption(Route.RouteOption.CreateSubPaths,false)',routes),('surface_not_projected',routes[0],'point=World.SnapToFloor(point);','',routes),('no_exact_floor_check',c/'WorkbenchMunchieDelivery.cs','!World.TestObjectPlacement(meal.ObjectId, TestObjectPlacementBooleans.Routable, position, forward)','false',delivery),('no_stationary_sentry_pose',c/'WorkbenchSentry.cs','if (!WorkbenchRobots.Phase(dock,"LoopIdle",false) || !live()) return false;','if (!live()) return false;',delivery)]:
  text=source.read_text(encoding='utf8');assert text.count(old)==(3 if name=="missing_door_fallback" else 1);mut=S/(name+'.cs');mut.write_text(text.replace(old,new),encoding='utf8');r=run([mut if p==source else p for p in files],name);assert r.returncode!=0 and 'FAIL:'in r.stdout+r.stderr,(name,r.stdout,r.stderr);bad.append(name)
 # Reproduce the user's door failure against exact previous source, not a substitute.
 import json as j
 previous=Path('D:/TS3_Modding_Build/OFB/sentry_tracking_0_35_24/checkpoint/sources/modules/services/crafting/WorkbenchRobotRouting.cs')
 manifest=j.loads(Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.35.24/Elanvr_OpenForBusiness_TS3.manifest.json').read_text())
 assert sha(previous)==manifest['production_source_hashes']['modules/services/crafting/WorkbenchRobotRouting.cs']
 r=run([previous,*routes[1:]],'DoorBaseline03524');assert r.returncode!=0 and 'FAIL:'in r.stdout+r.stderr
 (S/'door_baseline.log').write_text(r.stdout+r.stderr,encoding='utf8');print('Exact 0.35.24 source reproduces door failure')
 source=routes[0];original=source.read_text(encoding='utf8')
 for label,old,new in [('missing_path_pop','route.PopPath();',';'),('accept_locked_door','!door.IsLocked&&',''),('missing_door_release','}finally{pass.Close();}','}finally{}'),('missing_footprint_ignore','if(door!=null)route.AddObjectToIgnoreForRoute(door.ObjectId);',';'),('missing_footprint_restore','if(door!=null)route.RemoveObjectToIgnoreForRoute(door.ObjectId);',';'),('cross_foreign_door','door.LotCurrent==body.LotCurrent&&',''),('wrong_door_leaf','lane=(uint)i;','lane=0;'),('missing_generation_guard','Generation!=Bootstrap.Generation||','')]:
  assert original.count(old)==1,label
  m=S/(label+'.cs');m.write_text(original.replace(old,new),encoding='utf8');r=run([m,*routes[1:]],label);assert r.returncode!=0 and 'FAIL:'in r.stdout+r.stderr,(label,r.stdout,r.stderr);bad.append(label)
 paths=set(routes+delivery+[ROOT/'tools/verify_robot_controller_03525.py']);report=dict(status='PASS',results=results,negative_controls=bad,native_game_executed=False,sources={str(p.relative_to(ROOT)):sha(p)for p in paths});(S/'controller_verification.json').write_text(json.dumps(report,indent=2)+'\n',encoding='utf8');print('Negative controls rejected:',len(bad))
if __name__=='__main__':main()
