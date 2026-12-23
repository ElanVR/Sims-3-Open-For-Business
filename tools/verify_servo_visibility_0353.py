"""Reproduce the observed boot handoff fault against the production command."""
from pathlib import Path
import hashlib,json,subprocess
ROOT=Path(__file__).resolve().parents[1]
OUT=Path('D:/TS3_Modding_Build/OFB/servo_visibility_0_35_3/tests')
def main():
    OUT.mkdir(exist_ok=True)
    source=ROOT/'modules/services/crafting/WorkbenchServoCommand.cs';boundary=ROOT/'tests/ServoVisibility0353Tests.cs'
    csc='C:/Windows/Microsoft.NET/Framework/v3.5/csc.exe'
    def run(path,label):
        exe=OUT/(label+'.exe');r=subprocess.run([csc,'/nologo','/out:'+str(exe),str(path),str(boundary)],capture_output=True,text=True)
        assert r.returncode==0,r.stdout+r.stderr
        return subprocess.run([str(exe)],capture_output=True,text=True,timeout=15)
    result=run(source,'Production');assert result.returncode==0,result.stdout+result.stderr
    print(result.stdout.strip())
    old=ROOT/'../unused'
    previous=Path('D:/TS3_Modding_Build/OFB/workbenches_0_35_0/checkpoints/original_0352/sources/modules/services/crafting/WorkbenchServoCommand.cs')
    failure=run(previous,'Previous0352');assert failure.returncode!=0 and 'FAIL:' in failure.stdout+failure.stderr
    report=dict(status='PASS',result=result.stdout.strip(),previous_0352_rejected=True,native_game_executed=False,
        sources={str(p.relative_to(ROOT)):hashlib.sha256(p.read_bytes()).hexdigest() for p in [source,boundary]},
        native_boundaries='Native handoff, SACS phases/reset, world/queue and Sim simulated; actual production Run/CheckBoot/cleanup executed')
    (OUT/'visibility_verification.json').write_text(json.dumps(report,indent=2)+'\n',encoding='utf8')
    print('Previous 0.35.2 rejected by visibility/finally fault replay')
if __name__=='__main__':main()
