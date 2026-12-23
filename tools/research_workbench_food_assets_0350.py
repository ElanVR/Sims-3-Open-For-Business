"""Extract original delivery containers without changing the workstation stage."""
import hashlib,json
from pathlib import Path
from research_workbenches_0350 import O,GAME,dump
from ts2_reader import Package
from animation_catalog import sg_name
from research_workbench_assets_0350 import lifos

STEMS=['foodpizzabox','foodtraytakeout','foodeattakeout']
TYPES=[0xac4f8687,0xe519c933,0xfc6eb1f7,0x1c4a276c,0x49596978,0x1c0532fa,0xed534136]

def main():
 out=O/'research/food_assets';out.mkdir(exist_ok=True);catalog=out/'catalog.json'
 if catalog.exists():rows=json.loads(catalog.read_text(encoding='utf8'))
 else:
  rows=[]
  for ep,relative in [('Base','Sims3D'),('EP1','3D')]:
   for path in sorted((GAME/ep/'TSData/Res'/relative).glob('*.package')):
    if not(path.stem.startswith('Objects')or path.stem=='Textures'):continue
    p=Package(path)
    for e in p.entries:
     if e[0]not in TYPES:continue
     raw=p.read(e);n=sg_name(raw)
     if n:rows.append(dict(name=n,package=str(path),tgi=list(e[:3])))
    print('Indexed food sources:',ep,path.name,flush=True)
  dump(catalog,rows)
 by={r['name'].lower():r for r in rows};records={};current=None;package=None
 def extract(n):
  nonlocal current,package
  if n in records:return
  r=by[n]
  if current!=r['package']:package=Package(r['package']);current=r['package']
  e=next(e for e in package.entries if e[:3]==tuple(r['tgi']));raw=package.read(e)
  file=out/('%08X_%08X_%016X.bin'%e[:3]);file.write_bytes(raw)
  records[n]=dict(r,file=str(file),sha256=hashlib.sha256(raw).hexdigest())
 for r in sorted(rows,key=lambda r:r['package']):
  if any(r['name'].lower().startswith(stem)for stem in STEMS):extract(r['name'].lower())
 needed=set()
 for row in list(records.values()):
  if row['name'].lower().endswith('_txmt'):
   raw=Path(row['file']).read_bytes();key=b'stdMatBaseTextureName';pos=raw.find(key)
   if pos>=0:
    pos+=len(key);value=raw[pos+1:pos+1+raw[pos]].decode('ascii').split('!')[-1]
    needed.add((value if value.lower().endswith('_txtr')else value+'_txtr').lower())
 for n in sorted(needed):extract(n)
 for row in list(records.values()):
  if row['name'].lower().endswith('_txtr'):needed.update(lifos(Path(row['file']).read_bytes()))
 for n in sorted(needed):extract(n)
 for stem in STEMS:assert stem+'_cres'in records,stem
 dump(out/'assets.json',list(records.values()));dump(out/'contract.json',dict(stems=STEMS,resources=len(records),unresolved_textures=sorted(needed-set(records)),native_game_executed=False))
 print('Original delivery containers:',len(records),'resources')

if __name__=='__main__':main()
