"""Close original sampled cycles and give simultaneous overlays one clock."""
from pathlib import Path
import sys,json,struct,hashlib,io,contextlib
ROOT=Path(__file__).resolve().parents[1];sys.path[:0]=[str(ROOT/'tools'),str(ROOT)]
from dbpf import read_index,read_resource
from package_mod import fnv
from clip_verify import read_clip
from build_business_animations import rcol_chunks
from s3py.animation import ClipResource
from s3py.helpers import FNV32
import build_trade_animations as jazz
S=Path('D:/TS3_Modding_Build/OFB/servo_running_0_35_37');A=S/'assets'
BASE=Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.35.36/Elanvr_OpenForBusiness_TS3.package')
BASE_HASH='3a93e0c30bb8ee1d318377c62ba3f12415638f0cd72ecd73e148d7d67ab51b74'
def sha(b):return hashlib.sha256(b).hexdigest()
def save(name,typ,key,raw,ext,**meta):
 p=A/(name+ext);p.write_bytes(raw);return dict(name=name,type=typ,group=0,instance=key,file=p.name,sha256=sha(raw),added=True,**meta)

def records(raw):
 start=12+struct.unpack_from('<I',raw,12)[0];size=struct.unpack_from('<I',raw,8)[0];d=raw[start:start+size]
 count,_,table=struct.unpack_from('<3I',d,24);rows=[]
 for i in range(count):
  h=d[table+20*i:table+20*(i+1)];offset,key,_,_,n,flags,kind=struct.unpack('<IIffHBB',h)
  assert flags&7==4 and n==16 and kind==2 # original packed orientations
  rows.append((key,h,d[offset:offset+n*12]))
 return rows

def closed(raw,name,rows):
 start=12+struct.unpack_from('<I',raw,12)[0];size=struct.unpack_from('<I',raw,8)[0];d=raw[start:start+size]
 assert struct.unpack_from('<I',d,28)[0]==0
 sp=struct.unpack_from('<I',d,44)[0];source=d[sp:d.index(b'\0',sp)+1]
 data=bytearray(d[:48])+bytearray(20*len(rows));np=len(data);data+=name.encode()+b'\0';sp=len(data);data+=source;fp=len(data)
 for i,(key,h,block) in enumerate(rows):
  h=bytearray(h);struct.pack_into('<I',h,0,len(data));struct.pack_into('<H',h,16,17);data[48+20*i:48+20*(i+1)]=h
  # Keep every original packed key. Add the first pose as the next sample so
  # the renderer interpolates the wrap instead of jumping at the seam.
  wrap=bytearray(block[:12]);struct.pack_into('<H',wrap,0,16)
  bias,scale=struct.unpack_from('<ff',h,8)
  def q(frame):
   sign=struct.unpack_from('<H',frame,2)[0]
   return [bias+scale*(v&4095)/4095*(-1 if sign&(1<<j)else 1)for j,v in enumerate(struct.unpack_from('<4H',frame,4))]
  first,last=q(block[:12]),q(block[-12:])
  if sum(a*b for a,b in zip(first,last))<0:
   # The identical physical pose can be q or -q. Keep the extra sample
   # in the last sample's hemisphere, without rewriting any original key.
   signed=[(-v-bias)/scale for v in first];assert all(abs(v)<=1 for v in signed)
   struct.pack_into('<H4H',wrap,2,sum(1<<j for j,v in enumerate(signed)if v<0),*[round(abs(v)*4095)for v in signed])
  data+=block+wrap
 struct.pack_into('<H',data,20,17);struct.pack_into('<6I',data,24,len(rows),0,48,fp,np,sp)
 old_end=(start+size+3)&~3;new_end=(start+len(data)+3)&~3;delta=new_end-old_end
 result=bytearray(raw[:start])+data+bytearray(b'~'*(new_end-start-len(data)))+raw[old_end:];struct.pack_into('<I',result,8,len(data))
 for p in [16,20,24,36]:
  off=struct.unpack_from('<I',raw,p)[0]
  if off:assert p+off>=old_end;struct.pack_into('<I',result,p,off+delta)
 c=ClipResource();buf=io.StringIO()
 with contextlib.redirect_stdout(buf):c.read(io.BytesIO(result))
 assert not buf.getvalue() and c.clip.name==name and c.clip.max_frame_count==17
 return bytes(result)

