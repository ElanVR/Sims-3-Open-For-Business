"""Read original shop pet selectors without modifying accepted exports."""
from pathlib import Path
import sys,json,re,hashlib,shutil
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B),str(B/'tools')]
from ts2_reader import Package
from extract_ts2_ui_assets import parse,walk
O=Path('D:/TS3_Modding_Build/OFB/pet_fixes_0_32_1');R=O/'research';R.mkdir(parents=True,exist_ok=True)
G=Path('D:/SteamLibrary/steamapps/common/The Sims 2 Legacy Collection')
def main():
 rows=[]
 for ep in ['EP4','EP9']:
  p=Package(G/ep/'TSData/Res/UI/ui.package')
  for e in p.entries:
   if e[0]!=0:continue
   raw=p.read(e)
   if not re.search(rb'breed|pet.?select|pet.?shop',raw,re.I):continue
   name='%s_%08X_%016X'%(ep,e[1],e[2]);(R/(name+'.txt')).write_bytes(raw)
   nodes=parse(raw);controls=[dict(attrs=n['attrs'],absolute=n['absolute'])for n in walk(nodes)]
   rows.append(dict(name=name,tgi=list(e[:3]),sha256=hashlib.sha256(raw).hexdigest(),controls=controls))
   (R/(name+'.json')).write_text(json.dumps(nodes,indent=2),encoding='utf8')
   print(name,len(raw),[(c['attrs'].get('caption'),c['attrs'].get('id'),c['absolute'])for c in controls if 'breed'in str(c).lower()][:4])
 (R/'selectors.json').write_text(json.dumps(rows,indent=2),encoding='utf8')
 baseline=O/'baseline';baseline.mkdir(exist_ok=True)
 for rel in ['candidate/Elanvr_OpenForBusiness_TS3.package','candidate/manifest.json','compile_manifest.json']:
  source=O.parent/'pet_shops_0_32_0'/rel;dest=baseline/source.name
  if not dest.exists():shutil.copyfile(source,dest)
 for name,path in json.loads((B/'.project/current_sources.json').read_text(encoding='utf8'))[0].items():pass
 sources=json.loads((B/'build/compile_manifest.json').read_text(encoding='utf8'))['sources']
 for rel in sources:
  dest=baseline/rel;dest.parent.mkdir(parents=True,exist_ok=True)
  if not dest.exists():shutil.copyfile(B/rel,dest)
 print('Original selectors and exact 0.32.0 baseline preserved.')
if __name__=='__main__':main()
