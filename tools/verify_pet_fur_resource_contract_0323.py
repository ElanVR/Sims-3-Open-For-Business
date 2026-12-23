"""Verify native fur profile resources and the original button semantics."""
from pathlib import Path
import sys,json,hashlib,re
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B),str(B/'tools')]
from dbpf import read_index,read_namemap,read_resource
from package_mod import fnv
O=Path('D:/TS3_Modding_Build/OFB/pet_buy_ui_0_32_3');R=O/'research/marking_names'
def sha(data):return hashlib.sha256(data).hexdigest()
def main():
 p=Path('D:/The Sims 3 Ultimate Collection/The Sims 3 Pets/GameData/Shared/Packages/FullBuild0_p10.package');entries=read_index(p);names=read_namemap(p,entries);by={e[:3]:e for e in entries}
 maps=[]
 for name in ['adBody_fur_fine','adBody_fur_medFine','adBody_fur_med','adBody_fur_medCoarse','adBody_fur_coarse']:
  key=(0x00b2d882,0x48000000,fnv(name));assert key in by;maps.append(dict(name=name,tgi=list(key),sha256=sha(read_resource(p,by[key]))))
 expected={0x3593DE2F826FD4CD:'Short',0xF92F4A45D6B23F80:'Havanese',0x081E26D4E1982C70:'Terrier',0xF1FABD399324E0FE:'Schnauzer',0x74B34BD8CC3BAA23:'LongCombed',0xD0668A7EC6417873:'Long',0xADD8A6DA4D2377C8:'GoldenRetriever',0xA78E02437415325D:'Collie',0xEC24429BA740F734:'Fluff',0xB62A1C5131A75B7D:'Samoyed',0x494FAAB0D05D53DD:'ChowChow',0x9D6DEABA42F63CC9:'Pomeranian',0x71353C9A6661CD16:'Poodle',0xBD5E989C782CE16C:'Bichon',0xE647A993E62BD1DD:'TerrierKerryBlue'}
 shapes=[]
 for instance,name in expected.items():
  matches=[e for e in entries if e[0]==0x93d84841 and e[2]==instance];assert len(matches)==1 and names[instance]==name,(hex(instance),name,names.get(instance));e=matches[0];shapes.append(dict(name=name,tgi=list(e[:3]),sha256=sha(read_resource(p,e))))
 original=(O/'research/FEEDBAA5_original.txt').read_text(encoding='utf8');semantics=[]
 for image,caption in [(0xfeef2002,'Smooth'),(0xfeef2000,'Shag'),(0xfeef2003,'Flowing'),(0xfeef2001,'Furry'),(0xfeef2004,'Curly')]:
  lines=[x for x in original.splitlines()if f'image={{499db772,{image:08x}}}'in x];assert lines and all(f'caption="{caption}"'in x for x in lines);semantics.append(dict(image=image,caption=caption,occurrences=len(lines)))
 assert [r['occurrences']for r in semantics]==[2,1,2,2,1]
 native=(R/'CAPFurShapes.cs').read_text(encoding='utf8');assert 'dictionary.Add(furBlend, CAPCCMAdvanced.kMaxHairLength)'in native
 native=(R/'CAPCCMAdvanced.cs').read_text(encoding='utf8');assert 'public static float kMaxHairLength = 1.5f;'in native and 'private static float kMaxCurls = 3f;'in native and 'private static float kMaxCurlSize = 1.5f;'in native
 report=dict(status='PASS',package=str(p),original_layout_semantics=semantics,native_maps=maps,native_shapes=shapes,profiles_are_ts3_adaptation=True,native_game_tested=False)
 (R/'fur_resource_contract.json').write_text(json.dumps(report,indent=2),encoding='utf8');print('PASS:5nativeDDS,15namedfurshapes,original5dog/3catbuttonsemantics; native engine/render not executed.')
if __name__=='__main__':main()
