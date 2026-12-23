"""Private attachment contract and compiled native boundaries, not render proof."""
from pathlib import Path
import json,sys,io,subprocess,hashlib,struct
ROOT=Path(__file__).resolve().parents[1];sys.path[:0]=[str(ROOT/'tools'),str(ROOT)]
from animation_retarget import SkeletonRig,FNV32
from package_mod import fnv
from dbpf import read_index,read_resource
S=Path('D:/TS3_Modding_Build/OFB/robot_split_0_35_19')
def sha(p):return hashlib.sha256(Path(p).read_bytes()).hexdigest()
def main():
 m=json.loads((S/'assets_manifest.json').read_text());assert m['base_sha256']=='5d435054d37c55a93bf2c63a13b8a550c8cd63407ab14532164f432d425c20d9';base=Path(m['base']);assert sha(base)==m['base_sha256'];idx={e[:3]:e for e in read_index(base)};checks=0
 for row in m['resources']:
  assert sha(row['file'])==row['sha256'] and tuple(row[k]for k in ['type','group','instance'])not in idx;checks+=2
 assert len(m['resources'])==7 and len(m['definitions'])==2;checks+=2
 # Native Walk bones/hierarchy/IK indices stay unchanged. Appended aliases
 # preserve all legacy model bindings without animating the visible model.
 native=SkeletonRig();native.read(io.BytesIO((ROOT/'research/animations/auRig.rig').read_bytes()))
 def bone_end(raw):
  offset=12
  for _ in range(struct.unpack_from('<I',raw,8)[0]):
   offset+=40;n=struct.unpack_from('<I',raw,offset)[0];offset+=4+n+16
  return offset
 original_raw=(ROOT/'research/animations/auRig.rig').read_bytes();native_end=bone_end(original_raw)
 for row in m['motion_rigs']:
  raw=Path(row['file']).read_bytes();r=SkeletonRig();r.read(io.BytesIO(raw));assert raw[12:native_end]==original_raw[12:native_end] and raw[bone_end(raw):]==original_raw[native_end:];checks+=2
  assert len(r.bones)==len(native.bones)+row['appended_bones'];checks+=1
  for x,y in zip(native.bones,r.bones):
   assert x.name==y.name and x.flags==y.flags and tuple(x.position)==tuple(y.position) and tuple(x.orientation)==tuple(y.orientation) and tuple(x.scale)==tuple(y.scale) and native.get_bone_index(x.parent)==r.get_bone_index(y.parent) and native.get_bone_index(x.opposite)==r.get_bone_index(y.opposite);checks+=1
  root=next(b for b in r.bones if b.name=='b__ROOT__');assert root.parent is None and tuple(root.position)==(0.,0.,0.) and tuple(root.orientation)==(0.,0.,0.,1.);assert FNV32.hash(root.name)==4272843137;checks+=2
  original=SkeletonRig();original.read(io.BytesIO(read_resource(base,idx[(0x8EAF13DE,0,row['original_robot_rig'])])));assert {b.name for b in original.bones}<={b.name for b in r.bones};checks+=1
  assert row['instance']==fnv('Elanvr.OFB03519.'+row['label']+'MotionRig');checks+=1
 aliases=next(row for row in m['resources']if row['type']==0xF3A38370);raw=Path(aliases['file']).read_bytes();assert struct.unpack_from('<II',raw)==(1,2);mapping=dict(struct.unpack_from('<QQ',raw,8+i*16)for i in range(2));checks+=1
 for d in m['definitions']:
  assert mapping[fnv('OFB_'+d['label'])]==d['keys']['OBJD'];checks+=1
  original=d['original'];k=(0x8EAF13DE,0,original['keys']['Model']);assert k in idx;rr=SkeletonRig();rr.read(io.BytesIO(read_resource(base,idx[k])));assert not any(b.name=='b_ROOT_export__'for b in rr.bones);checks+=1
  if d['label']=='WorkbenchMunchieVisual':assert len(rr.bones)==33;checks+=1
  assert b'Sims3.Gameplay.Objects.ElanvrBusiness.BusinessAnimationProp' in (S/'assets'/(d['label']+'.objk')).read_bytes();checks+=1
 # Existing graphs continue using normal priorities and original resources.
 graphs=[(0x02D5DF13,0,fnv(name))for name in ['ElanvrOFB0350Robot16','ElanvrOFB0350Munchie']];assert all(k in idx for k in graphs);checks+=2
 probe=ROOT/'tests/RobotVisual03519Probe.cs';exe=S/'VisualProbe.exe';csc='C:/Windows/Microsoft.NET/Framework/v3.5/csc.exe';r=subprocess.run([csc,'/nologo','/out:'+str(exe),str(probe)],capture_output=True,text=True);assert r.returncode==0,r.stdout+r.stderr
 r=subprocess.run([str(exe),str(ROOT/'build/Elanvr_OpenForBusiness.dll'),str((ROOT/'local_refs').resolve())],capture_output=True,text=True);assert r.returncode==0,r.stdout+r.stderr;print(r.stdout.strip())
 sources=[ROOT/'tools/verify_robot_split_assets_03519.py',probe,ROOT/'modules/services/crafting/WorkbenchRobotVisuals.cs',ROOT/'modules/services/crafting/WorkbenchRobots.cs',ROOT/'modules/services/crafting/WorkbenchMunchieDelivery.cs',ROOT/'modules/services/crafting/WorkbenchRobotRouting.cs',ROOT/'modules/retail/logic/animations/TradeAnimationSession.cs']
 report=dict(status='PASS',checks=checks,private_resources=7,compiled_probe=r.stdout.strip(),assembly_sha256=sha(ROOT/'build/Elanvr_OpenForBusiness.dll'),native_game_executed=False,native_visibility_hover_route_save_validation_pending=True,sources={str(p.relative_to(ROOT)):sha(p)for p in sources})
 (S/'asset_verification.json').write_text(json.dumps(report,indent=2)+'\n',encoding='utf8');print('Private attachment asset checks:',checks)
if __name__=='__main__':main()
