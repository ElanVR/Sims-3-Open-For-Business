"""Repair immutable 0.21.2 render streams; leave gameplay and geometry intact."""
from pathlib import Path
import sys,json,hashlib,io,struct,xml.etree.ElementTree as ET
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B/'tools'),str(B)]
import build_commercial_objects as c
from dbpf import read_index,read_resource
import swatch_audit_0213_inventory as sw
from compress_fixture_dds import encode
from PIL import Image
import numpy as np
OLD=Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.21.2/Elanvr_OpenForBusiness_TS3.package')
BASELINE='1921ccfba64566da28e1a287fce1ac1734f8e9e182bb91b57c2e01de64a6a5b2'
O=B/'local_ts3_surface_repairs_0_21_3'
MODELS={0x01661233,0x01d10f34}
def sha(data):return hashlib.sha256(data).hexdigest()
def key(r):return r['type'],r['group'],r['instance']
def model_sources():
 result={}
 for folder in sorted(B.glob('local_ts3_*')):
  p=folder/'manifest.json'
  if not p.exists()or folder==O:continue
  m=json.loads(p.read_text(encoding='utf-8-sig'))
  for r in m.get('resources',[]):
   if r['type']in MODELS:
    source=folder/Path(r['file']).with_suffix('.json');groups=None
    if source.exists():
     g=json.loads(source.read_text(encoding='utf-8-sig'))
     if isinstance(g,list)and all(isinstance(x,dict)and 'properties'in x for x in g):groups=source
    if key(r)not in result or groups:result[key(r)]=(Path(r['file']).stem,groups)
 # Catalog material recipes contain full source properties and take priority.
 for r in sw.M['resources']:
  if r['type']in MODELS:result[key(r)]=(Path(r['file']).stem,B/'local_ts3_catalog_repairs'/(Path(r['file']).stem+'.materials.json'))
 return result
def alpha_blocks_only(original,new):
 """BC3 alpha has independent eight-byte blocks: preserve ALL RGB/mip bytes."""
 assert original[:4]==new[:4]==b'DDS 'and original[84:88]==new[84:88]==b'DXT5'
 assert len(original)==len(new)and original[12:32]==new[12:32]
 raw=bytearray(original)
 for i in range(128,len(raw),16):raw[i:i+8]=new[i:i+8]
 assert all(raw[i+8:i+16]==original[i+8:i+16]for i in range(128,len(raw),16))
 return bytes(raw)
def main():
 assert sha(OLD.read_bytes())==BASELINE
 O.mkdir(exist_ok=True);before=O/'before';after=O/'after';before.mkdir(exist_ok=True);after.mkdir(exist_ok=True)
 index={e[:3]:e for e in read_index(OLD)};sources=model_sources();resources=[];commands=[];models=[]
 def add(k,p,original):resources.append(dict(type=k[0],group=k[1],instance=k[2],file=p.relative_to(O).as_posix(),sha256=sha(p.read_bytes()),previous_sha256=sha(original)))
 for k,e in index.items():
  if k[0]not in MODELS:continue
  label,source=sources.get(k,(f'{k[2]:016X}',None));suffix='.modl'if k[0]==0x01661233 else'.mlod';filename=f'{label}_{k[2]:016X}{suffix}'
  p=before/filename;q=after/filename;raw=read_resource(OLD,e);p.write_bytes(raw)
  commands.append(['repair',str(p),str(q),str(source)if source else'-'])
  models.append(dict(type=k[0],group=k[1],instance=k[2],file=q.relative_to(O).as_posix(),before=p.relative_to(O).as_posix(),label=label,source=source.relative_to(B).as_posix()if source else None))
 command=O/'commands.json';command.write_text(json.dumps(commands));lines=c.tool('material_audit_0213_repair','batch',command).splitlines();assert len(lines)==len(models)
 for m in models:
  p=O/m['file'];original=(O/m['before']).read_bytes()
  if p.read_bytes()!=original:add(key(m),p,original)
 alpha=[];done={}
 for label,obj in sw.OBJECTS.items():
  for vi,v in enumerate(obj['variants']):
   if not any(abs(float(p.get('stdMatAlphaMultiplier','1'))-1)>1e-9 for g,p in sw.effective(label,v)):continue
   k=0x00b2d882,0,v['texture'];raw=read_resource(OLD,index[k]);im,changes=sw.corrected_alpha_atlas(label,v,raw)
   encoded=alpha_blocks_only(raw,encode(im));decoded=Image.open(io.BytesIO(encoded)).convert('RGBA');oldim=Image.open(io.BytesIO(raw)).convert('RGBA')
   assert np.array_equal(np.array(oldim)[:,:,:3],np.array(decoded)[:,:,:3]),'Alpha repair changed RGB'
   samples=sw.triangle_alpha_samples(label,v,encoded);original_samples=sw.triangle_alpha_samples(label,v,raw)
   for row in samples:
    if abs(row['multiplier']-1)>1e-9:assert row['mae']<.02,(label,row)
   if k in done:assert done[k]==sha(encoded),'Conflicting shared swatch atlas'
   else:
    done[k]=sha(encoded);p=after/f'{v["texture"]:016X}.dds';p.write_bytes(encoded);add(k,p,raw)
   alpha.append(dict(label=label,variant=vi,key=list(k),changes=changes,before=original_samples,after=samples,rgb_blocks_identical=True))
 # Legacy generic presets include awning recolors with different cutout masks.
 # They need both samplers updated. Counter-family masks are invariant, so keep
 # their original recipes instead of generating an unused second large atlas.
 xml=[]
 for k,e in index.items():
  if k[0]!=0x0333406c:continue
  if k[2]!=sw.M['complate']:continue
  raw=read_resource(OLD,e)
  if b'OFBOriginalAtlas'not in raw:continue
  tree=ET.fromstring(raw);count=0
  for part in tree.findall('texturePart'):
   diffuse=part.find("destination[@textureName='DiffuseMap']")
   if diffuse is not None and part.find("destination[@textureName='AlphaMap']")is None:
    dest=ET.fromstring(ET.tostring(diffuse));dest.set('textureName','AlphaMap');part.append(dest);count+=1
  assert count>0
  p=after/f'{k[2]:016X}.xml';p.write_bytes(ET.tostring(tree,encoding='utf-8'));add(k,p,raw);xml.append(dict(key=list(k),parts=count))
 manifest=dict(version='0.21.3',baseline_sha256=BASELINE,resources=resources,models=models,alpha=alpha,compositors=xml,geometry_and_anchors_preserved=True,material_hashes_preserved=True,game_executed=False)
 (O/'manifest.json').write_text(json.dumps(manifest,indent=2));print(json.dumps(dict(models=len(models),changed_models=sum(r['type']in MODELS for r in resources),alpha_atlases=len(done),alpha_variants=len(alpha),compositors=len(xml),resources=len(resources))))
if __name__=='__main__':main()
