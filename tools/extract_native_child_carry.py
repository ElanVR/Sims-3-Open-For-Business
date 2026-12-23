"""Extract only the native child carry CLIP and updated child rig."""
from pathlib import Path
from dbpf import read_index,read_namemap,read_resource
from animation_retarget import RESEARCH
from s3py.animation import ClipResource

ROOT=Path('D:/The Sims 3 Ultimate Collection/The Sims 3/GameData/Shared/Packages')
for filename in ['FullBuild0.package','FullBuild1.package','DeltaBuild0.package']:
    path=ROOT/filename;entries=read_index(path);names=read_namemap(path,entries)
    for e in entries:
        name=names.get(e[2],'')
        if e[0]==0x8EAF13DE and name.lower()in ['curig','crig','carig']:
            print(filename,name,hex(e[2]),e[5]);(RESEARCH/'cuRig.rig').write_bytes(read_resource(path,e))
        if e[0]==0x6B20C4F3 and (name.lower()=='c2o_trashpile_carry_x' or e[2]==ClipResource.create_key('c2o_trashPile_carry_x').i):
            print(filename,'child carry',hex(e[2]),e[5]);(RESEARCH/'c2o_trashPile_carry_x.clip').write_bytes(read_resource(path,e))
