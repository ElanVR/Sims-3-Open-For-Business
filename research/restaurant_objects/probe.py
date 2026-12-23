from pathlib import Path
import sys,json
B=Path(__file__).resolve().parents[2];sys.path.insert(0,str(B/'tools'))
from ts2_reader import Package,name
from dbpf import read_index,read_namemap
ts2=Path('D:/SteamLibrary/steamapps/common/The Sims 2 Legacy Collection/EP3/TSData/Res/Objects/objects.package')
p=Package(ts2)
groups={0x7f1fbdcf,0x7f103b34,0x7f827001}
lines=[]
for e in p.entries:
 if e[1] in groups and e[0] in (0x4f424a44,0x43545353,0x53545223,0x42434f4e):
  raw=p.read(e);text=raw.decode('cp1252',errors='replace').replace('\x00','|')
  lines.append({'type':f'{e[0]:08X}','group':f'{e[1]:08X}','instance':f'{e[2]:X}','name':name(raw),'text':text[:6000]})
(B/'research/restaurant_objects/ts2_catalog.json').write_text(json.dumps(lines,indent=2,ensure_ascii=False),encoding='utf8')
del p
result=[]
root=Path('D:/The Sims 3 Ultimate Collection')
for pack in ('The Sims 3','The Sims 3 University Life','The Sims 3 Late Night'):
 for package in (root/pack/'GameData/Shared/Packages').glob('*Build*.package'):
  matches={f'{key:016X}':value for key,value in read_namemap(package,[e for e in read_index(package)if e[5]!=0xffffffff and e[4]>8]).items()if any(s in value.lower()for s in ('podium','lectern','stove','register','restaurant'))}
  if matches:result.append({'package':str(package),'names':matches})
(B/'research/restaurant_objects/ts3_catalog.json').write_text(json.dumps(result,indent=2),encoding='utf8')
print(json.dumps(result,indent=2))
