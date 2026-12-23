"""Read original TS2 pie strings (English/Spanish), with per-resource provenance."""
from pathlib import Path
import json,re,struct
from prepare_interactions_0295 import O,sha
from ts2_reader import Package,name
GAME=Path('D:/SteamLibrary/steamapps/common/The Sims 2 Legacy Collection')
def strings(raw):
 if len(raw)<68 or struct.unpack_from('<H',raw,64)[0]!=0xfffd:return {}
 count=struct.unpack_from('<H',raw,66)[0];pos=68;rows={}
 for _ in range(count):
  lang=raw[pos];pos+=1;end=raw.index(0,pos);s=raw[pos:end].decode('utf8',errors='replace');pos=end+1;end=raw.index(0,pos);pos=end+1
  rows.setdefault(lang,[]).append(s)
 return rows
def main():
 rows=[];packages=[];pattern=re.compile(r'assign|sales/|management/|business/|employee|manager|restock|uniform|rally|dazzle|hard sell|be seated|makeover|cashier|tend register|salary|wholesale',re.I)
 for ep in ('EP3','EP9'):
  path=GAME/ep/'TSData/Res/Objects/objects.package';p=Package(path);packages.append(dict(path=str(path),sha256=sha(path)))
  for e in p.entries:
   if e[0] not in (0x53545223,0x54544173):continue
   raw=p.read(e);ss=strings(raw);english=ss.get(1,[])
   if not any(pattern.search(s)for s in english):continue
   # Entire selected tables retain indices for dynamic ActionString references.
   rows.append(dict(ep=ep,tgi='%08X:%08X:%016X'%e[:3],name=name(raw),sha256=__import__('hashlib').sha256(raw).hexdigest(),strings={str(k):v for k,v in ss.items()if k in (1,6)}))
 out=O/'research';out.mkdir(exist_ok=True,parents=True)
 (out/'original_menu_tables.json').write_text(json.dumps(dict(packages=packages,tables=rows),ensure_ascii=False,indent=2),encoding='utf8')
 lines=[]
 for r in rows:
  if r['tgi'].startswith('54544173') or any('/'in s and pattern.search(s) for s in r['strings'].get('1',[])):
   lines.append('\n'+r['ep']+' '+r['tgi']+' '+r['name'])
   for i,s in enumerate(r['strings'].get('1',[])):
    if s:lines.append(str(i)+' EN '+s+' | ES '+(r['strings'].get('6',[])[i]if i<len(r['strings'].get('6',[]))else''))
 (out/'original_menu_paths.txt').write_text('\n'.join(lines),encoding='utf8');print('Original tables:',len(rows),'; selected path report:',out/'original_menu_paths.txt')
if __name__=='__main__':main()
