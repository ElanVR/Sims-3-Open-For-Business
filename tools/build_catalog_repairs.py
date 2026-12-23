"""Repair localization, native sockets, alpha shaders and original catalog presets.

Inputs are the installed 0.21.0 candidate and the owned original TS2 resources.
No game/save/cache access. All previous release assets remain immutable.
"""
from pathlib import Path
import sys,json,io,hashlib,math,copy,struct,subprocess
import numpy as np
from PIL import Image
import build_shop_fixtures as f
import build_commercial_objects as c
from s3py.animation.rig import SkeletonRig,Bone
from native_animation_slots import read_slots,matrix_quaternion
from animation_retarget import rotate,multiply,inverse
from package_mod import fnv
from dbpf import read_index,read_resource
B=c.BASE;O=B/'local_ts3_catalog_repairs';OLD=Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.21.0/Elanvr_OpenForBusiness_TS3.package')
XML=fnv('Elanvr.OpenForBusiness.OriginalAtlas.Complate')
def sha(data):return hashlib.sha256(data).hexdigest()
def main():
 O.mkdir(exist_ok=True);old={e[:3]:read_resource(OLD,e)for e in read_index(OLD)};assert sha(OLD.read_bytes())=='cc97602a68eeafa519e8d646c749ab1432bcc320abf7082efc09074f4c4dc8a0'
 resources={};objects=[]
 def add(key,path):
  raw=path.read_bytes();assert key not in resources;resources[key]=dict(type=key[0],group=key[1],instance=key[2],file=path.name,sha256=sha(raw),previous_sha256=sha(old[key])if key in old else None)
 # Native DrawImage schema: copy every RGBA channel without the opaque RGB-mask
 # compositor that discarded alpha. A separate named material protects glass.
 xml='''<complate name="OFBOriginalAtlas" typeConverter="Medator.ComplateConverter, Medator">
 <variables><param type="texture" name="Atlas" default="" uiCategory="Textures" /></variables>
 <texturePart part="($partType)" uniqueTextureSpace="false"><destination textureName="DiffuseMap">
 <step type="DrawImage" texture="($Atlas)" enableFiltering="true" enableBlending="false" colorWrite="All" />
 </destination></texturePart></complate>'''
 file=O/'OriginalAtlas.xml';file.write_text(xml,encoding='utf8');add((0x0333406c,0,XML),file)
 deps=['s3pi.Interfaces','s3pi.Helpers','s3pi.Settings','System.Custom'];c.clothing.compile_tool('CatalogRepairTool',deps+['s3pi.CatalogResource','s3pi.GenericRCOLResource','s3pi.RCOLChunks','s3pi.MeshChunks'])
 # All original TXMT/TXTR/LIFO dependencies are resolved by resource name.
 source={**c.BY,**f.BY};c.trade.original=lambda n:source[n.lower()]
 def material(name):
  p=dict(f.load_resource(str(source[name.lower()+'_txmt']),0).nodes[0].Mat_properties)
  for k,v in [('stdMatSpecCoef','0,0,0'),('stdMatSpecPower','20'),('stdMatAlphaBlendMode','none')]:p.setdefault(k,v)
  return p
 cache={}
 def image(props):
  token=json.dumps(props,sort_keys=True)
  if token in cache:return cache[token].copy()
  tex=props.get('stdMatBaseTextureName');diff=[float(x)for x in props.get('stdMatDiffCoef','1,1,1').split(',')[:3]]
  if tex:
   raw=c.trade.texture(tex.split('!')[-1]+'_txtr');im=Image.open(io.BytesIO(raw)).convert('RGBA');p=np.array(im);p[:,:,:3]=np.clip(p[:,:,:3].astype(float)*np.array(diff)/.8,0,255).astype('uint8');im=Image.fromarray(p)
  else:im=Image.new('RGBA',(16,16),tuple(round(min(1,x/.8)*255)for x in diff)+(round(float(props.get('stdMatUntexturedDiffAlpha','1'))*255),))
  # Keep cached source images unmultiplied. The atlas applies the multiplier
  # once after copying the source and its padding, without altering straight RGB.
  cache[token]=im;return im.copy()
 def alternate_maps(label,gs,obj):
  maps=[{}]
  if label.startswith(('ProduceMarketSign','SynapseSign','ClothingSaleSign')):return maps
  # Same original subset, clean material family; no shadows, dirty states or
  # emissive on/off states are offered as user color swatches.
  for ix,g in enumerate(gs):
   n=g['material'].lower();base=n[:-6]if n.endswith('_clean')else n;parts=base.rsplit('_',1)
   if n==g['name'].lower()or n.endswith('_'+g['name'].lower())or parts[-1]in ['on','off','lit','unlit']:continue
   if len(parts)<2:continue
   prefix=parts[0]+'_';choices=sorted(k[:-5]for k in source if k.endswith('_txmt')and k.startswith(prefix)and not any(x in k for x in ['shadow','null','_dirty']))
   choices=[k for k in choices if k!=n and (k.endswith('_clean')if n.endswith('_clean')else not k.endswith('_clean'))]
   # At most one suffix is a recolor; other subsets are not interchangeable.
   choices=[k for k in choices if '_'not in k[len(prefix):].removesuffix('_clean')]
   for k in choices:maps.append({ix:k})
  if label.startswith('Awning'):
   stem=obj['style'];family='awningSlant'if stem.lower().startswith('awningslant')else'awningRound'if stem.lower().startswith('awninground')else None
   if family:
    first=gs[0]['material'];suffix=first[len(stem):]
    for style in commercial['awning_styles']:
     name=(style+suffix).lower()
     if style.lower().startswith(family.lower())and name+'_txmt'in source and name!=first.lower():maps.append({0:name})
  return maps
 def atlas_variant(gs,mapping,size):
  out=Image.new('RGBA',size);x=4
  for ix,g in enumerate(gs):
   original=image(g['properties']);effective=material(mapping[ix])if ix in mapping else g['properties'];im=image(effective);im=im.resize(original.size,Image.Resampling.LANCZOS)
   uv=np.array(g.get('source_uv',g['uv']));lo=np.floor(uv.min(axis=0)+1e-5).astype(int);hi=np.maximum(np.ceil(uv.max(axis=0)-1e-5).astype(int),lo+1);span=hi-lo
   tile=Image.new('RGBA',(original.width*int(span[0]),original.height*int(span[1])))
   for y in range(int(span[1])):
    for z in range(int(span[0])):tile.paste(im,(z*im.width,y*im.height))
   out.paste(tile,(x,4));out.paste(tile.crop((0,0,1,tile.height)).resize((4,tile.height)),(x-4,4));out.paste(tile.crop((tile.width-1,0,tile.width,tile.height)).resize((4,tile.height)),(x+tile.width,4));out.paste(tile.crop((0,0,tile.width,1)).resize((tile.width,4)),(x,0));out.paste(tile.crop((0,tile.height-1,tile.width,tile.height)).resize((tile.width,4)),(x,4+tile.height))
   box=(x-4,0,x+tile.width+4,tile.height+8);out.paste(c.materials.apply_material_alpha(out.crop(box),effective),box[:2]);x+=tile.width+8
  assert x-4<=size[0];return out
 fixtures=json.loads((B/'local_ts3_shop_fixtures/manifest.json').read_text(encoding='utf8'));commercial=json.loads((B/'local_ts3_commercial_objects/manifest.json').read_text(encoding='utf8'))
 for folder,manifest in [('local_ts3_shop_fixtures',fixtures),('local_ts3_commercial_objects',commercial)]:
  for obj in manifest['objects']:
   label=obj['label'];src=B/folder;gs=json.loads((src/(label+'.json')).read_text(encoding='utf8'));key=obj['keys'];presets=[];hashes=set();variantrows=[]
   # Texture alpha and original texels are preserved even in the default preset.
   imagekey=key['Texture'];basepng=src/(label+'.png');size=Image.open(basepng).size
   for mapping in alternate_maps(label,gs,obj):
    if not mapping:raw=old[(0x00b2d882,0,imagekey)];tex=imagekey
    else:
     try:im=atlas_variant(gs,mapping,size)
     except KeyError as ex:raise ValueError((label,mapping,'missing original dependency',ex))
     token=sha(im.tobytes())
     if token in hashes:continue
     hashes.add(token);tex=fnv('Elanvr.OpenForBusiness.Swatch.'+label+'.'+json.dumps(mapping,sort_keys=True));file=O/(label+'.swatch'+str(len(presets))+'.png');im.save(file);raw=None
    presets.append(dict(id=len(presets),texture=f'{tex:016X}'));variantrows.append(dict(mapping=mapping,texture=tex,png=None if raw else file.name))
   # One true default is retained for originals that have no alternate material.
   iscatalog=any(r['type']==0x319e4f1d for r in obj['resources'])
   if iscatalog:
    spec=O/(label+'.presets.json');spec.write_text(json.dumps(presets),encoding='utf8');objd=O/(label+'.objd');c.tool('CatalogRepairTool','catalog',src/(label+'.objd'),objd,spec,f'{XML:016X}','ofbAtlas.'+label);add((0x319e4f1d,0,key['OBJD']),objd)
   config=O/(label+'.materials.json');config.write_text(json.dumps(gs),encoding='utf8')
   for r in obj['resources']:
    if r['type']not in [0x01661233,0x01d10f34]:continue
    target=O/r['file'];c.tool('CatalogRepairTool','model',src/r['file'],target,config,'presets'if iscatalog else'none',B/'research/catalog_repairs/EndTable.modl','ofbAtlas.'+label);add((r['type'],r['group'],r['instance']),target)
   objects.append(dict(label=label,catalog=iscatalog,folder=folder,variants=variantrows,groups=[dict(name=g['name'],properties=g['properties'],material=g['material'])for g in gs]))
   print(label,len(presets),'original presets',flush=True)
 # Concrete native sockets: animated parenting uses actual RIG transforms, not
 # only RSLT fallback matrices. Preserve all source bones and their indices.
 for obj in fixtures['objects']:
  label=obj['label'];src=B/'local_ts3_shop_fixtures';rig=SkeletonRig();rig.read(io.BytesIO((src/(label+'.rig')).read_bytes()));anchor=next(b for b in rig.bones if b.name=='transformBone');rows=json.loads((src/(label+'.slots.json')).read_text(encoding='utf8'))
  for ix,row in enumerate(rows):
   m=np.array(row['matrix']).reshape(3,4);name=('_ctnm_ofb_'if row.get('container')else'_route_ofb_')+str(ix);bone=Bone(rig);bone.name=name;bone.flags=0x23;bone.parent=anchor;bone.position=list(m[:,3]);bone.orientation=list(matrix_quaternion(m[:,:3]));rig.bones.append(bone);bone.opposite=bone;row['bone_hash']=c.FNV32.hash(name)
  stream=io.BytesIO();rig.write(stream);path=O/(label+'.rig');path.write_bytes(stream.getvalue());add((0x8eaf13de,0,obj['keys']['Model']),path)
  path=O/(label+'.slots.json');path.write_text(json.dumps(rows),encoding='utf8');target=O/(label+'.rslt');c.tool('FixturePhysicsTool','slots',c.N/'Dresser_8DA50A85609E4ACC.rslt',target,f"{obj['keys']['Slots']:016X}",path);add((0xd3044521,0,obj['keys']['Slots']),target)
 (O/'manifest.json').write_text(json.dumps(dict(baseline_sha256=sha(OLD.read_bytes()),resources=list(resources.values()),objects=objects,complate=XML,translations_languages=[0,0x13,0x14],in_game_tested=False),indent=2,ensure_ascii=False),encoding='utf8')
 print('Catalog resources ready; encode swatch DDS with the pinned Pillow runtime')
if __name__=='__main__':main()
