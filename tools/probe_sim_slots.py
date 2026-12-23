"""Find native human containment slot resources, read-only."""
from pathlib import Path
from dbpf import read_index,read_namemap,read_resource
ROOT=Path('D:/The Sims 3 Ultimate Collection/The Sims 3/GameData/Shared/Packages')
OUT=Path(__file__).resolve().parents[1]/'research/animations'
for filename in ['FullBuild0.package','DeltaBuild0.package']:
    path=ROOT/filename;entries=read_index(path);names=read_namemap(path,entries)
    for entry in entries:
        if entry[0]!=0xD3044521:continue
        name=names.get(entry[2],'')
        if name.lower().startswith(('au','am','af','sim')):
            print(filename,name,hex(entry[2]),entry[5]);(OUT/(filename.split('.')[0]+'_'+f'{entry[2]:016X}'+'.rslt')).write_bytes(read_resource(path,entry))
