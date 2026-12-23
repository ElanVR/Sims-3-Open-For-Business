"""Add the original Servo discharge animation, preserving every released asset."""
from pathlib import Path
import sys,json,hashlib,inspect
ROOT=Path(__file__).resolve().parents[1];sys.path[:0]=[str(ROOT/'tools'),str(ROOT)]
import build_workbench_secondary_motion_0352 as secondary
import build_business_scenes_0340 as human
import build_workbench_servo_motion_0350 as graphs
from ts2_reader import Package
from package_mod import fnv
S=Path('D:/TS3_Modding_Build/OFB/servo_water_0_35_28');A=S/'animations';OUT=S/'assets'
def sha(p):return hashlib.sha256(Path(p).read_bytes()).hexdigest()
def main():
 A.mkdir(exist_ok=True);OUT.mkdir(exist_ok=True)
 catalog=json.loads((ROOT/'research/animations/ts2_catalog.json').read_text(encoding='utf8'));selected=[]
 for name in ['a-servo-electrocute_anim','a-react-electrocuted-loopStanding_anim','a-react-electrocuted-stop-standing_anim']:
  source=next(r for r in catalog if r['name'].lower()==name.lower());pkg=Package(source['package']);key=tuple(int(v,16)for v in source['tgi']);raw=pkg.read(next(e for e in pkg.entries if e[:3]==key));assert hashlib.sha256(raw).hexdigest()==source['sha256'];(A/(source['name']+'.bin')).write_bytes(raw);selected.append(source)
 human.A=A;human.OUT=OUT;secondary.ANIMS=A;secondary.OUT=OUT
 row=secondary.convert(('ServoDischarge','Shock','x','a-servo-electrocute','a',None))
 loop=secondary.convert(('ServoDischarge','Shock','y','a-react-electrocuted-loopStanding','a',None))
 stop=secondary.convert(('ServoDischarge','Stop','y','a-react-electrocuted-stop-standing','a',None))
 # Global Electrocute Me performs three full loops at -12 motive units each.
 # Repeat the decoded accepted curves locally; never edit the Sentry resource.
 from clip_verify import read_clip
 from animation_retarget import target_skeleton
 from build_business_animations import make_clip
 from s3py.helpers import FNV32
 import numpy as np
 clip=read_clip((OUT/loop['file']).read_bytes());target=target_skeleton();frames=clip['frames'];poses=[]
 lookup={FNV32.hash(n):n for n in target.names};curves=clip['curves'];maps={k:dict(v)for k,v in curves.items()}
 for i in range((frames-1)*3+1):
  frame=i%(frames-1)if i<(frames-1)*3 else frames-1;pose={}
  for (bone,kind),values in maps.items():
   if kind!=2:continue
   assert frame in values,(bone,kind,frame)
   name=lookup[bone];position=maps.get((bone,1),{}).get(frame,target.bones[name]['p'])
   pose[name]=(np.array(position),np.array(values[frame]))
  assert pose;poses.append(pose)
 name='a_elanvrOFB03528_ServoVictim3_y';key,raw=make_clip(name,target,poses,actor='y');file=OUT/(name+'.clip');file.write_bytes(raw)
 repeated=dict(loop,instance=key,name=name,file=file.name,sha256=sha(file),frames=len(poses),original_loops=3)
 graphs.OUT=OUT;graph=graphs.graph('ElanvrOFB03528ServoDischarge',{'Shock':{'x':row,'y':repeated},'Stop':{'y':stop}},['x','y'])
 source=selected
 manifest=dict(status='BUILT',resources=[row,repeated,stop,graph],original=source,native_game_executed=False)
 (S/'assets_manifest.json').write_text(json.dumps(manifest,indent=2)+'\n',encoding='utf8');print('Original Servo discharge: three private CLIPs and private JAZZ')
if __name__=='__main__':main()
