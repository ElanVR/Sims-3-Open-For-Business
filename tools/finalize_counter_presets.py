"""Native modular counters share the matching base/top/corner color recipe."""
from pathlib import Path
import sys,json,hashlib,io
import numpy as np
from PIL import Image
import build_commercial_objects as c
from package_mod import fnv
B=c.BASE;O=B/'local_ts3_catalog_repairs'
def main():
 m=json.loads((O/'manifest.json').read_text(encoding='utf8'));objects={o['label']:o for o in m['objects']};resources={(r['type'],r['group'],r['instance']):r for r in m['resources']};fixtures=json.loads((B/'local_ts3_shop_fixtures/manifest.json').read_text(encoding='utf8'));catalogs={o['label']:o for o in fixtures['objects']}
 c.clothing.compile_tool('CatalogRepairTool',['s3pi.Interfaces','s3pi.Helpers','s3pi.Settings','System.Custom','s3pi.CatalogResource','s3pi.GenericRCOLResource','s3pi.RCOLChunks','s3pi.MeshChunks'])
 # These original signs have light-state materials, not alternate colors.
 # Keep one real preset; never expose lit/unlit screen states as color choices.
 commercial=json.loads((B/'local_ts3_commercial_objects/manifest.json').read_text(encoding='utf8'));commercial={o['label']:o for o in commercial['objects']}
 for label,obj in objects.items():
  if not label.startswith(('ProduceMarketSign','SynapseSign','ClothingSaleSign')):continue
  obj['variants']=obj['variants'][:1];presets=[dict(id=0,texture=f"{obj['variants'][0]['texture']:016X}")];spec=O/(label+'.presets.json');spec.write_text(json.dumps(presets),encoding='utf8');out=O/(label+'.objd');c.tool('CatalogRepairTool','catalog',B/'local_ts3_commercial_objects'/(label+'.objd'),out,spec,f"{m['complate']:016X}",'ofbAtlas.'+label);resources[(0x319e4f1d,0,commercial[label]['keys']['OBJD'])]['sha256']=c.sha(out)
 for family in ['ClubCounter','LoftCounter']:
  labels=[family+s for s in ['', 'Top','Corner']];params=['BaseAtlas','TopAtlas','CornerAtlas'];xmlid=fnv('Elanvr.OpenForBusiness.OriginalAtlas.'+family+'.Complate')
  groups={label:json.loads((B/'local_ts3_shop_fixtures'/(label+'.json')).read_text(encoding='utf8'))for label in labels}
  def effective(label,v):return tuple(v['mapping'].get(str(i),v['mapping'].get(i,g['material']))for i,g in enumerate(groups[label][:2]))
  choices={effective(label,v)for label in labels for v in objects[label]['variants']}
  # Original corner and straight models can have different default finishes.
  # Combine their original two independent channels so every section matches.
  for label in labels:
   obj=objects[label];gs=groups[label]
   for desired in sorted(choices):
    if any(effective(label,v)==desired for v in obj['variants']):continue
    image=Image.open(B/'local_ts3_shop_fixtures'/(label+'.png')).convert('RGBA');width,height=image.size
    for i,mat in enumerate(desired):
     v=next(v for v in obj['variants']if effective(label,v)[i]==mat);source=Image.open(O/v['png'] if v['png'] else B/'local_ts3_shop_fixtures'/(label+'.png')).convert('RGBA');g=gs[i];u=np.array(g['source_uv'])[:,0];uv=np.array(g['uv'])[:,0];slope,intercept=np.linalg.lstsq(np.column_stack([u,np.ones(len(u))]),uv,rcond=None)[0];lo=np.floor(u.min()+1e-5);hi=np.ceil(u.max()-1e-5);left=max(0,round((slope*lo+intercept)*width)-4);right=min(width,round((slope*hi+intercept)*width)+4);image.paste(source.crop((left,0,right,height)),(left,0))
    texture=fnv('Elanvr.OpenForBusiness.Swatch.'+label+'.matched.'+';'.join(desired));path=O/(label+'.matched'+str(len(obj['variants']))+'.png');image.save(path);obj['variants'].append(dict(mapping={str(i):mat for i,mat in enumerate(desired)},texture=texture,png=path.name))
  xml='<complate name="OFBOriginalAtlas" typeConverter="Medator.ComplateConverter, Medator"><variables>'+''.join('<param type="texture" name="'+p+'" default="" uiCategory="Textures" />'for p in params)+'</variables>'+''.join('<texturePart part="ofbAtlas.'+label+'" uniqueTextureSpace="false"><destination textureName="DiffuseMap"><step type="DrawImage" texture="($'+p+')" enableFiltering="true" enableBlending="false" colorWrite="All" /></destination></texturePart>'for label,p in zip(labels,params))+'</complate>'
  file=O/(family+'.Complate.xml');file.write_text(xml,encoding='utf8');resources[(0x0333406c,0,xmlid)]=dict(type=0x0333406c,group=0,instance=xmlid,file=file.name,sha256=c.sha(file),previous_sha256=None)
  for label in labels:
   presets=[]
   for i,v in enumerate(objects[label]['variants']):
    extra=[]
    for target,param in zip(labels,params):
     match=next(w for w in objects[target]['variants']if effective(target,w)==effective(label,v));extra.append(dict(parameter=param,texture=f"{match['texture']:016X}"))
    presets.append(dict(id=i,texture=f"{v['texture']:016X}",additional=extra))
   spec=O/(label+'.presets.json');spec.write_text(json.dumps(presets),encoding='utf8');out=O/(label+'.objd');c.tool('CatalogRepairTool','catalog',B/'local_ts3_shop_fixtures'/(label+'.objd'),out,spec,f'{xmlid:016X}','ofbAtlas.'+label);r=resources[(0x319e4f1d,0,catalogs[label]['keys']['OBJD'])];r['sha256']=c.sha(out)
 m['resources']=list(resources.values());(O/'manifest.json').write_text(json.dumps(m,indent=2,ensure_ascii=False),encoding='utf8');print('Counter color recipes cover base, top and corner with their own UV atlases')
if __name__=='__main__':main()
