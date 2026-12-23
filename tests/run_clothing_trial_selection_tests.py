from pathlib import Path
import subprocess,sys,json
B=Path(__file__).resolve().parents[1]
files=['tests/ClothingTrialSelectionTests.cs','tests/ClothingCollectionTests.cs','src/ClothingTrialSelection.cs','src/ClothingCollection.cs','src/ClothingRules.cs','src/ClothingDelivery.cs','src/Transaction.cs','build/ClothingCollectionProductionMembers.cs']
exe=B/'build/ClothingTrialSelectionTests.exe';p=subprocess.run([r'C:\Windows\Microsoft.NET\Framework\v3.5\csc.exe','/nologo','/main:ClothingTrialSelectionTests',f'/out:{exe}']+[str(B/n)for n in files],capture_output=True,text=True);print(p.stdout,p.stderr)
if p.returncode:raise SystemExit(p.returncode)
p=subprocess.run([str(exe)],capture_output=True,text=True);print(p.stdout,p.stderr);(B/'build/clothing_trial_selection_tests.json').write_text(json.dumps(dict(exit_code=p.returncode,output=p.stdout,stderr=p.stderr,native_game_executed=False),indent=2),encoding='utf8');raise SystemExit(p.returncode)
