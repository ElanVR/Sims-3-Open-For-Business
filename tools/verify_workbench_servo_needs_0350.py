"""Execute actual Servo rules/needs with isolated native boundaries and mutants."""
import subprocess,hashlib
from pathlib import Path
from research_workbenches_0350 import B,O,dump
def main():
 out=O/'tests/servo_needs';out.mkdir(parents=True,exist_ok=True);rules=B/'modules/services/crafting/WorkbenchServoRules.cs';needs=B/'modules/services/crafting/WorkbenchServoNeeds.cs';sources=[rules,needs,B/'tests/WorkbenchServo0350Boundary.cs',B/'tests/WorkbenchServo0350Tests.cs'];csc='C:/Windows/Microsoft.NET/Framework/v3.5/csc.exe'
 def run(paths,name):
  exe=out/(name+'.exe');r=subprocess.run([csc,'/nologo','/out:'+str(exe),*map(str,paths)],capture_output=True,text=True);assert r.returncode==0,r.stdout+r.stderr;return subprocess.run([str(exe)],capture_output=True,text=True)
 r=run(sources,'Servo');assert r.returncode==0,r.stdout+r.stderr;result=r.stdout.strip();print(result);mutants=[]
 for label,source,old,new in [('wrong_charge',rules,'return recharging?15:','return recharging?30:'),('wrong_low_power_boundary',rules,'return power< -80;','return power<= -80;'),('wrong_power_clock',rules,'Math.Floor(minutes/10)','Math.Floor(minutes/1)'),('room_without_dirtiness',rules,'Clamp(decoration+dirtiness)','Clamp(decoration)'),('water_while_powered_down',needs,'!state.PoweredDown&&Wet(sim)','Wet(sim)'),('uncommitted_servo',needs,'if(state.Committed&&state.SimId==id)','if(state.SimId==id)'),('foreign_world_rebind',needs,'WorkbenchServoAppearance.Matches(sim.SimDescription)','true'),('lost_existing_freeze',needs,'motive.SetDecay(lease.Decay[pair.Key]);','motive.SetDecay(true);')]:
  text=source.read_text(encoding='utf8');assert text.count(old)==1,(label,text.count(old));p=out/(label+'.cs');p.write_text(text.replace(old,new),encoding='utf8');r=run([p if x==source else x for x in sources],label);assert r.returncode!=0 and'FAIL:'in r.stderr+r.stdout,'Survived: '+label;mutants.append(label)
 dump(O/'tests/servo_needs_verification.json',dict(status='PASS',result=result,negative_controls=mutants,sources={str(p.relative_to(B)):hashlib.sha256(p.read_bytes()).hexdigest()for p in sources},native_game_executed=False,boundaries=['native Sim descriptions, world/clock and motives','native room Decoration and Dirtiness values','queue requests only; no native animation, routing or UI execution','recovery household identity and destruction']))
 print('Servo negative controls rejected:',len(mutants))
if __name__=='__main__':main()
