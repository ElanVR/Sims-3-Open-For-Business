from pathlib import Path
import subprocess,json,sys
B=Path(__file__).resolve().parents[1];exe=B/'build/TicketVenueTests.exe'
files=[B/'tests/TicketVenueTests.cs']+[B/'src'/name for name in ['TicketVenueValue.cs','TicketAdmissionRules.cs','OriginalCustomerTuning.cs']]
p=subprocess.run([r'C:\Windows\Microsoft.NET\Framework\v3.5\csc.exe','/nologo','/out:'+str(exe)]+list(map(str,files)),capture_output=True,text=True)
if not p.returncode:p=subprocess.run([str(exe)],capture_output=True,text=True)
print(p.stdout,p.stderr);(B/'build/ticket_venue_tests.json').write_text(json.dumps(dict(exit_code=p.returncode,output=p.stdout,stderr=p.stderr,native_game_executed=False),indent=2));sys.exit(p.returncode)
