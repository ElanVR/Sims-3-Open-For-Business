from pathlib import Path
import subprocess,sys,json,hashlib
B=Path(__file__).resolve().parents[1]
files=['tests/ClothingSelectedTrialTests.cs','tests/ClothingUiNativeDoubles.cs','tests/ClothingCollectionTests.cs','src/ClothingCollection.cs','src/ClothingRules.cs','src/ClothingDelivery.cs','src/ClothingCollectionDialog.cs','src/ClothingCart.cs','src/ClothingTrial.cs','src/Transaction.cs','build/ClothingCollectionProductionMembers.cs']
exe=B/'build/ClothingSelectedTrialTests.exe';p=subprocess.run([r'C:\Windows\Microsoft.NET\Framework\v3.5\csc.exe','/nologo','/main:ClothingSelectedTrialTests',f'/out:{exe}']+[str(B/n)for n in files],capture_output=True,text=True);print(p.stdout,p.stderr)
if p.returncode:raise SystemExit(p.returncode)
p=subprocess.run([str(exe)],cwd=B,capture_output=True,text=True);print(p.stdout,p.stderr);report=dict(exit_code=p.returncode,output=p.stdout,stderr=p.stderr,native_game_executed=False,production_sources={f:hashlib.sha256((B/f).read_bytes()).hexdigest()for f in files if f.startswith('src/')});(B/'build/clothing_selected_trial_tests.json').write_text(json.dumps(report,indent=2),encoding='utf8');raise SystemExit(p.returncode)
