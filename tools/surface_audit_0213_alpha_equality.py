"""Check whether each native PhongAlpha subset needs a dynamic AlphaMap.

Compare every decoded alpha texel in the subset's complete UV bounding region,
not a visual guess or a handful of pixels. Recolor diffuse atlases can differ
outside that region without changing the material's actual transparency.
"""
from pathlib import Path
import sys,json,io,subprocess
from functools import lru_cache
import numpy as np
from PIL import Image
B=Path(__file__).resolve().parents[1];sys.path.insert(0,str(B))
from dbpf import read_index,read_resource
S=B/'local_ts3_surface_repairs_0_21_3';O=S/'specular'
OLD=Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.21.2/Elanvr_OpenForBusiness_TS3.package')

def main():
 old={e[:3]:e for e in read_index(OLD)}
 surface=json.loads((S/'manifest.json').read_text(encoding='utf8'))
 resources={(r['type'],r['group'],r['instance']):r for r in surface['resources']}
 manifest=json.loads((B/'local_ts3_catalog_repairs/manifest.json').read_text(encoding='utf8'))
 objects={o['label']:o for o in manifest['objects']}
 rows=[json.loads(s)for s in subprocess.check_output([str(B/'build/object_tools/SpecularMapTool0213.exe'),'model-info',str(O)],text=True).splitlines()]
 @lru_cache(maxsize=8)
 def alpha(key):
  k=(0x00b2d882,0,key)
  raw=(S/resources[k]['file']).read_bytes()if k in resources else read_resource(OLD,old[k])
  return np.array(Image.open(io.BytesIO(raw)).convert('RGBA'))[:,:,3]
 details=[];checks=0;failures=[]
 for row in rows:
  label=Path(row['file']).stem;obj=objects[label]
  groups=json.loads((B/obj['folder']/(label+'.json')).read_text(encoding='utf8'))
  assert len(groups)==len(row['meshes'])
  for n,(g,m)in enumerate(zip(groups,row['meshes'])):
   if m['shader']!='PhongAlpha':continue
   assert m['alpha']is not None,(label,n)
   base=alpha(m['alpha']);h,w=base.shape;uv=np.array(g['uv'])
   x0,y0=np.maximum(0,np.floor(uv.min(0)*[w,h]).astype(int))
   x1,y1=np.minimum([w,h],np.ceil(uv.max(0)*[w,h]).astype(int)+1)
   crop=base[y0:y1,x0:x1].copy();compared=[]
   for v in obj['variants']:
    image=alpha(v['texture']);assert image.shape==base.shape,(label,n,'different atlas dimensions')
    delta=np.abs(crop.astype(int)-image[y0:y1,x0:x1].astype(int));bad=int(np.count_nonzero(delta));maximum=int(delta.max())if delta.size else 0
    compared.append(dict(texture=v['texture'],different_texels=bad,maximum=maximum))
    checks+=1
    if bad:failures.append(dict(label=label,subset=n,texture=v['texture'],different_texels=bad,maximum=maximum))
   details.append(dict(label=label,subset=n,name=g['name'],base_alpha=m['alpha'],rectangle=[int(x0),int(y0),int(x1),int(y1)],variants=compared))
 result=dict(status='PASS'if not failures else'DIFFERENCES',comparisons=checks,subsets=details,failures=failures,native_game_executed=False)
 (B/'research/surface_audit_0213/alpha_equality.json').write_text(json.dumps(result,indent=2),encoding='utf8')
 print('ALPHA EQUALITY',result['status'],checks,'variant/subset comparisons',len(failures),'differing regions')
 print(failures[:15])

if __name__=='__main__':main()
