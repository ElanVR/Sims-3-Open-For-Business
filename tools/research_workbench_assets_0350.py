"""Extract original EP3 workstations, products, materials, and animation sources."""
from pathlib import Path
import hashlib,json,re,collections,sys
from ts2_reader import Package
from animation_catalog import sg_name
from research_workbenches_0350 import B,O,GAME,dump
def lifos(raw):
 import struct
 marker=b'\x0bcSGResource\0\0\0\0\x02\0\0\0';p=raw.index(marker)+len(marker);p+=1+raw[p];w,h,fmt,levels=struct.unpack_from('<4I',raw,p);p+=20;frames=struct.unpack_from('<I',raw,p)[0];p+=8;p+=1+raw[p];n=struct.unpack_from('<I',raw,p)[0];p+=4;result=[]
 for i in range(n):
  external=raw[p];p+=1
  if external:size=raw[p];p+=1;result.append(raw[p:p+size].decode('ascii').lower());p+=size
  else:size=struct.unpack_from('<I',raw,p)[0];p+=4+size
 return result

def texture_closure(records,a):
 # A texture discovered in the final material pass may itself reference
 # external full-size LIFOs. Recompute after the last TXTR was imported.
 needed={name for row in records.values()if row['name'].lower().endswith('_txtr')for name in lifos(Path(row['file']).read_bytes())};missing=needed-set(records)
 for folder in[GAME/'EP3/TSData/Res/3D',GAME/'Base/TSData/Res/Sims3D']:
  for path in sorted(folder.glob('*.package')):
   if not missing:break
   package=Package(path)
   for entry in package.entries:
    if entry[0]!=0xED534136:continue
    raw=package.read(entry);name=sg_name(raw)
    if not name or name.lower()not in missing:continue
    file=a/('%08X_%08X_%016X.bin'%entry[:3]);file.write_bytes(raw);records[name.lower()]=dict(name=name,file=str(file),package=str(path),tgi=list(entry[:3]),sha256=hashlib.sha256(raw).hexdigest());missing.remove(name.lower())
   print('LIFO closure:',path.name,'remaining',len(missing),flush=True)
 return missing
