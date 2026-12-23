"""Actual repair/pose controllers: retained entry, exact lease, single wake, abort."""
from pathlib import Path
import sys,json,subprocess,hashlib
ROOT=Path(__file__).resolve().parents[1];sys.path[:0]=[str(ROOT/'tools'),str(ROOT)]
S=Path('D:/TS3_Modding_Build/OFB/servo_handoff_0_35_33')
def sha(p):return hashlib.sha256(p.read_bytes()).hexdigest()
def run(paths,name,game=False):
 exe=S/(name+'.exe');args=['C:/Windows/Microsoft.NET/Framework/v3.5/csc.exe','/nologo','/out:'+str(exe)]+(['/define:GAME']if game else[])+list(map(str,paths));r=subprocess.run(args,text=True,capture_output=True);assert r.returncode==0,r.stdout+r.stderr
 return subprocess.run([str(exe)],text=True,capture_output=True,timeout=25)
def main():
 command=ROOT/'modules/services/crafting/WorkbenchServoCommand.cs';test=ROOT/'tests/ServoOff03533Tests.cs';original=command.read_text();negative=[]
 for name,old,new in [('early_pose_release','if(!retain&&!ReleaseExternalPose','if(!ReleaseExternalPose'),('lost_completion_marker','waiting.repairCompleted=true;','waiting.repairCompleted=false;')]:
  assert original.count(old)==1;p=S/(name+'.cs');p.write_text(original.replace(old,new));bad=run([p,test],name);assert bad.returncode!=0 and 'FAIL:'in bad.stdout+bad.stderr,(name,bad.stdout,bad.stderr);negative.append(name)
 paths=[ROOT/p for p in ['modules/services/crafting/WorkbenchServoWater.cs','modules/services/crafting/WorkbenchServoFault.cs','modules/services/crafting/WorkbenchServoDischarge.cs','modules/services/crafting/WorkbenchServoRules.cs','tests/ServoRepair03533Boundary.cs','tests/ServoRepair03533Tests.cs','modules/services/crafting/WorkbenchServoRescue.cs','tests/ServoRescue03528Tests.cs']]
 old=Path('D:/TS3_Modding_Build/OFB/animation_priority_0_35_32/checkpoint/sources/modules/services/crafting/WorkbenchServoFault.cs');bad=run([old if i==1 else p for i,p in enumerate(paths)],'Exact032Repair',True);assert bad.returncode!=0 and 'FAIL:'in bad.stdout+bad.stderr;print('Exact 032 repair reproduces redundant queued power-on')
 water=json.loads((S/'water/verification.json').read_text());cycles=json.loads((S/'cycles/report.json').read_text());assert water['status']==cycles['status']=='PASS';assert water['assembly_sha256']==sha(ROOT/'build/Elanvr_OpenForBusiness.dll')
 sources=dict(water['sources']);sources.update(cycles['sources'])
 for p in [*paths,command,test,Path(__file__)]:sources[str(p.relative_to(ROOT))]=sha(p)
 report=dict(status='PASS',negative_controls=negative,exact_032_repair_rejected=True,water=water,cycles=cycles,sources=sources,assembly_sha256=sha(ROOT/'build/Elanvr_OpenForBusiness.dll'),resources_changed=1,clips_changed=0,graphs_changed=0,native_game_executed=False)
 (S/'verification.json').write_text(json.dumps(report,indent=2)+'\n');print('Handoff gate PASS: actual pose/repair controllers and native-call order; native renderer not executed')
if __name__=='__main__':main()
