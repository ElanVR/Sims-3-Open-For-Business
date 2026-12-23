"""Audit real native resource streams, original contracts and final package.

Does not simulate rendering. In-game verification remains explicitly separate.
"""
from pathlib import Path
import sys,json,hashlib,io,struct,subprocess,xml.etree.ElementTree as ET
import numpy as np
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B/'tools'),str(B)]
from build_catalog_repairs_0_21_1 import OLD,OUT,stbl
import build_commercial_objects as c
from native_animation_slots import read_slots
from s3py.animation.rig import SkeletonRig
from animation_retarget import rotate,multiply,unit
from dbpf import read_index,read_resource
O=B/'local_ts3_catalog_repairs';checks=0
def check(ok,label):
 global checks
 if not ok:raise AssertionError(label)
 checks+=1
def package(path):return{e[:3]:read_resource(path,e)for e in read_index(path)}
def main():
 data=package(OUT/'Elanvr_OpenForBusiness_TS3.package');old=package(OLD);m=json.loads((O/'manifest.json').read_text(encoding='utf8'));resources={(r['type'],r['group'],r['instance']):r for r in m['resources']};check(len(resources)==len(m['resources']),'Unique resource keys')
 for key,r in resources.items():check(key in data and hashlib.sha256(data[key]).hexdigest()==r['sha256'],'Readback '+r['file'])
 check(all(data[k]==v for k,v in old.items()if k not in resources and k[0]!=0x073faa07),'Every unrelated old resource byte-identical')
 path=B/'build/catalog_repair_native_readback';path.mkdir(exist_ok=True);commands=[];models=[]
 for key,r in resources.items():
  if key[0]in [0x01661233,0x01d10f34]:
   p=path/('old_'+r['file']);p.write_bytes(old[key]);q=path/('new_'+r['file']);q.write_bytes(data[key]);commands.append(['verify-model',str(p),str(q)]);models.append((Path(r['file']).stem,r['file']))
  if key[0]==0x319e4f1d:(path/r['file']).write_bytes(data[key])
 c.clothing.compile_tool('CatalogRepairTool',['s3pi.Interfaces','s3pi.Helpers','s3pi.Settings','System.Custom','s3pi.CatalogResource','s3pi.GenericRCOLResource','s3pi.RCOLChunks','s3pi.MeshChunks'])
 commandsfile=path/'commands.json';commandsfile.write_text(json.dumps(commands),encoding='utf8');raw=c.tool('CatalogRepairTool','batch',commandsfile);readback=[json.loads(l)for l in raw.splitlines()];check(len(readback)==len(models),'Every modified native model parsed')
 objects={o['label']:o for o in m['objects']};alphatest=glass=0;preserved=0
 for (label,file),parsed in zip(models,readback):
  source=objects[label];gs=source['groups'];check(len(parsed['materials'])==len(gs),'Every visible subset has its own original material '+file);preserved+=parsed['preserved']
  for g,mat in zip(gs,parsed['materials']):
   props=g['properties'];blend=props.get('stdMatAlphaBlendMode','none');cutout=props.get('stdMatAlphaTestEnabled')=='1';isglass=blend=='blend'and 'stdMatBaseTextureName'not in props
   if isglass:
    check(mat['shader']=='GlassForObjects'and not mat['texture'],'Uniform glass uses native untextured glass shader '+label);check(abs(mat['diffuse'][0][3]-float(props.get('stdMatUntexturedDiffAlpha','1')))<1e-5,'Original glass alpha '+label);glass+=1
   elif cutout:
    check(mat['shader']=='PhongAlpha'and mat['cutout']==[1],'Original alpha-test connected to TS3 shader '+label);check(mat['texture'],'Cutout uses original RGBA map');alphatest+=1
   elif blend=='blend':check(mat['shader']=='PhongAlpha','Blended original texture '+label)
   elif blend=='additive':check(mat['shader']=='Additive','Additive original material '+label)
   if source['catalog']and not isglass:check(mat['name']==c.FNV32.hash('ofbAtlas.'+label),'Native material part matches preset recipe '+label)
 # Native catalogs and private compositor resources, not manifest preset counts.
 catalogs=[json.loads(l)for l in c.tool('CatalogRepairTool','cataloginfo',path).splitlines()];bylabel={o['label']:o for o in m['objects']};swatches=0;visible=0
 for row in catalogs:
  label=Path(row['file']).stem;expect=bylabel[label];check(len(row['presets'])==len(expect['variants']),'Real OBJD preset count '+label);visible+=row['visible'];swatches+=len(row['presets'])
  for preset,v in zip(row['presets'],expect['variants']):
   check((0x0333406c,0,preset['xml'])in data,'Preset compositor exists');xml=ET.fromstring(data[(0x0333406c,0,preset['xml'])]);check(xml.tag=='complate','Native complate XML');check(v['texture']in preset['textures'],'Preset points to exact original color texture')
   for tex in preset['textures']:check((0x00b2d882,0,tex)in data,'Every preset DDS exists')
   for step in xml.findall('.//step'):check(step.attrib.get('enableBlending')=='false'and step.attrib.get('colorWrite')=='All','Native RGBA copy preserves alpha')
   if label.endswith('Counter')or label.endswith('CounterTop')or label.endswith('CounterCorner'):check(len(xml.findall('texturePart'))==3 and len(preset['textures'])==4,'Modular straight/top/corner atlases all supplied')
 # Engine parenting resolves the actual RIG bone. Check its composed pose against
 # the serialized RSLT fallback, including orientation, not generated metadata.
 fixtures=json.loads((B/'local_ts3_shop_fixtures/manifest.json').read_text(encoding='utf8'));sockets=0
 for obj in fixtures['objects']:
  rig=SkeletonRig();rig.read(io.BytesIO(data[(0x8eaf13de,0,obj['keys']['Model'])]));poses={}
  def pose(bone):
   if bone.name in poses:return poses[bone.name]
   p=np.array(bone.position);q=np.array(bone.orientation)
   if bone.parent:
    pp,qq=pose(bone.parent);p=pp+rotate(qq,p);q=unit(multiply(qq,q))
   poses[bone.name]=(p,q);return p,q
  bones={c.FNV32.hash(b.name):b for b in rig.bones};slots=read_slots(data[(0xd3044521,0,obj['keys']['Slots'])]);names=set()
  for slot in slots:
   check(slot['name']not in names,'Unique slot name '+obj['label']);names.add(slot['name']);check(slot['bone']in bones,'Slot has real native bone');p,q=pose(bones[slot['bone']]);check(np.allclose(p,slot['matrix'][:,3],atol=1e-5),'RIG/RSLT world position '+obj['label']);rotation=np.column_stack([rotate(q,np.eye(3)[i])for i in range(3)]);check(np.allclose(rotation,slot['matrix'][:,:3],atol=2e-5),'RIG/RSLT world orientation '+obj['label']);sockets+=slot['kind']=='container'
  check(len({s['bone']for s in slots})==len(slots),'Each native slot has its own socket bone')
 # Real locale keys: English/Spanish ES/MX resolve every visible product GUID.
 source=json.loads((B/'build/fixture_catalog.json').read_text());allvisible=set(source['visible']);locales={}
 for (t,g,k),raw in data.items():
  if t==0x220557da:locales.setdefault(k>>56,{}).update(stbl(raw))
 for row in source['catalogs']:
  if int(Path(row['file']).stem,16)not in allvisible:continue
  for lang in [0,0x13,0x14]:
   check(bool(locales[lang].get(row['data']['name_guid'])),'Localized catalog name '+row['data']['name']);check(bool(locales[lang].get(row['data']['desc_guid'])),'Localized catalog description '+row['data']['name'])
 report=dict(status='PASS',checks=checks,visible_catalogs_with_native_presets=visible,presets=swatches,visible_catalog_strings_checked=len(allvisible),native_model_resources=len(models),geometry_skin_bounds_chunks_byte_identical=preserved,cutout_subsets=alphatest,native_glass_subsets=glass,physical_container_sockets=sockets,resources=len(resources),native_game_executed=False)
 (B/'build/catalog_repairs_audit.json').write_text(json.dumps(report,indent=2),encoding='utf8');print(json.dumps(report,indent=2))
if __name__=='__main__':main()
