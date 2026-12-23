"""Add native sun-shadow LODs without re-exporting any accepted visible assets."""
from pathlib import Path
import sys,json,struct,hashlib,subprocess,collections
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B),str(B/'tools')]
from prepare_shadows_0309 import O,sha
CAST={'Phong','SolidPhong','FullBright'}
def unpack(raw):
 h=list(struct.unpack_from('<5I',raw));assert h[0]==3
 n=h[4];e=h[3];tgis=[raw[20+16*i:36+16*i]for i in range(n)];refs=[raw[20+16*(n+i):36+16*(n+i)]for i in range(e)]
 chunks=[]
 for i in range(n):
  p,z=struct.unpack_from('<II',raw,20+16*(n+e)+8*i);assert p+z<=len(raw);chunks.append(raw[p:p+z])
 return h,tgis,refs,chunks
def pack(h,tgis,refs,chunks):
 h=h.copy();h[3]=len(refs);h[4]=len(chunks);out=bytearray(struct.pack('<5I',*h)+b''.join(tgis+refs)+bytes(8*len(chunks)));table=len(out)-8*len(chunks)
 for i,c in enumerate(chunks):
  out+=bytes((-len(out))%4);struct.pack_into('<II',out,table+8*i,len(out),len(c));out+=c
 return bytes(out)
def patch_primary(raw,audit,instance):
 h,tgis,refs,cs=unpack(raw);changes=0;models=0;oldrefs=len(refs)
 for i,c in enumerate(cs):
  if c[:4]==b'MLOD':
   meshinfo=next(x['meshes']for x in audit['chunks']if x['tag']=='MLOD');data=bytearray(c);pos=12;assert struct.unpack_from('<I',c,8)[0]==len(meshinfo)
   for m in meshinfo:
    size=struct.unpack_from('<I',c,pos)[0]
    if m['vertices']and m['shader']in CAST:
     at=pos+24;flags=struct.unpack_from('<I',c,at)[0];assert flags>>8==m['flags'];assert not flags&0x800
     struct.pack_into('<I',data,at,flags|0x1000);changes+=1
    pos+=4+size
   assert pos==len(c);cs[i]=bytes(data)
  elif c[:4]==b'MODL':
   models+=1;n=struct.unpack_from('<I',c,8)[0];start=len(c)-20*n;assert start>=36
   entries=[struct.unpack_from('<IIIff',c,start+20*j)for j in range(n)];assert [e[2]for e in entries]==[0,1]
   data=bytearray(c);struct.pack_into('<I',data,8,n+2)
   for j,e in enumerate(entries):
    refs.append(struct.pack('<QII',instance,0x01d10f34,0x18010000+j));data+=struct.pack('<IIIff',0x30000000+len(refs),0,0x10000+j,e[3],e[4])
   cs[i]=bytes(data)
 assert changes>0
 return pack(h,tgis,refs,cs),dict(caster_groups=changes,shadow_lods_added=2*models,old_external_refs=oldrefs)
def main():
 lock=json.loads((O/'baseline/current_resource_lock.json').read_text(encoding='utf8'));rows=[r for r in lock['resources']if r['type']in [0x01661233,0x01d10f34]]
 audits={r['file']:r for r in map(json.loads,(O/'research/current_models.jsonl').read_text(encoding='utf8').splitlines())}
 template=B/'research/retail_0_6/native/01D10F34_18010000_0000000018D0EFEE.bin'
 commands=[];patches=[];excluded=[];coverage=[]
 for r in rows:
  p=B/r['path'];a=audits[str(p)];casters=[m for c in a['chunks']for m in c['meshes']or[]if m['vertices']and m['shader']in CAST]
  if not casters:excluded.append(dict(key=[r['type'],r['group'],r['instance']],path=r['path'],reason='No opaque physical surface (indicator or transparent-only prop)'));continue
  name='%08X_%08X_%016X.rcol'%(r['type'],r['group'],r['instance']);out=O/'assets'/name
  raw,stats=patch_primary(p.read_bytes(),a,r['instance']);out.write_bytes(raw)
  patches.append(dict(type=r['type'],group=r['group'],instance=r['instance'],file=str(out.relative_to(O)),sha256=sha(out),size=len(raw),previous_sha256=r['sha256']))
  group=0x18010000 if r['type']==0x01d10f34 else 0x18010001
  dest=O/'assets'/('%08X_%08X_%016X.rcol'%(0x01d10f34,group,r['instance']))
  commands.append('|'.join([str(p),str(template),str(dest),f'{r["instance"]:016X}',f'{group:08X}']))
  coverage.append(dict(source=r['path'],key=[r['type'],r['group'],r['instance']],shadow_key=[0x01d10f34,group,r['instance']],shadow=str(dest.relative_to(O)),casters=len(casters),source_sha256=sha(p),**stats))
 batch=O/'research/shadow_commands.txt';batch.write_text('\n'.join(commands),encoding='utf8')
 subprocess.run([str(B/'build/object_tools/ShadowResourceTool0309.exe'),'shadow-batch',str(batch)],check=True)
 oldkeys={(r['type'],r['group'],r['instance'])for r in lock['resources']}
 for row in coverage:
  k=row['shadow_key'];assert tuple(k)not in oldkeys;p=O/row['shadow'];patches.append(dict(type=k[0],group=k[1],instance=k[2],file=row['shadow'],sha256=sha(p),size=p.stat().st_size,previous_sha256=None))
 m=dict(version='0.30.9',baseline_sha256=lock['package_sha256'],resources=patches,coverage=coverage,excluded=excluded,native_template=dict(path=str(template),sha256=sha(template)),render_verified=False)
 (O/'assets_manifest.json').write_text(json.dumps(m,indent=2),encoding='utf8')
 geometry=O/'research/source_geometry.jsonl'
 with geometry.open('w',encoding='utf8')as f:subprocess.run([str(B/'build/object_tools/ShadowResourceTool0309.exe'),'geometry-batch',str(O/'research/current_paths.txt')],stdout=f,check=True)
 print(json.dumps(dict(patched_visible_resources=len(coverage),added_shadow_resources=len(coverage),physical_models=len(coverage)//2,excluded=len(excluded))))
if __name__=='__main__':main()
