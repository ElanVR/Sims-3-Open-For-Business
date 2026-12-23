"""Native shadow resource classes must match at the actively referenced chunk indexes."""
from pathlib import Path
import json,sys,struct,hashlib
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B),str(B/'tools')]
from prepare_shadow_streams_0311 import O,sha
from verify_shadows_0309 import verify_shadow,read as shape_read,u32 as shape_u32,meshes as shape_meshes,block as shape_block
def parse(raw):
 v,public,unused,external,count=struct.unpack_from('<5I',raw);assert v==3
 keys=[struct.unpack_from('<QII',raw,20+16*i)for i in range(count)];chunks=[];positions=[]
 for i in range(count):
  offset,size=struct.unpack_from('<II',raw,20+16*(count+external)+8*i);assert offset+size<=len(raw);chunks.append(raw[offset:offset+size]);positions.append(offset)
 return public,keys,chunks,positions
def typed_streams(raw):
 public,keys,cs,positions=parse(raw);out=[]
 for c in cs:
  if c[:4]!=b'MLOD':continue
  p=12
  for _ in range(struct.unpack_from('<I',c,8)[0]):
   n=struct.unpack_from('<I',c,p)[0];flags=struct.unpack_from('<I',c,p+24)[0];vertices=struct.unpack_from('<I',c,p+44)[0]
   if vertices:
    assert flags==0x5003 and struct.unpack_from('<I',c,p+12)[0]==0
    active=[]
    for delta,kind,tag in [(16,0x0229684b,b'VBUF'),(20,0x0229684f,b'IBUF')]:
     ref=struct.unpack_from('<I',c,p+delta)[0];mode=ref>>28;assert mode in[0,1];index=(ref&0xfffffff)-1+(public if mode==1 else 0);key=keys[index]
     assert key[1]==kind,('Wrong native resource class at active stream',hex(key[1]),hex(kind));assert cs[index][:4]==tag
     active.append(index)
    out.append(active)
   p+=4+n
  assert p==len(c)
 return out
def rejected(raw):
 try:typed_streams(raw)
 except AssertionError:return True
 return False
def main():
 native=json.loads((O/'research/stream_contract.json').read_text(encoding='utf8'));assert len(native['native_sources'])==80
 for row in native['native_sources']:assert sha(row['file'])==row['sha256'];typed_streams(Path(row['file']).read_bytes())
 m=json.loads((O/'assets_manifest.json').read_text(encoding='utf8'));assert len(m['resources'])==490
 old=Path('D:/TS3_Modding_Build/OFB/shadows_0_30_9');coverage=json.loads((old/'assets_manifest.json').read_text(encoding='utf8'))['coverage'];origins={tuple(r['shadow_key']):r for r in coverage};geometry={r['file']:r for r in map(json.loads,(old/'research/source_geometry.jsonl').read_text(encoding='utf8').splitlines())}
 template=shape_read((B/'research/retail_0_6/native/01D10F34_18010000_0000000018D0EFEE.bin').read_bytes());lod=next(c for c in template['chunks']if c[:4]==b'MLOD');shader=shape_block(template,shape_u32(shape_meshes(lod)[0][1],8))
 cases=[];negatives=0
 for row in m['resources']:
  source=B/row['previous_path'];target=O/row['file'];assert sha(source)==row['previous_sha256']and sha(target)==row['sha256'];a=source.read_bytes();b=target.read_bytes();expected=bytearray(a)
  assert len(row['fixes'])==2 and len(a)==len(b)
  for f in row['fixes']:assert struct.unpack_from('<I',a,f['offset'])[0]==f['before'];struct.pack_into('<I',expected,f['offset'],f['after'])
  assert expected==b
  active=typed_streams(b);assert len(active)==1;pa,ka,ca,oa=parse(a);pb,kb,cb,ob=parse(b);assert pa==pb and ca==cb and oa==ob # Every serialized chunk body is identical.
  assert any(k[1]==0x0229684b for k in ka)and any(k[1]==0x0229684f for k in ka) # Old unused native buffers already existed; inspecting presence was insufficient.
  assert rejected(a)
  origin=origins[(row['type'],row['group'],row['instance'])];g=geometry[str(B/origin['source'])];vertices,triangles,error=verify_shadow(b,g,origin['shadow_key'],shader)
  factory=O/'factory'/target.name;assert sha(factory)==sha(target)
  if not negatives:
   negatives+=int(rejected(a))
   partial=bytearray(b);f=row['fixes'][1];struct.pack_into('<I',partial,f['offset'],f['before']);negatives+=int(rejected(partial))
   wrong=bytearray(b);f=row['fixes'][0];struct.pack_into('<I',wrong,f['offset'],0x0229684f);negatives+=int(rejected(wrong))
  cases.append(dict(key=[row['type'],row['group'],row['instance']],active_chunks=active,vertices=vertices,triangles=triangles,maximum_reconstruction_error=error,sha256=row['sha256']))
 assert negatives==3
 p=B/'modules/core/lifecycle/Bootstrap.cs';assert p.read_text(encoding='utf8')==(O/'baseline/src/Bootstrap.cs').read_text(encoding='utf8').replace('0.30.10','0.30.11')
 report=dict(status='PASS',native_shadows=80,corrected_shadow_lods=490,corrected_active_buffers=980,exact_factory_reproductions=490,negative_controls=3,cases=cases,inputs={str(p):sha(p)for p in [B/'tools/ShadowResourceTool0311.cs',B/'tools/prepare_shadow_streams_0311.py',B/'tools/build_shadow_streams_0311.py',B/'tools/verify_shadow_streams_0311.py',O/'assets_manifest.json',O/'research/stream_contract.json']},native_game_render_verified=False)
 (O/'verification.json').write_text(json.dumps(report,indent=2),encoding='utf8');print(json.dumps({k:v for k,v in report.items()if k not in['cases','inputs']}))
if __name__=='__main__':main()
