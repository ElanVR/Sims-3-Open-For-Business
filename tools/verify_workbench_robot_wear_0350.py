"""Actual wear/deadline code and its job-scheduler integration under native doubles."""
import subprocess,hashlib
from research_workbenches_0350 import B,O,dump

def main():
 out=O/'tests/robot_wear';out.mkdir(parents=True,exist_ok=True)
 sources=[B/'modules/services/crafting'/name for name in['WorkbenchRobotWear.cs','WorkbenchRobotRules.cs','WorkbenchRobotWorker.cs','WorkbenchRobotJobs.cs','WorkbenchRobotMalfunctions.cs']]
 bounds=[B/'tests/WorkbenchRobotWork0350Boundary.cs',B/'tests/WorkbenchRobotWear0350Tests.cs'];csc='C:/Windows/Microsoft.NET/Framework/v3.5/csc.exe'
 sources.extend(B/'modules/services/crafting'/file for file in ['WorkbenchMunchieDelivery.cs','WorkbenchMunchieDemand.cs','WorkbenchMunchieRules.cs','WorkbenchSentry.cs'])
 def run(paths,name):
  exe=out/(name+'.exe');r=subprocess.run([csc,'/nologo','/out:'+str(exe),*map(str,paths+bounds)],capture_output=True,text=True);assert r.returncode==0,r.stdout+r.stderr
  return subprocess.run([str(exe)],capture_output=True,text=True,timeout=20)
 r=run(sources,'Wear');assert r.returncode==0,r.stdout+r.stderr;result=r.stdout.strip();print(result);negative=[]
 for n,name,old,new in[
  (0,'protection_too_short','dock.BreakProtectionUntil=now+1440;','dock.BreakProtectionUntil=now+60;'),
  (0,'strict_expiry','if(now>=dock.BreakProtectionUntil)','if(now>dock.BreakProtectionUntil)'),
  (0,'rollback_immortality','||now<dock.BreakProtectionClock',''),
  (0,'wrong_world_clock','world!=dock.BreakProtectionWorld||',''),
  (0,'learned_wear_missing','dock.Wear=wear;',''),
  (0,'lost_dorm_exemption','protection,sample,dorm,false,false','protection,sample,false,false,false'),
  (0,'random_while_protected','dorm||protection>0?1:RandomUtil.GetInt(1,199)','RandomUtil.GetInt(1,199)'),
  (2,'work_after_break','while(dock.RecipeId<=15&&Live(run)&&dock.Powered&&!dock.Broken&&Reserve(run))','while(dock.RecipeId<=15&&Live(run)&&dock.Powered&&Reserve(run))'),
  (2,'missing_job_wear','if(completed&&Live(run))WorkbenchRobotWear.AfterWork(dock);',''),
  (2,'missing_idle_expiry','WorkbenchRobotWear.Protection(dock);',''),
 ]:
  s=sources[n].read_text(encoding='utf8');assert s.count(old)==1,(name,s.count(old));p=out/(name+'.cs');p.write_text(s.replace(old,new),encoding='utf8');paths=list(sources);paths[n]=p;r=run(paths,name);assert r.returncode!=0 and 'FAIL:'in r.stdout+r.stderr,'Survived: '+name;negative.append(name)
 dump(O/'tests/robot_wear_verification.json',dict(status='PASS',result=result,negative_controls=negative,sources={str(p.relative_to(B)):hashlib.sha256(p.read_bytes()).hexdigest()for p in sources+bounds},native_game_executed=False,adaptation='One repaired day is 1440 simulated TS3 minutes even while household is at another lot; explicitly approved 2026-11-15.',scope='Actual protection clock, original arithmetic and normal-job integration executed with native boundaries simulated. Rover malfunction integration has a separate production gate. No native save/routing/render proof.'))
 print('Robot wear negative controls rejected:',len(negative))
if __name__=='__main__':main()
