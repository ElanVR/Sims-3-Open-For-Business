"""Actual command and actual pounding scene integration under native doubles."""
import hashlib,json,subprocess
from research_workbenches_0350 import B,O,dump

def main():
 out=O/'tests/robot_command';out.mkdir(parents=True,exist_ok=True);source=B/'modules/services/crafting/WorkbenchRobotCommand.cs';pound=B/'modules/services/crafting/WorkbenchRemotePound.cs';bounds=[B/'tests/WorkbenchRobotRepair0350Boundary.cs',B/'tests/WorkbenchRobotCommand0350Tests.cs'];csc='C:/Windows/Microsoft.NET/Framework/v3.5/csc.exe'
 rows=json.loads((O/'remote_pound_motion/manifest.json').read_text(encoding='utf8'))['resources'];edges=[]
 for row in rows:
  for start,ends in row.get('transitions',{}).items():edges.extend(row['name']+':'+start+':'+end for end in ends)
 contract=out/'edges.txt';contract.write_text('\n'.join(edges),encoding='ascii')
 def run(actual,name):
  exe=out/(name+'.exe');r=subprocess.run([csc,'/nologo','/out:'+str(exe),str(actual),str(pound),*map(str,bounds)],capture_output=True,text=True);assert r.returncode==0,r.stdout+r.stderr
  return subprocess.run([str(exe),str(contract)],capture_output=True,text=True,timeout=20)
 r=run(source,'Command');assert r.returncode==0,r.stdout+r.stderr;result=r.stdout.strip();print(result);negative=[]
 for name,old,new in[
  ('broken_off_hidden','(!target.Broken||!On)','!target.Broken'),
  ('batch_result_as_switch','while(Live(generation)&&Target.Powered)','if(Live(generation)&&Target.Powered)'),
  ('foreign_world','generation==Bootstrap.Generation&&Actor!=null','Actor!=null'),
  ('unreserved_command','Target.User=Actor;',''),
  ('missing_post_release_schedule','WorkbenchRobotWorker.Pulse();',';'),
  ('lost_mid_press_break','if(!definition.On&&Target.Broken)return BrokenOff(generation);\n    return WorkbenchRobotWorker.Request','return WorkbenchRobotWorker.Request'),
 ]:
  s=source.read_text(encoding='utf8');assert s.count(old)==1,(name,s.count(old));p=out/(name+'.cs');p.write_text(s.replace(old,new),encoding='utf8');r=run(p,name);assert r.returncode!=0 and 'FAIL:'in r.stdout+r.stderr,'Survived: '+name;negative.append(name)
 dump(O/'tests/robot_command_verification.json',dict(status='PASS',result=result,negative_controls=negative,sources={str(p.relative_to(B)):hashlib.sha256(p.read_bytes()).hexdigest()for p in[source,pound]+bounds},native_game_executed=False,scope='Actual normal-command dispatch and original pounding batch retry, switch outcome, base lease, cancellation/reset and menu binding. Native regular remote, scheduling/route/SACS boundaries simulated; broken roaming still unfinished.'))
 print('Robot command negative controls rejected:',len(negative))
if __name__=='__main__':main()
