"""Read-only bounded TS2 Particle prefix and TS3 shader evidence.
The version 8 effect suffix is not decoded.
"""
from pathlib import Path
import ctypes,hashlib,json,math,re,struct,sys
B=Path(__file__).resolve().parents[1];sys.path.insert(0,str(B/'tools'))
from dbpf import read_index,read_resource
E=B/'research/customer_indicator/effects';N=B/'research/customer_indicator/native_plumbbob'
class Prefix:
 def __init__(self,b,start):self.b=b;self.p=start
 def u(self,f):v=struct.unpack_from('<'+f,self.b,self.p)[0];self.p+=struct.calcsize(f);return v
 def floats(self,n):
  a=[self.u('f')for _ in range(n)]
  if not all(math.isfinite(x)and abs(x)<1e6 for x in a):raise ValueError('Invalid floats')
  return a
 def curve(self):
  n=self.u('I')
  if not 0<=n<=32:raise ValueError('Curve bound')
  return self.floats(n)
 def vectors(self):
  n=self.u('I')
  if not 0<=n<=32:raise ValueError('Vector bound')
  return [self.floats(3)for _ in range(n)]
def read_prefix(b,name):
 needle=name.encode('ascii');locations=[m.start()for m in re.finditer(re.escape(needle),b)];found=[]
 for loc in locations:
  for start in range(max(0,loc-600),loc):
   try:
    r=Prefix(b,start);version=r.u('H')
    if version!=8:continue
    flags=r.u('Q');life=r.floats(3);r.floats(2+2+6+2+6);r.floats(1);rates=r.curve();rate_time=r.u('f');cycles=r.u('H');rate_scale=r.u('f');size=r.curve();r.floats(1);r.curve();r.floats(1);axis=r.floats(3);r.floats(3);kind=r.u('B');r.floats(4);offset=r.floats(2);x=r.curve();y=r.curve();r.vectors();r.floats(3);alpha=r.curve();r.floats(1);colour=r.vectors();r.floats(3);n=r.u('I')
    if r.p==loc and n==len(needle):found.append(dict(record_offset=start,name_offset=loc,version=version,flags=flags,life=life,rotate_type=kind,axis=axis,offset=offset,rotate_x=x,rotate_y=y,rates=rates,rate_time=rate_time,rate_cycles=cycles,rate_scale=rate_scale,size=size,alpha=alpha,colour=colour,model=name))
   except (ValueError,struct.error,OverflowError):pass
 if len(found)!=1:raise ValueError('Expected one unique original prefix '+name+'; found '+str(len(found)))
 return found[0]
def disassemble(code):
 fun=ctypes.WinDLL('d3dcompiler_47.dll').D3DDisassemble;fun.argtypes=[ctypes.c_void_p,ctypes.c_size_t,ctypes.c_uint,ctypes.c_char_p,ctypes.POINTER(ctypes.c_void_p)];fun.restype=ctypes.c_long
 blob=ctypes.c_void_p();buf=ctypes.create_string_buffer(code);hr=fun(buf,len(code),0,None,ctypes.byref(blob))
 if hr:raise ValueError('D3DDisassemble failed '+str(hr))
 v=ctypes.cast(blob,ctypes.POINTER(ctypes.POINTER(ctypes.c_void_p))).contents
 try:
  ptr=ctypes.WINFUNCTYPE(ctypes.c_void_p,ctypes.c_void_p)(v[3])(blob);size=ctypes.WINFUNCTYPE(ctypes.c_size_t,ctypes.c_void_p)(v[4])(blob);return ctypes.string_at(ptr,size).decode('utf8').rstrip(chr(0))
 finally:ctypes.WINFUNCTYPE(ctypes.c_ulong,ctypes.c_void_p)(v[2])(blob)