def main():
 a=O/'research/assets';a.mkdir(parents=True,exist_ok=True)
 logic=json.loads((O/'research/original/EP3_logic.json').read_text(encoding='utf8'))
 stems={s.lower()for r in logic['other']if r['tgi'].startswith('53545223')and r['instance']=='0085'for s in r['strings']if s}
 stems.update(['accessorytoolshammer','accessorytoolsscrewdriver','accessorytoolswrench','aubodylobot','amhairlobot','afhairlobot','tvaccessoryremote','accessorykitespool'])
 rows=json.loads((B/'research/commercial_objects/scene_names.json').read_text(encoding='utf8'))
 selected=[r for r in rows if any(r['name'].lower().startswith(s)for s in stems)]
 records={};packages={}
 def extract(row):
  path=row['package'];p=packages.get(path)
  if p is None:packages.clear();p=Package(path);packages[path]=p
  key=tuple(row['tgi']);e=next(e for e in p.entries if e[:3]==key);raw=p.read(e);n=sg_name(raw);assert n.lower()==row['name'].lower()
  file=a/('%08X_%08X_%016X.bin'%key);file.write_bytes(raw);records[n.lower()]=dict(name=n,file=str(file),package=path,tgi=list(key),sha256=hashlib.sha256(raw).hexdigest())
 for r in sorted(selected,key=lambda r:r['package']):extract(r)
 # The dormant Servo uses the playable Servo's body/hair materials, stored
 # among Sim resources rather than ObjectsXX. Hand tools share base assets.
 extras=['accessorytoolshammer','accessorytoolsscrewdriver','accessorytoolswrench','aubodylobot','amhairlobot','afhairlobot','tvaccessoryremote','accessorykitespool']
 for folder in [GAME/'EP3/TSData/Res/3D',GAME/'Base/TSData/Res/Sims3D']:
  for path in sorted(folder.glob('*.package')):
   if path.stem.startswith('Objects')and folder.parts[-1]=='3D':continue
   p=Package(path)
   for e in p.entries:
    if e[0]not in [0xAC4F8687,0xE519C933,0xFC6EB1F7,0x1C4A276C,0x49596978,0x1C0532FA,0xED534136]:continue
    raw=p.read(e);n=sg_name(raw)
    if n and any(n.lower().startswith(s)for s in extras):
     file=a/('%08X_%08X_%016X.bin'%e[:3]);file.write_bytes(raw);records[n.lower()]=dict(name=n,file=str(file),package=str(path),tgi=list(e[:3]),sha256=hashlib.sha256(raw).hexdigest())
 needed=set()
 for r in list(records.values()):
  if r['name'].lower().endswith('_txmt')and not any(s in r['name'].lower()for s in ['shadow','null']):
   raw=Path(r['file']).read_bytes();key=b'stdMatBaseTextureName';pos=raw.find(key)
   if pos>=0:
    pos+=len(key);n=raw[pos];v=raw[pos+1:pos+1+n].decode('ascii').split('!')[-1];needed.add((v if v.lower().endswith('_txtr')else v+'_txtr').lower())
  if r['name'].lower().endswith('_txtr'):
   needed.update(lifos(Path(r['file']).read_bytes()))
 missing=needed-set(records)
 for r in rows:
  if r['name'].lower()in missing:extract(r)
 for r in list(records.values()):
  if r['name'].lower().endswith('_txtr'):needed.update(lifos(Path(r['file']).read_bytes()))
 missing=needed-set(records)
 for r in rows:
  if r['name'].lower()in missing:extract(r)
 for folder in [GAME/'EP3/TSData/Res/3D',GAME/'Base/TSData/Res/Sims3D']:
  for path in sorted(folder.glob('*.package')):
   missing=needed-set(records)
   if not missing:break
   p=Package(path)
   for e in p.entries:
    if e[0]not in [0x1C4A276C,0xED534136]:continue
    raw=p.read(e);n=sg_name(raw)
    if n and n.lower()in missing:
     file=a/('%08X_%08X_%016X.bin'%e[:3]);file.write_bytes(raw);records[n.lower()]=dict(name=n,file=str(file),package=str(path),tgi=list(e[:3]),sha256=hashlib.sha256(raw).hexdigest())
 missing_lifos=texture_closure(records,a);dump(a/'assets.json',list(records.values()));dump(a/'contract.json',dict(stems=sorted(stems),resources=len(records),unresolved_textures=sorted((needed-set(records))|missing_lifos)))
 catalog=json.loads((B/'research/animations/ts2_catalog.json').read_text(encoding='utf8'));names={s.lower()+'_anim'for r in logic['other']if r['tgi'].startswith('53545223')and r['instance']in['0081','0082','0086']for s in r['strings']if s}
 clips=[r for r in catalog if r['name'].lower()in names or r['name'].lower()=='02a-toybench-build-medskill-loop_anim'];dump(a/'animation_sources.json',clips)
 sources=O/'research/animations';sources.mkdir(exist_ok=True)
 for r in sorted(clips,key=lambda r:r['package']):
  path=r['package'];p=packages.get(path)
  if p is None:packages.clear();p=Package(path);packages[path]=p
  key=tuple(int(x,16)for x in r['tgi']);e=next(e for e in p.entries if e[:3]==key);raw=p.read(e);assert hashlib.sha256(raw).hexdigest()==r['sha256'];(sources/(r['name']+'.bin')).write_bytes(raw)
 print('Assets',len(records),'missing textures',sorted(needed-set(records)),'animation sources',len(clips))
if __name__=='__main__':
 if '--texture-closure'in sys.argv:
  a=O/'research/assets';records={r['name'].lower():r for r in json.loads((a/'assets.json').read_text(encoding='utf8'))};missing=texture_closure(records,a);dump(a/'assets.json',list(records.values()));contract=json.loads((a/'contract.json').read_text(encoding='utf8'));contract.update(resources=len(records),unresolved_textures=sorted(missing));dump(a/'contract.json',contract);assert not missing,missing;print('Texture closure complete:',len(records),'source resources')
 else:main()
