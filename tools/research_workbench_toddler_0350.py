"""Read-only toddler skeletons for original toy clips; no adult rig fallback."""
from pathlib import Path
import json,hashlib
from research_workbenches_0350 import B,O,GAME,dump
from ts2_reader import Package
from animation_catalog import sg_name
from dbpf import read_index,read_namemap,read_resource
def main():
 out=O/'research/toddler';out.mkdir(exist_ok=True);proof={}
 p=Package(GAME/'Base/TSData/Res/Sims3D/Sims06.package')
 for e in p.entries:
  if e[0]!=0xe519c933:continue
  raw=p.read(e);name=sg_name(raw)
  if name and name.lower()=='puskel_cres':
   f=out/'puSkel_controls.cres';f.write_bytes(raw);proof['source']=dict(package=str(p.path),tgi=list(e[:3]),file=str(f),sha256=hashlib.sha256(raw).hexdigest());break
 root=Path('D:/The Sims 3 Ultimate Collection/The Sims 3/GameData/Shared/Packages')
 for filename in['FullBuild0.package','DeltaBuild0.package']:
  path=root/filename;entries=read_index(path);names=read_namemap(path,entries)
  for e in entries:
   if e[0]!=0x8eaf13de or names.get(e[2],'').lower()!='purig':continue
   raw=read_resource(path,e);f=out/'puRig.rig';f.write_bytes(raw);proof['target']=dict(package=str(path),tgi=list(e[:3]),file=str(f),sha256=hashlib.sha256(raw).hexdigest())
 assert set(proof)=={'source','target'},proof
 dump(out/'skeletons.json',proof);print('Original toddler CRES and native toddler rig extracted:',[(k,v['tgi'])for k,v in proof.items()])
if __name__=='__main__':main()
