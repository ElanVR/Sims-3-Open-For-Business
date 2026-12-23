"""Read-only native Pets NMAP/CASP name evidence for marking-style taxonomy."""
from pathlib import Path
import sys,json,hashlib,re
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B/'tools'),str(B)]
from dbpf import read_index,read_namemap
O=Path('D:/TS3_Modding_Build/OFB/pet_buy_ui_0_32_3/research/marking_names');G=Path('D:/The Sims 3 Ultimate Collection/The Sims 3 Pets/GameData/Shared/Packages')
def main():
 O.mkdir(parents=True,exist_ok=True);found=[];scans=[]
 for p in G.glob('*.package'):
  entries=read_index(p);names=read_namemap(p,entries);casp={e[2]for e in entries if e[0]==0x034aeecb}
  types={e[2]:e[0]for e in entries};rows=[dict(key=f'{key:016X}',name=value,casp=key in casp,type=types.get(key))for key,value in names.items()if re.search('pelt|marking|stripe|spot|patch|fur',value,re.I)or types.get(key)==2480425025]
  scans.append(dict(package=str(p),resources=len(entries),casp=len(casp),nmap_names=len(names),matches=len(rows)))
  found.extend(dict(package=str(p),**r)for r in rows)
 (O/'names.json').write_text(json.dumps(dict(scans=scans,names=found),indent=2),encoding='utf8')
 print(json.dumps(scans));print('\n'.join(r['key']+' '+hex(r['type']or 0)+' '+r['name']for r in found if r['type']==2480425025 or 'adBody_fur_'in r['name']))
if __name__=='__main__':main()
