"""Read-only native catalog/compositor/surface references for 0.21.1."""
from pathlib import Path
import sys,json,subprocess
B=Path(__file__).resolve().parents[1];sys.path.insert(0,str(B))
from dbpf import read_index,read_resource
N=B/'research/catalog_repairs';N.mkdir(exist_ok=True)
P=Path('D:/The Sims 3 Ultimate Collection/The Sims 3/GameData/Shared/Packages')
indexes=[(p,{e[:3]:e for e in read_index(p)})for p in sorted(P.glob('*Build*.package'),key=lambda p:(not p.name.startswith('Delta'),p.name))]
def get(key,label):
 for p,index in indexes:
  if key in index:
   data=read_resource(p,index[key]);(N/label).write_bytes(data);return data
 raise ValueError(key)
def tool(name,*args):return subprocess.check_output([str(B/'build/object_tools'/(name+'.exe')),*map(str,args)],text=True)
for name,key in [('ObjectRgbMask',0xfafb98b5b96a98c9),('SolidColor',0x71d5efb6c391bc17)]:get((0x0333406c,0,key),name+'.xml')
for label,key in [('EndTable',0x5c5),('NativeCounter',0x5f3)]:
 get((0x319e4f1d,0,key),label+'.objd');info=json.loads(tool('ObjectCatalogTool','inspect',N).splitlines()[-1]) if False else next(json.loads(l)['data']for l in tool('ObjectCatalogTool','inspect',N).splitlines()if Path(json.loads(l)['file']).stem==label)
 k=info['tgi'][info['objk_index']];get((k['type'],k['group'],k['instance']),label+'.objk');ki=json.loads(tool('ObjectCatalogTool','keyinfo',N/(label+'.objk')));v=next(k for k in ki['tgi']if k['type']==0x736884f1);get((v['type'],v['group'],v['instance']),label+'.vpxy')
 vp=json.loads(tool('CommercialMeshTool','inspect',N/(label+'.vpxy')))
 for k in [k for c in vp['chunks']for k in c['refs']]:
  ext={0xd382bf57:'ftpt',0xd3044521:'rslt',0x8eaf13de:'rig',0x01661233:'modl'}.get(k['type'])
  if ext:get((k['type'],k['group'],k['instance']),label+'.'+ext)
 (N/(label+'.catalog.txt')).write_text(tool('ObjectCatalogTool','dump',N/(label+'.objd')),encoding='utf8')
 (N/(label+'.model.txt')).write_text(tool('CommercialMeshTool','dump',N/(label+'.modl')),encoding='utf8')
print('Native compositor and surface references extracted')