def graph(clips,masks):
 name='ElanvrOFB03537ServoRun';states={'Enter':None,'LoopFlail':'Flail','LoopSpin':'Spin','LoopBoth':'Both','Exit':None}
 chunks=[None];actor=1;p=jazz.template(5);struct.pack_into('<I',p,8,FNV32.hash('x'));chunks.append(bytes(p))
 ids={n:len(chunks)+i for i,n in enumerate(states)};chunks.extend([None]*len(states))
 for state,kind in states.items():
  nodes=[]
  if kind:
   clip=clips[kind];mask=masks['Spin'if kind=='Spin'else'Flail'];p=jazz.template(39)
   struct.pack_into('<Q',p,8,clip['instance']);p[24:40]=struct.pack('<QII',mask['instance'],mask['type'],0)
   struct.pack_into('<II',p,92,0x83,10000);struct.pack_into('<ff',p,104,.15,.15);struct.pack_into('<I',p,120,0x10000000+actor)
   nodes.append(len(chunks));chunks.append(bytes(p))
  # Exit is deliberately empty. Do not issue a Stop node to the actor's
  # animation priorities; retire only this driver's masked layer.
  dg=len(chunks);chunks.append(b'S_DG'+jazz.u(0x101,0)+jazz.refs(nodes)+jazz.refs(nodes)+jazz.u(0xdeadbeef))
  flags=0x103 if state=='Enter'else 0x105 if state=='Exit'else 0x109
  nexts=[]if state=='Exit'else[n for n in states if n!=state and n!='Enter']
  chunks[ids[state]]=b'S_St'+jazz.u(0x101,FNV32.hash(state),flags,0x10000000+dg)+jazz.refs([ids[n]for n in nexts])+jazz.u(6)
 chunks[0]=b'S_SM'+jazz.u(0x202,FNV32.hash(name))+jazz.refs([actor])+jazz.refs([])+jazz.refs(list(ids.values()))+jazz.u(0,0xdeadbeef,1,10000,0,0,0,0,0)
 n=len(chunks);pos=20+24*n;raw=bytearray(jazz.u(3,1,0,0,n))
 for i,c in enumerate(chunks):raw+=struct.pack('<QII',fnv(name)if i==0 else 0,jazz.TYPES[c[:4]],0)
 for c in chunks:raw+=struct.pack('<II',pos,len(c));pos+=len(c)
 for c in chunks:raw+=c
 return save(name,0x02d5df13,fnv(name),raw,'.jazz')

def main():
 assert sha(BASE.read_bytes())==BASE_HASH;A.mkdir(parents=True,exist_ok=True);ix={r[:3]:r for r in read_index(BASE)}
 prior=json.loads(Path('D:/TS3_Modding_Build/OFB/servo_running_0_35_36/assets_manifest.json').read_text())['resources'];clips={};rows=[];inputs={};masks={}
 for kind in ['Flail','Spin']:
  r=next(r for r in prior if r['type']==0x6b20c4f3 and ('armsFlail'if kind=='Flail'else'headSpin')in r['name']);raw=read_resource(BASE,ix[r['type'],0,r['instance']]);inputs[kind]=raw
  name=r['name'].replace('03536','03537');out=closed(raw,name,records(raw));row=save(name,r['type'],ClipResource.create_key(name).i,out,'.clip',kind=kind,retained_bones=r['retained_bones'],previous_instance=r['instance']);rows.append(row);clips[kind]=row
  masks[kind]=next(r for r in prior if r['type']==0x033260e3 and r['name'].endswith('.'+kind))
 head={key:(key,h,b)for key,h,b in records(inputs['Spin'])};both=[head.get(key,(key,h,b))for key,h,b in records(inputs['Flail'])]
 name='a_elanvrOFB03537_servo_malfunction_both_x';out=closed(inputs['Flail'],name,both);r=save(name,0x6b20c4f3,ClipResource.create_key(name).i,out,'.clip',kind='Both',retained_bones=clips['Flail']['retained_bones'],flail_instance=clips['Flail']['previous_instance'],spin_instance=clips['Spin']['previous_instance']);rows.append(r);clips['Both']=r
 rows.append(graph(clips,masks));(S/'assets_manifest.json').write_text(json.dumps(dict(version='0.35.37',base=str(BASE),base_sha256=BASE_HASH,resources=rows,reused_masks=masks),indent=2)+'\n',encoding='utf8');print('4 private resources: three closed 17-frame cycles, one clock per state, empty Exit')
if __name__=='__main__':main()
