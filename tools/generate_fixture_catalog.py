"""Generate runtime catalogue solely from actual visible OBJD resources."""
from pathlib import Path
import json,subprocess,sys
B=Path(__file__).resolve().parents[1];sys.path.insert(0,str(B));from dbpf import read_index,read_resource
BASE=Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.20.0/Elanvr_OpenForBusiness_TS3.package')
def main():
 out=B/'build/fixture_catalog_inputs';out.mkdir(exist_ok=True);paths={}
 for entry in read_index(BASE):
  if entry[0]!=0x319e4f1d:continue
  assert entry[1]==0;p=out/(f'{entry[2]:016X}'+'.objd');p.write_bytes(read_resource(BASE,entry));paths[str(p)]=entry[2]
 manifest=json.loads((B/'local_ts3_shop_fixtures/manifest.json').read_text(encoding='utf8'))
 for obj in manifest['objects']:
  p=out/(f"{obj['keys']['OBJD']:016X}"+'.objd');p.write_bytes((B/'local_ts3_shop_fixtures'/(obj['label']+'.objd')).read_bytes());paths[str(p)]=obj['keys']['OBJD']
 raw=subprocess.check_output([str(B/'build/object_tools/ObjectCatalogTool.exe'),'inspect',str(out)],text=True);rows=[json.loads(line)for line in raw.splitlines()];visible=[paths[r['file']]for r in rows if r['data']['status']&1];assert len(visible)==len(set(visible));assert len(rows)==len(paths)
 lines=['// Generated from independently parsed final Buy/Build catalog; hidden props excluded.','using Sims3.Gameplay.Abstracts;using Sims3.SimIFace;using Sims3.Gameplay.Objects.ElanvrBusiness;','namespace Elanvr.OpenForBusiness{public static class FixtureCatalog{','public static readonly ulong[] VisibleProducts=new ulong[]{'+','.join(f'0x{k:016X}UL'for k in sorted(visible))+'};','public static bool TrySlot(ShopDisplay display,Slot slot,out Vector3 position,out float capacity){position=Vector3.Zero;capacity=0;if(display==null||display.Product==null)return false;switch(display.Product.ProductResourceKey.InstanceId){']
 for obj in manifest['objects']:
  if not obj['slots']:continue
  lines.append('case 0x%016XUL:switch((uint)slot){'%obj['keys']['OBJD'])
  sys.path.insert(0,str(B/'tools'));import build_clothing_objects;from s3py.helpers import FNV32
  for s in obj['slots']:
   size={'small':.34,'medium':.48,'large':.85,'stack':1.05}[s['size']];lines.append('case 0x%08Xu:position=new Vector3(%sf,%sf,%sf);capacity=%sf;return true;'%(FNV32.hash(s['name']),*['%.8f'%v for v in s['position']],str(size)))
  lines.append('}break;')
 lines+=['}return false;}}}'];(B/'src/FixtureCatalog.cs').write_text('\n'.join(lines)+'\n',encoding='utf8');(B/'build/fixture_catalog.json').write_text(json.dumps(dict(visible=sorted(visible),catalogs=rows),indent=2),encoding='utf8');print('Visible OFB catalog objects',len(visible))
if __name__=='__main__':main()
