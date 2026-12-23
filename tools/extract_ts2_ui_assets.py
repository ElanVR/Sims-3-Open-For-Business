"""Local read-only extraction of owned TS2 artwork and layout geometry for TS3."""
from pathlib import Path
import re,json,io,hashlib,sys
from PIL import Image,ImageDraw
from ts2_reader import Package
BASE=Path(__file__).resolve().parents[1]
GAME=Path(r'D:\SteamLibrary\steamapps\common\The Sims 2 Legacy Collection')
OUT=BASE/'local_ts2_ui';OUT.mkdir(exist_ok=True)
ATTR=re.compile(r'(\w+)=("[^"]*"|\([^)]*\)|\{[^}]*\}|[^\s]+)',re.S)
TAGS=re.compile(r'<LEGACY\b((?:"[^"]*"|[^>])*)>|<CHILDREN>|</CHILDREN>',re.S)
def parse(data):
 text=data.decode('cp1252');roots=[];stack=[roots];last=None;serial=0
 for tag in TAGS.finditer(text):
  if tag[1] is not None:
   attrs={k:v.strip('"') for k,v in ATTR.findall(tag[1])}
   serial+=1;last={'attrs':attrs,'children':[],'serial':serial};stack[-1].append(last)
  elif tag[0]=='<CHILDREN>':
   if last is None:raise ValueError('Children without control')
   stack.append(last['children'])
  else:
   if len(stack)<2:raise ValueError('Unbalanced hierarchy')
   stack.pop()
 if len(stack)!=1:raise ValueError('Unclosed hierarchy')
 return roots
def walk(nodes,origin=(0,0)):
 for node in nodes:
  a=node['attrs'];r=tuple(map(float,a.get('area','(0,0,0,0)').strip('()').split(',')))
  node['absolute']=[r[0]+origin[0],r[1]+origin[1],r[2]+origin[0],r[3]+origin[1]]
  yield node
  yield from walk(node['children'],(r[0]+origin[0],r[1]+origin[1]))
def key(group,instance,frame=None):
 name=f'Elanvr.OpenForBusiness.TS2.{group:08x}.{instance:08x}'+(''if frame is None else f'.frame{frame}')
 h=0xcbf29ce484222325
 for byte in name.lower().encode():h=((h*0x100000001b3)^byte)&0xffffffffffffffff
 return f'{h:016x}'
def main():
 packages=[Package(GAME/x/'TSData/Res/UI/ui.package')for x in ('EP3','Base','EP9')]
 packages.append(Package(GAME/'EP3/TSData/Res/Objects/objects.package'))
 index={}
 for p in reversed(packages):
  for e in p.entries:index[(e[0],e[1],e[2])]=(p,e)
 screens={};references=set();summary=[]
 ids={'hud':0xabba8000,'perks':0xabba4020,'hire':0xabba4000,'price':0xabba3900,'loyalty_card':0xabba8005,'loyalty_panel':0xabba8006}
 for name,i in ids.items():
  p,e=index[(0,0xa99d8a11,i)];nodes=parse(p.read(e));screens[name]=nodes
  rows=[]
  for n in walk(nodes):
   a=n['attrs'];ref=a.get('image','');match=re.match(r'\{([0-9a-f]+),([0-9a-f]+)\}',ref,re.I)
   if match:references.add(tuple(int(x,16)for x in match.groups()))
   rows.append({k:a[k]for k in ('id','iid','area','caption','image','winflag_visible')if k in a})
  summary.append({'screen':name,'source':str(p.path),'instance':f'{i:08x}','controls':rows})
 # These 25 icons are instantiated dynamically from the business reward token,
 # not referenced literally in the UI layout. Badge art is also token-based.
 references.update((0x7ffd6d58,i)for i in range(2,27))
 references.update((g,i)for g in (0x7f00facb,0x7fad17e1,0x7fbf272f,0x7faa8142,0x7f1ca6f1,0x7f2eba31,0x7f75ee7f)for i in(1,2,3))
 references.update((0x499db772,i)for i in (0xabba5100,0xabba8190,0xabba7401))
 assets=[];missing=[]
 for group,i in sorted(references):
  source=index.get((0x856ddbac,group,i))
  if source is None:missing.append(f'{group:08x}:{i:08x}');continue
  p,e=source;b=p.read(e);im=Image.open(io.BytesIO(b)).convert('RGBA')
  # TS2 uses opaque magenta as a chroma key in addition to the alpha channel.
  pixels=list(im.getdata());im.putdata([(r,g,b,0 if (r,g,b)==(255,0,255)else a)for r,g,b,a in pixels])
  target=OUT/f'{group:08x}_{i:08x}.png';im.save(target)
  assets.append({'group':group,'instance':i,'file':target.name,'ts3_key':key(group,i),'size':list(im.size),'source':str(p.path),'source_sha256':hashlib.sha256(b).hexdigest()})
 (OUT/'screens.json').write_text(json.dumps(screens,indent=2),encoding='utf8')
 (OUT/'manifest.json').write_text(json.dumps({'screens':summary,'assets':assets,'missing':missing,'read_only_source':True},indent=2),encoding='utf8')
 # Small labelled atlas for visual inspection, preserving transparency on grey.
 thumb=Image.new('RGB',(1000,((len(assets)+5)//6)*105),(220,224,232));d=ImageDraw.Draw(thumb)
 for n,a in enumerate(assets):
  im=Image.open(OUT/a['file']);im.thumbnail((154,78));x=(n%6)*166;y=(n//6)*105
  thumb.paste(im,(x,y),im);d.text((x,y+80),f"{a['instance']:08x} {a['size'][0]}x{a['size'][1]}",fill=(0,0,0))
 thumb.save(OUT/'atlas.png')
 print(json.dumps({'screens':len(screens),'assets':len(assets),'missing':missing}))
if __name__=='__main__':main()
