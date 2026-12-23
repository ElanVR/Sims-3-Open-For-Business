"""Independent binary reader: references, native compression, silhouette and immutable chunks."""
from pathlib import Path
import sys,json,struct,hashlib,subprocess,math
B=Path(__file__).resolve().parents[1];O=Path('D:/TS3_Modding_Build/OFB/shadows_0_30_9')
CAST={'Phong','SolidPhong','FullBright'}
def sha(p):return hashlib.sha256(Path(p).read_bytes()).hexdigest()
def u32(b,p):return struct.unpack_from('<I',b,p)[0]
def read(b):
 version,public,_,external,count=struct.unpack_from('<5I',b);assert version==3
 keys=[struct.unpack_from('<QII',b,20+16*i)for i in range(count+external)];cs=[]
 for i in range(count):
  p,n=struct.unpack_from('<II',b,20+16*(count+external)+8*i);assert p+n<=len(b);cs.append(b[p:p+n])
 return dict(public=public,keys=keys[:count],refs=keys[count:],chunks=cs)
def block(r,k):
 assert k&0xfffffff;index=(k&0xfffffff)-1
 if k>>28==1:index+=r['public']
 else:assert k>>28==0
 return r['chunks'][index]
def meshes(c):
 assert c[:4]==b'MLOD';p=12;result=[]
 for _ in range(u32(c,8)):
  n=u32(c,p);result.append((p,c[p:p+4+n]));p+=4+n
 assert p==len(c);return result
def fields(c):
 assert c[:4]==b'MATD';p=c.index(b'MTNF');n=u32(c,p+12);out={}
 for i in range(n):
  key,typ,count,off=struct.unpack_from('<4I',c,p+16+16*i);out[key]=(typ,count,p+off)
 return out
