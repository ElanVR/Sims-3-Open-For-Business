"""Read original TS2 Pets display resources into an isolated versioned stage."""
from pathlib import Path
import sys,json,hashlib
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B/'tools'),str(B)]
from ts2_reader import Package
from animation_catalog import sg_name
O=Path('D:/TS3_Modding_Build/OFB/pet_shops_0_32_0');A=O/'research/assets'
GAME=Path('D:/SteamLibrary/steamapps/common/The Sims 2 Legacy Collection')
SCENE={0xAC4F8687,0xE519C933,0x1C4A276C,0x49596978,0x1C0532FA,0xED534136,0xFB00791E}
def main():
 A.mkdir(parents=True,exist_ok=True);records={};scans=[]
 def save(p,e,n,raw):
  file=A/('%08X_%08X_%016X.bin'%e[:3]);file.write_bytes(raw);records[n.lower()]=dict(name=n,file=str(file),package=str(p.path),tgi=list(e[:3]),sha256=hashlib.sha256(raw).hexdigest())
 paths=sorted((GAME/'EP4/TSData/Res/3D').glob('Objects*.package'))
 for path in paths:
  p=Package(path);count=0
  for e in p.entries:
   if e[0] not in SCENE:continue
   raw=p.read(e);n=sg_name(raw)
   if n and n.lower().startswith('displaycasepet'):save(p,e,n,raw);count+=1
  scans.append(dict(package=str(path),matched=count));print(path.name,count,flush=True)
 needed=set()
 for r in list(records.values()):
  if r['name'].lower().endswith('_txmt'):
   raw=Path(r['file']).read_bytes();key=b'stdMatBaseTextureName';pos=raw.find(key)
   if pos>=0:
    pos+=len(key);n=raw[pos];v=raw[pos+1:pos+1+n].decode('ascii').split('!')[-1];needed.add((v if v.lower().endswith('_txtr')else v+'_txtr').lower())
 for ep,folder in [('EP4','3D'),('EP3','3D'),('Base','Sims3D')]:
  for path in sorted((GAME/ep/'TSData/Res'/folder).glob('Objects*.package')):
   missing=needed-set(records)
   if not missing:break
   p=Package(path)
   for e in p.entries:
    if e[0] not in [0x1C4A276C,0xED534136]:continue
    raw=p.read(e);n=sg_name(raw)
    if n and n.lower() in missing:save(p,e,n,raw)
 result=dict(objects=['displayCasePetCat','displayCasePetDog'],resources=list(records.values()),scans=scans,unresolved_textures=sorted(needed-set(records)))
 (A/'assets.json').write_text(json.dumps(list(records.values()),indent=2),encoding='utf8');(A/'contract.json').write_text(json.dumps(result,indent=2),encoding='utf8')
 print('Original resources',len(records),'missing',result['unresolved_textures'])
if __name__=='__main__':main()
