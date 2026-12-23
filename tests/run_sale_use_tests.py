from pathlib import Path
import sys,subprocess,json,hashlib
B=Path(__file__).resolve().parents[1];O=Path('D:/TS3_Modding_Build/OFB/commercial_motion_0_25_3');C='C:/Windows/Microsoft.NET/Framework/v3.5/csc.exe'
dll=O/'native/SaleUseNativeBoundary.dll';exe=O/'SaleUseTests.exe'
for cmd in [[C,'/nologo','/target:library','/out:'+str(dll),str(B/'tests/SaleUseNativeBoundary.cs')],[C,'/nologo','/reference:'+str(dll),'/out:'+str(exe),str(B/'src/SaleUse.cs'),str(B/'src/DisplayRouting.cs'),str(B/'tests/SaleUseTests.cs')]]:
 p=subprocess.run(cmd,capture_output=True,text=True);print(p.stdout,p.stderr);assert p.returncode==0
# Keep the assembly beside the host; it is a separate boundary so assembly-based
# commerce filtering is exercised against genuinely external definitions.
(O/dll.name).write_bytes(dll.read_bytes());p=subprocess.run([str(exe)],capture_output=True,text=True);print(p.stdout,p.stderr)
sources={f:hashlib.sha256((B/f).read_bytes()).hexdigest()for f in ['src/SaleUse.cs','src/DisplayRouting.cs','tests/SaleUseNativeBoundary.cs','tests/SaleUseTests.cs']}
(O/'runtime_tests.json').write_text(json.dumps(dict(status='PASS'if p.returncode==0 else'FAIL',exit_code=p.returncode,output=p.stdout,stderr=p.stderr,sources=sources,in_game_tested=False),indent=2));sys.exit(p.returncode)
