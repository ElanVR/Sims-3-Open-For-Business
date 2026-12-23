"""Native clothing UI button states and Human-species cart acceptance."""
from pathlib import Path
import sys,json,hashlib,subprocess
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B/'tools'),str(B/'tests'),str(B)]
import verify_clothing_0_19_4 as regression
FEATURES=[('ClothingNativeSelectionCart','tests/run_clothing_ui_selection_tests.py'),('ClothingNativeButtonLayouts','tests/verify_clothing_button_layouts_0_19_5.py')]
def sha(p):return hashlib.sha256(p.read_bytes()).hexdigest()
def inputs():
 result=regression.inputs();paths=[B/'tools'/n for n in ['verify_clothing_0_19_5.py','build_clothing_0_19_5.py','build_clothing_ui_0_19_5.py']]
 paths += [B/'docs/ROPA_UI_CARRITO_0_19_5.md',B/'research/clothing/native/Sims3.UI.DrawableBase.decompiled.cs',B/'research/clothing/native/Sims3.UI.Button.decompiled.cs',B/'research/clothing/native/Sims3.SimIFace.CAS.CASAgeGenderFlags.decompiled.cs',B/'research/clothing/native/OutfitUtils.cs',B/'local_ts3_clothing_ui_0_19_5/manifest.json']
 paths += [B/'local_ts3_clothing_ui_0_19_5'/r['file']for r in json.loads((B/'local_ts3_clothing_ui_0_19_5/manifest.json').read_text(encoding='utf8'))['resources']]
 result.update({p.relative_to(B).as_posix():sha(p)for p in paths});return result
def main():
 before=inputs();regression.main();reports=json.loads((B/'build/clothing_0_19_4_tests.json').read_text(encoding='utf8'))
 for name,file in FEATURES:
  p=subprocess.run([sys.executable,str(B/file)],capture_output=True,text=True);reports.append(dict(name=name,exit_code=p.returncode,output=p.stdout,stderr=p.stderr));print(name,p.returncode,p.stdout,p.stderr,flush=True)
 report=B/'build/clothing_0_19_5_tests.json';report.write_text(json.dumps(reports,indent=2),encoding='utf8')
 if any(r['exit_code']for r in reports)or before!=inputs():raise ValueError('Failed regression or changed verification inputs')
 (B/'build/clothing_0_19_5_stamp.json').write_text(json.dumps(dict(status='PASS',version='0.19.5',assembly_sha256=sha(B/'build/Elanvr_OpenForBusiness.dll'),report_sha256=sha(report),inputs=before,test_suites=len(reports),native_game_executed=False),indent=2),encoding='utf8');print('Clothing UI states/cart gate PASS; suites=',len(reports))
if __name__=='__main__':main()
