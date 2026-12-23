import sys,json,hashlib
from pathlib import Path
sys.path.insert(0,'tools');from ts2_reader import Package
from animation_catalog import sg_name
A=Path('research/shop_fixtures/assets');rows=json.loads((A/'assets.json').read_text(encoding='utf8'));names={r['name'].lower()for r in rows}
root=Path('D:/SteamLibrary/steamapps/common/The Sims 2 Legacy Collection/Base/TSData/Res/Sims3D');needed=set()
def save(p,e,n,raw):
 if n.lower()in names:return
 file=f'{e[0]:08X}_{e[1]:08X}_{e[2]:016X}.bin';(A/file).write_bytes(raw);rows.append(dict(name=n,file=file,package=str(p.path),tgi=list(e[:3]),sha256=hashlib.sha256(raw).hexdigest()));names.add(n.lower());print(n,flush=True)
for path in sorted(root.glob('Objects*.package')):
 p=Package(path)
 for e in p.entries:
  if e[0]!=0x49596978:continue
  raw=p.read(e);n=sg_name(raw)
  if n and n.lower().startswith(('counterclub','counterloft')):save(p,e,n,raw)
for r in rows:
 if r['name'].lower().startswith(('counterclub','counterloft'))and r['name'].endswith('_txmt'):
  raw=(A/r['file']).read_bytes();tag=b'stdMatBaseTextureName';at=raw.find(tag)
  if at>=0:
   at+=len(tag);n=raw[at+1:at+1+raw[at]].decode('ascii').split('!')[-1];needed.add(n.lower()+'_txtr')
for path in sorted(root.glob('*.package')):
 if not(needed-names):break
 if path.name.lower().startswith(('anim','sound')):continue
 p=Package(path)
 for e in p.entries:
  if e[0]not in [0x1c4a276c,0xed534136]:continue
  raw=p.read(e);n=sg_name(raw)
  if n and n.lower()in needed:save(p,e,n,raw)
(A/'assets.json').write_text(json.dumps(rows,indent=2),encoding='utf8');print('missing',needed-names)
