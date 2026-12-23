from pathlib import Path
import subprocess,sys,json
B=Path(__file__).resolve().parents[1]
csc=r'C:\Windows\Microsoft.NET\Framework\v3.5\csc.exe'
native=B/'build/RemovalNativeBoundary.dll';exe=B/'build/ModRemovalTests.exe'
commands=[[csc,'/nologo','/target:library',f'/out:{native}',str(B/'tests/ModRemovalBoundary.cs')],[csc,'/nologo',f'/reference:{native}',f'/out:{exe}',str(B/'src/ModRemoval.cs'),str(B/'tests/ModRemovalTests.cs')],[str(exe)]]
for command in commands:
 p=subprocess.run(command,capture_output=True,text=True);print(p.stdout,p.stderr)
 if p.returncode:sys.exit(p.returncode)
(B/'build/mod_removal_tests.json').write_text(json.dumps(dict(exit_code=0,output=p.stdout,native_game_executed=False,production='src/ModRemoval.cs'),indent=2))
