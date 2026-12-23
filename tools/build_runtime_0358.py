"""Private scene hold flags, original left-hand remote and robotic arm slot."""
from pathlib import Path
import sys,json,hashlib,struct,io,copy,subprocess
ROOT=Path(__file__).resolve().parents[1];sys.path[:0]=[str(ROOT),str(ROOT/'tools')]
from dbpf import read_index,read_resource
from package_mod import fnv
from build_business_animations import rcol_chunks
from research_workbenches_0350 import O,dump
from s3py.animation.rig import SkeletonRig
from s3py.helpers import FNV32
import build_workbench_animations_0350 as motion
STAGE=Path('D:/TS3_Modding_Build/OFB/runtime_0_35_8')
BASE=Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.35.7/Elanvr_OpenForBusiness_TS3.package')
HASH='0fdbcfcd4b007d04444a91bcdd2579a3d8ff3dde4a2a64687c694e647e076845'
def sha(p):return hashlib.sha256(Path(p).read_bytes()).hexdigest()
def main():
 assert sha(BASE)==HASH;out=STAGE/'assets';out.mkdir(exist_ok=True);idx={e[:3]:e for e in read_index(BASE)};rows=[]
 def add(key,p,repair):
  assert key in idx;old=read_resource(BASE,idx[key]);assert p.read_bytes()!=old
  before=out/(p.name+'.0357');before.write_bytes(old)
  rows.append(dict(type=key[0],group=key[1],instance=key[2],file=str(p),sha256=sha(p),previous_file=str(before),previous_sha256=sha(before),repair=repair))
 names=['ElanvrOFBWorkbench'+n for n in ['Toys','Flowers','Robotics']]+['ElanvrOFB0350Servo','ElanvrOFB0350Munchie']+['ElanvrOFB0350Robot'+str(n) for n in [14,15,16,17]]
 poses=json.loads((O/'product_poses/manifest.json').read_text())
 names += [r['name'] for r in poses['resources'] if r['type']==0x02d5df13]
 for name in names:
  key=(0x02d5df13,0,fnv(name));raw=bytearray(read_resource(BASE,idx[key]));count=0
  for off,size in rcol_chunks(raw):
   if raw[off:off+4]==b'Play':
    flags=struct.unpack_from('<I',raw,off+92)[0];struct.pack_into('<I',raw,off+92,flags|0x8000);count+=1
  assert count;p=out/(name+'.jazz');p.write_bytes(raw);add(key,p,'hold_last_pose')
 # Original use-standing actor holds the controller with the left hand.
 motion.OUT=out
 for age,phase in [('a','Remote'),('c','RemoteChild')]:
  r=motion.prop_clip('Servo',phase,'remote','TVAccessoryRemote','o-TVAccessoryRemote-remote-use','l_hand_grip',age=age,native_bond=O/'research/child_remote/cuBottomShortsPEnormal.bond' if age=='c' else None)
  add((r['type'],r['group'],r['instance']),out/r['file'],'left_hand_remote')
 obj=next(r for r in json.loads((O/'assets/manifest.json').read_text())['objects'] if r['label']=='RobotWorkbench');keys=obj['keys'];key=(0x8eaf13de,0,keys['Model']);rig=SkeletonRig();rig.read(io.BytesIO(read_resource(BASE,idx[key])))
 alias=next(b for b in rig.bones if b.name=='ContainmentSlot_11');alias.parent=next(b for b in rig.bones if b.name=='slot_robotcraftingstation_2');alias.position=[0.,0.,0.];alias.orientation=[0.,0.,0.,1.];p=out/'RobotWorkbench.rig';stream=io.BytesIO();rig.write(stream);p.write_bytes(stream.getvalue());add(key,p,'robot_arm_material')
 routes=copy.deepcopy(obj['routes']);row=next(r for r in routes if r['slot_hash']==FNV32.hash('ContainmentSlot_11'));source=next(r for r in routes if r.get('source')=='slot_robotcraftingstation_2' and r['container'])
 for field in ['matrix','position','orientation','source']:row[field]=copy.deepcopy(source[field])
 recipe=out/'RobotWorkbench.slots.json';dump(recipe,routes);key=(0xd3044521,0,keys['Slots']);original=out/'RobotWorkbench.input.rslt';original.write_bytes(read_resource(BASE,idx[key]));p=out/'RobotWorkbench.rslt'
 # Preserve all previously accepted output/work aliases from the current RSLT.
 from native_animation_slots import read_slots
 current=read_slots(original.read_bytes())
 for row in routes:
  if row['slot_hash']!=FNV32.hash('ContainmentSlot_11'):
   match=next((x for x in current if x['name']==row['slot_hash']),None)
   if match:row['matrix']=match['matrix'].reshape(-1).tolist()
 dump(recipe,routes);subprocess.run([str(ROOT/'build/object_tools/CommercialPhysicsTool.exe'),'slots',str(original),str(p),f'{keys["Slots"]:016X}',str(recipe)],check=True);add(key,p,'robot_arm_material')
 dump(STAGE/'assets_manifest.json',dict(version='0.35.8',base=str(BASE),base_sha256=HASH,resources=rows,native_game_executed=False));print('Runtime assets:',len(rows))
if __name__=='__main__':main()
