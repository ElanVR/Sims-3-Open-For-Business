"""Private TS2 Servo overlays: preserve packed curves, mask only authored bones."""
from pathlib import Path
import sys,json,struct,hashlib
ROOT=Path(__file__).resolve().parents[1];sys.path[:0]=[str(ROOT/'tools'),str(ROOT)]
from dbpf import read_index,read_resource
from package_mod import fnv
from animation_retarget import mapping,target_skeleton
from social_motion_source_0338 import read_anim
from clip_verify import read_clip
import build_trade_animations as jazz
from build_business_animations import rcol_chunks
from s3py.animation import ClipResource
from s3py.helpers import FNV32
S=Path('D:/TS3_Modding_Build/OFB/servo_running_0_35_36');A=S/'assets'
BASE=Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.35.35/Elanvr_OpenForBusiness_TS3.package')
BASE_HASH='f85b98e4dbd7bab79d9b60ac45789c9d8fc7f44f0c4d6edfd65163177b0802d5'
ORIGINAL=Path('D:/TS3_Modding_Build/OFB/workbenches_0_35_0')
def sha(b):return hashlib.sha256(b).hexdigest()
def save(name,typ,instance,raw,ext,**meta):
 p=A/(name+ext);p.write_bytes(raw);return dict(name=name,type=typ,group=0,instance=instance,file=p.name,sha256=sha(raw),added=True,**meta)

def sparse(raw,names):
 # Compact the table AND frame blocks without requantizing a single key.
 # Sequential readers and the native absolute pointers must agree everywhere.
 start=12+struct.unpack_from('<I',raw,12)[0];old_size=struct.unpack_from('<I',raw,8)[0]
 data=raw[start:start+old_size];count=struct.unpack_from('<I',data,24)[0];table=struct.unpack_from('<I',data,32)[0]
 wanted={FNV32.hash(n)for n in names};headers=[];blocks=[]
 for i in range(count):
  h=data[table+20*i:table+20*(i+1)]
  if struct.unpack_from('<I',h,4)[0]not in wanted:continue
  offset=struct.unpack_from('<I',h)[0];keys=struct.unpack_from('<H',h,16)[0];typ=h[18]&7
  stride={2:8,3:10,4:12,5:6}[typ];headers.append(h);blocks.append(data[offset:offset+keys*stride])
 assert len(headers)==len(names)
 old=read_clip(raw)['name'];new=old.replace('0352','03536');assert new!=old
 source_pos=struct.unpack_from('<I',data,44)[0];source=data[source_pos:data.index(b'\0',source_pos)+1]
 floats=struct.unpack_from('<I',data,28)[0];float_pos=struct.unpack_from('<I',data,36)[0];palette=data[float_pos:float_pos+4*floats]
 result=bytearray(data[:48])+bytearray(20*len(headers));name_pos=len(result);result+=new.encode()+b'\0';source_pos=len(result);result+=source;float_pos=len(result);result+=palette
 for i,(h,block)in enumerate(zip(headers,blocks)):
  header=bytearray(h);struct.pack_into('<I',header,0,len(result));result[48+20*i:48+20*(i+1)]=header;result+=block
 struct.pack_into('<6I',result,24,len(headers),floats,48,float_pos,name_pos,source_pos)
 old_end=(start+old_size+3)&~3;new_end=(start+len(result)+3)&~3;delta=new_end-old_end
 wrapper=bytearray(raw[:start])+result+bytearray(b'~'*(new_end-start-len(result)))+raw[old_end:]
 struct.pack_into('<I',wrapper,8,len(result))
 for p in [16,20,24,36]:
  offset=struct.unpack_from('<I',raw,p)[0]
  if offset:
   assert p+offset>=old_end
   struct.pack_into('<I',wrapper,p,offset+delta)
 return new,bytes(wrapper)

