"""0.40.10: bar, barista and DJ posts and wholesale, with the production files and a simulated game."""
import subprocess,sys
from pathlib import Path
B=Path(__file__).resolve().parents[1];exe=B/'build/VenuePostsTests0410.exe';exe.parent.mkdir(exist_ok=True)
p=subprocess.run([r'C:\Windows\Microsoft.NET\Framework\v4.0.30319\csc.exe','/nologo','/out:'+str(exe)]+[str(B/f)for f in('tests/VenuePostsTests0410.cs','src/VenueRules.cs','src/VenuePosts.cs','src/WorkbenchWholesale.cs')],capture_output=True,text=True,errors='replace')
if p.returncode:sys.exit(p.stdout[-3000:])
r=subprocess.run([str(exe)],capture_output=True,text=True,errors='replace');print((r.stdout+r.stderr)[-2000:]);sys.exit(r.returncode)
