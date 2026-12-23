from pathlib import Path
import subprocess,sys
B=Path(__file__).resolve().parents[1];exe=B/'build/CustomerDutyTests.exe'
p=subprocess.run([r'C:\Windows\Microsoft.NET\Framework\v3.5\csc.exe','/nologo','/out:'+str(exe)]+[str(B/f)for f in ['tests/CustomerDutyTests.cs','src/CustomerDuty.cs','src/EmployeeDuty.cs']],capture_output=True,text=True);print(p.stdout,p.stderr)
if not p.returncode:p=subprocess.run([str(exe)],capture_output=True,text=True);print(p.stdout,p.stderr)
sys.exit(p.returncode)
