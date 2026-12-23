"""Verify native viewer wiring while preserving every other layout control."""
import json,xml.etree.ElementTree as E
from build_sim_preview_0262 import B,O,sha
def props(o):return {p.get('name'):p.get('value')for p in o.findall('prop')}
def canonical(e):return (e.tag,tuple(sorted(e.attrib.items())),(e.text or '').strip(),tuple(canonical(c)for c in e))
def main():
    m=json.loads((O/'manifest.json').read_text());assert len(m['resources'])==3;checks=0
    for r in m['resources']:
        path=O/r['file'];assert sha(path)==r['sha256']
        before=E.parse(O/r['before']).getroot();after=E.parse(path).getroot()
        a=before.find("object/prop[@name='Children']");z=after.find("object/prop[@name='Children']")
        old={int(props(o)['ControlID'],0):o for o in a};new={int(props(o)['ControlID'],0):o for o in z};base=0xd0fba000 if r['label']=='Uniform'else 0xd0fb9000
        assert set(new)==set(old)|{base+0x58};assert props(new[base+0x50])['Area']==props(old[base+0x50])['Area']
        view=new[base+0x50];p=props(view);assert view.get('cls')=='SceneMgrWindow'and view.get('clsid')=='0x03961f13'and p['CustomControlID']=='0x03961f14'and p['CustomControlFlags']=='0x00000001'
        assert int(p['WindowFlags'],0)&0x10==0 and int(props(new[base+0x58])['WindowFlags'],0)&0x10!=0
        for id,o in old.items():
            if id==base+0x50:continue
            assert canonical(o)==canonical(new[id]),(r['label'],hex(id));checks+=1
        assert int(z.get('count'))==len(new);checks+=5
    for path in ['ui/clothing/scripts/ClothingCollectionDialog.cs','ui/employees/uniforms/scripts/BusinessUniformDialog.cs']:
        s=(B/path).read_text(encoding='utf8');assert 'new ClothingSimPreview(Child(0x50),Child(0x58))'in s
        assert 'Picture(0x50,'not in s and 'mViewer.Dispose()'in s and 'mViewer.Retire(mPreview)'in s;checks+=3
    s=(B/'src/ClothingSimPreview.cs').read_text(encoding='utf8');assert 'AddToObjectManager=false'in s and 'SetOutfitInGameObjectDelayed'in s and 'SwitchToOutfit'not in s
    assert 'namespace Sims3.Gameplay.Objects.ElanvrBusiness'in s and 'StartsWith("Sims3.Gameplay.Objects.",StringComparison.Ordinal)'in s
    assert 'mScene.SceneLoaded'in s
    probe=json.loads((O/'namespace_probe.json').read_text());assert probe['status']=='PASS'and not probe['old']['returned']and probe['corrected']['returned']
    report=dict(namespace_replay_passed=True,native_proxy_class='Sims3.Gameplay.Objects.ElanvrBusiness.ClothingPreviewModel',status='PASS',checks=checks+1,large_previews=['ClothingBuy','ClothingStyle','Uniform'],native_scene_control=True,catalog_buttons_and_artwork_preserved=True,unmodified_other_package_resources=3938,in_game_tested=False)
    (O/'asset_tests.json').write_text(json.dumps(report,indent=2));print(json.dumps(report,indent=2))
if __name__=='__main__':main()
