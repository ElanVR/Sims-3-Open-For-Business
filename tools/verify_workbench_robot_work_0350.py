"""Actual production hydro/cleanup scheduler and target mutation under native doubles."""
import subprocess,hashlib
from research_workbenches_0350 import B,O,dump

def main():
 out=O/'tests/robot_work';out.mkdir(parents=True,exist_ok=True);sources=[B/'modules/services/crafting/WorkbenchRobotWorker.cs',B/'modules/services/crafting/WorkbenchRobotJobs.cs',B/'modules/services/crafting/WorkbenchRobotWear.cs',B/'modules/services/crafting/WorkbenchRobotRules.cs',B/'modules/services/crafting/WorkbenchRobotMalfunctions.cs'];boundaries=[B/'tests/WorkbenchRobotWork0350Boundary.cs',B/'tests/WorkbenchRobotWork0350Tests.cs'];csc='C:/Windows/Microsoft.NET/Framework/v3.5/csc.exe'
 sources.extend(B/'modules/services/crafting'/file for file in ['WorkbenchMunchieDelivery.cs','WorkbenchMunchieDemand.cs','WorkbenchMunchieRules.cs','WorkbenchSentry.cs'])
 def run(paths,name):
  exe=out/(name+'.exe');r=subprocess.run([csc,'/nologo','/out:'+str(exe),*map(str,paths)],capture_output=True,text=True);assert r.returncode==0,r.stdout+r.stderr;return subprocess.run([str(exe)],capture_output=True,text=True,timeout=20)
 result=run(sources+boundaries,'Work');assert result.returncode==0,result.stdout+result.stderr;print(result.stdout.strip());negatives=[]
 changes=[(1,'held_object_cleanup','if(current is Sim)return true;',''),(1,'fresh_newspaper_cleanup','paper.IsOld&&',''),(0,"early_release","if(!run.Executing||run.Generation!=Bootstrap.Generation)","if(true)"),(0,'duplicate_task','||Runs.ContainsKey(dock)',''),(0,'foreign_world','run.Generation==Bootstrap.Generation&&',''),(0,'switch_off_work','if(!dock.Powered)break;',''),(0,'lost_reservation','new List<GameObject>(Targets.Keys)','new List<GameObject>()'),(0,'lost_ignore_list','if(Live(run)&&dock.Powered)Ignore(run);',''),(1,'stale_target_mutation','if(!Valid(dock,target))return false;',''),(1,'lost_stock_ancestors','current=current.Parent as GameObject;','current=null;'),(1,'fresh_food_cleanup','(!plate.HasFood||plate.IsSpoiled)','true'),(1,'lost_fire_priority','if(fireFound&&!fire)continue;','')]
 for n,name,old,new in changes:
  s=sources[n].read_text(encoding='utf8');assert old in s,name;p=out/(name+'.cs');p.write_text(s.replace(old,new),encoding='utf8');paths=list(sources);paths[n]=p;r=run(paths+boundaries,name);assert r.returncode!=0 and'FAIL:'in r.stdout+r.stderr,'Survived: '+name;negatives.append(name)
 dump(O/'tests/robot_work_verification.json',dict(status='PASS',result=result.stdout.strip(),negative_controls=negatives,sources={str(p.relative_to(B)):hashlib.sha256(p.read_bytes()).hexdigest()for p in sources+boundaries},native_game_executed=False,scope='Actual hydro/cleanup scheduler and target filtering/mutation; native paths/animation/factory simulated. Separate gates cover puddles, repair, wear and rover malfunctions; hover robots and native execution remain unfinished.'))
 print('Robot work negative controls rejected:',len(negatives))

if __name__=='__main__':main()
