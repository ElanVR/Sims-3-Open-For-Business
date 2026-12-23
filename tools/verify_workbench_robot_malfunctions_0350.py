"""Actual rover malfunction scheduler, spawning, reservations and lifecycle."""
import subprocess,hashlib,json
from research_workbenches_0350 import B,O,dump

def main():
 out=O/'tests/robot_malfunctions';out.mkdir(parents=True,exist_ok=True)
 sources=[B/'modules/services/crafting'/name for name in['WorkbenchRobotMalfunctions.cs','WorkbenchRobotWorker.cs','WorkbenchRobotJobs.cs','WorkbenchRobotWear.cs','WorkbenchRobotRules.cs']];bounds=[B/'tests/WorkbenchRobotWork0350Boundary.cs',B/'tests/WorkbenchRobotMalfunctions0350Tests.cs'];csc='C:/Windows/Microsoft.NET/Framework/v3.5/csc.exe'
 sources.extend(B/'modules/services/crafting'/file for file in ['WorkbenchMunchieDelivery.cs','WorkbenchMunchieDemand.cs','WorkbenchMunchieRules.cs','WorkbenchSentry.cs'])
 # Probability/cadence constants are read back from both original versions.
 for pack in['EP3','EP9']:
  original=json.loads((O/'research/original'/(pack+'_logic.json')).read_text(encoding='utf8'))
  for group in['7F4A54F6','7F7A90F3']:
   assert next(r['values'][0]for r in original['resources']if r['group']==group and r['instance']=='1001'and'values'in r)==35
   behavior=next(r for r in original['resources']if r['group']==group and r['instance']=='1004'and'nodes'in r);nodes=behavior['nodes'];action=next(n for n in nodes if n['opcode']==(0x1010 if group=='7F4A54F6'else 0x1006));check_off=nodes[int(action['true'])];assert check_off['opcode']==0x2012 and nodes[int(check_off['true'])]['opcode']==8
   idle=next(n for n in nodes if n['opcode']==0x118);assert int.from_bytes(bytes.fromhex(idle['operands'])[:2],'little')==60 and idle['true']==action['true']
  assert next(r['values']for r in original['resources']if r['group']=='7F9BFA55'and r['instance']=='2004'and'values'in r)[1:]==[10,30]
 def run(paths,name):
  exe=out/(name+'.exe');r=subprocess.run([csc,'/nologo','/out:'+str(exe),*map(str,paths+bounds)],capture_output=True,text=True);assert r.returncode==0,r.stdout+r.stderr
  return subprocess.run([str(exe)],capture_output=True,text=True,timeout=20)
 r=run(sources,'Malfunctions');assert r.returncode==0,r.stdout+r.stderr;result=r.stdout.strip();print(result);negative=[]
 for n,name,old,new in[
  (0,'early_wake','++dock.BrokenIdleCycles<30','++dock.BrokenIdleCycles<29'),
  (0,'inclusive_wake','if(sample>=10)','if(sample>10)'),
  (0,'inclusive_bad_work','if(draw>=35)','if(draw>35)'),
  (0,'duplicate_idle_pulse','if(minute<=dock.BrokenIdleMinute){dock.BrokenIdleMinute=minute;return false;}',''),
  (0,'foreign_lot','World.GetLotLocation(point,ref location)==dock.LotCurrent.LotId','World.GetLotLocation(point,ref location)!=0'),
  (0,'foreign_floor','&&location.mLevel==dock.Level',''),
  (0,'wrong_factory_leak','created.Destroy();',';'),
  (0,'stacked_locations','if(other.Lot==dock.LotCurrent.LotId&&other.Location==location)return false;',''),
  (0,'missing_reset_cleanup','if(spot!=null)Active.Remove(spot);',';'),
  (1,'return_on_break','if(Live(run)&&dock.Powered)return;','if(Live(run)&&dock.Powered)dock.Powered=false;'),
  (1,'extra_delay_after_action','attempted?0:2','2'),
 ]:
  s=sources[n].read_text(encoding='utf8');assert s.count(old)==1,(name,s.count(old));p=out/(name+'.cs');p.write_text(s.replace(old,new),encoding='utf8');paths=list(sources);paths[n]=p;r=run(paths,name);assert r.returncode!=0 and 'FAIL:'in r.stdout+r.stderr,'Survived: '+name;negative.append(name)
 dump(O/'tests/robot_malfunctions_verification.json',dict(status='PASS',result=result,negative_controls=negative,sources={str(p.relative_to(B)):hashlib.sha256(p.read_bytes()).hexdigest()for p in sources+bounds},native_game_executed=False,scope='Actual 30 idle-cycle/10-percent wake, original 35-percent draw with immediate reroll after action and sixty-tick idle on miss, source bad clips, native trash/puddle adapters, point reservations, off/return and native-fault cleanup under doubles. Native route/render/save/VFX and hover behavior remain unverified/unfinished.'))
 print('Robot malfunction negative controls rejected:',len(negative))
if __name__=='__main__':main()
