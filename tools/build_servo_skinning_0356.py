"""Original Servo meshes bound against an actual native human skin controller."""
from pathlib import Path
import copy,hashlib,inspect,io,json,struct,subprocess,sys
ROOT=Path(__file__).resolve().parents[1];sys.path[:0]=[str(ROOT),str(ROOT/'tools')]
import numpy as np
from PIL import Image
import build_workbench_servo_cas_0350 as cas
from animation_retarget import *
from native_animation_slots import matrix_quaternion
from verify_workbench_servo_cas_0350 import skcon
from compress_clothing_dds import encode
from dbpf import read_index,read_resource
from research_workbenches_0350 import O,dump
STAGE=Path('D:/TS3_Modding_Build/OFB/servo_skinning_0_35_6')
BASE=Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.35.5/Elanvr_OpenForBusiness_TS3.package')
HASH='16372f2052fe1695ed78ae4994e10a78f118684dc18faecba084c06519b9b5bf'
def sha(p):return hashlib.sha256(Path(p).read_bytes()).hexdigest()
def main():
 assert sha(BASE)==HASH;out=STAGE/'assets';out.mkdir(exist_ok=True);index={e[:3]:e for e in read_index(BASE)};rows=[]
 def add(key,p,repair):
  old=read_resource(BASE,index[key])
  if old==p.read_bytes():return
  previous=out/(p.name+'.0355');previous.write_bytes(old);rows.append(dict(type=key[0],group=key[1],instance=key[2],file=str(p),sha256=sha(p),previous_file=str(previous),previous_sha256=sha(previous),repair=repair))
 # The actual human amTopNude high LOD BONE. Preserve its native ordering,
 # names and matrices byte-for-byte; do not serialize the animation rig as skin.
 proxy=json.loads((STAGE/'research/human_proxy_metadata.json').read_text(encoding='utf8'));source=Path('D:/The Sims 3 Ultimate Collection/The Sims 3/GameData/Shared/Packages/FullBuild0.package');entries={e[:3]:e for e in read_index(source)};k=next(k for k in proxy['keys'] if k['type']==0xae6c67);key=(k['type'],k['group'],int(k['instance'],16));native=read_resource(source,entries[key]);assert native==(STAGE/'research/Human.skcon').read_bytes();bind=skcon(native);world={}
 for n,m in bind.items():
  u,_,v=np.linalg.svd(m[:3]);rotation=u@v;q=matrix_quaternion(rotation);p=-rotate(q,m[3]);world[n]=(p,q)
 bone=cas.key(0xae6c67,'Skeleton');p=out/'Servo.skcon';p.write_bytes(native);add((bone['type'],0,int(bone['instance'],16)),p,'native_human_controller')
 original=inspect.getsource(cas.geometry);original=original.replace('tw=target.world(target.bind())','tw=native_world')
 needle='sp,sq=sw[src];tp,tq=tw[dst];'
 replacement="""sp,sq=sw[src];tp,tq=tw[dst];
   if src.endswith(('_foot','_toe')):
    side=src[0];sf=side+'_foot';st=side+'_toe';df='b__'+side.upper()+'_Foot__';dt='b__'+side.upper()+'_Toe__'
    fp,fq=sw[sf];dp,dq=tw[df];calibration=between(rotate(inverse(fq),sw[st][0]-fp),rotate(inverse(dq),tw[dt][0]-dp))
    sq=fq;tq=unit(multiply(dq,calibration))
   """
 assert original.count(needle)==1;scope=dict(cas.__dict__,native_world=world);exec(original.replace(needle,replacement),scope)
 plan=copy.deepcopy(json.loads((O/'servo_cas/build_plan.json').read_text(encoding='utf8')));plan['skins']=[];plan['parts']=[]
 for p in plan['geometry']:
  name=Path(p['file']).name.split('.lod')[0];stem=('afHairLobot' if name=='FemaleHead' else 'amHairLobot') if name.endswith('Head') else 'auBodyLobotNaked';lod=int(Path(p['file']).name.split('.lod')[1][0]);g=scope['geometry'](stem,lod);assert all(n in bind for n in g['native_palette']);p.update(g);p['file']=str(out/Path(p['file']).name)
 for p in plan['proxies']:
  p['file']=str(out/Path(p['file']).name);name=Path(p['file']).stem;g=next(r for r in plan['geometry'] if Path(r['file']).name==name+'.lod1.geom');points=np.array([v['position'] for v in g['vertices']]);p['bounds']=[*points.min(0),*points.max(0)]
 dump(out/'build_plan.json',plan);subprocess.run([str(O/'research/servo_native/vendor/WorkbenchServoCasTool0350.exe'),str(out/'build_plan.json')],check=True)
 metal=ROOT/'build/object_tools/WorkshopRepairTool0355.exe'
 for p in plan['geometry']+plan['proxies']:
  path=Path(p['file']);key=(p['key']['type'],0,int(p['key']['instance'],16));geom=key[0]==0x015a1849
  if geom:
   fixed=out/(path.name+'.metal');subprocess.run([str(metal),'metal',str(path),str(fixed)],check=True);path.write_bytes(fixed.read_bytes())
  raw=bytearray(path.read_bytes());struct.pack_into('<II',raw,0,3,0 if geom else 1)
  if geom:raw[20:36]=bytes(16)
  path.write_bytes(raw);add(key,path,'native_skin_bind')
 key=cas.key(0xb2d882,'Normal');path=out/'Normal.dds';path.write_bytes(encode(Image.new('RGBA',(16,16),(128,128,128,128))));add((key['type'],0,int(key['instance'],16)),path,'native_normal_channels')
 dump(STAGE/'assets_manifest.json',dict(version='0.35.6',base=str(BASE),base_sha256=HASH,resources=rows,native_controller_source=dict(package=str(source),key=list(next(tuple(k[f] if f!='instance' else int(k[f],16) for f in ['type','group','instance']) for k in proxy['keys'] if k['type']==0xae6c67)),sha256=hashlib.sha256(native).hexdigest(),bones=len(bind)),native_game_executed=False))
 print('Servo native skin/normal resources:',len(rows))
if __name__=='__main__':main()
