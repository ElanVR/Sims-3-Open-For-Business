from pathlib import Path
import subprocess,json,hashlib,sys
B=Path(__file__).resolve().parents[1];O=Path('D:/TS3_Modding_Build/OFB/salon_0_28_0/research');source=B/'modules/services/logic/SalonAnimation.cs';test=B/'tests/SalonAnimationTests.cs';exe=O/'SalonAnimationTests.exe'
r=subprocess.run([r'C:/Windows/Microsoft.NET/Framework/v3.5/csc.exe','/nologo','/out:'+str(exe),str(source),str(test)],capture_output=True,text=True);print(r.stdout,r.stderr);r.check_returncode()
r=subprocess.run([str(exe)],capture_output=True,text=True);print(r.stdout,r.stderr)
(O/'animation_runtime_tests.json').write_text(json.dumps(dict(status='PASS'if r.returncode==0 else'FAIL',output=r.stdout,exit_code=r.returncode,native_game_executed=False,inputs={str(p):hashlib.sha256(p.read_bytes()).hexdigest()for p in[source,test,Path(__file__)]}),indent=2),encoding='utf8');sys.exit(r.returncode)
