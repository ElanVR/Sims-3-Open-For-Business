from pathlib import Path
import sys,json,re,hashlib
B=Path(__file__).resolve().parents[2];sys.path.insert(0,str(B/'tools'))
from ts2_reader import Package
GAME=Path('D:/SteamLibrary/steamapps/common/The Sims 2 Legacy Collection')
out=B/'research/restaurant_objects/menu_ui';out.mkdir(exist_ok=True)
results=[]
for pack in('EP3','EP2','EP9','Base'):
 p=Package(GAME/pack/'TSData/Res/UI/ui.package')
 for e in p.entries:
  if e[0]!=0 or e[1]!=0xa99d8a11:continue
  data=p.read(e);text=data.decode('cp1252',errors='replace')
  matches=re.findall(r'.{0,70}(?:food|restaurant|dish|skill|include|menuitem|menulist|selectmenu).{0,90}',text,re.I)
  if not matches:continue
  file=f'{pack}_{e[2]:016X}.txt';(out/file).write_text(text,encoding='utf8')
  results.append(dict(pack=pack,instance=f'{e[2]:016X}',sha256=hashlib.sha256(data).hexdigest(),file=file,matches=matches[:20]))
(out/'index.json').write_text(json.dumps(results,indent=2),encoding='utf8');print(json.dumps(results,indent=2))
