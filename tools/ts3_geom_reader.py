"""Read-only TS3 GEOM (RCOL chunk, version 5) reader for diagnostic renders.

Layout per s3pi GEOM.cs (research/retail_0_6/mesh_source/GEOM.cs): tag,
version, tgi offset/size, shader (+MTNF size/body), merge group, sort order,
vertex count, vertex formats (usage, data type, element size), interleaved
vertex data, face point sizes (1 x 2 bytes), face list, skin index, bone
hashes (FNV32 of the TS3 rig bone names).
"""
import struct,json
from pathlib import Path
import numpy as np
import dbpf
FULLBUILD0='D:/The Sims 3 Ultimate Collection/The Sims 3/GameData/Shared/Packages/FullBuild0.package'
GEOM_TYPE=0x015A1849
_index=None;_names=None
def _load():
 global _index,_names
 if _index is None:
  entries=dbpf.read_index(FULLBUILD0);_index={}
  for e in entries:
   if e[0]==GEOM_TYPE:_index.setdefault(e[2],e)
  nm=next(e for e in entries if e[0]==0x0166038C);raw=dbpf.read_resource(FULLBUILD0,nm)
  ver,cnt=struct.unpack_from('<II',raw,0);pos=8;_names={}
  for _ in range(cnt):
   inst,l=struct.unpack_from('<QI',raw,pos);pos+=12;_names[raw[pos:pos+l].decode('utf8','replace')]=inst;pos+=l
def parse(raw):
 at=raw.index(b'GEOM');p=at+4
 version,tgioff,tgisize,shader=struct.unpack_from('<4I',raw,p);p+=16
 if shader:size=struct.unpack_from('<I',raw,p)[0];p+=4+size
 merge,sort,count=struct.unpack_from('<IIi',raw,p);p+=12
 nfmt=struct.unpack_from('<i',raw,p)[0];p+=4;fmts=[]
 for _ in range(nfmt):usage,dtype=struct.unpack_from('<II',raw,p);size=raw[p+8];p+=9;fmts.append((usage,dtype,size))
 stride=sum(f[2]for f in fmts);pos=np.zeros((count,3));nor=np.zeros((count,3));bones=np.zeros((count,4),int);weights=np.zeros((count,4))
 for i in range(count):
  q=p+i*stride
  for usage,dtype,size in fmts:
   if usage==1:pos[i]=struct.unpack_from('<3f',raw,q)
   elif usage==2:nor[i]=struct.unpack_from('<3f',raw,q)
   elif usage==4:bones[i]=list(raw[q:q+4])
   elif usage==5:
    if size==16:weights[i]=struct.unpack_from('<4f',raw,q)
    else:weights[i]=[b/255. for b in raw[q:q+4]]
   q+=size
 p+=count*stride
 npts=struct.unpack_from('<i',raw,p)[0];p+=4;fps=raw[p];p+=1;assert npts==1 and fps==2
 nidx=struct.unpack_from('<i',raw,p)[0];p+=4;idx=np.frombuffer(raw[p:p+2*nidx],dtype='<u2').astype(int).reshape(-1,3);p+=2*nidx
 skin=struct.unpack_from('<i',raw,p)[0];p+=4;nb=struct.unpack_from('<i',raw,p)[0];p+=4;hashes=list(struct.unpack_from('<%dI'%nb,raw,p))
 s=weights.sum(1,keepdims=True);s[s==0]=1
 return dict(positions=pos,normals=nor,bones=bones,weights=weights/s,faces=idx,bone_hashes=hashes)
def by_name(name):
 _load();inst=_names[name];return parse(dbpf.read_resource(FULLBUILD0,_index[inst]))
