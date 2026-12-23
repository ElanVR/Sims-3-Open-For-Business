"""Read native shader programs and bindings for object alpha/depth diagnosis."""
from pathlib import Path
import re,struct,json,sys,hashlib
B=Path(__file__).resolve().parents[1];sys.path.insert(0,str(B/'tools'))
from surface_audit_0213_specular import disassemble
O=B/'resources/generated/overlays/materials_0_21_6/native_shader';P=Path('D:/The Sims 3 Ultimate Collection/The Sims 3/Game/Bin/Shaders_Win32.precomp')
def main():
 O.mkdir(exist_ok=True);raw=P.read_bytes();links=[];at=24
 for n in range(struct.unpack_from('<I',raw,20)[0]):
  size=struct.unpack_from('<I',raw,at+3)[0];tag=raw[at+7:at+11];length=struct.unpack_from('<I',raw,at+11)[0];assert size==length+8
  links.append((tag,raw[at+15:at+15+length]));at+=7+size
 fields={int(v):k for k,v in re.findall(r'^\s*(\w+) = (\d+)u,?',Path('D:/TS3_Modding_Build/OFB/materials_0_21_6_api/s3pi.GenericRCOLResource.FieldType.decompiled.cs').read_text(),re.M)}
 report=[]
 shaders={k:int(v)for k,v in re.findall(r'^\s*(\w+) = (\d+)u,?',Path('D:/TS3_Modding_Build/OFB/materials_0_21_6_api/s3pi.GenericRCOLResource.ShaderType.decompiled.cs').read_text(),re.M)}
 for shader in ['Phong','PhongAlpha','GlassForObjects']:
  id=shaders[shader];start=raw.index(b'SBLK'+struct.pack('<I',id));length=struct.unpack_from('<I',raw,start+12)[0];block=raw[start:start+16+length]
  (O/(shader+'.sblk')).write_bytes(block);passes=list(re.finditer(b'PASS',block));choices=[]
  for n,p in enumerate(passes):
   part=block[p.start():passes[n+1].start()if n+1<len(passes)else len(block)];params=[]
   for m in re.finditer(b'PARM',part):
    pos=m.start();seq,count=struct.unpack_from('<II',part,pos+4)
    if count>1000 or pos+12+count*12>len(part):continue
    for k in range(count):
     f,encoded,source=struct.unpack_from('<III',part,pos+12+k*12);params.append(dict(field=fields.get(f,f'{f:08X}'),register=(encoded>>14)&0x3ff,sequence=seq,encoded=f'{encoded:08X}',source=f'{source:08X}'))
   if not any(p['field']=='Diffuse'for p in params):continue
   vs,ps=struct.unpack_from('<II',part,12)
   if not 0<ps<=len(links)or links[ps-1][0]!=b'PSHD':continue
   choices.append((part,ps,params))
  assert choices,shader
  # Record a basic pass and a pass with actual alpha threshold sampling.
  chosen=[choices[0]]
  chosen+=next(([v]for v in choices if any(x['field']=='AlphaMaskThreshold'for x in v[2])),[])
  seen=set()
  for part,ps,params in chosen:
   if ps in seen:continue
   seen.add(ps);text=disassemble(links[ps-1][1]);file=f'{shader}_{ps}.asm';(O/file).write_text(text)
   report.append(dict(shader=shader,pixel_program=ps,assembly=file,parameters=params,pass_prefix=part[:80].hex(),pass_tail=part[-100:].hex()))
 (O/'evidence.json').write_text(json.dumps(dict(source=str(P),sha256=hashlib.sha256(raw).hexdigest(),programs=report,game_executed=False),indent=2))
 print(json.dumps([dict(shader=r['shader'],file=r['assembly'],params=[p for p in r['parameters']if p['field']in['Diffuse','AlphaMap','DiffuseMap','Transparency','AlphaMaskThreshold']])for r in report],indent=2))
if __name__=='__main__':main()
