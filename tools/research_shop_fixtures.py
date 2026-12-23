"""Read-only original catalog, meshes, material dependencies and object logic."""
from pathlib import Path
import json,hashlib,sys,struct,re
from ts2_reader import Package,name,BHAV,BCON,disassemble,constants
from reconstruct_customer_rules import strings
from animation_catalog import sg_name
B=Path(__file__).resolve().parents[1];R=B/'research/shop_fixtures';A=R/'assets'
GAME=Path('D:/SteamLibrary/steamapps/common/The Sims 2 Legacy Collection')
PREFIX=['displayCase','displayShelf','displaySlots','displayPedestal','templateDisplay','foodDisplay','counterCommercialClub','counterCommercialLoft','prototypeDisplay']
GROUPS={0x7FA981B1,0x7FE40CF2,0x7F30FBAC,0x7F83B6BD,0x7F9F2556,0x7F756FE4,0x7F5D8723,0x7FAD69DD,0x7FBD5574,0x7F8D672A,0x7FC927F1,0x7F2614E5,0x7FFC2E47,0x7FCC98D9,0x7FE6AFD5,0x7F95EEB0,0x7FC873CA,0x7FC57232,0x7FA1593E,0x7F1CBCF8,0x7F6399C8,0x7FD2DC4E,0x7FDC2970,0x7FE10572,0x7F4A60B2,0x7F3C9675}
SCENE={0xAC4F8687,0xE519C933,0x1C4A276C,0x49596978,0x1C0532FA,0xED534136,0xFB00791E}
def sha(raw):return hashlib.sha256(raw).hexdigest()
def main():
 A.mkdir(parents=True,exist_ok=True);records={};index=json.loads((B/'research/commercial_objects/scene_names.json').read_text(encoding='utf8'));wanted=set()
 for row in index:
  if row['name'].lower().startswith(tuple(s.lower()for s in PREFIX)):wanted.add((row['package'],tuple(row['tgi'])))
 # Base contains the stocked grocery fixtures inherited by OFB's empty models.
 for path in sorted((GAME/'Base/TSData/Res/Sims3D').glob('Objects*.package')):
  p=Package(path)
  for e in p.entries:
   if e[0]not in SCENE:continue
   n=sg_name(p.read(e))
   if n and n.lower().startswith(tuple(s.lower()for s in PREFIX)):
    index.append(dict(name=n,package=str(path),tgi=list(e[:3])));wanted.add((str(path),e[:3]))
 def save(p,e,n):
  raw=p.read(e);file=f'{e[0]:08X}_{e[1]:08X}_{e[2]:016X}.bin';(A/file).write_bytes(raw);row=dict(name=n,file=file,package=str(p.path),tgi=list(e[:3]),sha256=sha(raw));records[n.lower()]=row;return row
 for path in sorted({path for path,key in wanted}):
  p=Package(path);keys={key for path2,key in wanted if path2==path}
  for e in p.entries:
   if e[:3]in keys:save(p,e,sg_name(p.read(e)))
 # Resolve original material base textures, including generic shadows/glass.
 needed=set()
 for r in records.values():
  if r['name'].lower().endswith('_txmt'):
   raw=(A/r['file']).read_bytes();key=b'stdMatBaseTextureName';pos=raw.find(key)
   if pos>=0:
    pos+=len(key);n=raw[pos];v=raw[pos+1:pos+1+n].decode('ascii');v=v.split('!')[-1];needed.add((v if v.lower().endswith('_txtr')else v+'_txtr').lower())
 for pack,folder in [('EP3','3D'),('Base','Sims3D')]:
  for path in sorted((GAME/pack/'TSData/Res'/folder).glob('*.package')):
   missing=needed-set(records)
   if not missing:break
   if path.name.lower().startswith(('anim','sound')):continue
   p=Package(path)
   for e in p.entries:
    if e[0]not in (0x1C4A276C,0xED534136):continue
    n=sg_name(p.read(e))
    if n and n.lower()in missing:save(p,e,n)
 print('Original scene resources',len(records),'unresolved textures',sorted(needed-set(records)),flush=True)
 (A/'assets.json').write_text(json.dumps(list(records.values()),indent=2),encoding='utf8');(R/'scene_index.json').write_text(json.dumps(index,indent=2),encoding='utf8')
 for pack in ['EP3','EP9']:
  p=Package(GAME/pack/'TSData/Res/Objects/objects.package');objects=[];logic=[];tables=[]
  for e in p.entries:
   if e[1]not in GROUPS:continue
   raw=p.read(e);meta=dict(name=name(raw),tgi=list(e[:3]),sha256=sha(raw),file=f'{pack}_{e[0]:08X}_{e[1]:08X}_{e[2]:016X}.bin')
   if e[0]in (BHAV,BCON,0x4F424A44,0x534C4F54,0x53545223,0x43545353,0x474C4F42):
    (R/meta['file']).write_bytes(raw)
    if e[0]==0x4F424A44:objects.append(dict(meta,price=struct.unpack_from('<H',raw,100)[0]))
    elif e[0]in (BHAV,BCON):logic.append(dict(meta,decoded=disassemble(raw)if e[0]==BHAV else constants(raw)))
    elif e[0]in (0x53545223,0x43545353):tables.append(dict(meta,strings=strings(raw)))
  (R/(pack+'_logic.json')).write_text(json.dumps(dict(package=str(p.path),objects=objects,logic=logic,tables=tables),indent=2),encoding='utf8');print(pack,len(objects),'objects',len(logic),'behaviors',flush=True)
if __name__=='__main__':main()
