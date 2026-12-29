"""0.40.14: the food basket as a carried object. Whoever takes food from the store fridges and the produce stands keeps
the original basket (accessoryMarketBasket) in the hand until paying, instead of going back to the shopping bag.

Two models for CustomerBag, like the bags: in the hand (hung from the hand slot as the bag is, a little outwards along
its own handle so that it clears the leg) and on the floor. Mesh and texture are the shipped ones of OFB_FoodBasket."""
from pathlib import Path
import sys,json,hashlib,subprocess
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B/'tools'),str(B)]
from package_mod import fnv
OUT=Path('D:/TS3_Modding_Build/OFB/elanvr_0_40_14/basket');PROP=Path('D:/TS3_Modding_Build/OFB/elanvr_0_40_11/basket/prop')
NATIVE=B/'research/retail_0_6/native';TOOL=B/'build/object_tools/RestockMeshTool.exe'
KEYS={k:fnv('Elanvr.OpenForBusiness.CustomerBasket.'+k+'.Model')for k in('Held','Down')}
def held(v):x,y,z=v;return[x+.04,-(y-.005)+.005,.333-z] # upside down: "down" is +z in the hand slot
def main():
 OUT.mkdir(parents=True,exist_ok=True);made=json.loads((PROP/'manifest.json').read_text(encoding='utf8'))['objects'][0];texture=made['keys']['Texture'];source=json.loads((PROP/'FoodBasket.json').read_text(encoding='utf8'));rows=[]
 for kind,key in KEYS.items():
  groups=[dict(name=g['name'],vertices=[held(v)for v in g['vertices']]if kind=='Held'else g['vertices'],normals=[[n[0],-n[1],-n[2]]for n in g['normals']]if kind=='Held'else g['normals'],uv=g['uv'],faces=g['faces'])for g in source]
  mesh=OUT/(kind+'.json');mesh.write_text(json.dumps(groups))
  for t,g,src,ext in((0x736884f1,0x18000001,'NativeSign.vpxy','vpxy'),(0x01661233,0x18000001,'01661233_18000001_0000000018D0EFEE.bin','modl'),(0x01d10f34,0x18000000,'01D10F34_18000000_0000000018D0EFEE.bin','mlod')):
   f=OUT/f'{kind}.{ext}';subprocess.run([str(TOOL),'convert',str(NATIVE/src),str(mesh),str(f),f'{key:016X}',f'{texture:016X}','0'],check=True,stdout=subprocess.DEVNULL);rows.append(dict(type=t,group=g,instance=key,file=f.name,sha256=hashlib.sha256(f.read_bytes()).hexdigest(),replaces_sha256=None))
 (OUT/'manifest.json').write_text(json.dumps(dict(version='0.40.14',resources=rows),indent=1),encoding='utf8');print({k:'0x%016X'%v for k,v in KEYS.items()},len(rows),'texture %016X'%texture)
if __name__=='__main__':main()
