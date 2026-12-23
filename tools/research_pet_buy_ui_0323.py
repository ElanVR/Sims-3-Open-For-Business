"""Read-only extraction of the exact TS2 FEEDBAA5 purchase editor."""
from pathlib import Path
import sys,re,json,hashlib,io
from PIL import Image,ImageDraw
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B),str(B/'tools')]
from ts2_reader import Package
from extract_ts2_ui_assets import parse,walk
G=Path('D:/SteamLibrary/steamapps/common/The Sims 2 Legacy Collection')
O=Path('D:/TS3_Modding_Build/OFB/pet_buy_ui_0_32_3');R=O/'research';A=R/'art'
def sha(data):return hashlib.sha256(data).hexdigest()
def main():
 A.mkdir(parents=True,exist_ok=True);packages=[Package(G/ep/'TSData/Res/UI/ui.package')for ep in ['Base','EP4','EP9']];index={}
 for p in packages:
  for e in p.entries:index[e[:3]]=(p,e)
 p,e=index[0,0xa99d8a11,0xfeedbaa5];raw=p.read(e);(R/'FEEDBAA5_original.txt').write_bytes(raw);nodes=parse(raw);controls=[];refs=set()
 for n in walk(nodes):
  a=n['attrs'];controls.append(dict(attrs=a,absolute=n['absolute'],normalized=[v-(8 if k%2==0 else 15)for k,v in enumerate(n['absolute'])],children=len(n['children'])))
  for name in ['image','edgeimage']:
   m=re.fullmatch(r'\{([0-9a-fA-F]+),([0-9a-fA-F]+)\}',a.get(name,''))
   if m:refs.add(tuple(int(x,16)for x in m.groups()))
 # Dynamic editor tiles and increment/decrement art referenced by templates.
 for group,instance in [(0xa99d8a11,0xfeed0e55),(0xa99d8a11,0xfeedcacf)]:
  pair=index.get((0,group,instance))
  if pair:
   pp,ee=pair;rr=pp.read(ee);(R/('%08X_original.txt'%instance)).write_bytes(rr)
   for n in walk(parse(rr)):
    m=re.fullmatch(r'\{([0-9a-fA-F]+),([0-9a-fA-F]+)\}',n['attrs'].get('image',''))
    if m:refs.add(tuple(int(x,16)for x in m.groups()))
 arts=[]
 for g,i in sorted(refs):
  if(0x856ddbac,g,i)not in index:continue
  pp,ee=index[0x856ddbac,g,i];rr=pp.read(ee);im=Image.open(io.BytesIO(rr)).convert('RGBA');im.putdata([(r,g,b,0 if(r,g,b)==(255,0,255)else a)for r,g,b,a in im.getdata()]);dest=A/('%08X_%08X.png'%(g,i));im.save(dest);arts.append(dict(group=g,instance=i,file=dest.name,size=list(im.size),source=str(pp.path),source_sha256=sha(rr),sha256=sha(dest.read_bytes())))
 m=dict(layout='00000000:A99D8A11:FEEDBAA5',source=str(p.path),source_sha256=sha(raw),dimensions=[774,548],controls=controls,original_art=arts)
 (R/'original_purchase.json').write_text(json.dumps(m,indent=2),encoding='utf8')
 atlas=Image.new('RGB',(1100,((len(arts)+4)//5)*140),(180,190,206));d=ImageDraw.Draw(atlas)
 for k,a in enumerate(arts):
  im=Image.open(A/a['file']);im.thumbnail((210,110));x=k%5*220;y=k//5*140;atlas.paste(im,(x,y),im);d.text((x,y+112),'%08X %s'%(a['instance'],a['size']),fill=(0,0,0))
 atlas.save(R/'original_art_atlas.png');print('Extracted FEEDBAA5:',len(controls),'controls,',len(arts),'original bitmaps.')
if __name__=='__main__':main()
