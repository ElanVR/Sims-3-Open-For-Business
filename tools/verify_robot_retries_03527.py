"""Execute actual retry queues; replay prior production files and reject regressions."""
from pathlib import Path
import json,sys
ROOT=Path(__file__).resolve().parents[1];sys.path.insert(0,str(ROOT/'tools'))
from verify_robot_controller_03527 import run,sha,S

def main():
 c=ROOT/'modules/services/crafting';names=['WorkbenchRobotWorker','WorkbenchRobotJobs','WorkbenchRobotWear','WorkbenchRobotRules','WorkbenchRobotMalfunctions','WorkbenchMunchieDelivery','WorkbenchMunchieDemand','WorkbenchMunchieRules','WorkbenchSentry']
 work=[*[c/(n+'.cs')for n in names],ROOT/'tests/WorkbenchRobotWork0350Boundary.cs',ROOT/'tests/WorkbenchRobotWork0350Tests.cs']
 puddles=[c/'WorkbenchRobotPuddles.cs',ROOT/'tests/WorkbenchRobotPuddles0350Boundary.cs',ROOT/'tests/WorkbenchRobotPuddles0350Tests.cs'];results=[];bad=[];baseline=[]
 oldroot=Path('D:/TS3_Modding_Build/OFB/sentry_tracking_0_35_24/checkpoint/sources')
 prior=json.loads(Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.35.24/Elanvr_OpenForBusiness_TS3.manifest.json').read_text())['production_source_hashes']
 for files,label in [(work,'ObjectRetry'),(puddles,'PuddleRetry')]:
  r=run(files,label);assert r.returncode==0,r.stdout+r.stderr;results.append(r.stdout.strip());print(results[-1])
  source=files[0];name=source.relative_to(ROOT).as_posix();old=oldroot/name;assert sha(old)==prior[name]
  r=run([old,*files[1:]],label+'Baseline03524');assert r.returncode!=0 and 'FAIL:'in r.stdout+r.stderr;baseline.append(label);(S/(label+'_baseline.log')).write_text(r.stdout+r.stderr,encoding='utf8')
  cases=[('permanent_discard','Until=Bootstrap.Now+5','Until=Bootstrap.Now+500')]
  if label=='ObjectRetry':cases.extend([('no_moved_target','(pending.Position-f.Position).LengthSqr()>.01f','false'),('no_room_update','pending.RoomId!=f.Room','false')])
  else:cases.append(('no_wall_update','World.GetRoomId(position)!=f.Room','false'))
  original=source.read_text(encoding='utf8')
  for suffix,a,b in cases:
   assert original.count(a)==1;mut=S/(label+suffix+'.cs');mut.write_text(original.replace(a,b),encoding='utf8');r=run([mut,*files[1:]],label+suffix);assert r.returncode!=0 and 'FAIL:'in r.stdout+r.stderr,(label,suffix,r.stdout,r.stderr);bad.append(label+suffix)
 paths=set(work+puddles+[Path(__file__)])
 report=dict(status='PASS',results=results,baseline_reproduced=baseline,negative_controls=bad,native_game_executed=False,sources={str(p.relative_to(ROOT)):sha(p)for p in paths})
 (S/'retry_verification.json').write_text(json.dumps(report,indent=2)+'\n',encoding='utf8');print('Prior production queues rejected; negative controls:',len(bad))
if __name__=='__main__':main()
