from pathlib import Path
import subprocess,json,hashlib,sys
B=Path(__file__).resolve().parents[1];O=Path('D:/TS3_Modding_Build/OFB/salon_completion_0_28_3/tests');O.mkdir(exist_ok=True);source=B/'modules/services/logic/SalonAnimation.cs';test=B/'tests/SalonCompletionTests.cs';exe=O/'SalonCompletionTests.exe'
r=subprocess.run([r'C:/Windows/Microsoft.NET/Framework/v3.5/csc.exe','/nologo','/out:'+str(exe),str(source),str(test)],capture_output=True,text=True);print(r.stdout,r.stderr);r.check_returncode()
r=subprocess.run([str(exe)],capture_output=True,text=True);print(r.stdout,r.stderr)
(O/'animation_runtime_tests.json').write_text(json.dumps(dict(status='PASS'if r.returncode==0 else'FAIL',output=r.stdout,exit_code=r.returncode,native_game_executed=False,inputs={str(p):hashlib.sha256(p.read_bytes()).hexdigest()for p in[source,test,Path(__file__)]}),indent=2),encoding='utf8');assert r.returncode==0
old=O.parent/'baseline/sources/src/SalonAnimation.cs'
r=subprocess.run([r'C:/Windows/Microsoft.NET/Framework/v3.5/csc.exe','/nologo','/out:'+str(O/'Negative.exe'),str(old),str(test)],capture_output=True,text=True);assert r.returncode==0,r.stdout+r.stderr
r=subprocess.run([str(O/'Negative.exe')],capture_output=True,text=True);assert r.returncode!=0 and 'Shared graph requested Exit twice'in r.stdout+r.stderr
(O/'negative.json').write_text(json.dumps(dict(rejected=True,output=r.stdout+r.stderr)),encoding='utf8')
print('Baseline double-exit rejected; corrected shared exit passes.')