def digest(p):return hashlib.sha256(p.read_bytes()).hexdigest()
def main():
 fx=E/'EP3_EA5118B0_0000000000000004.bin';original=read_prefix(fx.read_bytes(),'buyBarSimolean_buybarsimolean_shpe')
 if original['life']!=[3,3,3]or original['axis']!=[0,0,1]or len(original['rotate_x'])!=2 or abs(original['rotate_x'][1]-2*math.pi)>.001:raise ValueError('Original rotation changed')
 (E/'original_spin_prefix.json').write_text(json.dumps(original,indent=2),encoding='utf8')
 package=Path('D:/The Sims 3 Ultimate Collection/The Sims 3/GameData/Shared/Packages/FullBuild0.package');key=(0x01661233,1,0x375553);entry=next(e for e in read_index(package)if e[:3]==key);model=N/'01661233_00000001_0000000000375553.bin';model.write_bytes(read_resource(package,entry))
 shaders=Path('D:/The Sims 3 Ultimate Collection/The Sims 3/Game/Bin/Shaders_Win32.precomp');b=shaders.read_bytes()
 tag=b'SBLK'+struct.pack('<I',0xDEF16564);s=b.find(tag);assert s>=0 and b.find(tag,s+1)==-1
 length=struct.unpack_from('<I',b,s+12)[0];block=b[s:s+16+length];(N/'Plumbob.sblk').write_bytes(block)
 # PASS links are 1-based indices into LINK. PARM locates each uniform.
 pass_pos=block.index(b'PASS');ids=struct.unpack_from('<II',block,pass_pos+12);assert ids==(12793,12794)
 assert struct.pack('<III',0x35C492B4,0x01020601,0x80004000)in block
 assert struct.pack('<III',0x32003AD4,0x01024001,0x00001000)in block
 assert struct.pack('<III',0xD8542D8B,0x01028001,0x80001000)in block
 pos=24;programs=[]
 for k in range(struct.unpack_from('<I',b,20)[0]):
  ty,version,n=struct.unpack_from('<BHI',b,pos);sz=struct.unpack_from('<I',b,pos+11)[0];assert sz+8==n
  if k+1 in ids:
   code=b[pos+15:pos+15+sz];assembly=disassemble(code);base='Plumbob.'+('vs'if ty==0 else'ps');(N/(base+'.bin')).write_bytes(code);(N/(base+'.asm')).write_text(assembly,encoding='utf8');programs.append(dict(index=k+1,offset=pos,file=base+'.bin',assembly=base+'.asm',sha256=digest(N/(base+'.bin'))))
  pos+=7+n
 vs=(N/'Plumbob.vs.asm').read_text(encoding='utf8');ps=(N/'Plumbob.ps.asm').read_text(encoding='utf8')
 assert all(x in vs for x in ('mov r0.w, c8.x','mul r0.w, r0.w, c9.x','0.159154937','6.28318548','sincos','mad r0.y, r0.x, c10.x, r3.y'))
 assert all(x in ps for x in ('mov_pp r1.y, c15.z','mad_pp r0.xyz, c10, r1.y, r0','0.200000003'))
 evidence=dict(original_effect=dict(file=fx.relative_to(B).as_posix(),sha256=digest(fx),type=0xEA5118B0,group=0xEA5118B1,instance=4,prefix=original),native_material=dict(file=model.relative_to(B).as_posix(),sha256=digest(model),package=str(package),key=key),native_shader=dict(source=str(shaders),sha256=digest(shaders),sblk_offset=s,sblk_file=(N/'Plumbob.sblk').relative_to(B).as_posix(),programs=programs,clock='GameTimeData.x',speed_units='radians per game-render time second',speed_register='c9.x',time_register='c8.x',bounce_register='c10.x',minimum_diffuse_factor=0.2),period_seconds=3,angular_speed=2*math.pi/3,parser_scope='Version 8 particle prefix through model name only; suffix not decoded',reader_reference='https://raw.githubusercontent.com/LazyDuchess/OpenTS2/bdabb07f4689ed91803a3d86dcbc8870b8832878/Assets/Scripts/OpenTS2/Files/Formats/DBPF/EffectsCodec.cs')
 (N/'rotation_evidence.json').write_text(json.dumps(evidence,indent=2),encoding='utf8');print(json.dumps({'period_seconds':3,'rotation_radians_per_second':evidence['angular_speed'],'native_shader':evidence['native_shader']['clock'],'original_record':original['record_offset']}))
if __name__=='__main__':main()
