from pathlib import Path
import sys,json,re,hashlib
B=Path(__file__).resolve().parents[1];sys.path.insert(0,str(B/'tools'))
from ts2_reader import Package
out=B/'research/clothing/wardrobe_ui';out.mkdir(exist_ok=True)
hits=[]
for version in ['Base','EP3','EP9']:
 p=Package(Path('D:/SteamLibrary/steamapps/common/The Sims 2 Legacy Collection')/version/'TSData/Res/UI/ui.package')
 for entry in p.entries:
  if entry[0]!=0:continue
  raw=p.read(entry);text=raw.decode('cp1252',errors='replace')
  terms=re.findall(r'(?:caption|tiptext)="[^"]*(?:clothes|clothing|outfit|wardrobe|pajamas|underwear)[^"]*"',text,re.I)
  if terms:
   filename=version+'_'+('_'.join(f'{n:08X}'for n in entry[:3]))+'.txt';(out/filename).write_text(text,encoding='utf8')
   hits.append(dict(version=version,tgi=entry[:3],sha256=hashlib.sha256(raw).hexdigest(),file=filename,terms=terms[:18]))
(out/'layouts.json').write_text(json.dumps(hits,indent=2),encoding='utf8')
for r in hits:print(r['file'],r['terms'][:5])
