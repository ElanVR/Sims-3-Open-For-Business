"""Exercise revision migration and rollback with native CAS boundaries simulated."""
from pathlib import Path
import hashlib,json,subprocess
ROOT=Path(__file__).resolve().parents[1]
OUT=Path('D:/TS3_Modding_Build/OFB/servo_visibility_0_35_3/tests')
def main():
    OUT.mkdir(exist_ok=True)
    source=ROOT/'modules/services/crafting/WorkbenchServoAppearance.cs';boundary=ROOT/'tests/ServoAppearance0353Tests.cs'
    csc='C:/Windows/Microsoft.NET/Framework/v3.5/csc.exe'
    exe=OUT/'Appearance.exe';r=subprocess.run([csc,'/nologo','/out:'+str(exe),str(source),str(boundary)],capture_output=True,text=True)
    assert r.returncode==0,r.stdout+r.stderr
    r=subprocess.run([str(exe)],capture_output=True,text=True,timeout=20);assert r.returncode==0,r.stdout+r.stderr
    report=dict(status='PASS',result=r.stdout.strip(),native_game_executed=False,
        sources={str(p.relative_to(ROOT)):hashlib.sha256(p.read_bytes()).hexdigest() for p in [source,boundary]},
        native_boundaries='Actual Recover/Build/rollback; native CAS builder, cache, model switch and thumbnail API simulated')
    (OUT/'appearance_verification.json').write_text(json.dumps(report,indent=2)+'\n',encoding='utf8');print(r.stdout.strip())
if __name__=='__main__':main()
