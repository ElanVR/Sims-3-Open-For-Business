from pathlib import Path
import json,sys,struct
from ts2_reader import Package,name
from lua50_reader import Reader,listing
B=Path(__file__).resolve().parents[1]
if sys.argv[1]=='lua':
 p=Package(Path('D:/SteamLibrary/steamapps/common/The Sims 2 Legacy Collection/EP9/TSData/Res/ObjectScripts/ObjectScripts.package'))
 for e in p.entries:
  if e[0]not in(0x9012468A,0x9012468B):continue
  d=p.read(e);n=struct.unpack_from('<I',d,4)[0];label=d[8:8+n].decode('utf8',errors='replace')
  if label not in sys.argv[2:]:continue
  f=Reader(d[8+n:]).read();out=B/'research/customer_audit'/('lua_'+label.replace('/','_')+'.txt');out.write_text('\n'.join(listing(f)),encoding='utf8');(out.with_suffix('.json')).write_text(json.dumps(f,indent=2),encoding='utf8');print(label,out)
else:
 rows=json.loads((B/'research/customer_audit/EP9_customers.json').read_text(encoding='utf8'))
 for r in rows:
  if r['group']+':'+r['instance']not in sys.argv[1:]:continue
  print(r['group'],r['instance'],r['name'])
  if 'values'in r:print(r['values']);continue
  for n in r['nodes']:print(n)
