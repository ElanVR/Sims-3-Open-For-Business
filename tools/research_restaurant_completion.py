"""Selective original restaurant scene/prop inventory; never unpack whole archives."""
from pathlib import Path
import json,hashlib,sys
BASE=Path(__file__).resolve().parents[1];sys.path.insert(0,str(BASE/'tools'))
from ts2_reader import Package
from animation_catalog import sg_name
from ts2_anim import decode
GAME=Path('D:/SteamLibrary/steamapps/common/The Sims 2 Legacy Collection')
OUT=BASE/'research/restaurant_completion'
def main():
 OUT.mkdir(exist_ok=True);aout=OUT/'animations';aout.mkdir(exist_ok=True);assets=OUT/'assets';assets.mkdir(exist_ok=True)
 catalog=json.loads((BASE/'research/animations/ts2_catalog.json').read_text())
 wanted=['industrialStove','servingTray','restaurantMenu','NPCRestaurantHost-seat','soc-dropTray','soc-tip','glasswareBlueGlass-drinkDN','idle-server-cleanGlass']
 selected=[r for r in catalog if any(s.lower() in r['name'].lower() for s in wanted)]
 sources=[];package=None;last=None
 for r in sorted(selected,key=lambda r:r['package']):
  if r['package']!=last:last=r['package'];package=Package(last)
  tgi=tuple(int(v,16)for v in r['tgi']);raw=package.read(next(e for e in package.entries if e[:3]==tgi))
  if hashlib.sha256(raw).hexdigest()!=r['sha256']:raise ValueError('Animation changed '+r['name'])
  file=r['name'].removesuffix('_anim')+'_anim.bin';(aout/file).write_bytes(raw)
  anim=decode(raw);sources.append(dict(r,file=file,duration_ms=anim['duration_ms'],events=anim['events'],actors=[dict(name=t['name'],ik=t['ik'],channels=len(t['channels']))for t in anim['targets']]))
 (aout/'sources.json').write_text(json.dumps(sources,indent=2),encoding='utf8')
 print('Animations',len(sources),flush=True)
 for r in sources:
  if 'industrialStove' in r['name'] or 'servingTray' in r['name']:print(r['name'],r['duration_ms'],[a['name']for a in r['actors']],r['events'],flush=True)
 words=['restauranttray','spiceshaker','woodenspoon','glasswareblueglass'];rows=[];seen=set()
 for pack in ['EP3','EP2','Base']:
  root=GAME/pack/'TSData/Res'/('Sims3D'if pack=='Base'else'3D')
  for path in sorted(root.glob('Objects*.package')):
   package=Package(path);matches=0
   for e in package.entries:
    if e[0] not in (0xac4f8687,0xe519c933,0x1c4a276c,0x49596978,0xed534136):continue
    raw=package.read(e);name=sg_name(raw)
    if not name or not any(w in name.lower()for w in words) or name.lower() in seen:continue
    seen.add(name.lower());file=f'{e[0]:08X}_{e[1]:08X}_{e[2]:016X}.bin';(assets/file).write_bytes(raw);matches+=1
    rows.append(dict(name=name,file=file,package=str(path),tgi=list(e[:3]),sha256=hashlib.sha256(raw).hexdigest()))
   print(pack,path.name,matches,flush=True)
 (assets/'assets.json').write_text(json.dumps(rows,indent=2),encoding='utf8')
 print('\n'.join(r['name']for r in rows),flush=True)
if __name__=='__main__':main()

