"""Selective read-only research of the owned EP3 badge controller and headline art."""
from pathlib import Path
import hashlib, io, json, re, struct, sys
from PIL import Image
sys.path.insert(0, str(Path(__file__).resolve().parents[1]))
from package_mod import fnv
from ts2_reader import Package, BHAV, BCON, disassemble, constants, name
from reconstruct_customer_rules import strings
B=Path(__file__).resolve().parents[1]
GAME=Path('D:/SteamLibrary/steamapps/common/The Sims 2 Legacy Collection')
R=B/'research/badges'; O=B/'local_ts3_badges'
KINDS=['Sales','Register','Stocking','Cosmotology','FlowerCrafting','ToyMaking','Robot']
GROUPS=[0x7f00facb,0x7fad17e1,0x7fbf272f,0x7faa8142,0x7f1ca6f1,0x7f2eba31,0x7f75ee7f]
SOCIAL_GROUPS=[0x7f862133,0x7fafbcc0,0x7ff1df47,0x7fc25194,0x7f582072,0x7f9d77cb,0x7f53eac7]
def sha(raw): return hashlib.sha256(raw).hexdigest()
def main():
 R.mkdir(exist_ok=True); O.mkdir(exist_ok=True)
 p=Package(GAME/'EP3/TSData/Res/Objects/objects.package'); rows=[]
 for e in p.entries:
  if e[0] not in (BHAV,BCON,0x53545223):continue
  raw=p.read(e); n=name(raw)
  if e[1]==0x7f8c9c15 or e[1]in SOCIAL_GROUPS or re.search('badge',n,re.I):
   row=dict(tgi=e[:3],name=n,sha256=sha(raw))
   if e[0]==BHAV:row.update(disassemble(raw))
   elif e[0]==BCON:row.update(constants(raw))
   else:row['strings']=strings(raw)
   rows.append(row)
 (R/'original_rules.json').write_text(json.dumps(rows,indent=2),encoding='utf8')
 if '--rules-only' in sys.argv:print('Original rules:',len(rows));return
 art={}; evidence=[]
 # Headline images are billboard textures, including the green +, not meshes.
 for path in sorted((GAME/'EP3/TSData/Res/3D').glob('*.package')):
  if path.name.startswith('Objects') or path.name.startswith('Sims') or path.name=='Textures.package':
   package=Package(path)
   for e in package.entries:
    if e[0] not in (0x1c4a276c,0xed534136):continue
    raw=package.read(e)
    names=[m[0].decode('ascii') for m in re.finditer(rb'[A-Za-z][A-Za-z0-9@_\-]{5,}',raw[:600])]
    targets=[n for n in names if 'billboardtextures-' in n.lower() and ('badge' in n.lower() or re.search('(?:gold|silver|bronze)(?:cosmotology|flowercrafting|register|restocking|robotcrafting|sales|toymaking)',n,re.I))]
    if not targets:continue
    filename=f'{e[0]:08x}_{e[1]:08x}_{e[2]:016x}.bin'
    (R/filename).write_bytes(raw)
    for n in targets:art[n.lower().lstrip('@>?A'.lower())]=raw
    evidence.append(dict(tgi=e[:3],file=filename,source=str(path),sha256=sha(raw),names=targets))
 (R/'headline_sources.json').write_text(json.dumps(evidence,indent=2),encoding='utf8')
 def original(n):
  hits=[r for r in evidence if any(x.lower().endswith(n.lower()) for x in r['names'])]
  if len(hits)!=1:raise ValueError('Original art ambiguous/missing '+n+' '+str(len(hits)))
  return (R/hits[0]['file']).read_bytes()
 import build_trade_objects as trade
 previous=trade.original; trade.original=lambda n:R/next(r['file']for r in evidence if any(x.lower().endswith(n.lower())for x in r['names']))
 resources=[]
 for r in evidence:
  if r['tgi'][0]!=0x1c4a276c:continue
  n=next(n for n in r['names']if n.lower().endswith('_txtr'))
  raw=trade.texture(n); im=Image.open(io.BytesIO(raw)).convert('RGBA')
  short=n.lower().split('billboardtextures-')[1].removesuffix('_txtr')
  file=short+'.png';im.save(O/file);key=fnv('Elanvr.OpenForBusiness.Badges.Head.'+short)
  resources.append(dict(type=0x2f7d0004,group=0,instance=key,file=file,sha256=sha((O/file).read_bytes()),original=r,size=list(im.size)))
 trade.original=previous
 for kind,group in zip(KINDS,GROUPS):
  for level in (1,2,3):
   file=B/f'local_ts2_ui/{group:08x}_{level:08x}.png'; target=O/(kind.lower()+str(level)+'.png');target.write_bytes(file.read_bytes())
   key=fnv(f'Elanvr.OpenForBusiness.TS2.{group:08x}.{level:08x}')
   resources.append(dict(type=0x2f7d0004,group=0,instance=key,file=target.name,sha256=sha(target.read_bytes()),original=dict(group=group,instance=level),size=list(Image.open(target).size)))
 (O/'manifest.json').write_text(json.dumps(dict(resources=resources,original_source='Owned EP3',native_game_executed=False),indent=2),encoding='utf8')
 print('Original resources:',len(rows),'headline textures:',len(evidence),'PNG assets:',len(resources))
if __name__=='__main__':main()
