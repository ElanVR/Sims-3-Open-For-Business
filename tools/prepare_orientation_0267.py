"""Snapshot the accepted package before correcting clothing world-object axes."""
from pathlib import Path
import json,hashlib,shutil
B=Path(__file__).resolve().parents[1]
O=Path('D:/TS3_Modding_Build/OFB/booth_orientation_0_26_7')
def sha(p):
 h=hashlib.sha256()
 with Path(p).open('rb')as f:
  for block in iter(lambda:f.read(1048576),b''):h.update(block)
 return h.hexdigest()
def main():
 d=O/'baseline';d.mkdir(exist_ok=False)
 current=json.loads((B/'.project/current_release.json').read_text(encoding='utf8'));assert current['version']=='0.26.6'
 assert sha(Path(current['installation']['installed_package']))==current['sha256']
 for n in ['current_release.json','current_resource_lock.json','current_sources.json']:shutil.copyfile(B/'.project'/n,d/n)
 for file in ['modules/clothing/objects/clothing_racks/scripts/ClothingRackUse.cs','modules/core/lifecycle/Bootstrap.cs','tools/build_clothing_objects.py','tools/build_clothing_animations.py','tools/verify_clothing_objects.py','tests/ClothingBoothEngineDoubles.cs','tests/ClothingBoothFlowTests.cs']:
  shutil.copyfile(B/file,d/Path(file).name)
 shutil.copyfile(Path(current['package']).parent/'compile_manifest.json',d/'compile_manifest.json')
 (O/'manifest.json').write_text(json.dumps(dict(version='0.26.7',baseline=current,resources=[],in_game_tested=False),indent=2),encoding='utf8')
 print('0.26.6 package and clothing source/exporters preserved.')
if __name__=='__main__':main()
