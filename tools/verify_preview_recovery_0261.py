"""Check the released UI resources, not just a permissive managed mock."""
from pathlib import Path
import json,hashlib,xml.etree.ElementTree as E
B=Path(__file__).resolve().parents[1];O=Path('D:/TS3_Modding_Build/OFB/sim_preview_0_26_1');OLD=Path('D:/TS3_Modding_Build/OFB/sim_preview_0_26_0')
def sha(p):return hashlib.sha256(p.read_bytes()).hexdigest()
def key(r):return r['type'],r['group'],r['instance']
def main():
 m=json.loads((O/'manifest.json').read_text());assert len(m['resources'])==3
 for r in m['resources']:
  p=O/r['file'];assert sha(p)==r['sha256']==sha(OLD/'baseline'/p.name)
  tree=E.parse(p);assert not any(o.get('cls')=='SceneMgrWindow'for o in tree.iter('object'))
  base=0xd0fba000 if r['label']=='Uniform'else 0xd0fb9000
  view=next(o for o in tree.iter('object')if o.find("prop[@name='ControlID']")is not None and int(o.find("prop[@name='ControlID']").get('value'),0)==base+0x50)
  assert view.get('cls')=='Window'
 for f in ['ClothingCollectionDialog.cs','BusinessUniformDialog.cs']:
  assert sha(B/'src'/f)==sha(OLD/'baseline'/f)
 bootstrap=(B/'src/Bootstrap.cs').read_bytes();assert bootstrap==(OLD/'baseline/Bootstrap.cs').read_bytes().replace(b'0.25.3',b'0.26.1')
 rows=json.loads((B/'.project/current_sources.json').read_text());assert len(rows)==157
 for r in rows:
  s=(B/r['old']).read_text(encoding='utf8');assert 'BabyMakerSceneWindow'not in s and 'ClothingPreviewModel'not in s and 'ClothingSimPreview'not in s
 assert not(B/'src/ClothingSimPreview.cs').exists()
 report=dict(status='PASS',three_layouts_exactly_restored_to_stable=True,dialog_sources_exactly_restored=True,production_sources=157,cas_scene_controls_in_clothing_modals=0,preview_native_factory_calls=0,embedded_3d_enabled=False,in_game_tested=False)
 (O/'asset_tests.json').write_text(json.dumps(report,indent=2));print(json.dumps(report,indent=2))
if __name__=='__main__':main()
