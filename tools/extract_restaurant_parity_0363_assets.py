"""0.36.3: extract the original TS2 utensilLargePot model/materials into a NEW folder.
Read-only on TS2 packages. The chrome reflection cube is reused from the
accepted restaurant_completion extraction (same original resource)."""
from pathlib import Path
import json,hashlib,sys
B=Path(__file__).resolve().parents[1];sys.path.insert(0,str(B/'tools'))
from ts2_reader import Package
R='D:/SteamLibrary/steamapps/common/The Sims 2 Legacy Collection/Base/TSData/Res/Sims3D/'
O=B/'research/restaurant_parity_0363/assets'
ITEMS=[('Objects05.package',0xE519C933,0x6da0423dff317549,'utensilLargePot_cres'),
 ('Objects03.package',0xAC4F8687,0xbed31171ff3ee148,'utensilLargePot_root_rot_gmdc'),
 ('Objects02.package',0x49596978,0x4ae5482effd065cf,'utensillargepot_null_txmt'),
 ('Objects02.package',0x49596978,0x303b1e68ff640998,'utensillargepot_pan_txmt'),
 ('Objects02.package',0x49596978,0xb130a592ff53899f,'utensillargepot_shadow_alpha_txmt'),
 ('Objects02.package',0x49596978,0x6d7441b5ff52bdd4,'utensillargepot_chrome_txmt')]
def main():
 O.mkdir(parents=True,exist_ok=True);rows=[];packs={}
 for pkg,typ,inst,name in ITEMS:
  p=packs.setdefault(pkg,Package(R+pkg));e=next(e for e in p.entries if e[0]==typ and e[2]==inst);raw=p.read(e)
  if name.encode().lower() not in raw[:400].lower():raise ValueError('Unexpected resource name '+name)
  file=f'{typ:08X}_{e[1]:08X}_{inst:016X}.bin';(O/file).write_bytes(raw)
  rows.append(dict(name=name,file=file,package=R+pkg,tgi=[typ,e[1],inst],sha256=hashlib.sha256(raw).hexdigest()))
 (O/'assets.json').write_text(json.dumps(rows,indent=2));print('0.36.3 original assets:',len(rows))
if __name__=='__main__':main()
