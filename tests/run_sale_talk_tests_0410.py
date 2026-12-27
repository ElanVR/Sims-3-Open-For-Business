"""0.40.10: runs the production "can't afford" methods and the Servo tune-up class with simulator doubles."""
from pathlib import Path
import subprocess,sys
B=Path(__file__).resolve().parents[1];s=(B/'src/CustomerAttention.cs').read_text(encoding='utf8')
def method(sign):
 a=s.index(sign);z=s.index('{',a)+1;depth=1
 while depth:depth+=(s[z]=='{')-(s[z]=='}');z+=1
 return s[a:z]
host=B/'build/CantAffordHost.cs'
host.write_text('using Sims3.Gameplay.Actors;using Sims3.Gameplay.Socializing;namespace Elanvr.OpenForBusiness{public static class CustomerAttention{'+method('public static bool CannotPay')+method('public static void ApplyCantAfford')+'}}',encoding='utf8')
def run(name,files):
 exe=B/'build'/(name+'.exe');p=subprocess.run([r'C:\Windows\Microsoft.NET\Framework\v3.5\csc.exe','/nologo',f'/out:{exe}',*[str(B/x)for x in files]],capture_output=True,text=True,encoding='cp850',errors='replace');print(p.stdout,p.stderr)
 return p.returncode or subprocess.call([str(exe)])
a=run('SaleTalkTests0410',[host,'tests/SaleTalkTests0410.cs','src/CustomerSalesRules.cs','src/CustomerRules.cs','src/OriginalCustomerTuning.cs','src/WorkbenchServoRules.cs','src/WorkbenchServoTuneUp.cs'])
b=run('BusinessMemoriesTests0410',['tests/BusinessMemoriesTests0410.cs','src/BusinessMemories.cs','src/WorkbenchToyRules.cs'])
c=run('BusinessTransferTests0410',['tests/BusinessTransferTests0410.cs','src/BusinessTransfer.cs','src/BusinessSuccession.cs'])
def cut(name,sign):
 t=(B/'src'/name).read_text(encoding='utf8');a=t.index(sign);z=t.index('{',a)+1;depth=1
 while depth:depth+=(t[z]=='{')-(t[z]=='}');z+=1
 return t[a:z]
rules=B/'build/ToyRulesHost.cs'
rules.write_text('using System;namespace Sims3.Gameplay.Objects.ElanvrBusiness{'+cut('LemonadeService.cs','public static class LemonadeRules')+'}namespace Elanvr.OpenForBusiness{public static class WorkbenchCatalog{'+cut('WorkbenchCatalog.cs','public static int SaleValue')+'}}',encoding='utf8')
d=run('ToyRulesTests0410',[rules,'tests/ToyRulesTests0410.cs','src/WorkbenchToyRules.cs','src/WorkbenchRobotRules.cs','src/WorkbenchServoRules.cs'])
sys.exit(a or b or c or d)
