"""Production feature/regression gate. No Windows/game control or save edits."""
from pathlib import Path
import sys,json,hashlib,subprocess
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B/'tools'),str(B/'tests'),str(B)]
import verify_mixed_business_0_18_0 as regression
FEATURES=[('ClothingCollectionTests','tests/run_clothing_collection_tests.py'),('ClothingAccessTests','tests/run_clothing_access_tests.py'),('ClothingCommunityTests','tests/run_clothing_community_tests.py'),('ClothingShoppingFlowTests','tests/run_clothing_shopping_flow_tests.py'),('ModRemovalTests','tests/run_mod_removal_tests.py'),('ClothingBoothFlowTests','tests/run_clothing_booth_tests.py'),('ClothingCategoryPickerTests','tests/run_clothing_category_picker_tests.py'),('ClothingDiagnosticEpisodeTests','tests/run_clothing_diagnostic_episode_tests.py'),('ClothingNativeLifecycleAudit','tests/verify_clothing_native_lifecycle.py'),('ClothingExtensionResources','tests/verify_clothing_extensions_0_19_0.py'),('ClothingGraphTopology','tests/verify_clothing_animations.py','--topology-only')]
def sha(p):return hashlib.sha256(p.read_bytes()).hexdigest()
def inputs():
 paths=[p for folder in ['src','tests']for p in(B/folder).glob('*')if p.suffix in('.cs','.py','.tsv')]
 paths += [B/'tools'/name for name in ['verify_clothing_0_19_0.py','build_clothing_0_19_0.py','prepare_clothing_0_19_0.py','ClothingPriceTool.cs','build_clothing_collection_ui.py','build_clothing_extensions_0_19_0.py','verify_mixed_business_0_18_0.py','build_mixed_business_0_18_0.py']]
 paths += [B/'assets/Elanvr.OpenForBusiness.ClothingCollection.xml',B/'docs/ROPA_ADQUIRIDA_Y_RETIRADA_0_19_0.md']
 for folder in ['local_ts3_clothing_collection','local_ts3_clothing_extensions','local_ts3_clothing_catalog_0_19_0']:
  manifest=B/folder/'manifest.json';paths.append(manifest)
  paths += [B/folder/r['file']for r in json.loads(manifest.read_text(encoding='utf8'))['resources']]
 return {p.relative_to(B).as_posix():sha(p)for p in sorted(set(paths))}
def main():
 before=inputs();regression.main();reports=json.loads((B/'build/mixed_business_0_18_0_tests.json').read_text())
 for name,path,*args in FEATURES:
  p=subprocess.run([sys.executable,str(B/path)]+args,capture_output=True,text=True);print(name,p.returncode,p.stdout,p.stderr,flush=True);reports.append(dict(name=name,exit_code=p.returncode,output=p.stdout,stderr=p.stderr))
 report=B/'build/clothing_0_19_0_tests.json';report.write_text(json.dumps(reports,indent=2),encoding='utf8')
 if any(r['exit_code']for r in reports)or before!=inputs():raise ValueError('Failed feature/regression or inputs changed during gate')
 stamp=dict(status='PASS',version='0.19.0',assembly_sha256=sha(B/'build/Elanvr_OpenForBusiness.dll'),report_sha256=sha(report),inputs=before,test_suites=len(reports),native_game_executed=False)
 (B/'build/clothing_0_19_0_stamp.json').write_text(json.dumps(stamp,indent=2),encoding='utf8');print('Clothing 0.19.0 gate PASS; suites=',len(reports))
if __name__=='__main__':main()
