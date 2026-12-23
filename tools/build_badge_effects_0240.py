"""New graphs from the current approved clips; immutable assets remain intact."""
from pathlib import Path
import sys,json,hashlib,struct,io,copy
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B/'tools'),str(B)]
from package_mod import fnv
from build_trade_animations import graph
from build_business_animations import rcol_chunks
from build_animation_transitions_0_17_5 import play_offset
from s3py.animation import ClipResource
from s3py.helpers import FNV32
O=Path('D:/TS3_Modding_Build/OFB/badge_effects_0_24_0')
LOCK=json.loads((O/'baseline/current_resource_lock.json').read_text(encoding='utf8'))
BYKEY={(r['type'],r['group'],r['instance']):r for r in LOCK['resources']}
resources=[];evidence=[]
def sha(raw):return hashlib.sha256(raw).hexdigest()
def raw(key):
 r=BYKEY[key];data=(B/r['path']).read_bytes();assert sha(data)==r['sha256'];return data
def save(name,typ,key,data,**extra):
 file=name+('.clip'if typ==0x6b20c4f3 else'.jazz');(O/file).write_bytes(data)
 row=dict(name=name,type=typ,group=0,instance=key,file=file,sha256=sha(data),**extra);resources.append(row);return row
def phases(name,roles,states):
 data=raw((0x02d5df13,0,fnv(name)));chunks=[data[p:p+n]for p,n in rcol_chunks(data)];out={}
 for node in chunks:
  if node[:4]!=b'S_St':continue
  state=next((s for s in states if FNV32.hash(s)==struct.unpack_from('<I',node,8)[0]),None)
  if state is None:continue
  dg=chunks[struct.unpack_from('<I',node,16)[0]&0xfffffff];count=struct.unpack_from('<I',dg,12)[0];out[state]={}
  for i in range(count):
   play=chunks[struct.unpack_from('<I',dg,16+4*i)[0]&0xfffffff]
   if play[:4]!=b'Play':continue
   actor=chunks[struct.unpack_from('<I',play,play_offset(play)+28)[0]&0xfffffff]
   role=next(r for r in roles if FNV32.hash(r)==struct.unpack_from('<I',actor,8)[0])
   out[state][role]=dict(instance=struct.unpack_from('<Q',play,8)[0])
 assert set(out)==set(states);return out
def hold(record,seconds):
 key=record['instance'];old=raw((0x6b20c4f3,0,key));clip=ClipResource();clip.read(io.BytesIO(old));old_count=clip.clip.max_frame_count
 name=clip.clip.name+'_badgeMoney';clip.clip.name=name;last=int(round(seconds/clip.clip.frame_duration));clip.clip.max_frame_count=last+1
 for track in clip.clip.tracks:
  for curve in track:
   if curve.frames and curve.frames[-1].frame_index<last:
    f=copy.deepcopy(curve.frames[-1]);f.frame_index=last;curve.frames.append(f)
 stream=io.BytesIO();clip.write(stream);new=stream.getvalue();newkey=ClipResource.create_key(name).i
 # Reuse an already produced identical padded clip across graphs.
 found=next((r for r in resources if r['type']==0x6b20c4f3 and r['instance']==newkey),None)
 if found:return found
 result=save(name,0x6b20c4f3,newkey,new,source_key=key,source_sha256=sha(old),original_frames=old_count,held_frames=last+1)
 # Native object clips can inherit either participant's age namespace.
 if name.startswith(('a2o_','c2o_')):
  alias=('c2o_'if name.startswith('a2o_')else'a2o_')+name.split('_',1)[1]
  clip.clip.name=alias;stream=io.BytesIO();clip.write(stream);save(alias,0x6b20c4f3,ClipResource.create_key(alias).i,stream.getvalue(),alias_of=newkey)
 return result
def finite(name,roles,states):
 for state in list(states):
  if state.startswith('Loop'):states[state+'Repeat']=states[state]
 data=bytearray(graph(name,roles,states));chunks=[data[p:p+n]for p,n in rcol_chunks(data)]
 for off,length in rcol_chunks(data):
  node=data[off:off+length]
  if node[:4]==b'Play':
   p=play_offset(node);flags=struct.unpack_from('<I',node,p)[0];struct.pack_into('<I',data,off+p,(flags&~0x82)|0x100);struct.pack_into('<ff',data,off+p+12,8/30,8/30)
  elif node[:4]==b'S_St':
   flags=struct.unpack_from('<I',node,12)[0];struct.pack_into('<I',data,off+12,flags&~8)
  elif node[:4]==b'Stop':
   actor=chunks[struct.unpack_from('<I',node,36)[0]&0xfffffff]
   if struct.unpack_from('<I',actor,8)[0]not in [FNV32.hash('x'),FNV32.hash('y')]:continue
   struct.pack_into('<I',data,off+8,struct.unpack_from('<I',node,8)[0]|0x100);struct.pack_into('<f',data,off+24,8/30)
 return save(name,0x02d5df13,fnv(name),bytes(data))
def main():
 roles=['x','y','register','customerCash','cashierCash']
 for suffix in ['', 'Child']:
  low=phases('ElanvrOFBCheckoutLow'+suffix,roles,['Start','Loop1','Loop2','Money'])
  high=phases('ElanvrOFBCheckoutHigh'+suffix,roles,['Start','Loop1','Loop2','Money'])
  for trained in [False,True]:
   money=dict(low['Money'])
   if trained:
    # Original 2017 compares badge level with literal 500: purchaser stays Low.
    # 2016 uses High cashier/drawer from bronze. Hold their end pose until x ends.
    x=ClipResource();x.read(io.BytesIO(raw((0x6b20c4f3,0,money['x']['instance']))));duration=(x.clip.max_frame_count-1)*x.clip.frame_duration
    for role in ['y','register','cashierCash']:money[role]=hold(high['Money'][role],duration)
   states={'Enter':{},'Start':low['Start'],'Loop1':low['Loop1'],'Loop2':low['Loop2'],'Loop3':high['Loop1'],'Loop4':high['Loop2'],'Money':money,'Exit':{}}
   finite('ElanvrOFBCheckout'+('Trained'if trained else'Novice')+suffix,roles,states)
 restock=phases('ElanvrOFBRestock',['x','clipboard','pen'],['Start','Loop1','Loop2','Loop3','End'])
 finite('ElanvrOFBRestockOriginal',['x','clipboard','pen'],dict(Enter={},**restock,Exit={}))
 manifest=dict(version='0.24.0',resources=resources,baseline_package_sha256=LOCK['package_sha256'],native_game_executed=False,original_counter_ticks=[500,350,200,100],original_restock_loops=[4,3,2,1])
 (O/'manifest.json').write_text(json.dumps(manifest,indent=2),encoding='utf8');print('Badge graphs/clips:',len(resources))
if __name__=='__main__':main()
