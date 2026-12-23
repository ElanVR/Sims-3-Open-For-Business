from pathlib import Path
import subprocess,sys,json,hashlib
B=Path(__file__).resolve().parents[1]
# Existing collection suite supplies only native CAS/engine doubles. Its Main
# is not selected; this executable runs the complete production dialog class.
gen=B/'build/ClothingCollectionProductionMembers.cs'
if not gen.exists():raise RuntimeError('Run collection production tests first')
files=['tests/ClothingUiSelectionTests.cs','tests/ClothingUiFlowTests.cs','tests/ClothingUiNativeDoubles.cs','tests/ClothingCollectionTests.cs','src/ClothingCollection.cs','src/ClothingRules.cs','src/ClothingDelivery.cs','src/ClothingCollectionDialog.cs','src/ClothingCart.cs','src/Transaction.cs']
exe=B/'build/ClothingUiSelectionTests.exe';p=subprocess.run([r'C:\Windows\Microsoft.NET\Framework\v3.5\csc.exe','/nologo','/main:ClothingUiSelectionTests',f'/out:{exe}',str(gen)]+[str(B/file)for file in files],capture_output=True,text=True);print(p.stdout,p.stderr)
if p.returncode:sys.exit(p.returncode)
p=subprocess.run([str(exe)],cwd=B,capture_output=True,text=True);print(p.stdout,p.stderr)
(B/'build/clothing_ui_0_19_5_selection_tests.json').write_text(json.dumps(dict(exit_code=p.returncode,stdout=p.stdout,stderr=p.stderr,native_game_executed=False,production_sources={f:hashlib.sha256((B/f).read_bytes()).hexdigest()for f in files if f.startswith('src/')}),indent=2),encoding='utf8');sys.exit(p.returncode)
