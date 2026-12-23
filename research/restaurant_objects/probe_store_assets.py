from pathlib import Path
import sys,json,struct
B=Path(__file__).resolve().parents[2];sys.path.insert(0,str(B/'tools'))
from dbpf import read_index,read_namemap
root=Path('D:/Sims 3 Saves/Los Sims 3')
paths=list((root/'DCCache').glob('*.*'))+list((root/'DCBackup').glob('*.package'))+list((root/'Mods/Packages').rglob('*.package'))
results=[]
for package in paths:
 try:
  entries=read_index(package);names=read_namemap(package,[e for e in entries if e[5]!=0xffffffff and e[4]>8])
  match={f'{k:016X}':v for k,v in names.items()if any(t in v.lower()for t in('industrialoven','bistro','restaurantmenu','waitingstation','waiter'))}
  if match:results.append(dict(package=str(package),names=match))
 except (ValueError,struct.error,OSError):continue
(B/'research/restaurant_objects/installed_store_assets.json').write_text(json.dumps(results,indent=2),encoding='utf8')
print(json.dumps(results,indent=2))
