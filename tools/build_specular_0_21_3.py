"""Native preset RGB specular maps, retaining the original uniform shininess.

Uses immutable 0.21.2 catalogs and completed surface-repair model inputs.
Produces a separate overlay manifest; does not mutate any existing inputs.
SpecularMap alpha is deliberately zero: native Phong's RGB coefficient is
supported by inspected bytecode, but per-pixel shininess is not.
"""
from pathlib import Path
import sys,json,io,hashlib,copy,subprocess,xml.etree.ElementTree as ET
B=Path(__file__).resolve().parents[1]
sys.path[:0]=[str(B/'build/clothing_python'),str(B/'tools')]
import numpy as np
from PIL import Image
from compress_fixture_dds import encode
import build_shop_fixtures as f
import build_commercial_objects as c
from dbpf import read_index,read_resource
from package_mod import fnv

S=B/'local_ts3_surface_repairs_0_21_3';O=S/'specular'
OLD=Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.21.2/Elanvr_OpenForBusiness_TS3.package')
SOURCE={**c.BY,**f.BY}
def sha(raw):return hashlib.sha256(raw).hexdigest()

def main():
 O.mkdir(exist_ok=True);before=O/'before';before.mkdir(exist_ok=True)
 old={e[:3]:e for e in read_index(OLD)}
 surface=json.loads((S/'manifest.json').read_text(encoding='utf8'))
 assert sha(OLD.read_bytes())==surface['baseline_sha256']
 current={(r['type'],r['group'],r['instance']):r for r in surface['resources']}
 base=json.loads((B/'local_ts3_catalog_repairs/manifest.json').read_text(encoding='utf8'))
 repairs={o['label']:o for o in base['objects']}
 alpha_report=B/'research/surface_audit_0213/alpha_equality.json'
 # This release's independent audit compares every alpha texel in every
 # active PhongAlpha subset/variant. Without its evidence retain the safe
 # unoptimized recipe; never guess that alternate awning cutouts are equal.
 dynamic_alpha=None
 if alpha_report.exists():
  report=json.loads(alpha_report.read_text(encoding='utf8'))
  if report.get('comparisons')!=262:raise ValueError('Unexpected alpha audit input set')
  dynamic_alpha={row['label']for row in report['failures']}
 catalog={};groups={}
 for folder in ['local_ts3_shop_fixtures','local_ts3_commercial_objects']:
  m=json.loads((B/folder/'manifest.json').read_text(encoding='utf8'))
  for obj in m['objects']:
   label=obj['label'];catalog[label]=obj
   groups[label]=json.loads((B/folder/(label+'.json')).read_text(encoding='utf8'))
 c.trade.original=lambda n:SOURCE[n.lower()]
 images={};props={};resources={};variant_maps={};records=[];commands=[];checks=[];model_inputs={}
 def add(key,path,oldraw=None):
  resources[key]=dict(type=key[0],group=key[1],instance=key[2],
    file=path.relative_to(S).as_posix(),sha256=sha(path.read_bytes()),
    previous_sha256=sha(oldraw)if oldraw is not None else None)
 def material(n):
  if n not in props:
   props[n]=dict(f.load_resource(str(SOURCE[n.lower()+'_txmt']),0).nodes[0].Mat_properties)
  return props[n]
 def dimensions(g):
  p=g['properties'];name=p.get('stdMatBaseTextureName')
  if not name:return (16,16)
  if name not in images:
   images[name]=Image.open(io.BytesIO(c.trade.texture(name.split('!')[-1]+'_txtr'))).size
  return images[name]
 def coefficients(label,v):
  return [tuple(float(x)for x in material(v['mapping'].get(str(n),v['mapping'].get(n,g['material']))).get('stdMatSpecCoef','0,0,0').split(','))for n,g in enumerate(groups[label])]
 def eligible(g):
  p=g['properties'];blend=p.get('stdMatAlphaBlendMode','none')
  if blend in ['additive']or blend=='blend'and not p.get('stdMatBaseTextureName'):return False
  if blend=='none'and sum(float(x)for x in p.get('stdMatEmissiveCoef','0,0,0').split(','))>.01:return False
  return True
 texture_cache={};texture_specs={}
 def specular(label,v):
  gs=groups[label];colors=coefficients(label,v)
  if any(min(k)<0 or max(k)>1 for k in colors):raise ValueError('Specular coefficient cannot be represented: '+label)
  active=[col for g,col in zip(gs,colors)if eligible(g)]
  if not active:active=[(0.,0.,0.)]
  uniform=all(col==active[0]for col in active)
  size=(4,4)if uniform else Image.open(B/repairs[label]['folder']/(label+'.png')).size
  signature=(size,tuple(active)if uniform else tuple(colors),
    None if uniform else tuple((dimensions(g),tuple(np.floor(np.array(g['source_uv']).min(0)+1e-5).astype(int)),tuple(np.maximum(np.ceil(np.array(g['source_uv']).max(0)-1e-5).astype(int),np.floor(np.array(g['source_uv']).min(0)+1e-5).astype(int)+1)))for g in gs))
  if signature in texture_specs:return texture_specs[signature]
  def rgba(col):return tuple(round(x*255)for x in col)+(0,)
  if uniform:im=Image.new('RGBA',size,rgba(active[0]))
  else:
   im=Image.new('RGBA',size,(0,0,0,0));x=4
   for g,col in zip(gs,colors):
    w,h=dimensions(g);uv=np.array(g['source_uv']);lo=np.floor(uv.min(0)+1e-5).astype(int);hi=np.maximum(np.ceil(uv.max(0)-1e-5).astype(int),lo+1);span=hi-lo
    w*=int(span[0]);h*=int(span[1]);im.paste(rgba(col),(x-4,0,x+w+4,h+8));x+=w+8
   if x-4>size[0]:raise ValueError('Specular atlas layout overflow '+label)
  # BC3 encoders are allowed to discard RGB of fully transparent pixels.
  # Specular RGB is independent of opacity, so encode opaque RGB first, then
  # write exact zero-only BC3 alpha blocks without touching any RGB block.
  encoding=im.copy();encoding.putalpha(255);raw=bytearray(encode(encoding))
  assert (len(raw)-128)%16==0
  for block in range(128,len(raw),16):raw[block:block+8]=b'\0'*8
  raw=bytes(raw)
  # The encoder pads sub-4x4 inputs with black. A constant BC3 block is valid
  # for the smaller final mips too; retain its color at 2x2 and 1x1 explicitly.
  if uniform:raw=raw[:128]+raw[128:144]*3
  digest=sha(raw)
  if digest in texture_cache:key=texture_cache[digest]
  else:
   key=fnv('Elanvr.OpenForBusiness.Surface0213.Specular.'+digest);path=O/(f'Specular_{key:016X}.dds');path.write_bytes(raw);add((0x00b2d882,0,key),path);texture_cache[digest]=key
   decoded=np.array(Image.open(io.BytesIO(raw)).convert('RGBA'));expected=np.array(im)
   error=np.abs(decoded[:,:,:3].astype(int)-expected[:,:,:3].astype(int));
   if error.mean()>6 or error.max()>16:raise ValueError('Specular compression mismatch '+label+': '+str((error.mean(),error.max(),colors)))
  texture_specs[signature]=key;return key
 # Compute every variant first, so counter base/top/corner matches do not rely
 # on aliased diffuse texture identities (finishes can share diffuse texels).
 for label,obj in repairs.items():
  variant_maps[label]=[specular(label,v)for v in obj['variants']]
 for label,obj in repairs.items():
  gs=groups[label];definition=catalog[label];base_spec=variant_maps[label][0]
  for r in definition['resources']:
   if r['type']not in [0x01661233,0x01d10f34]:continue
   key=r['type'],r['group'],r['instance']
   if key in current:
    source=S/current[key]['file']
    if sha(source.read_bytes())!=current[key]['sha256']:raise ValueError('Surface input still changing '+str(source))
   else:
    source=before/(label+'.'+('modl'if r['type']==0x01661233 else'mlod'));source.write_bytes(read_resource(OLD,old[key]))
   model_inputs[key]=source
   path=O/(label+'.'+('modl'if r['type']==0x01661233 else'mlod'))
   commands.append(['model',str(source),str(path),f'{base_spec:016X}'])
   checks.append(['verify-model',str(source),str(path)])
  if not obj['catalog']:continue
  family=next((name for name in ['ClubCounter','LoftCounter']if label.startswith(name)),None)
  source_xml=fnv('Elanvr.OpenForBusiness.OriginalAtlas.'+family+'.Complate')if family else base['complate']
  key=(0x0333406c,0,source_xml)
  xml=(S/current[key]['file']).read_bytes()if key in current else read_resource(OLD,old[key])
  root=ET.fromstring(xml)
  if dynamic_alpha is not None and label not in dynamic_alpha:
   for part in root.findall('texturePart'):
    for destination in list(part.findall('destination')):
     if destination.attrib.get('textureName')=='AlphaMap':part.remove(destination)
  variables=root.find('variables');rows=[]
  if family:
   targets=[family+s for s in ['', 'Top','Corner']];params=['BaseSpecAtlas','TopSpecAtlas','CornerSpecAtlas']
   def effective(l,v):return tuple(v['mapping'].get(str(i),v['mapping'].get(i,g['material']))for i,g in enumerate(groups[l][:2]))
   for v in obj['variants']:
    desired=effective(label,v);values=[]
    for target,param in zip(targets,params):
     candidates=repairs[target]['variants'];n=next(n for n,w in enumerate(candidates)if effective(target,w)==desired)
     values.append(dict(parameter=param,texture=f'{variant_maps[target][n]:016X}'))
    rows.append(dict(specular=values))
  else:
   targets=[label];params=['AtlasSpec'];rows=[dict(specular=[dict(parameter='AtlasSpec',texture=f'{tex:016X}')])for tex in variant_maps[label]]
  for param in params:ET.SubElement(variables,'param',dict(type='texture',name=param,default='',uiCategory='Textures'))
  parts=root.findall('texturePart');assert len(parts)==len(targets)
  for part,param in zip(parts,params):
   dest=ET.SubElement(part,'destination',dict(textureName='SpecMap'))
   ET.SubElement(dest,'step',dict(type='DrawImage',texture='($'+param+')',enableFiltering='true',enableBlending='false',colorWrite='All'))
  private=fnv('Elanvr.OpenForBusiness.Surface0213.'+label+'.ComplateSpecular')
  path=O/(label+'.Complate.xml');ET.ElementTree(root).write(path,encoding='utf-8',xml_declaration=False);add((0x0333406c,0,private),path)
  objd=(0x319e4f1d,0,definition['keys']['OBJD']);oldraw=read_resource(OLD,old[objd]);source=before/(label+'.objd');source.write_bytes(oldraw)
  path=O/(label+'.objd');spec=O/(label+'.presets.json');spec.write_text(json.dumps(rows),encoding='utf8')
  commands.append(['catalog',str(source),str(path),str(spec),f'{private:016X}']);checks.append(['verify-catalog',str(source),str(path)])
  changed_power=[]
  for n,v in enumerate(obj['variants']):
   for k,g in enumerate(gs):
    original=float(g['properties'].get('stdMatSpecPower','20'));selected=material(v['mapping'].get(str(k),v['mapping'].get(k,g['material'])))
    if float(selected.get('stdMatSpecPower','20'))!=original:changed_power.append(dict(preset=n+1,subset=k,source_power=selected.get('stdMatSpecPower'),retained_uniform_power=original))
  records.append(dict(label=label,private_complate=private,presets=len(rows),specular_textures=variant_maps[label],uniform_shininess_differences=changed_power,dynamic_alpha_destination=dynamic_alpha is None or label in dynamic_alpha))
 deps=['s3pi.Interfaces','s3pi.Helpers','s3pi.Settings','System.Custom','s3pi.CatalogResource','s3pi.GenericRCOLResource','s3pi.RCOLChunks','s3pi.MeshChunks']
 c.clothing.compile_tool('SpecularMapTool0213',deps)
 path=O/'commands.json';path.write_text(json.dumps(commands),encoding='utf8');print(c.tool('SpecularMapTool0213','batch',path),flush=True)
 path=O/'checks.json';path.write_text(json.dumps(checks),encoding='utf8');print(c.tool('SpecularMapTool0213','batch',path),flush=True)
 for label,obj in repairs.items():
  definition=catalog[label]
  for r in definition['resources']:
   if r['type']not in [0x01661233,0x01d10f34]:continue
   key=r['type'],r['group'],r['instance'];path=O/(label+'.'+('modl'if r['type']==0x01661233 else'mlod'));oldraw=read_resource(OLD,old[key])
   if path.read_bytes()!=model_inputs[key].read_bytes():add(key,path,oldraw)
  if obj['catalog']:
   key=(0x319e4f1d,0,definition['keys']['OBJD']);add(key,O/(label+'.objd'),read_resource(OLD,old[key]))
 result=dict(version='0.21.3',baseline_sha256=surface['baseline_sha256'],resources=list(resources.values()),
  objects=records,native_game_executed=False,contract='SpecMap.rgb * MATD.Specular, MATD.Shininess uniform; native bytecode verified',
  limits=['Original base uniform shininess retained. Per-swatch exponent differences cannot be represented in SpecularMap alpha.'],
  native_shader_evidence='research/surface_audit_0213/native_specular_contract.json',
  alpha_equality_report='research/surface_audit_0213/alpha_equality.json',dynamic_alpha_labels=sorted(dynamic_alpha)if dynamic_alpha is not None else None)
 (O/'manifest.json').write_text(json.dumps(result,indent=2),encoding='utf8')
 print('SPECULAR OVERLAY',len(resources),'resources',len(records),'catalogs',len(texture_cache),'native specular DDS',flush=True)

if __name__=='__main__':main()
