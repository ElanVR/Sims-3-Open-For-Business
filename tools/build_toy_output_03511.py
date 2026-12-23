"""Give the finished toy a fixed original work-height slot; materials still move."""
from pathlib import Path
import sys,json,io,struct,hashlib
ROOT=Path(__file__).resolve().parents[1];sys.path[:0]=[str(ROOT),str(ROOT/'tools')]
import numpy as np
import build_workbench_animations_0350 as motion
from animation_retarget import COORDINATES,source_pose,rotate,multiply,inverse,unit,FNV32
from build_trade_objects import skeleton
from s3py.animation.rig import SkeletonRig
from dbpf import read_index,read_resource
STAGE=Path('D:/TS3_Modding_Build/OFB/toy_output_0_35_11')
BASE=Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.35.10/Elanvr_OpenForBusiness_TS3.package')
HASH='89dbcd19c474953d2df853a281423357dbe0cbb05e84689ba47538ebfa6f819c'
def sha(p):return hashlib.sha256(Path(p).read_bytes()).hexdigest()
def matrix_offsets(raw):
 p=raw.index(b'RSLT');version,*counts=struct.unpack_from('<6I',raw,p+4);p+=28;rows=[]
 for kind,count in zip(['route','container','effect','target','cone'],counts):
  names=struct.unpack_from('<'+'I'*count,raw,p);p+=4*count
  bones=struct.unpack_from('<'+'I'*count,raw,p);p+=4*count
  if kind=='container':p+=4*count
  for name,bone in zip(names,bones):rows.append((kind,name,bone,p));p+=48
  if kind=='cone':p+=8*count
  if count:n=struct.unpack_from('<I',raw,p)[0];p+=4+n*28
 return rows
def main():
 assert sha(BASE)==HASH;STAGE.mkdir(exist_ok=True);idx={e[:3]:e for e in read_index(BASE)}
 objects=json.loads((motion.O/'assets/manifest.json').read_text(encoding='utf8'))['objects'];obj=next(o for o in objects if o['label']=='ToyWorkbench');keys=obj['keys']
 original,_=skeleton(motion.BY['toybench_cres']);manifest=json.loads((motion.O/'animations/manifest.json').read_text(encoding='utf8'));work=next(r for r in manifest['resources'] if r.get('kind')=='Toys' and r.get('phase')=='Low' and r['name'].startswith('a2o_') and not r.get('prop'))
 anim=motion.read_anim(motion.A/(work['source']+'_anim.bin'));p,_=source_pose(original,anim,0,False);world=original.world(p);sp,sq=world['slot_containment'];point=rotate(COORDINATES,sp-np.array([.5,0.,0.]));orientation=unit(multiply(multiply(COORDINATES,sq),inverse(COORDINATES)))
 rigkey=(0x8eaf13de,0,keys['Model']);raw=read_resource(BASE,idx[rigkey]);rig=SkeletonRig();rig.read(io.BytesIO(raw));alias=next(b for b in rig.bones if b.name=='ContainmentSlot_0');root=next(b for b in rig.bones if b.name=='b__ROOT__');assert root.parent is None and np.linalg.norm(root.position)<1e-8
 alias.parent=root;alias.position=list(point);alias.orientation=list(orientation);s=io.BytesIO();rig.write(s);out=STAGE/'ToyWorkbench.rig';out.write_bytes(s.getvalue());before=STAGE/'ToyWorkbench.previous.rig';before.write_bytes(raw)
 rows=[dict(type=rigkey[0],group=0,instance=rigkey[2],file=str(out),sha256=sha(out),previous_file=str(before),previous_sha256=sha(before))]
 slotkey=(0xd3044521,0,keys['Slots']);raw=read_resource(BASE,idx[slotkey]);new=bytearray(raw);kind,name,bone,offset=next(r for r in matrix_offsets(raw) if r[0]=='container' and r[1]==FNV32.hash('ContainmentSlot_0'));assert bone==name
 matrix=np.column_stack([np.column_stack([rotate(orientation,axis) for axis in np.eye(3)]),point]);struct.pack_into('<12f',new,offset,*matrix.reshape(-1));out=STAGE/'ToyWorkbench.rslt';out.write_bytes(new);before=STAGE/'ToyWorkbench.previous.rslt';before.write_bytes(raw)
 rows.append(dict(type=slotkey[0],group=0,instance=slotkey[2],file=str(out),sha256=sha(out),previous_file=str(before),previous_sha256=sha(before)))
 report=dict(version='0.35.11',base_sha256=HASH,resources=rows,position=list(point),orientation=list(orientation),rslt_matrix_offset=offset,source_animation=work['source'],source_animation_sha256=sha(motion.A/(work['source']+'_anim.bin')),native_game_executed=False)
 (STAGE/'assets_manifest.json').write_text(json.dumps(report,indent=2)+'\n',encoding='utf8');print('Fixed output height from original scene:',point)
if __name__=='__main__':main()
