"""0.36.3 D1: extract original TS2 prop models (CRES/GMDC/TXMT/TXTR/LIFO) by name.
Read-only on TS2 packages; appends rows to research/restaurant_parity_0363/assets/assets.json."""
from pathlib import Path
import sys,json,hashlib,glob,re
B=Path(__file__).resolve().parents[1];sys.path.insert(0,str(B/'tools'))
from ts2_reader import Package
ROOT='D:/SteamLibrary/steamapps/common/The Sims 2 Legacy Collection/'
O=B/'research/restaurant_parity_0363/assets'
TYPES={0xE519C933:'cres',0xAC4F8687:'gmdc',0x49596978:'txmt',0x1C4A276C:'txtr',0xED534136:'lifo'}
MODELS=['barTumbler','utensilFork','utensilSpoon','toastFlute','afAccessoryEngagementRing','uuAccessoryrRngBox']
def resname(raw):
 m=re.search(rb'cSGResource.{0,12}?([\x20-\x7e]{3,120})',raw[:300],re.S)
 if not m:return None
 s=re.match(r'[^A-Za-z0-9]*([A-Za-z0-9_\-\.]+)',m.group(1).decode());return s.group(1) if s else None
def main():
 O.mkdir(parents=True,exist_ok=True);rows=json.loads((O/'assets.json').read_text())if(O/'assets.json').exists()else[]
 have={r['name'].lower()for r in rows};pkgs=sorted(glob.glob(ROOT+'*/TSData/Res/Sims3D/*.package'))
 index={}
 for path in pkgs:
  p=Package(path)
  for e in p.entries:
   if e[0]not in TYPES:continue
   raw=p.read(e);n=resname(raw)
   if n:index.setdefault(n.lower(),(path,e,raw,n))
 wanted=set()
 for model in MODELS:
  for k in index:
   if k.startswith(model.lower()):wanted.add(k)
 # textures referenced by the selected materials
 for k in list(wanted):
  if k.endswith('_txmt'):
   txt=index[k][2]
   for m in re.finditer(rb'stdMat(?:BaseTexture|EnvCubeTexture|NormalMap)Name.{1,4}?([\w\-]+)',txt):
    t=m.group(1).decode().lower()
    for cand in index:
     if cand==t+'_txtr' or re.fullmatch(re.escape(t)+r'\d*_lifo',cand):wanted.add(cand)
 added=[]
 for k in sorted(wanted):
  if k in have:continue
  path,e,raw,n=index[k];file=f'{e[0]:08X}_{e[1]:08X}_{e[2]:016X}.bin';(O/file).write_bytes(raw)
  rows.append(dict(name=n,file=file,package=path,tgi=[e[0],e[1],e[2]],sha256=hashlib.sha256(raw).hexdigest()));added.append(n)
 (O/'assets.json').write_text(json.dumps(rows,indent=2));print('added',len(added));[print(' ',a)for a in added]
 for model in MODELS:print(model,'cres' if any(r['name'].lower()==model.lower()+'_cres'for r in rows)else 'MISSING CRES')
if __name__=='__main__':main()
