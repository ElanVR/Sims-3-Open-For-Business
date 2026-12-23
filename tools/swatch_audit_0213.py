"""Read-only source/packed RGBA, material-family and native compositor audit."""
import io,json,sys,hashlib
from pathlib import Path
import numpy as np
from PIL import Image
import build_commercial_objects as c
import build_shop_fixtures as f
from dbpf import read_index,read_resource

B=c.BASE; O=B/'research/swatch_audit_0213';O.mkdir(exist_ok=True)
P=Path('D:/Sims 3 Saves/Los Sims 3/Mods/Packages/Elanvr_OpenForBusiness_TS3.package')
SOURCE={**c.BY,**f.BY};c.trade.original=lambda n:SOURCE[n.lower()]
INDEX={e[:3]:e for e in read_index(P)}

def rgba(raw):return np.array(Image.open(io.BytesIO(raw)).convert('RGBA'))
def stats(a):
 return dict(size=[a.shape[1],a.shape[0]],alpha_min=int(a[:,:,3].min()),alpha_max=int(a[:,:,3].max()),alpha_mean=float(a[:,:,3].mean()),partial=float(((a[:,:,3]>0)&(a[:,:,3]<255)).mean()),opaque=float((a[:,:,3]==255).mean()),rgb_mean=[float(x)for x in a[:,:,:3].mean(axis=(0,1))])

def main():
 report={'package':str(P),'sha256':hashlib.sha256(P.read_bytes()).hexdigest(),'models':[]}
 for label in ['JustShelves','Roedisplay','DecraChill','StockStackCube','FoodShrine','FoodTemple','PoleAir']:
  groups=json.loads((B/'local_ts3_shop_fixtures'/(label+'.json')).read_text());manifest=json.loads((B/'local_ts3_shop_fixtures/manifest.json').read_text());obj=next(x for x in manifest['objects']if x['label']==label)
  packed=rgba(read_resource(P,INDEX[(0x00b2d882,0,obj['keys']['Texture'])]));row=dict(label=label,packed=stats(packed),groups=[])
  for g in groups:
   props=g['properties'];tex=props.get('stdMatBaseTextureName');group=dict(name=g['name'],material=g['material'],properties=props,uv_min=np.array(g['uv']).min(axis=0).tolist(),uv_max=np.array(g['uv']).max(axis=0).tolist())
   if tex:
    src=rgba(c.trade.texture(tex.split('!')[-1]+'_txtr'));group['source']=stats(src)
    Image.fromarray(src).save(O/(label+'.'+g['name']+'.source.png'))
   uv=np.array(g['uv']);lo=np.maximum(0,np.floor(uv.min(axis=0)*[packed.shape[1],packed.shape[0]]).astype(int));hi=np.minimum([packed.shape[1],packed.shape[0]],np.ceil(uv.max(axis=0)*[packed.shape[1],packed.shape[0]]).astype(int));crop=packed[lo[1]:max(lo[1]+1,hi[1]),lo[0]:max(lo[0]+1,hi[0])];group['packed_uv_rectangle']=stats(crop);Image.fromarray(crop).save(O/(label+'.'+g['name']+'.packed.png'));row['groups'].append(group)
  report['models'].append(row)
 relevant=['stdMatAlphaBlendMode','stdMatAlphaTestEnabled','stdMatAlphaRefValue','stdMatAlphaMultiplier','stdMatUntexturedDiffAlpha','stdMatSpecCoef','stdMatSpecPower','stdMatEnvCubeCoef','stdMatEnvCubeMode','stdMatEnvCubeTextureName','stdMatEmissiveCoef','stdMatCullMode']
 report['swatch_render_property_differences']=[]
 cm=json.loads((B/'local_ts3_catalog_repairs/manifest.json').read_text(encoding='utf8'))
 for obj in cm['objects']:
  for v in obj['variants']:
   for ix,material_name in v['mapping'].items():
    source=obj['groups'][int(ix)];props=dict(f.load_resource(str(SOURCE[material_name.lower()+'_txmt']),0).nodes[0].Mat_properties)
    changed={k:[source['properties'].get(k),props.get(k)]for k in relevant if source['properties'].get(k)!=props.get(k)}
    if changed:report['swatch_render_property_differences'].append(dict(label=obj['label'],subset=source['name'],old_material=source['material'],new_material=material_name,differences=changed))
 (O/'rgba_report.json').write_text(json.dumps(report,ensure_ascii=False,indent=2),encoding='utf8')
 print('SWATCH RENDER PROPERTY DIFFERENCES',len(report['swatch_render_property_differences']))
 print(json.dumps(report['swatch_render_property_differences'][:20],indent=2))
 print(json.dumps({r['label']:[{'group':g['name'],'material':g['material'],'source':g.get('source'),'packed_uv_rectangle':g['packed_uv_rectangle']}for g in r['groups']]for r in report['models']},indent=2))
if __name__=='__main__':main()
