from pathlib import Path
import subprocess,sys,json
B=Path(__file__).resolve().parents[1]
s=(B/'src/CustomerBasket.cs').read_text(encoding='utf8');start=s.index('public static void DeferCarryRecovery(');a=s.index('{',start);end=a+1;depth=1
while depth:depth+=(s[end]=='{')-(s[end]=='}');end+=1
host=B/'build/ClothingCarryRecoveryProduction.cs';host.write_text('namespace Elanvr.OpenForBusiness{public static partial class CustomerBasket{'+s[start:end]+'}}',encoding='utf8')
exe=B/'build/ClothingCarryRecoveryTests.exe';files=['tests/ClothingCarryRecoveryTests.cs','tests/ShoppingBagPostureTests.cs','src/ShoppingBagPosture.cs'];p=subprocess.run([r'C:\Windows\Microsoft.NET\Framework\v3.5\csc.exe','/nologo','/main:ClothingCarryRecoveryTests',f'/out:{exe}',str(host)]+[str(B/f)for f in files],capture_output=True,text=True);print(p.stdout,p.stderr)
if p.returncode:raise SystemExit(p.returncode)
p=subprocess.run([str(exe)],capture_output=True,text=True);print(p.stdout,p.stderr);(B/'build/clothing_carry_recovery_tests.json').write_text(json.dumps(dict(exit_code=p.returncode,output=p.stdout,stderr=p.stderr,native_game_executed=False),indent=2),encoding='utf8');raise SystemExit(p.returncode)
