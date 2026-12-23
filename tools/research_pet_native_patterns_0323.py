from pathlib import Path
import sys,json,hashlib
B=Path(__file__).resolve().parents[1];sys.path.insert(0,str(B/'tools'))
from dbpf import read_index,read_namemap,read_resource
from package_mod import fnv
O=Path('D:/TS3_Modding_Build/OFB/pet_buy_ui_0_32_3/native');O.mkdir(parents=True,exist_ok=True)
def main():
 rows=[]
 for path in Path('D:/The Sims 3 Ultimate Collection/The Sims 3 Pets/GameData/Shared/Packages').glob('*.package'):
  entries=read_index(path);names=read_namemap(path,entries)
  for e in entries:
   if e[0]!=0x034aeecb:continue
   n=names.get(e[2],'')
   if any(t in n.lower()for t in ['pelt','mark','stripe','spot','patch','coat']):rows.append(dict(package=str(path),key=list(e[:3]),name=n))
  print(path.name,'casparts',sum(e[0]==0x034aeecb for e in entries),'named',len(names),'matched',len(rows))
 (O/'pet_pattern_names.json').write_text(json.dumps(rows,indent=2),encoding='utf8')
 path=Path('D:/The Sims 3 Ultimate Collection/The Sims 3/Game/Bin/Gameplay/GameplayData.package');entries=read_index(path)
 for e in entries:
  if e[2]!=fnv('Traits'):continue
  data=read_resource(path,e);p=O/'Traits.xml';p.write_bytes(data);print('Traits',e[:3],len(data))
 print('\n'.join(r['name']for r in rows[:80]))
if __name__=='__main__':main()
