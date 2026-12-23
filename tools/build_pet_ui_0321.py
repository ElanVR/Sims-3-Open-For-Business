"""Port TS2 FEEDA015 breed picker geometry/art, plus correct buy modal order."""
from pathlib import Path
import sys,json,hashlib,copy,io,xml.etree.ElementTree as E
from PIL import Image
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B),str(B/'tools')]
from ts2_reader import Package
from package_mod import fnv
import build_business_layouts as ui
O=Path('D:/TS3_Modding_Build/OFB/pet_fixes_0_32_1');A=O/'ui';A.mkdir(parents=True,exist_ok=True)
ROOT=0xd0fcb800;NAME='Elanvr.OpenForBusiness.PetShop.Breed'
def sha(p):return hashlib.sha256(Path(p).read_bytes()).hexdigest()
def main():
 packages=[Package(Path('D:/SteamLibrary/steamapps/common/The Sims 2 Legacy Collection')/ep/'TSData/Res/UI/ui.package')for ep in ['EP9','EP4','Base']]
 index={}
 for p in reversed(packages):
  for e in p.entries:index[e[:3]]=(p,e)
 resources=[];artworks={};keys={}
 def art(i,frame=None):
  if (i,frame)in keys:return keys[i,frame]
  p,e=index[0x856ddbac,0x499db772,i];raw=p.read(e);im=Image.open(io.BytesIO(raw)).convert('RGBA');im.putdata([(r,g,b,0 if(r,g,b)==(255,0,255)else a)for r,g,b,a in im.getdata()])
  artworks[str(i)]=dict(package=str(p.path),tgi=list(e[:3]),sha256=hashlib.sha256(raw).hexdigest(),size=list(im.size))
  if frame is not None:
   assert im.width%4==0,(i,im.size);w=im.width//4;im=im.crop((frame*w,0,(frame+1)*w,im.height))
  k=fnv('Elanvr.OFB.PetUI0321.%08x.%s'%(i,'all'if frame is None else frame));dest=A/('%016x.png'%k);im.save(dest)
  resources.append(dict(type=0x2f7d0004,group=0,instance=k,file=dest.name,sha256=sha(dest),size=dest.stat().st_size,original_image=i,frame=frame));keys[i,frame]='%016x'%k;return keys[i,frame]
 def picture(c,id,rect,i=None):
  n=ui.picture(c,id,rect,art(i)if i else'');ui.prop(n,'WindowFlags','0xeec1b000','uint32','0x2013');return n
 def button(c,id,rect,image,toggle=False):
  n=ui.node(c,'Button',id,rect);n.remove(n.find("prop[@name='ButtonDrawable']"));p=E.SubElement(n,'prop',name='ButtonDrawable',propid='0xeec1b007',type='object');d=E.SubElement(p,'object',cls='StdDrawable',clsid='0xb03c196f');images=E.SubElement(d,'prop',name='Image',propid='0x0f3ac75e',type='image',count='8')
  for frame in [0,1,2,3,2,2,2,3]:E.SubElement(images,'value',type='image',key='2f7d0004:00000000:'+art(image,frame))
  ui.prop(d,'ScaleType','0xef3c000a','uint32',2);ui.prop(n,'ButtonType','0xeec1d003','uint32',2 if toggle else 1);return n
 ui.ROOT=ROOT;g=E.Element('graph',{'class':'Layout','type':'Layout'});root=ui.node(g,'Dialog',0,(0,0,554,570));root.set('id','0x00000001');c=E.SubElement(root,'prop',name='Children',propid='0xeec1b00b',type='object')
 # Original FEEDA015 authored layers, normalized only to the visible bitmap.
 picture(c,0x700,(18,58,522,503),0xa9b30210);picture(c,0x702,(34,71,514,494),0xcca50605);picture(c,0x701,(0,0,554,570),0xcca50600);picture(c,0x703,(31,110,517,128),0xcca50610)
 title=ui.node(c,'Text',8,(35,26,510,58));ui.prop(title,'HorizontalAlign','0x6f43fccf','uint32',1);ui.prop(title,'TextFont','0xeec1b00e','uint32','0x062eae08')
 for id,rect,image in [(0x20,(369,71,409,115),0xfeed1006),(0x21,(420,82,450,111),0xfeed1005),(0x22,(462,81,492,112),0xfeed1007)]:button(c,id,rect,image,True)
 for n in range(9):
  x=40+n%3*154;y=125+n//3*112;button(c,0x100+n,(x,y,x+154,y+112),0xfeedcc93,True);picture(c,0x120+n,(x+3,y+2,x+151,y+110))
 button(c,3,(43,473,63,494),0xcb002305);button(c,4,(488,473,508,494),0xcb002300)
 template=E.parse(B/'resources/generated/overlays/sim_preview_0_26_2/after/Elanvr.OpenForBusiness.Uniform.xml')
 slider=copy.deepcopy(next(n for n in template.findall('.//object')if n.find("prop[@name='ControlID']")is not None and int(n.find("prop[@name='ControlID']").get('value'),0)==0xd0fba060))
 ui.prop(slider,'ControlID','0xeec1b001','uint32',hex(ROOT+0x60));ui.prop(slider,'Area','0xeec1b005','rectf','62,478,487,490');c.append(slider)
 button(c,1,(215,517,255,557),0xac76e005);button(c,2,(295,517,335,557),0xac76e000)
 order=[int(n.find("prop[@name='ControlID']").get('value'),0)-ROOT for n in c];c[:]=reversed(list(c));c.set('count',str(len(c)));E.indent(g);dest=A/(NAME+'.xml');E.ElementTree(g).write(dest,encoding='utf-8',xml_declaration=True)
 resources.append(dict(type=0x025c95b6,group=0,instance=fnv(NAME),file=dest.name,sha256=sha(dest),size=dest.stat().st_size))
 # The old buy layout had back-to-front construction order in a front-to-back LAYO.
 old=O.parent/'pet_shops_0_32_0/ui/Elanvr.OpenForBusiness.PetShop.Select.xml';buy=E.parse(old);children=buy.find("./object/prop[@name='Children']")
 # The previous exporter erased the check/cancel captions from generic circles.
 # Use the real original button artwork rather than depending on font glyphs.
 for id in [1,2]:
  src=next(n for n in c if int(n.find("prop[@name='ControlID']").get('value'),0)==ROOT+id)
  target=next(n for n in children if int(n.find("prop[@name='ControlID']").get('value'),0)==0xd0fcb000+id)
  target.remove(target.find("prop[@name='ButtonDrawable']"));target.append(copy.deepcopy(src.find("prop[@name='ButtonDrawable']")))
 children[:]=reversed(list(children));dest=A/old.name;E.indent(buy);buy.write(dest,encoding='utf-8',xml_declaration=True)
 resources.append(dict(type=0x025c95b6,group=0,instance=fnv('Elanvr.OpenForBusiness.PetShop.Select'),file=dest.name,sha256=sha(dest),size=dest.stat().st_size))
 # Preserve the exact source thumbnail template, which defines grid cell geometry.
 p,e=index[0,0xa99d8a11,0xfeedcacf];(O/'research/FEEDCACF_original.txt').write_bytes(p.read(e))
 m=dict(version='0.32.1',resources=resources,breed_root=ROOT,dimensions=[554,570],front_order=order,original_layout='00000000:A99D8A11:00000000FEEDA015',original_art=artworks,native_render_verified=False)
 (A/'manifest.json').write_text(json.dumps(m,indent=2),encoding='utf8');print('Pet UI:',len(resources),'resources; exact FEEDA015 art/geometry; 3x3 thumbnails; native slider.')
if __name__=='__main__':main()
