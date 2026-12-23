from pathlib import Path
import subprocess,json,hashlib,argparse
B=Path(__file__).resolve().parents[1]
def sha(p):return hashlib.sha256(p.read_bytes()).hexdigest()
def main():
 p=argparse.ArgumentParser();p.add_argument('--stage',type=Path,default=Path('D:/TS3_Modding_Build/OFB/attendance_0_29_4'));a=p.parse_args();o=a.stage/'attendance_tests';o.mkdir(parents=True,exist_ok=True)
 source=B/'modules/shared/employees/EmployeeDuty.cs';test=B/'tests/EmployeeDutyTests.cs';baseline=a.stage/'baseline/sources/src/EmployeeDuty.cs';native=B/'research/animations/Sim.cs'
 assert 'GetPriority().Level <= InteractionPriorityLevel.Autonomous' in native.read_text(encoding='utf8')
 def run(name,s):
  f=o/(name+'.cs');f.write_text(s,encoding='utf8');exe=o/(name+'.exe');r=subprocess.run(['C:/Windows/Microsoft.NET/Framework/v3.5/csc.exe','/nologo','/out:'+str(exe),str(f),str(test)],capture_output=True,text=True);assert r.returncode==0,r.stdout+r.stderr
  return subprocess.run([str(exe)],capture_output=True,text=True)
 capture=a.stage/'logs/recall_capture.xml';assert b'AthleticGameObject+WorkOut' in capture.read_bytes()
 s=source.read_text(encoding='utf8');r=run('current',s);print(r.stdout+r.stderr);assert r.returncode==0
 old=run('baseline',baseline.read_text(encoding='utf8'));assert old.returncode!=0
 bad=run('missing_priority',s.replace('&&i.GetPriority().Level>InteractionPriorityLevel.Autonomous',''));assert bad.returncode!=0
 (a.stage/'attendance_verification.json').write_text(json.dumps(dict(status='PASS',version='0.29.4',output=r.stdout,baseline_reproduced=True,negative_controls=[dict(name='missing_priority',rejected=True,output=bad.stdout+bad.stderr)],inputs={str(q):sha(q)for q in [source,test,baseline,native,capture,Path(__file__)]},native_game_executed=False),indent=2),encoding='utf8')
if __name__=='__main__':main()