def graph(clips,masks):
 name='ElanvrOFB03536ServoRun';states={'Enter':[],
 'LoopFlail':[(clips['Flail'],masks['Flail'])],
 'LoopSpin':[(clips['Spin'],masks['Spin'])],
 'LoopBoth':[(clips['Flail'],masks['Body']),(clips['Spin'],masks['Spin'])], 'Exit':[]}
 chunks=[None];actor=1;x=jazz.template(5);struct.pack_into('<I',x,8,FNV32.hash('x'));chunks.append(bytes(x))
 ids={n:len(chunks)+i for i,n in enumerate(states)};chunks.extend([None]*len(states))
 for state,items in states.items():
  nodes=[]
  for clip,mask in items:
   p=jazz.template(39);struct.pack_into('<Q',p,8,clip['instance']);p[24:40]=struct.pack('<QII',mask['instance'],mask['type'],0)
   # Inherited NormalPlus, LoopAsNeeded+looping, no HoldPose or priority override.
   struct.pack_into('<II',p,92,0x83,10000);struct.pack_into('<ff',p,104,.15,.15);struct.pack_into('<I',p,120,0x10000000+actor)
   nodes.append(len(chunks));chunks.append(bytes(p))
  if state=='Exit':
   p=jazz.template(30);struct.pack_into('<II',p,8,1,10000);struct.pack_into('<ff',p,20,0.,.15);struct.pack_into('<I',p,36,0x10000000+actor)
   nodes.append(len(chunks));chunks.append(bytes(p))
  dg=len(chunks);chunks.append(b'S_DG'+jazz.u(0x101,0)+jazz.refs(nodes)+jazz.refs(nodes)+jazz.u(0xdeadbeef))
  flags=0x103 if state=='Enter' else 0x105 if state=='Exit' else 0x109
  nexts=[] if state=='Exit'else [n for n in states if n!=state and n!='Enter']
  chunks[ids[state]]=b'S_St'+jazz.u(0x101,FNV32.hash(state),flags,0x10000000+dg)+jazz.refs([ids[n]for n in nexts])+jazz.u(6)
 chunks[0]=b'S_SM'+jazz.u(0x202,FNV32.hash(name))+jazz.refs([actor])+jazz.refs([])+jazz.refs(list(ids.values()))+jazz.u(0,0xdeadbeef,1,10000,0,0,0,0,0)
 n=len(chunks);pos=20+24*n;raw=bytearray(jazz.u(3,1,0,0,n))
 for i,c in enumerate(chunks):raw+=struct.pack('<QII',fnv(name)if i==0 else 0,jazz.TYPES[c[:4]],0)
 for c in chunks:raw+=struct.pack('<II',pos,len(c));pos+=len(c)
 for c in chunks:raw+=c
 return save(name,0x02d5df13,fnv(name),raw,'.jazz')

def main():
 assert sha(BASE.read_bytes())==BASE_HASH;A.mkdir(parents=True,exist_ok=True);idx={e[:3]:e for e in read_index(BASE)};rows=[];clips={};bones={}
 for phase,suffix in [('Flail','armsFlail'),('Spin','headSpin')]:
  source='a-servo-malfunction-'+suffix+'-overlay';old='a_elanvrOFB0352_'+source.replace('-','_')+'_x';meta=json.loads((ORIGINAL/'secondary_motion_0352'/(old+'.json')).read_text())
  anim=read_anim(ORIGINAL/'research/animations'/(source+'_anim.bin'));assert anim['duration_ms']==500 and not anim['targets'][0]['ik']
  bones[phase]=[mapping()[c['name']]for c in anim['targets'][0]['channels']if c['name']in mapping()]
  raw=read_resource(BASE,idx[meta['type'],0,meta['instance']]);name,new=sparse(raw,bones[phase]);oldclip=read_clip(raw);newclip=read_clip(new)
  assert newclip['frames']==16 and all(oldclip['curves'][k]==v for k,v in newclip['curves'].items())
  r=save(name,meta['type'],ClipResource.create_key(name).i,new,'.clip',source=source,original_source_sha256=sha((ORIGINAL/'research/animations'/(source+'_anim.bin')).read_bytes()),retained_bones=bones[phase],previous_instance=meta['instance']);rows.append(r);clips[phase]=r
 bones['Body']=[n for n in bones['Flail']if n not in bones['Spin']];masks={};rig=target_skeleton('auRig.rig')
 for phase in ['Flail','Spin','Body']:
  name='Elanvr.OFB03536.ServoRun.'+phase;raw=bytearray((ROOT/'local_ts3_animations/ShoppingBagCarry.tkmk').read_bytes());off,size=rcol_chunks(raw)[0];assert raw[off:off+4]==b'TkMk'and struct.unpack_from('<I',raw,off+56)[0]==len(rig.names)
  struct.pack_into('<Q',raw,20,fnv(name))
  for i,n in enumerate(rig.names):struct.pack_into('<f',raw,off+60+i*4,float(n in bones[phase]))
  r=save(name,0x033260e3,fnv(name),raw,'.tkmk',weighted_bones=bones[phase]);rows.append(r);masks[phase]=r
 rows.append(graph(clips,masks));(S/'assets_manifest.json').write_text(json.dumps(dict(version='0.35.36',base=str(BASE),base_sha256=BASE_HASH,resources=rows),indent=2)+'\n');print('6 private resources; retained packed curves exact; 34/2 authored bones, no pelvis or legs')
if __name__=='__main__':main()
