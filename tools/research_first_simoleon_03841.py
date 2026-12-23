"""Extract the original TS2 «First Simoleon Award» scenegraph (read-only; never modifies TS2 packages).

TS2 object: EP3 objects.package, OBJD group 0x7F1CB141 «Award - First Simoleon» (GUID 0x908F7829),
STR# 0x85 models 'signFirstSimolean' (wall) and 'signFirstSimoleanStand' (unused by the award's OBJD).
Granted by global BHAV 0x7FD46CD0:0x04FE «Business - Award First Simolean Reward» at the first sale.
Models plus their texture closure (TXMT -> TXTR -> LIFO) are copied to
D:/TS3_Modding_Build/OFB/first_simoleon_0_38_41/research/assets with an assets.json index.
"""
from pathlib import Path
import sys,json,hashlib
sys.path.insert(0,str(Path(__file__).resolve().parent))
import research_massage_lemonade_assets_0370 as base
from ts2_reader import Package
from animation_catalog import sg_name
O=Path('D:/TS3_Modding_Build/OFB/first_simoleon_0_38_41')
STEMS=['signfirstsimolean']
def main():
 base.PACKS=['EP3','EP9','Base'];a=O/'research/assets';a.mkdir(parents=True,exist_ok=True)
 records={};texture_rows={}
 for path in base.packages():
  p=Package(path);hit=0
  for e in p.entries:
   if e[0] not in base.SCENE:continue
   raw=p.read(e);n=sg_name(raw)
   if not n:continue
   low=n.lower();row=dict(name=n,package=str(path),tgi=['%08X'%e[0],'%08X'%e[1],'%016X'%e[2]],size=len(raw),sha256=hashlib.sha256(raw).hexdigest())
   if e[0] in (0x1C4A276C,0xED534136):texture_rows.setdefault(low,(row,raw))
   if any(low.startswith(s) for s in STEMS) and low not in records:
    f=a/('%08X_%08X_%016X.bin'%e[:3]);f.write_bytes(raw);row['file']=str(f);records[low]=row;hit+=1
  if hit:print(path.parent.parent.parent.parent.name,path.name,hit,flush=True)
 needed=set()
 for r in list(records.values()):
  raw=Path(r['file']).read_bytes()
  if r['name'].lower().endswith('_txmt'):
   for key in (b'stdMatBaseTextureName',b'stdMatNormalMapTextureName',b'stdMatEnvCubeTextureName'):
    pos=raw.find(key)
    if pos>=0:
     pos+=len(key);n=raw[pos];val=raw[pos+1:pos+1+n].decode('ascii').split('!')[-1].lower();needed.add(val if val.endswith('_txtr') else val+'_txtr')
 for _ in range(3):
  for n in sorted(needed-set(records)):
   if n in texture_rows:
    row,raw=texture_rows[n];f=a/('%s_%s_%s.bin'%tuple(row['tgi']));f.write_bytes(raw);row=dict(row,file=str(f));records[n]=row
  for r in list(records.values()):
   if r['name'].lower().endswith('_txtr'):needed.update(base.lifos(Path(r['file']).read_bytes()))
 missing=sorted(needed-set(records));base.dump(a/'assets.json',list(records.values()))
 base.dump(O/'research/asset_contract.json',dict(stems=STEMS,resources=len(records),names=sorted(records),missing_textures=missing))
 print('assets',len(records),sorted(records),'missing',missing)
if __name__=='__main__':main()
