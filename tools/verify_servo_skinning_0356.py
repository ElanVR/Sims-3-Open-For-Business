"""Verify the real human skin schema and native CAS normal-map channels."""
from pathlib import Path
import hashlib,io,json,struct,subprocess,sys
ROOT=Path(__file__).resolve().parents[1];sys.path[:0]=[str(ROOT),str(ROOT/'tools')]
import numpy as np
from PIL import Image
from animation_retarget import *
from verify_workbench_servo_cas_0350 import skcon
from build_servo_skinning_0356 import STAGE,BASE,HASH,sha
from dbpf import read_index,read_resource
from native_animation_slots import matrix_quaternion
from research_workbenches_0350 import dump
COUNT=0

def check(b,label):
 global COUNT
 COUNT+=1
 if not b:raise AssertionError(label)

def main():
 out=STAGE/'tests';out.mkdir(exist_ok=True);m=json.loads((STAGE/'assets_manifest.json').read_text(encoding='utf8'));check(sha(BASE)==HASH,'Pinned 0.35.5 base');rows=m['resources'];check(len(rows)==18,'Only the eighteen private Servo resources')
 index={e[:3]:e for e in read_index(BASE)}
 for r in rows:
  check(sha(r['file'])==r['sha256'] and sha(r['previous_file'])==r['previous_sha256'],'Resource hashes');check(read_resource(BASE,index[tuple(r[k] for k in ['type','group','instance'])])==Path(r['previous_file']).read_bytes(),'Actual previous package bytes')
 skin=next(r for r in rows if r['type']==0xae6c67);native=(STAGE/'research/Human.skcon').read_bytes();check(Path(skin['file']).read_bytes()==native,'Exact native human skin controller, including ordering and matrices');bones=skcon(native);check(len(bones)==121 and len(skcon(Path(skin['previous_file']).read_bytes()))==257,'Animation rig no longer serialized as CAS skin');old=skcon(Path(skin['previous_file']).read_bytes());check(list(old)!=list(bones),'Previous controller rejected by native body contract')
 normal=next(r for r in rows if r['repair']=='native_normal_channels');pixels=np.array(Image.open(normal['file']).convert('RGBA'));prior=np.array(Image.open(normal['previous_file']).convert('RGBA'));check(np.max(abs(pixels.astype(int)-128))<=4,'Neutral encoded RGBA channels');check(np.max(abs(pixels[:,:,:3].astype(int)-pixels[:,:,1:2].astype(int)))<=2,'Green channel replicated to red/blue as native CAS requires');check(np.max(abs(prior[:,:,0].astype(int)-prior[:,:,1].astype(int)))>100,'Old green-only normal encoding rejected');check(np.all(pixels[:,:,3]==128),'Neutral red-coordinate stored in alpha')
 exe=ROOT/'build/object_tools/WorkbenchCasMeshProbe0350.exe';meshes=[r for r in rows if r['type']==0x015a1849];result=subprocess.run([str(exe),'--geometry',*[r['file'] for r in meshes]],capture_output=True,text=True,check=True);decoded=json.loads(result.stdout);dump(out/'decoded.json',decoded);plan=json.loads((STAGE/'assets/build_plan.json').read_text());by={Path(r['file']).name:r['chunks'][0] for r in decoded};names={FNV32.hash(n):n for n in bones};handvertices=0
 for p in plan['geometry']:
  key=Path(p['file']).name;g=by[key];raw=Path(p['file']).read_bytes();check(struct.unpack_from('<5I',raw)==(3,0,0,0,1) and raw[20:36]==bytes(16),'Visible native GEOM envelope');check(g['geometry']['faces']==p['faces'] and g['bones']==p['bone_hashes'],'Original topology and intended palette');check(all(h in names for h in g['bones']),'Every influence exists in actual human skin');check(g['keys'][g['skinIndex']]==p['references'][3],'Actual GEOM refers to corrected private native skin')
  for v,e in zip(g['geometry']['vertices'],p['vertices']):
   check(np.max(abs(np.array(v['position'])-e['position']))<2e-7,'Actual serialized human-bind geometry');check(np.max(abs(np.array(v['normal'])-e['normal']))<2e-7,'Actual serialized normals');check(abs(sum(v['weights'])-1)<1e-6,'Normalized weights');check(v['uv']==e['uv'] or np.max(abs(np.array(v['uv'])-e['uv']))<1e-7,'Original UV')
   selected=[names[g['bones'][(v['joints']>>(8*i))&255]] for i,w in enumerate(v['weights']) if w>1e-8]
   if any(any(x in n for x in ['Forearm','Wrist','Hand','Thumb','Index','Mid','Pinky']) for n in selected):handvertices+=1
  # Bind transforms are read from native BONE, rather than inferred solely
  # from the animation RIG which made the previous checks self-consistent.
  for h in g['bones']:
   n=names[h];matrix=bones[n];check(np.max(abs(matrix[:3].T@matrix[:3]-np.eye(3)))<1e-5,'Native human skin has rigid inverse frame')
 for r in rows:
  if r['type']==0x736884f1:check(struct.unpack_from('<5I',Path(r['file']).read_bytes())==(3,1,0,0,1),'Native VPXY envelope')
 check(handvertices>1000,'All body LODs contain checked arm/hand influences')
 inputs=['tools/build_servo_skinning_0356.py','tools/verify_servo_skinning_0356.py','modules/services/crafting/WorkbenchServoAppearance.cs','tests/ServoAppearance0353Tests.cs']
 dump(STAGE/'verification.json',dict(status='PASS',checks=COUNT,resources=len(rows),meshes=len(meshes),native_skin_bones=len(bones),previous_skin_bones=len(old),arm_hand_vertices=handvertices,previous_controller_rejected=True,previous_normal_rejected=True,native_game_executed=False,sources={p:sha(ROOT/p) for p in inputs},normal_map_reference='https://modthesims.info/wiki.php?title=Tutorials%3ACreating_Bumpmaps_%28Normal_Maps%29_for_TS3_-_Main',limitation='Native skin schema and serialized assets checked; native rendering and deformation blending require in-game validation.'))
 print('Servo native skin/normal PASS:',COUNT,'checks;',handvertices,'arm/hand vertices;',len(bones),'native skin bones')
if __name__=='__main__':main()
