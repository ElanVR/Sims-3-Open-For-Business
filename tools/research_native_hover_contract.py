"""Offline native motion-contract audit and neutral rig experiment. Never installs."""
from pathlib import Path
import sys,io,json,hashlib,copy
ROOT=Path(__file__).resolve().parents[1];sys.path[:0]=[str(ROOT/'tools'),str(ROOT)]
import numpy as np
from verify_workbench_robot_motion_0350 import native_rig
from verify_workbench_twirl_motion_0350 import pose
from clip_verify import read_clip
from s3py.animation.rig import SkeletonRig,Bone
from s3py.animation import ClipResource
from s3py.helpers import FNV32
from dbpf import read_index,read_resource
S=Path('D:/TS3_Modding_Build/OFB/hover_native_research_2026_11_23')
BASE=Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.35.18/Elanvr_OpenForBusiness_TS3.package')
CONTRACT={'b_ROOT_bind__':'b__ROOT__','b_ROOT_export__':'b__ROOT__','orientation':'b_ROOT_export__','world_offset':'b_ROOT_export__'}
def sha(p):return hashlib.sha256(Path(p).read_bytes()).hexdigest()
def main():
 original_refs=json.loads((S/'rig_sources.json').read_text());clip_refs=json.loads((S/'clip_sources.json').read_text());robots=json.loads((S/'robot_contract_comparison.json').read_text());checks=0
 for row in original_refs:
  assert sha(row['file'])==row['sha256'];checks+=1
 for row in clip_refs:
  assert sha(row['file'])==row['sha256'];assert all(row['root_tracks'][n] for n in CONTRACT);checks+=2
 for name in ['minorPetBirdLargeMoac_rig','shark_rig']:
  r=SkeletonRig();r.read(io.BytesIO((S/(name+'.rig')).read_bytes()));bones={b.name:b for b in r.bones}
  for child,parent in CONTRACT.items():assert bones[child].parent.name==parent;checks+=1
  assert bones['offsetBone'].parent.name=='b_ROOT_bind__';checks+=1
 idx={e[:3]:e for e in read_index(BASE)};prototypes=[]
 for row in robots:
  path=S/(row['label']+'.installed.rig');assert sha(path)==row['rig_sha256'];raw=path.read_bytes();r=SkeletonRig();r.read(io.BytesIO(raw));old_names=[b.name for b in r.bones];bones={b.name:b for b in r.bones};assert all(n not in bones for n in CONTRACT)
  for name,parent in CONTRACT.items():
   b=Bone(r);b.name=name;b.flags=35;b.parent=bones[parent];r.bones.append(b);b.opposite=b;bones[name]=b
  bones['offsetBone'].parent=bones['b_ROOT_bind__'];stream=io.BytesIO();r.write(stream);p=S/(row['label']+'.neutral_moac_EXPERIMENT.rig');p.write_bytes(stream.getvalue())
  before=native_rig(path);after=native_rig(p);assert after.names[:len(old_names)]==old_names;max_bind=max(float(np.linalg.norm(before.world(before.bind())[n][0]-after.world(after.bind())[n][0]))for n in old_names);assert max_bind<1e-7
  clip=read_clip(read_resource(BASE,idx[tuple(row['clip_key'])]));maximum=0.
  for frame in range(clip['frames']):
   a=before.world(pose(before,clip,frame));b=after.world(pose(after,clip,frame))
   for n in old_names:maximum=max(maximum,float(np.max(np.abs(a[n][0]-b[n][0]))),float(min(np.max(abs(a[n][1]-b[n][1])),np.max(abs(a[n][1]+b[n][1])))))
  assert maximum<1e-7;checks+=3
  prototypes.append(dict(file=str(p),sha256=sha(p),original_bones=len(old_names),appended_bones=4,frames=clip['frames'],max_bind_position_error=max_bind,max_existing_clip_pose_error=maximum,scope='Neutral structural experiment only: not a working locomotion conversion, not packaged or installed'))
 report=dict(status='PASS',checks=checks,native_rigs=3,native_locomotion_clips=len(clip_refs),native_motion_rigs_verified=2,robot_rigs_missing_contract=2,neutral_prototypes=prototypes,native_game_executed=False,installed_package_changed=False,source_sha256=sha(Path(__file__)),limitations=['No route was executed in TS3','Adding bones alone does not register a style or supply motion accumulation curves','The existing independent clip reader does not decode all native curve encodings; six native CLIPs were read with s3py, not certified by that independent reader'])
 (S/'audit.json').write_text(json.dumps(report,indent=2)+'\n',encoding='utf8');print(json.dumps(report,indent=2))
if __name__=='__main__':main()
