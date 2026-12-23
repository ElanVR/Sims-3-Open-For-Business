from pathlib import Path
import sys,json,re,shutil
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B),str(B/'tools')]
from dbpf import read_index,read_resource
from package_mod import fnv
O=Path('D:/TS3_Modding_Build/OFB/catalog_identity_0_32_0')
R=Path('D:/TS3_Modding_Build/OFB/catalog_identity_0_31_5/research')
def main():
 (O/'research').mkdir(parents=True,exist_ok=True)
 for p in R.glob('*.cs'):shutil.copyfile(p,O/'research'/p.name)
 names=['CustomContentIcon','CatalogProductFilterCell','CatalogProductFilter','BuyCatalogItem','BuildCatalogPatternItem']
 wanted={fnv(n):n for n in names};found=[]
 for package in [Path('D:/The Sims 3 Ultimate Collection/The Sims 3/Game/Bin/UI/UI.package'),Path('D:/The Sims 3 Ultimate Collection/The Sims 3/GameData/Shared/Packages/DeltaBuild0.package'),Path('D:/The Sims 3 Ultimate Collection/The Sims 3/GameData/Shared/Packages/FullBuild0.package')]:
  if not package.exists():continue
  for e in read_index(package):
   if e[0]==0x025c95b6 and e[2]in wanted:
    name=wanted[e[2]];p=O/'research'/(name+'.xml');p.write_bytes(read_resource(package,e));found.append(dict(name=name,package=str(package),tgi=list(e[:3])))
 (O/'research/layout_sources.json').write_text(json.dumps(found,indent=2))
 print(json.dumps(found,indent=2))
if __name__=='__main__':main()
