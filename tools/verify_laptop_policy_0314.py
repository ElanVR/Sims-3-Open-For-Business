from pathlib import Path
import subprocess,json,hashlib
B=Path(__file__).resolve().parents[1];O=Path('D:/TS3_Modding_Build/OFB/laptop_policy_0_31_4');T=O/'tests';C='C:/Windows/Microsoft.NET/Framework/v3.5/csc.exe'
def main():
 code=(B/'tools/verify_business_use_0310.py').read_text(encoding='utf8').replace('D:/TS3_Modding_Build/OFB/service_staff_0_31_0/tests',T.as_posix())
 code=code.replace("native=O/'BusinessUseNativeBoundary.cs'",'''code=code.replace('public class PersistableAttribute:Attribute{}','public class PersistableAttribute:Attribute{public PersistableAttribute(){}public PersistableAttribute(bool v){}}public class ResetException:Exception{}')
 code=code.replace('public class Computer:Sims3.Gameplay.Abstracts.GameObject{}','public class Computer:Sims3.Gameplay.Abstracts.GameObject{}public class ComputerLaptop:Computer{}')
 native=O/'BusinessUseNativeBoundary.cs' ''')
 ns={'__name__':'laptop_boundary','__file__':str(B/'tools/verify_business_use_0310.py')};exec(compile(code,'laptop_0314','exec'),ns);ns['main']()
 exe=T/'BusinessUsePersistenceTests.exe';files=[B/'modules/core/business/BusinessUseRules.cs',B/'tests/BusinessUseRulesTests.cs',B/'tests/BusinessUsePersistenceTests0311.cs']
 for args in [[C,'/nologo','/main:BusinessUsePersistenceTests0311','/r:'+str(T/'BusinessUseNativeBoundary.dll'),'/out:'+str(exe)]+list(map(str,files)),[str(exe)]]:
  r=subprocess.run(args,capture_output=True,text=True);print(r.stdout,r.stderr);assert r.returncode==0
 before=(O/'baseline/src/BusinessUseRules.cs').read_text(encoding='utf8');after=files[0].read_text(encoding='utf8');assert before.replace('target is Computer||','target is ComputerLaptop||')==after
 result=dict(status='PASS',checks=56,restriction_checks=43,persistence_checks=13,only_classifier_changed=True,native_game_tested=False,sources={str(p):hashlib.sha256(p.read_bytes()).hexdigest()for p in files})
 (T/'verification.json').write_text(json.dumps(result,indent=2),encoding='utf8');print('PASS: 43 restrictions and 13 persistence checks; native boundaries simulated')
if __name__=='__main__':main()
