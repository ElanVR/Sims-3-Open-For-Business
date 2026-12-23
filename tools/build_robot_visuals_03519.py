"""Private original visual definitions + private native Walk rig; no global edits."""
from pathlib import Path
import sys,json,hashlib,subprocess,shutil,struct,io
ROOT=Path(__file__).resolve().parents[1];sys.path[:0]=[str(ROOT),str(ROOT/'tools')]
from dbpf import read_index,read_resource
from package_mod import fnv
from animation_retarget import SkeletonRig,FNV32
fnv32=FNV32.hash
from s3py.animation.rig import Bone
S=Path('D:/TS3_Modding_Build/OFB/robot_split_0_35_19')
BASE=Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.35.18/Elanvr_OpenForBusiness_TS3.package')
def sha(p):return hashlib.sha256(Path(p).read_bytes()).hexdigest()
def bone_end(raw):
 offset=12
 for _ in range(struct.unpack_from('<I',raw,8)[0]):
  offset+=40;n=struct.unpack_from('<I',raw,offset)[0];offset+=4+n+16
 return offset
def main():
 S.mkdir(exist_ok=True);out=S/'assets';out.mkdir(exist_ok=True);tools=ROOT/'build/object_tools'
 for p in tools.glob('*.dll'):shutil.copy2(p,out/p.name)
 src=ROOT/'tools/RobotVisual03519Tool.cs';exe=out/'RobotVisual03519Tool.exe'
 refs=['System.Custom.dll','s3pi.CatalogResource.dll','s3pi.ObjKeyResource.dll','s3pi.Interfaces.dll','s3pi.GenericRCOLResource.dll','s3pi.Settings.dll']
 r=subprocess.run(['C:/Windows/Microsoft.NET/Framework/v4.0.30319/csc.exe','/nologo','/out:'+str(exe),*['/r:'+str(out/n)for n in refs],str(src)],capture_output=True,text=True);assert r.returncode==0,r.stdout+r.stderr
 idx={e[:3]:e for e in read_index(BASE)};manifest=json.loads(Path('D:/TS3_Modding_Build/OFB/workbenches_0_35_0/accessories/manifest.json').read_text());rows=[];definitions=[];aliases=[]
 def add(key,p):
  assert key not in idx and all(tuple(r[k]for k in ['type','group','instance'])!=key for r in rows)
  rows.append(dict(zip(['type','group','instance'],key),file=str(p),sha256=sha(p)))
 for label in ['WorkbenchSentryBody','WorkbenchMunchieBody']:
  old=next(o for o in manifest['objects']if o['label']==label);visual=label.replace('Body','Visual');keys={f:fnv('Elanvr.OFB03519.'+visual+'.'+f)for f in ['OBJD','OBJK']}
  for kind,typ in [('objd',0x319E4F1D),('objk',0x02DC343F)]:
   p=out/(label+'.'+kind);p.write_bytes(read_resource(BASE,idx[(typ,0,old['keys'][kind.upper()])]))
  r=subprocess.run([str(exe),str(out/(label+'.objd')),str(out/(label+'.objk')),str(out/visual),visual,str(keys['OBJK'])],capture_output=True,text=True);assert r.returncode==0,r.stdout+r.stderr;print(r.stdout.strip())
  add((0x319E4F1D,0,keys['OBJD']),out/(visual+'.objd'));add((0x02DC343F,0,keys['OBJK']),out/(visual+'.objk'))
  aliases.append((fnv('OFB_'+visual),keys['OBJD']));definitions.append(dict(label=visual,keys=keys,original=old))
 p=out/'aliases.ngmp';p.write_bytes(struct.pack('<II',1,len(aliases))+b''.join(struct.pack('<QQ',*a)for a in aliases));add((0xF3A38370,0,fnv('Elanvr.OFB03519.RobotVisualAliases')),p)
 rig=ROOT/'research/animations/auRig.rig';motion=[]
 for d in definitions:
  original=d['original'];native=SkeletonRig();native.read(io.BytesIO(rig.read_bytes()));before=len(native.bones);robot=SkeletonRig();robot.read(io.BytesIO(read_resource(BASE,idx[(0x8EAF13DE,0,original['keys']['Model'])])))
  bones={b.name:b for b in native.bones};added=[]
  # Native Walk hierarchy/indices stay unchanged. Keep legacy model-binding
  # bones too, even though this mover's original mesh is hidden.
  for old in robot.bones:
   if old.name in bones:continue
   b=Bone(native);b.name=old.name;b.position=list(old.position);b.orientation=list(old.orientation);b.scale=list(old.scale);b.flags=old.flags;native.bones.append(b);bones[b.name]=b;added.append(old)
  for old in added:
   b=bones[old.name];b.parent=bones[old.parent.name]if old.parent else None;b.opposite=bones[old.opposite.name]if old.opposite else b
  original_raw=rig.read_bytes();end=bone_end(original_raw);blocks=[]
  for old in added:
   b=bones[old.name];name=b.name.encode('ascii');blocks.append(struct.pack('<10fI',*(list(b.position)+list(b.orientation)+list(b.scale)),len(name))+name+struct.pack('<iiII',native.get_bone_index(b.opposite),native.get_bone_index(b.parent),fnv32(b.name),b.flags))
  raw=original_raw[:8]+struct.pack('<I',len(native.bones))+original_raw[12:end]+b''.join(blocks)+original_raw[end:]
  label='Sentry'if 'Sentry'in d['label']else'Munchie';p=out/(label+'Motion.rig');p.write_bytes(raw);key=fnv('Elanvr.OFB03519.'+label+'MotionRig');add((0x8EAF13DE,0,key),p);motion.append(dict(label=label,file=str(p),instance=key,native_bones=before,appended_bones=len(added),original_robot_rig=original['keys']['Model']))
 data=dict(status='PASS',base=str(BASE),base_sha256=sha(BASE),resources=rows,definitions=definitions,motion_rigs=motion,private_native_rig=dict(file=str(rig),sha256=sha(rig)),sources={str(src.relative_to(ROOT)):sha(src),str(Path(__file__).relative_to(ROOT)):sha(__file__)},native_game_executed=False)
 (S/'assets_manifest.json').write_text(json.dumps(data,indent=2)+'\n',encoding='utf8');print('Private motion rigs:',[(r['label'],r['instance'])for r in motion]);print('Resources added:',len(rows))
if __name__=='__main__':main()