def indices(ib):
 assert ib[:4]==b'IBUF'and u32(ib,4)==2;flags=u32(ib,8);fmt='i'if flags&2 else'h';sz=4 if flags&2 else 2
 raw=struct.unpack_from('<'+fmt*((len(ib)-16)//sz),ib,16);out=[];last=0
 for v in raw:last=v+last if flags&1 else v;out.append(last)
 return out
def verify_primary(before,after,audit,instance):
 x=read(before);y=read(after);assert x['public']==y['public']and x['keys']==y['keys'];assert y['refs'][:len(x['refs'])]==x['refs']and len(x['chunks'])==len(y['chunks'])
 count=0
 for old,new in zip(x['chunks'],y['chunks']):
  if old[:4]==b'MLOD':
   expected=bytearray(old);info=next(c['meshes']for c in audit['chunks']if c['tag']=='MLOD')
   for (p,m),data in zip(meshes(old),info):
    if data['vertices']and data['shader']in CAST:
     flags=u32(old,p+24);struct.pack_into('<I',expected,p+24,flags|0x1000);count+=1
   assert new==expected,'Visible geometry/material/state changed'
  elif old[:4]==b'MODL':
   n=u32(old,8);assert u32(new,8)==n+2 and len(new)==len(old)+40
   body=bytearray(new[:-40]);struct.pack_into('<I',body,8,n);assert body==old
   for j in range(2):
    ref,flags,id,mi,ma=struct.unpack_from('<IIIff',new,len(old)+j*20);assert id==0x10000+j and flags==0
    assert ref>>28==3 and y['refs'][(ref&0xfffffff)-1]==(instance,0x01d10f34,0x18010000+j)
   assert len(y['refs'])==len(x['refs'])+2
  else:assert old==new,'Immutable chunk changed '+str(old[:4])
 assert count>0
 return count
def verify_shadow(raw,geometry,key,native_shader):
 r=read(raw);assert r['keys'][0]==(key[2],key[0],key[1]);assert r['refs']==[]
 lod=next(c for c in r['chunks']if c[:4]==b'MLOD');_,m=meshes(lod)[0];assert len(meshes(lod))==1
 assert u32(m,24)>>8==0x50 and u32(m,12)==0 # Native ShadowCaster + Pickable, implicit SHORT4
 mat=block(r,u32(m,8));assert mat==native_shader,'Sun-shadow shader contract'
 count=u32(m,44);faces=u32(m,48);vb=block(r,u32(m,16));ib=block(r,u32(m,20));jointcount=u32(m,80);so=block(r,u32(m,84+jointcount*4));ps=fields(so)
 scale=struct.unpack_from('<4f',so,ps[0x487648e5][2]);offset=struct.unpack_from('<4f',so,ps[0x790ebf2c][2]);assert all(math.isfinite(s)and s>0 for s in scale[:3])
 assert all(math.isfinite(v)for v in offset)
 start=16+u32(m,28);assert start+8*count<=len(vb)
 decoded=[]
 for i in range(count):
  v=struct.unpack_from('<4h',vb,start+i*8);assert v[3]==0;decoded.append([v[j]*scale[j]+offset[j]for j in range(3)])
 expected=[];ix=[]
 for mesh in geometry['meshes']:
  if mesh['shader']not in CAST:continue
  begin=len(expected);expected.extend(mesh['positions']);ix.extend(i+begin for i in mesh['indices'])
 assert len(expected)==count and len(ix)==3*faces
 got=indices(ib)[u32(m,36):u32(m,36)+3*faces];assert got==ix,'Shadow topology mismatch'
 assert all(0<=i<count for i in got)
 error=max(abs(a[j]-b[j])for a,b in zip(decoded,expected)for j in range(3));assert error<=max(scale[:3])*.55+2e-6,(error,scale)
 # Reprojecting from multiple sun directions must keep the same outline to quantization tolerance.
 for dx,dz in [(1,0),(-1,1),(.35,-.7)]:
  assert max(abs((a[0]-a[1]*dx)-(b[0]-b[1]*dx))+abs((a[2]-a[1]*dz)-(b[2]-b[1]*dz))for a,b in zip(decoded,expected))<max(scale[:3])*4+1e-5
 sw=block(r,u32(vb,12));assert u32(sw,0)==1 and u32(sw,4)==8 and u32(sw,8)==count
 return count,faces,error
def main():
 m=json.loads((O/'assets_manifest.json').read_text(encoding='utf8'));assert len(m['coverage'])==490 and len(m['excluded'])==6
 audits={r['file']:r for r in map(json.loads,(O/'research/current_models.jsonl').read_text(encoding='utf8').splitlines())}
 gs={r['file']:r for r in map(json.loads,(O/'research/source_geometry.jsonl').read_text(encoding='utf8').splitlines())}
 patches={(r['type'],r['group'],r['instance']):r for r in m['resources']}
 native=read(Path(m['native_template']['path']).read_bytes());nl=next(c for c in native['chunks']if c[:4]==b'MLOD');native_shader=block(native,u32(meshes(nl)[0][1],8))
 checks=[];vertices=faces=0;negative=0
 for row in m['coverage']:
  p=B/row['source'];assert sha(p)==row['source_sha256'];k=tuple(row['key']);after=O/patches[k]['file'];assert sha(after)==patches[k]['sha256']
  groups=verify_primary(p.read_bytes(),after.read_bytes(),audits[str(p)],k[2]);s=O/row['shadow'];assert sha(s)==patches[tuple(row['shadow_key'])]['sha256']
  n,f,e=verify_shadow(s.read_bytes(),gs[str(p)],row['shadow_key'],native_shader);vertices+=n;faces+=f
  checks.append(dict(key=row['key'],caster_groups=groups,vertices=n,triangles=f,maximum_error=e))
  if not negative:
   try:verify_primary(p.read_bytes(),p.read_bytes(),audits[str(p)],k[2])
   except AssertionError:negative+=1
   bad=bytearray(s.read_bytes());rc=read(bad);chunk=next(c for c in rc['chunks']if c[:4]==b'MLOD');mm=meshes(chunk)[0][1];ref=u32(mm,84+4*u32(mm,80));so=block(rc,ref);off=fields(so)[0x790ebf2c][2];ci=(ref&0xfffffff)-1+(rc['public']if ref>>28==1 else 0);table=20+16*(len(rc['keys'])+len(rc['refs']));at=u32(bad,table+8*ci)+off;struct.pack_into('<f',bad,at,999)
   try:verify_shadow(bytes(bad),gs[str(p)],row['shadow_key'],native_shader)
   except AssertionError:negative+=1
 assert negative==2
 allpaths=O/'research/patched_paths.txt';allpaths.write_text('\n'.join(str(O/r['file'])for r in m['resources']),encoding='utf8')
 with (O/'research/patched_readback.jsonl').open('w',encoding='utf8')as f:subprocess.run([str(B/'build/object_tools/ShadowResourceTool0309.exe'),'batch',str(allpaths)],stdout=f,check=True)
 report=dict(status='PASS',physical_models=245,resources=len(checks),vertices=vertices,triangles=faces,negative_controls=negative,cases=checks,inputs={str(p):sha(p)for p in [B/'tools/ShadowResourceTool0309.cs',B/'tools/build_shadows_0309.py',B/'tools/verify_shadows_0309.py',O/'assets_manifest.json',O/'research/source_geometry.jsonl']},native_game_tested=False)
 (O/'verification.json').write_text(json.dumps(report,indent=2),encoding='utf8');print(json.dumps({k:v for k,v in report.items()if k not in ['cases','inputs']}))
if __name__=='__main__':main()
