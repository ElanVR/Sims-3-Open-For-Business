"""Original hiring and merchandise interactions; read-only TS2 evidence."""
from pathlib import Path
import sys,json,hashlib,re
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B/'tools'),str(B)]
from ts2_reader import Package,BHAV,BCON,name,disassemble,constants
from reconstruct_customer_rules import strings
O=Path('D:/TS3_Modding_Build/OFB/direct_business_0_33_7/research')
def main():
 for pack in ['EP3','EP9']:
  path=Path('D:/SteamLibrary/steamapps/common/The Sims 2 Legacy Collection')/pack/'TSData/Res/Objects/objects.package';p=Package(path);matches=[];groups=set()
  for e in p.entries:
   if e[0]!=BHAV:continue
   n=name(p.read(e))
   if re.search(r'hire|for sale|sale -|sell price|not.*sale',n,re.I):matches.append(dict(group=e[1],instance=e[2],name=n));groups.add(e[1])
  rows=[]
  for e in p.entries:
   if e[1]not in groups or e[0]not in [BHAV,BCON,0x53545223,0x54544173,0x54544142,0x4f424a44]:continue
   raw=p.read(e);n=name(raw)
   if e[1]in[0x7fd46cd0,0x7f01ec29]and e[0]==BHAV and not re.search(r'hire|for sale|price|sell|business|accept|reject|relation',n,re.I):continue
   r=disassemble(raw)if e[0]==BHAV else constants(raw)if e[0]==BCON else dict(name=n,strings=strings(raw)if e[0]in[0x53545223,0x54544173]else None)
   r.update(type=e[0],group=e[1],instance=e[2],sha256=hashlib.sha256(raw).hexdigest());rows.append(r)
  (O/(pack+'.json')).write_text(json.dumps(dict(source=str(path),source_sha256=hashlib.sha256(p.data).hexdigest(),matches=matches,records=rows),ensure_ascii=False,indent=2),encoding='utf8')
  print(pack,[(f'{r["group"]:08X}:{r["instance"]:04X}',r['name'])for r in matches if 'hire'in r['name'].lower()])
if __name__=='__main__':main()
