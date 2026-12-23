from pathlib import Path
import json,subprocess,sys
B=Path(__file__).resolve().parents[1];O=Path('D:/TS3_Modding_Build/OFB/sim_preview_0_26_2');exe=O/'ClothingPreviewDialogTests.exe'
ui=O/'ClothingUiBoundary.cs';ui.write_text((B/'tests/ClothingUiNativeDoubles.cs').read_text().replace('"assets/"+layout','@"D:\\TS3_Modding_Build\\OFB\\sim_preview_0_26_2\\after\\"+layout'))
files=['tests/ClothingPreviewDialogTests.cs','tests/ClothingUiFlowTests.cs','tests/ClothingCollectionTests.cs','src/ClothingCollection.cs','src/ClothingRules.cs','src/ClothingDelivery.cs','src/ClothingCollectionDialog.cs','src/ClothingCart.cs','src/Transaction.cs','build/ClothingCollectionProductionMembers.cs']
p=subprocess.run(['C:/Windows/Microsoft.NET/Framework/v3.5/csc.exe','/nologo','/main:ClothingPreviewDialogTests','/out:'+str(exe)]+[str(ui)]+[str(B/f)for f in files],capture_output=True,text=True);print(p.stdout,p.stderr)
if not p.returncode:p=subprocess.run([str(exe)],cwd=B,capture_output=True,text=True);print(p.stdout,p.stderr)
(O/'dialog_tests.json').write_text(json.dumps(dict(status='PASS'if p.returncode==0 else'FAIL',exit_code=p.returncode,output=p.stdout,stderr=p.stderr,in_game_tested=False),indent=2));sys.exit(p.returncode)
