"""Add the original wooden spoon (utensilWoodenSpoon, right-hand prop of the
TS2 makeLemonade animation) to the 0.37.0 asset extraction (read-only on TS2).

STR# 0x85 of the lemonade stand does not list it: the original clip snaps it
by name (o2a-lemonadeStand-makeLemonade-rhPose). Its scenegraph lives in
Base/TSData/Res/Sims3D/Objects*.package (OBJD 7FEC7510 STR# 0x85
'utensilWoodenSpoon'); only object/texture packages are scanned and the
result is merged into research/assets/assets.json.
"""
from pathlib import Path
import sys,json,hashlib
sys.path.insert(0,str(Path(__file__).resolve().parent))
from ts2_reader import Package
from animation_catalog import sg_name
import research_massage_lemonade_assets_0370 as base
STEM='utensilwoodenspoon'
def main():
 a=base.O/'research/assets';rows=json.loads((a/'assets.json').read_text(encoding='utf8'));records={r['name'].lower():r for r in rows};texture_rows={};added=0
 for pack in['EP3','Base','EP9','EP6']:
  for sub in['3D','Sims3D']:
   d=base.GAME/pack/'TSData/Res'/sub
   if not d.exists():continue
   for path in sorted(d.glob('*.package')):
    if sub=='Sims3D'and not(path.name.startswith('Objects')or path.name=='Textures.package'):continue
    p=Package(path)
    for e in p.entries:
     if e[0]not in base.SCENE:continue
     raw=p.read(e);n=sg_name(raw)
     if not n:continue
     low=n.lower();row=dict(name=n,package=str(path),tgi=['%08X'%e[0],'%08X'%e[1],'%016X'%e[2]],size=len(raw),sha256=hashlib.sha256(raw).hexdigest())
     if e[0]in(0x1C4A276C,0xED534136):texture_rows.setdefault(low,(row,raw))
     if low.startswith(STEM)and low not in records:
      f=a/('%08X_%08X_%016X.bin'%e[:3]);f.write_bytes(raw);row['file']=str(f);records[low]=row;added+=1
 needed=set()
 for r in list(records.values()):
  if not r['name'].lower().startswith(STEM)or not r['name'].lower().endswith('_txmt'):continue
  raw=Path(r['file']).read_bytes()
  for key in(b'stdMatBaseTextureName',b'stdMatNormalMapTextureName',b'stdMatEnvCubeTextureName'):
   pos=raw.find(key)
   if pos>=0:pos+=len(key);n=raw[pos];val=raw[pos+1:pos+1+n].decode('ascii').split('!')[-1].lower();needed.add(val if val.endswith('_txtr')else val+'_txtr')
 for _ in range(3):
  for n in sorted(needed-set(records)):
   if n in texture_rows:row,raw=texture_rows[n];f=a/('%s_%s_%s.bin'%tuple(row['tgi']));f.write_bytes(raw);records[n]=dict(row,file=str(f));added+=1
  for r in list(records.values()):
   if r['name'].lower().endswith('_txtr')and r['name'].lower()in needed:needed.update(base.lifos(Path(r['file']).read_bytes()))
 missing=sorted(needed-set(records));spoon=sorted(n for n in records if n.startswith(STEM))
 assert any(n.endswith('_cres')for n in spoon)and any(n.endswith('_gmdc')for n in spoon),spoon
 base.dump(a/'assets.json',list(records.values()))
 contract=json.loads((base.O/'research/asset_contract.json').read_text(encoding='utf8'));contract['stems']=sorted(set(contract['stems'])|{STEM});contract['resources']=len(records);contract['missing_textures']=sorted(set(contract['missing_textures'])|set(missing));base.dump(base.O/'research/asset_contract.json',contract)
 print('spoon resources',spoon,'added',added,'missing textures',missing)
if __name__=='__main__':main()
