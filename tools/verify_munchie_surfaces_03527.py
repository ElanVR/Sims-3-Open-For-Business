from pathlib import Path
import sys,json
ROOT=Path(__file__).resolve().parents[1];sys.path.insert(0,str(ROOT/'tools'))
from verify_robot_controller_03527 import run,sha,S

def main():
 c=ROOT/'modules/services/crafting';names=['WorkbenchRobotWorker','WorkbenchRobotJobs','WorkbenchRobotWear','WorkbenchRobotRules','WorkbenchRobotMalfunctions','WorkbenchMunchieDelivery','WorkbenchMunchieDemand','WorkbenchMunchieRules','WorkbenchSentry'];files=[*[c/(n+'.cs')for n in names],ROOT/'tests/WorkbenchRobotWork0350Boundary.cs',ROOT/'tests/MunchieSurfaces03527Tests.cs'];r=run(files,'Surfaces');assert r.returncode==0,r.stdout+r.stderr;result=r.stdout.strip();print(result);negative=[];source=c/'WorkbenchMunchieDelivery.cs';original=source.read_text(encoding='utf8')
 for label,old,new in [('lost_surface_priority','int rank=first.Priority.CompareTo(second.Priority);return rank!=0?rank:first.Distance.CompareTo(second.Distance);','return first.Distance.CompareTo(second.Distance);'),('lost_stock_exclusion','&& !SaleUse.Blocked(item)',''),('lost_preflight_restaurant','&&restaurant;',';'),('lost_placement_revalidation','if (!Place(lot, dock.Level, meal, destination) || !valid()) return false;','Place(lot, dock.Level, meal, destination);')]:
  assert old in original,label;p=S/(label+'.cs');p.write_text(original.replace(old,new),encoding='utf8');r=run([p if f==source else f for f in files],label);assert r.returncode!=0 and 'FAIL:'in r.stdout+r.stderr,(label,r.stdout,r.stderr);negative.append(label)
 paths=[*files,Path(__file__)];(S/'surface_verification.json').write_text(json.dumps(dict(status='PASS',result=result,negative_controls=negative,native_game_executed=False,sources={str(p.relative_to(ROOT)):sha(p)for p in paths}),indent=2)+'\n',encoding='utf8')
if __name__=='__main__':main()
