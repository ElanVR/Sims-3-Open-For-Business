from pathlib import Path
import json,re,sys
from ts2_reader import Package
B=Path(__file__).resolve().parents[1];out=B/'research/customer_audit/bag_assets';out.mkdir(exist_ok=True)
root=Path('D:/SteamLibrary/steamapps/common/The Sims 2 Legacy Collection/EP3/TSData/Res/3D')
rows=[]
for file in root.glob('Objects*.package'):
 p=Package(file)
 for e in p.entries:
  if e[0]not in(0xAC4F8687,0xE519C933,0x1C4A276C,0x49596978,0x1C0532FA,0xED534136):continue
  d=p.read(e)
  if not any(s in d.lower()for s in [b'shoppingbag',b'bagshopping',b'bagpile']):continue
  key=f'{e[0]:08X}_{e[1]:08X}_{e[2]:016X}';(out/(key+'.bin')).write_bytes(d)
  strings=[s.decode('ascii')for s in re.findall(rb'[ -~]{8,}',d)if any(w in s.lower()for w in[b'bag',b'txtr',b'gmdc'])]
  rows.append(dict(key=key,file=str(file),strings=strings[:15],size=len(d)))
(out/'index.json').write_text(json.dumps(rows,indent=2));print(json.dumps(rows,indent=2))
