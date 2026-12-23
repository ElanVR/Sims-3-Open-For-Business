"""Run actual robot creation/pose leases against hostile yielding boundaries."""
import subprocess,hashlib
from research_workbenches_0350 import B,O,dump
def main():
 out=O/'tests/robot_poses';out.mkdir(parents=True,exist_ok=True);source=B/'modules/services/crafting/WorkbenchRobots.cs';paths=[source,B/'tests/WorkbenchRobots0350Boundary.cs',B/'tests/RobotBodyPoses03515Tests.cs'];csc='C:/Windows/Microsoft.NET/Framework/v3.5/csc.exe'
 def run(paths,name):
  exe=out/(name+'.exe');r=subprocess.run([csc,'/nologo','/out:'+str(exe),*map(str,paths)],capture_output=True,text=True);assert r.returncode==0,r.stdout+r.stderr;return subprocess.run([str(exe)],capture_output=True,text=True)
 r=run(paths,'Poses');assert r.returncode==0,r.stdout+r.stderr;result=r.stdout.strip();print(result);negative=[]
 for label,old,new in [('duplicate_reentrant_body','if(lease.Pending&&lease.Task==Simulator.CurrentTask)return false;',''),('request_not_protected','   lease.Pending=true;lease.Task=Simulator.CurrentTask;\n   try{','   lease.Pending=false;lease.Task=Simulator.CurrentTask;\n   try{'),('wrong_undock_facing','if(opposite)forward=-forward;','forward=-forward;'),('hidden_phase_failure','if(lease.RevealAtStart&&!successor&&lease.Generation','if(false&&lease.RevealAtStart&&!successor&&lease.Generation'),('same_state_replay','if(lease.Phase==phase)return !reframe&&phase.StartsWith("Loop");',''),('stored_live_driver','if(!dock.InWorld||dock.InInventory)return true;','')]:
  text=source.read_text(encoding='utf8');assert text.count(old)==1,(label,text.count(old));p=out/(label+'.cs');p.write_text(text.replace(old,new),encoding='utf8');r=run([p,*paths[1:]],label);assert r.returncode!=0 and'FAIL:'in r.stdout+r.stderr,'Survived: '+label;negative.append(label)
 dump(O/'tests/robot_pose_verification.json',dict(status='PASS',result=result,negative_controls=negative,sources={str(p.relative_to(B)):hashlib.sha256(p.read_bytes()).hexdigest()for p in paths},native_game_executed=False,boundaries=['Native object factory/parenting/routes and SACS simulated','Actual EnsureBody/Phase/Reframe/Release/Stop executed','No native route following or pose-event timing/render proof']))
 print('Robot pose negative controls rejected:',len(negative))
if __name__=='__main__':main()
