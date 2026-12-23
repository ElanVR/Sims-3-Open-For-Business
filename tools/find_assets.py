from pathlib import Path
import json
from dbpf import read_index,read_namemap
root=Path(r'D:\The Sims 3 Ultimate Collection')
found=[]
for pack in ('The Sims 3','The Sims 3 Ambitions','The Sims 3 University Life','The Sims 3 Seasons'):
 for p in (root/pack/'GameData/Shared/Packages').glob('*Build*.package'):
  names=read_namemap(p,[e for e in read_index(p)if e[5]!=0xffffffff and e[4]>8])
  matches=[dict(package=str(p),instance=f'{k:016X}',name=v)for k,v in names.items()if any(s in v.lower()for s in ('storesign','storagesign','wildflower','cashregister','rewardbusiness','flowerarrang'))]
  found+=matches
  print(p.name,[(v['name'],v['instance'])for v in matches][:12],flush=True)
out=Path(__file__).resolve().parents[1]/'research/ts3/native_assets.json'
out.write_text(json.dumps(found,ensure_ascii=False,indent=2),encoding='utf8')
