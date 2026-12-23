"""Read-only native TS3 material contracts; exact source resource IDs recorded."""
from pathlib import Path
import json,struct,subprocess,sys
from dbpf import read_index,read_resource,read_namemap
B=Path(__file__).resolve().parents[1];O=B/'research/material_audit_0213';O.mkdir(exist_ok=True)
N=Path('D:/The Sims 3 Ultimate Collection/The Sims 3/GameData/Shared/Packages')
targets=[struct.pack('<I',x)for x in [0xfc5fc212,0xb597fa7f]]
rows=[]
for file in [N/'FullBuild0.package',N/'DeltaBuild0.package']:
 entries=read_index(file);names=read_namemap(file,entries);found=0;tested=0
 for e in entries:
  if e[0]not in [0x01661233,0x01d10f34]:continue
  tested+=1;raw=read_resource(file,e)
  if not any(x in raw for x in targets):continue
  label=file.stem+'_'+f'{e[0]:08X}_{e[1]:08X}_{e[2]:016X}'
  path=O/(label+'.rcol');path.write_bytes(raw);rows.append(dict(file=str(file),key=e[:3],name=names.get(e[2]),output=str(path)));found+=1
  if found>=30:break
 print(file.name,'tested',tested,'saved',found,flush=True)
(O/'native_sources.json').write_text(json.dumps(rows,indent=2),encoding='utf8')
paths=[r['output']for r in rows]+[str(B/'research/catalog_repairs/EndTable.modl')]+[str(B/'local_ts3_catalog_repairs'/(label+'.modl'))for label in ['JustShelves','DecraChill','StockStackCube','FoodShrine']]
result=subprocess.check_output([str(B/'build/object_tools/material_audit_0213.exe')]+paths,text=True)
(O/'materials.jsonl').write_text(result,encoding='utf8')
print('readback',len(result.splitlines()))
