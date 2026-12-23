"""0.37.3: toes of every mod animation pointed down (user report, 5/12/2026).

Cause (tools/animation_retarget.retarget): every TS3 bone took the TS2 world
rotation of its source bone. The foot had an axis correction (between(toe
offset, +Y)); the toe had none. TS2 toe frames are level at rest while TS3 toe
frames follow the pitched foot, so a TS2 toe at bind came out ~105 degrees bent
down (native TS3 standing clips keep the toe at its rest rotation; ours had
93-110 degrees in 1220 clips). retarget now carries the TS2 toe bend relative to
its bind into the TS3 toe rest frame (toe_local).

The shipped clips are fixed without rebuilding them: the old toe local q_old
gives back the TS2 toe local exactly, L = K * q_old with K the foot correction
(old foot world = C*S_foot*K, old toe world = C*S_toe), so the new toe local is
toe_local(L), proven equal to the fixed retarget on random poses for the a/c/p
rigs. The toe is a leaf bone (only b__X_Toe_slot below it): only the two toe
orientation curves change. Each one is re-encoded in place with the clip codec
(s3py VECTOR4_PACKED, 12 bits, offset/scale over the curve): same frame count,
frame indices and flags, so every other byte of the clip stays identical.

Reads the installed 0.37.2 package (never written) and stages the replacement
clips in D:/TS3_Modding_Build/OFB/toe_fix_0_37_3/clips with a manifest.
"""
from pathlib import Path
import sys,io,json,math,struct,hashlib
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B/'tools'),str(B)]
import numpy as np
from animation_retarget import (FNV32,unit,multiply,between,source_skeleton,target_skeleton,toe_local)
from dbpf import read_index,read_resource
from s3py.animation import ClipResource
PKG=Path('D:/Sims 3 Saves/Los Sims 3/Mods/Packages/Elanvr_OpenForBusiness_TS3.package')
PKG_SHA='04118c058ca0a9d14917f4e88197c0935f68b8036f81579d057721678e5420e6'
OUT=Path('D:/TS3_Modding_Build/OFB/toe_fix_0_37_3');CLIP=0x6B20C4F3
TODDLER='D:/TS3_Modding_Build/OFB/workbenches_0_35_0/research/toddler/'
RIGS={'a':('auSkel_controls.cres','auRig.rig'),'c':('cuSkel_controls.cres','cuRig.rig'),'p':(TODDLER+'puSkel_controls.cres',TODDLER+'puRig.rig')}
SIDES={FNV32.hash('b__L_Toe__'):'L',FNV32.hash('b__R_Toe__'):'R'}
MAXV=4095.0
def sha(b):return hashlib.sha256(b).hexdigest()
def ang(a,b):return math.degrees(2*math.acos(min(1.,abs(float(np.dot(unit(a),unit(b)))))))
_R={}
def rig(age):
 if age not in _R:
  s,t=RIGS[age];src=source_skeleton(s);tgt=target_skeleton(t);bind=src.bind();sw=src.world(bind)
  _R[age]=dict(src=src,tgt=tgt,K={x:between(tgt.bones[f'b__{x}_Toe__']['p'],np.array([0.,1.,0.]))for x in'LR'},
   L0={x:unit(multiply(np.array([-1,-1,-1,1.])*sw[x.lower()+'_foot'][1],sw[x.lower()+'_toe'][1]))for x in'LR'})
 return _R[age]
def fixed(age,side,q_old):
 r=rig(age);L=unit(multiply(r['K'][side],unit(q_old)))
 return toe_local(r['src'],r['tgt'],side.lower()+'_toe',f'b__{side}_Toe__',L),ang(L,r['L0'][side])
def curves(raw):
 """(clip start, [(cdi offset, track, offset, scale, count, flags, type, frame data offset)])."""
 assert struct.unpack_from('<I',raw,0)[0]==CLIP and struct.unpack_from('<I',raw,4)[0]==0
 start=12+struct.unpack_from('<I',raw,12)[0];assert raw[start:start+8]==b'_pilC3S_'
 count,floats,coff=struct.unpack_from('<III',raw,start+24);out=[]
 for i in range(count):
  o=start+coff+20*i;ptr,key,off,sc,n,fl,ty=struct.unpack_from('<IIffHBB',raw,o);out.append((o,key,off,sc,n,fl,ty,start+ptr))
 return start,floats,out
def decode(raw,c):
 o,key,off,sc,n,fl,ty,data=c;frames=[]
 for i in range(n):
  idx,flags,*packed=struct.unpack_from('<HH4H',raw,data+12*i)
  frames.append((idx,flags,[((-1 if flags&(1<<k)else 1)*(packed[k]/MAXV))*sc+off for k in range(4)]))
 return frames
