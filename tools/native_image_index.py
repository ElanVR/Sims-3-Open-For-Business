"""Find and extract TS3 UI images (type 2f7d0004) by instance from the installed game packages.

Read-only helper for native UI work: builds an index of every 2f7d0004 resource in the game's
UI/Shared packages (cached on D:), then extracts requested instances as PNG for inspection.
Usage: python tools/native_image_index.py <out_dir> <instance_hex> [...]
"""
from pathlib import Path
import sys,json,io
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B/'tools'),str(B)]
from build_business_schedule_ui_0381 import dbpf
GAME=Path('D:/The Sims 3 Ultimate Collection/The Sims 3')
CACHE=Path('D:/TS3_Modding_Build/OFB/salon_native_study/image_index.json')
def packages():
 out=[GAME/'Game/Bin/UI/UI.package']
 for p in sorted((GAME/'GameData/Shared/Packages').glob('*Build*.package')):out.append(p)
 for p in sorted(Path('D:/The Sims 3 Ultimate Collection').glob('*/GameData/Shared/Packages/*Build*.package')):
  if p not in out:out.append(p)
 return out
def index():
 if CACHE.exists():return json.loads(CACHE.read_text())
 idx={};dead=set()
 for p in packages():
  try:es=dbpf.read_index(str(p))
  except Exception as ex:print('skip',p,ex);continue
  for e in es:
   if e[0]!=0x2f7d0004:continue
   # DeltaBuild patches delete resources with a tombstone entry (size 0xffffffff): the game no
   # longer has that image (e.g. CAS glasses icon ecbb0dd43cf5d60d), so it must not be offered.
   if e[5]==0xffffffff:dead.add('%016x'%e[2]);continue
   idx['%016x'%e[2]]=str(p)
 for k in dead:idx.pop(k,None)
 CACHE.parent.mkdir(parents=True,exist_ok=True);CACHE.write_text(json.dumps(idx));return idx
def extract(instance,out):
 from PIL import Image
 idx=index();p=idx.get(instance.lower())
 if p is None:return None
 e=next(e for e in dbpf.read_index(p)if e[0]==0x2f7d0004 and e[2]==int(instance,16))
 im=Image.open(io.BytesIO(dbpf.read_resource(p,e)));dest=Path(out)/('%s.png'%instance.lower());dest.parent.mkdir(parents=True,exist_ok=True);im.save(dest);return dest,im.size
if __name__=='__main__':
 out=sys.argv[1]
 for k in sys.argv[2:]:print(k,extract(k,out))
