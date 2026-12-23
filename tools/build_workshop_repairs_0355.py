"""Bounded private asset repairs from the exact installed 0.35.4 package."""
from pathlib import Path
import copy,hashlib,inspect,io,json,struct,subprocess,sys
ROOT=Path(__file__).resolve().parents[1];sys.path[:0]=[str(ROOT),str(ROOT/'tools')]
import numpy as np
from PIL import Image
import build_workbench_servo_cas_0350 as cas
from animation_retarget import *
from build_trade_objects import skeleton
from compress_clothing_dds import encode
from native_animation_slots import read_slots,slot_local
from dbpf import read_index,read_resource
from research_workbenches_0350 import O,dump
STAGE=Path('D:/TS3_Modding_Build/OFB/workshop_repairs_0_35_5')
BASE=Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.35.4/Elanvr_OpenForBusiness_TS3.package')
HASH='bf291f321fb42068c75b56f91ace5c5a76c2970d29df3d737b435c70394e1c71'
def sha(p):return hashlib.sha256(Path(p).read_bytes()).hexdigest()
def main():
 assert sha(BASE)==HASH;STAGE.mkdir(exist_ok=True);out=STAGE/'assets';out.mkdir(exist_ok=True)
 index={e[:3]:e for e in read_index(BASE)};rows=[]
 def add(key,path,**meta):
  assert key in index
  old=read_resource(BASE,index[key]);before=out/(path.name+'.0354');before.write_bytes(old)
  assert path.read_bytes()!=old,path
  rows.append(dict(type=key[0],group=key[1],instance=key[2],file=str(path),sha256=sha(path),previous_file=str(before),previous_sha256=sha(before),**meta))
 libs=ROOT/'build/object_tools';vendor=O/'research/servo_native/vendor'
 deps=['s3pi.Interfaces','s3pi.Helpers','s3pi.Settings','System.Custom','s3pi.GenericRCOLResource','s3pi.RCOLChunks','s3pi.MeshChunks','s3pi.CatalogResource']
 # Catalogue wrapper is named CatalogResource in this established toolchain.
 deps=[n for n in deps if (libs/(n+'.dll')).exists()]
 cat=next(libs.glob('*CatalogResource.dll'));refs=[*['/reference:'+str(libs/(n+'.dll')) for n in deps],'/reference:'+str(cat)]
 exe=libs/'WorkshopRepairTool0355.exe';cmd=['C:/Windows/Microsoft.NET/Framework/v4.0.30319/csc.exe','/nologo','/out:'+str(exe),*refs,str(ROOT/'tools/WorkshopRepairTool0355.cs')]
 r=subprocess.run(cmd,capture_output=True,text=True);assert r.returncode==0,r.stdout+r.stderr
 objects=json.loads((O/'assets/manifest.json').read_text(encoding='utf8'))['objects']
 for obj in objects:
  label=obj['label'];keys=obj['keys']
  if label.startswith('Craft'):
   key=(0x319e4f1d,0,keys['OBJD']);source=out/(label+'.input.objd');source.write_bytes(read_resource(BASE,index[key]));target=out/(label+'.objd')
   subprocess.run([str(exe),'drag',str(source),str(target)],check=True);add(key,target,repair='live_drag',label=label)
  if label not in ['ToyWorkbench','RobotWorkbench']:continue
  rig=SkeletonRig();rig.read(io.BytesIO(read_resource(BASE,index[0x8eaf13de,0,keys['Model']])));routes=copy.deepcopy(obj['routes'])
  desired={0:'slot_containment',10:'slot_containment',11:'slot_containment'} if label=='ToyWorkbench' else {0:'slot_robotcraftingstation_0',10:'slot_robotcraftingstation_0',11:'slot_robotcraftingstation_1'}
  original_routes=copy.deepcopy(routes)
  for slot,source in desired.items():
   row=next(r for r in routes if r['slot_hash']==FNV32.hash('ContainmentSlot_'+str(slot)))
   authored=next(r for r in original_routes if r['source']==source and r['container'])
   for field in ['matrix','position','orientation','source']:row[field]=copy.deepcopy(authored[field])
   b=next(b for b in rig.bones if b.name=='ContainmentSlot_'+str(slot));b.parent=next(b for b in rig.bones if b.name==source);b.position=[0.,0.,0.];b.orientation=[0.,0.,0.,1.]
  target=out/(label+'.rig');s=io.BytesIO();rig.write(s);target.write_bytes(s.getvalue());add((0x8eaf13de,0,keys['Model']),target,repair='material_slots',label=label)
  recipe=out/(label+'.slots.json');dump(recipe,routes);source=out/(label+'.input.rslt');source.write_bytes(read_resource(BASE,index[0xd3044521,0,keys['Slots']]))
  target=out/(label+'.rslt');subprocess.run([str(libs/'CommercialPhysicsTool.exe'),'slots',str(source),str(target),f'{keys["Slots"]:016X}',str(recipe)],check=True)
  add((0xd3044521,0,keys['Slots']),target,repair='material_slots',label=label)
 # Recover the source anatomical foot direction instead of equating TS2 and
 # TS3 foot axes: the previous map sent a toe straight up the native calf.
 code=inspect.getsource(cas.geometry)
 needle='sp,sq=sw[src];tp,tq=tw[dst];'
 replacement="""sp,sq=sw[src];tp,tq=tw[dst];
   if src.endswith(('_foot','_toe')):
    side=src[0];sf=side+'_foot';st=side+'_toe';df='b__'+side.upper()+'_Foot__';dt='b__'+side.upper()+'_Toe__'
    fp,fq=sw[sf];dp,dq=tw[df];calibration=between(rotate(inverse(fq),sw[st][0]-fp),rotate(inverse(dq),tw[dt][0]-dp))
    sq=fq;tq=unit(multiply(dq,calibration))
   """
 assert code.count(needle)==1;scope=dict(cas.__dict__);exec(code.replace(needle,replacement),scope)
 plan=copy.deepcopy(json.loads((O/'servo_cas/build_plan.json').read_text(encoding='utf8')))
 plan['skins']=[];plan['parts']=[]
 for p in plan['geometry']:
  stem=Path(p['source']).name # authoritative source path retained by geometry()
  name=Path(p['file']).name.split('.lod')[0];stem=('afHairLobot' if name=='FemaleHead' else 'amHairLobot') if name.endswith('Head') else 'auBodyLobotNaked'
  lod=int(Path(p['file']).name.split('.lod')[1][0]);g=scope['geometry'](stem,lod);p.update(g);p['file']=str(out/Path(p['file']).name)
 for p in plan['proxies']:
  p['file']=str(out/Path(p['file']).name);name=Path(p['file']).stem
  g=next(r for r in plan['geometry'] if Path(r['file']).name==name+'.lod1.geom');points=np.array([v['position'] for v in g['vertices']]);p['bounds']=[*points.min(0),*points.max(0)]
 build=out/'servo_build_plan.json';dump(build,plan)
 subprocess.run([str(vendor/'WorkbenchServoCasTool0350.exe'),str(build)],check=True)
 for p in plan['geometry']+plan['proxies']:
  target=Path(p['file']);key=(p['key']['type'],0,int(p['key']['instance'],16));isgeom=key[0]==0x015a1849
  if isgeom:
   fixed=out/(target.name+'.metal');subprocess.run([str(exe),'metal',str(target),str(fixed)],check=True);target.write_bytes(fixed.read_bytes())
  raw=bytearray(target.read_bytes());struct.pack_into('<II',raw,0,3,0 if isgeom else 1)
  if isgeom:raw[20:36]=bytes(16)
  target.write_bytes(raw)
  if target.read_bytes()!=read_resource(BASE,index[key]):add(key,target,repair='servo_geometry_material')
 # The original TXMT is opaque with no alpha test. Its stored alpha must not
 # turn the original colored overlay into white in the CAS compositor.
 for p in json.loads((O/'servo_cas/manifest.json').read_text(encoding='utf8'))['resources']:
  if p.get('source_texture'):
   source=O/'servo_cas'/p['file'];raw=bytearray(source.read_bytes());assert raw[84:88]==b'DXT5' and (len(raw)-128)%16==0
   for offset in range(128,len(raw),16):raw[offset:offset+8]=bytes([255,255,0,0,0,0,0,0])
   target=out/p['file'];target.write_bytes(raw);add((p['type'],p['group'],p['instance']),target,repair='servo_opaque_texture')
 dump(STAGE/'assets_manifest.json',dict(version='0.35.5',base=str(BASE),base_sha256=HASH,resources=rows,native_game_executed=False))
 print('Private assets repaired:',len(rows))
if __name__=='__main__':main()