def encode(buf,c,frames,values):
 """In place, as s3py Clip.write encodes a VECTOR4_PACKED curve (offset/scale from min/max with 0)."""
 o,key,_,_,n,fl,ty,data=c;lo=min([0.]+[v for q in values for v in q]);hi=max([0.]+[v for q in values for v in q])
 off=np.float32((lo+hi)/2);sc=np.float32((lo-hi)/2)
 if sc==0:sc=np.float32(1)
 struct.pack_into('<ff',buf,o+8,off,sc)
 for i,((idx,flags,_),q) in enumerate(zip(frames,values)):
  signs=0;packed=[]
  for k,v in enumerate(q):
   x=(np.float32(v)-off)/sc
   if x<0:signs|=1<<k
   packed.append(min(int(MAXV),int(math.floor(abs(float(x))*MAXV))))
  struct.pack_into('<HH4H',buf,data+12*i,idx,(flags&~0xF)|signs,*packed)
def main():
 assert sha(PKG.read_bytes())==PKG_SHA,'installed package is not 0.37.2'
 (OUT/'clips').mkdir(parents=True,exist_ok=True);rows=[];skipped=0;stats=dict(max_quant_deg=0.,max_bend_from_bind_deg=0.,toe_before_deg=[1e9,0],toe_after_deg=[1e9,0])
 for e in read_index(PKG):
  if e[0]!=CLIP:continue
  raw=read_resource(PKG,e);start,floats,cs=curves(raw);toes=[c for c in cs if c[1]in SIDES and c[6]==2]
  if not toes:skipped+=1;continue
  res=ClipResource();res.read(io.BytesIO(raw));name=res.clip.name;age=name.split('_')[0].split('2')[0];assert age in RIGS,name
  assert all(c[5]&7==4 for c in toes),name  # toe curves VECTOR4_PACKED (a few clips also hold indexed floats for other curves)
  buf=bytearray(raw);want={}
  for c in toes:
   side=SIDES[c[1]];frames=decode(raw,c);values=[];tw=rig(age)['tgt'].bind()[f'b__{side}_Toe__'][1];last=None
   for idx,flags,q in frames:
    stats['toe_before_deg']=[min(stats['toe_before_deg'][0],ang(q,tw)),max(stats['toe_before_deg'][1],ang(q,tw))]
    nq,bend=fixed(age,side,np.array(q));stats['max_bend_from_bind_deg']=max(stats['max_bend_from_bind_deg'],bend)
    if last is not None and np.dot(last,nq)<0:nq=-nq
    values.append(nq);last=nq
   encode(buf,c,frames,values);want[c[1]]=values
  new=bytes(buf)
  # Check: decoded with s3py, the toe curves are the fixed rotations within the 12-bit codec; every other curve is identical.
  a=ClipResource();a.read(io.BytesIO(raw));b=ClipResource();b.read(io.BytesIO(new))
  ta={t.track_key:t for t in a.clip.tracks};tb={t.track_key:t for t in b.clip.tracks};assert ta.keys()==tb.keys()
  for k in ta:
   for ct in(1,2,7):
    x,y=ta[k][ct],tb[k][ct]
    if x is None:assert y is None;continue
    if k in want and ct==2:
     for f,q in zip(y.frames,want[k]):
      d=ang(f.data,q);stats['max_quant_deg']=max(stats['max_quant_deg'],d)
      t=rig(age)['tgt'].bind()[f'b__{SIDES[k]}_Toe__'][1];stats['toe_after_deg']=[min(stats['toe_after_deg'][0],ang(f.data,t)),max(stats['toe_after_deg'][1],ang(f.data,t))]
     assert [f.frame_index for f in x.frames]==[f.frame_index for f in y.frames]
    else:assert [(f.frame_index,f.data)for f in x.frames]==[(f.frame_index,f.data)for f in y.frames],(name,k,ct)
  assert a.actor_name==b.actor_name and len(raw)==len(new)
  changed=np.nonzero(np.frombuffer(raw,np.uint8)!=np.frombuffer(new,np.uint8))[0].tolist();allowed=set()
  for c in toes:allowed|=set(range(c[0]+8,c[0]+16))|set(range(c[7],c[7]+12*c[4]))
  assert set(changed)<=allowed,(name,'bytes outside the toe curves changed')
  f=OUT/'clips'/f'{e[0]:08X}_{e[1]:08X}_{e[2]:016X}.clip';f.write_bytes(new)
  rows.append(dict(name=name,age=age,file='clips/'+f.name,type=e[0],group=e[1],instance=e[2],sha256=sha(new),replaces_sha256=sha(raw),toe_curves=len(toes),bytes_changed=len(changed)))
 assert stats['max_quant_deg']<0.6,stats
 man=dict(version='0.37.3',source_package=str(PKG),source_sha256=PKG_SHA,resources=rows,clips_without_toe_curves=skipped,stats=stats,
  method='toe local = toe_local(K*q_old) (tools/animation_retarget.py), re-encoded in place; only toe curve offset/scale/frames changed',native_game_executed=False)
 (OUT/'manifest.json').write_text(json.dumps(man,indent=1)+'\n',encoding='utf8')
 print('PASS toes fixed in',len(rows),'clips (',skipped,'clips without toe curves untouched )',json.dumps(stats))
if __name__=='__main__':main()
