"""Preserve the accepted 0.26.5 before separating plan/change wardrobe flows."""
from pathlib import Path
import hashlib,json,shutil
B=Path(__file__).resolve().parents[1]
O=Path('D:/TS3_Modding_Build/OFB/wardrobe_0_26_6')
def sha(p):return hashlib.sha256(p.read_bytes()).hexdigest()
def main():
 current=json.loads((B/'.project/current_release.json').read_text(encoding='utf8'))
 assert current['version']=='0.26.5'
 assert sha(Path(current['installation']['installed_package']))==current['sha256']
 observed=dict(version='0.26.5',status='user_confirmed_visible_and_improved',user_report='ya se ve bastante bien! me encanta!',evidence='C:/Users/adaf2/AppData/Local/Temp/elanvr-clipboard-c1ea117d-8648-4bad-ae0d-b93828bae83f.png',all_three_menu_lifecycles_verified=False,game_controlled_by_agent=False)
 previous=Path('D:/TS3_Modding_Build/OFB/sim_preview_0_26_5/visual_validation.json')
 previous.write_text(json.dumps(observed,indent=2),encoding='utf8')
 current['native_render_status']=observed['status'];current['user_testing_preferred']=True
 (B/'.project/current_release.json').write_text(json.dumps(current,indent=2),encoding='utf8')
 d=O/'baseline';d.mkdir(parents=True,exist_ok=False)
 for name in ['current_release.json','current_resource_lock.json','current_sources.json']:
  shutil.copyfile(B/'.project'/name,d/name)
 for file in ['modules/clothing/logic/ClothingAccess.cs','modules/clothing/logic/ClothingWardrobe.cs','modules/core/lifecycle/Bootstrap.cs','ui/shared/sim_preview/scripts/ClothingSimPreview.cs','tests/ClothingCategoryPickerTests.cs','tests/ClothingBoothFlowTests.cs','tests/ClothingBoothEngineDoubles.cs','tests/run_clothing_booth_tests.py','tests/run_clothing_collection_tests.py','tests/ClothingCollectionTests.cs']:
  shutil.copyfile(B/file,d/Path(file).name)
 (O/'manifest.json').write_text(json.dumps(dict(version='0.26.6',candidate=True,baseline=current,resources=[],in_game_tested=False),indent=2),encoding='utf8')
 print('Accepted 0.26.5 preserved; wardrobe-only stage ready.')
if __name__=='__main__':main()
