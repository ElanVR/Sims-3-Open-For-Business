"""0.40.9: production BusinessSession hand-over (a reset Sim must not close the business) on doubled native boundaries."""
from pathlib import Path
import subprocess
B=Path(__file__).resolve().parents[1]
s=(B/'src/BusinessSession.cs').read_text(encoding='utf8');a=s.index('public override void Destructor()');z=s.index('private void Rejoin(Sim sim)');z=s.index('\n',z)
host=B/'build/SessionHandoverHost0409.cs';host.write_text('using System.Collections.Generic;namespace Elanvr.OpenForBusiness{public sealed partial class BusinessSession{'+s[a:z]+'}}',encoding='utf8')
exe=B/'build/SessionHandoverTests0409.exe'
p=subprocess.run([r'C:\Windows\Microsoft.NET\Framework\v3.5\csc.exe','/nologo','/nowarn:0649','/out:'+str(exe),str(host),str(B/'tests/SessionHandoverTests0409.cs')],capture_output=True,text=True);print(p.stdout,p.stderr)
if p.returncode:raise SystemExit(p.returncode)
p=subprocess.run([str(exe)],capture_output=True,text=True);print(p.stdout,p.stderr);raise SystemExit(p.returncode)
