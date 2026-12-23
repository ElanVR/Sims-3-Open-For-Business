"""Read the user crash without running TS3 or loading its native renderer."""
from pathlib import Path
import struct,json,hashlib
B=Path(__file__).resolve().parents[1]
O=Path('D:/TS3_Modding_Build/OFB/sim_preview_0_26_1');O.mkdir(exist_ok=True)
P=Path('C:/Users/adaf2/AppData/Local/CrashDumps/TS3W.exe.47292.dmp')
d=P.read_bytes()
def u32(p):return struct.unpack_from('<I',d,p)[0]
def u64(p):return struct.unpack_from('<Q',d,p)[0]
streams={u32(p):(u32(p+4),u32(p+8)) for p in range(u32(12),u32(12)+12*u32(8),12)}
mods=[]
for p in range(streams[4][1]+4,streams[4][1]+4+108*u32(streams[4][1]),108):
 n=u32(p+20);name=d[n+4:n+4+u32(n)].decode('utf-16-le')
 mods.append(dict(base=u64(p),size=u32(p+8),name=name))
def symbol(a):
 for m in mods:
  if m['base']<=a<m['base']+m['size']:return Path(m['name']).name+'+'+hex(a-m['base'])
 return None
ep=streams[6][1];tid=u32(ep);ctx=u32(ep+164)
exception=dict(thread=tid,code=hex(u32(ep+8)),address=hex(u64(ep+24)),module=symbol(u64(ep+24)),parameters=[hex(u64(ep+40+8*i)) for i in range(u32(ep+32))])
context=dict(eax=hex(u32(ctx+176)),ecx=hex(u32(ctx+172)),edx=hex(u32(ctx+168)),ebx=hex(u32(ctx+164)),ebp=hex(u32(ctx+180)),eip=hex(u32(ctx+184)),esp=hex(u32(ctx+196)))
threads=[]
for p in range(streams[3][1]+4,streams[3][1]+4+48*u32(streams[3][1]),48):
 ident=u32(p);start=u64(p+24);size=u32(p+32);rva=u32(p+36);frames=[]
 # Candidate code pointers in stack memory, not a symbolically unwound stack.
 for n in range(0,size,4):
  a=u32(rva+n);s=symbol(a)
  if s:frames.append(dict(stack=hex(start+n),address=hex(a),symbol=s))
 if ident==tid:threads.append(dict(thread=ident,stack_start=hex(start),size=size,code_pointer_candidates=frames))
report=dict(dump=str(P),sha256=hashlib.sha256(d).hexdigest(),exception=exception,context=context,threads=threads,modules=mods,exact_managed_call_known=False)
segments=[]
if 5 in streams:
 p=streams[5][1]
 for q in range(p+4,p+4+16*u32(p),16):segments.append((u64(q),u32(q+8),u32(q+12)))
if 9 in streams:
 p=streams[9][1];offset=u64(p+8)
 for q in range(p+16,p+16+16*u64(p),16):
  segments.append((u64(q),u64(q+8),offset));offset+=u64(q+8)
def memory(a,n=240):
 for start,size,offset in segments:
  if start<=a<start+size:return d[offset+a-start:offset+a-start+min(n,start+size-a)]
 return b''
f=threads[0]['code_pointer_candidates'];last=max(i for i,x in enumerate(f)if x['address']=='0xd7099a');addr=int(f[last]['stack'],16)
raw=memory(addr,20);arg=struct.unpack_from('<I',raw,4)[0]
report['recursive_argument']=dict(pointer=hex(arg),text=memory(arg,500).split(b'\0')[0].decode('ascii','replace'))
report['recursive_caller_stack']=f[last:last+25]
report['stack_excerpt']=memory(addr+12,1000).hex()
(O/'crash_dump.json').write_text(json.dumps(report,indent=2))
from collections import Counter
f=threads[0]['code_pointer_candidates']
print(json.dumps(dict(exception=exception,context=context,repeated=Counter(x['symbol']for x in f).most_common(4),argument=report['recursive_argument'],caller=report['recursive_caller_stack']),indent=2))
