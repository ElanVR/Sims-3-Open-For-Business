from pathlib import Path
import sys,json,subprocess,hashlib
B=Path(__file__).resolve().parents[1];O=Path('D:/TS3_Modding_Build/OFB/sim_preview_0_26_5');exe=O/'SimPreviewTests.exe'
sources=['src/ClothingSimPreview.cs','tests/SimPreviewNativeBoundary0265.cs','tests/SimPreviewTests0265.cs']
p=subprocess.run(['C:/Windows/Microsoft.NET/Framework/v3.5/csc.exe','/nologo','/out:'+str(exe)]+[str(B/f)for f in sources],capture_output=True,text=True);print(p.stdout,p.stderr)
if not p.returncode:p=subprocess.run([str(exe)],capture_output=True,text=True);print(p.stdout,p.stderr)
(O/'runtime_tests.json').write_text(json.dumps(dict(status='PASS'if not p.returncode else'FAIL',exit_code=p.returncode,output=p.stdout,stderr=p.stderr,sources={f:hashlib.sha256((B/f).read_bytes()).hexdigest()for f in sources},in_game_tested=False),indent=2));sys.exit(p.returncode)
