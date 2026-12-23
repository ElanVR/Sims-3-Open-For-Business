from pathlib import Path
import subprocess,json,sys
B=Path(__file__).resolve().parents[1];O=Path('D:/TS3_Modding_Build/OFB/awning_tool_0_22_0');exe=O/'AwningRuntimeTests.exe'
sources=['src/AwningGrid.cs','src/AwningBuilder.cs','src/AwningCatalog.cs','tests/AwningRuntimeBoundary.cs','tests/AwningRuntimeTests.cs']
run=subprocess.run(['C:/Windows/Microsoft.NET/Framework/v3.5/csc.exe','/nologo','/out:'+str(exe),*[str(B/p)for p in sources]],capture_output=True,text=True)
if run.returncode==0:run=subprocess.run([str(exe)],capture_output=True,text=True)
print(run.stdout,run.stderr);(O/'runtime_tests.json').write_text(json.dumps(dict(status='PASS'if run.returncode==0 else'FAIL',exit_code=run.returncode,output=run.stdout,stderr=run.stderr,game_executed=False,production_sources=sources[:3]),indent=2),encoding='utf8');raise SystemExit(run.returncode)
