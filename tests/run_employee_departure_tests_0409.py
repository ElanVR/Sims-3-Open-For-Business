"""0.40.9: production EmployeeDeparture (staff sent home really leave) on doubled native boundaries."""
from pathlib import Path
import subprocess
B=Path(__file__).resolve().parents[1]
s=(B/'src/BusinessSession.cs').read_text(encoding='utf8');body=''
for name in ('EmployeeDeparture','CustomerSendHome'):
 a=s.index('public static class '+name);z=s.index('{',a)+1;depth=1
 while depth:depth+=(s[z]=='{')-(s[z]=='}');z+=1
 body+=s[a:z]
host=B/'build/EmployeeDepartureHost0409.cs';host.write_text('using System.Collections.Generic;namespace Elanvr.OpenForBusiness{'+body+'}',encoding='utf8')
exe=B/'build/EmployeeDepartureTests0409.exe'
p=subprocess.run([r'C:\Windows\Microsoft.NET\Framework\v3.5\csc.exe','/nologo','/nowarn:0649','/out:'+str(exe),str(host),str(B/'tests/EmployeeDepartureTests0409.cs')],capture_output=True,text=True);print(p.stdout,p.stderr)
if p.returncode:raise SystemExit(p.returncode)
p=subprocess.run([str(exe)],capture_output=True,text=True);print(p.stdout,p.stderr);raise SystemExit(p.returncode)
