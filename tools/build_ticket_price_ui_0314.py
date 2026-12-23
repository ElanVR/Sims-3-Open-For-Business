from pathlib import Path
import sys,json,hashlib,xml.etree.ElementTree as E
from PIL import Image
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B/'tools'),str(B)]
import build_business_layouts as ui
from package_mod import fnv
O=Path('D:/TS3_Modding_Build/OFB/ticket_price_0_30_14');ROOT=0xD0FBF000;NAME='Elanvr.OpenForBusiness.TicketPrice'
def sha(p):return hashlib.sha256(Path(p).read_bytes()).hexdigest()
def main():
 ui.ROOT=ROOT;folder=O/'assets';folder.mkdir(exist_ok=True);resources=[];bykey={}
 manifest=json.loads((B/'local_ts2_ui/manifest.json').read_text(encoding='utf8'));original={a['instance']:a for a in manifest['assets']if a['group']==0x499db772}
 fonts=json.loads((B/'local_ts2_ui/font/resources.json').read_text(encoding='utf8'))['styles']
 def art(i,frame=None):
  key=fnv('Elanvr.OFB.TicketPrice0314.%08x.%s'%(i,'whole'if frame is None else str(frame)))
  if key in bykey:return '%016x'%key
  source=B/'local_ts2_ui'/original[i]['file'];im=Image.open(source).convert('RGBA')
  if frame is not None:
   assert im.width%4==0;w=im.width//4;im=im.crop((frame*w,0,(frame+1)*w,im.height))
  p=folder/('%016x.png'%key);im.save(p);bykey[key]=p
  resources.append(dict(type=0x2f7d0004,group=0,instance=key,file=p.relative_to(O).as_posix(),sha256=sha(p),source_file=str(source),source_sha256=sha(source),original_resource_sha256=original[i]['source_sha256'],source_image=i,frame=frame,size=list(im.size)))
  return '%016x'%key
 def pic(c,id,r,i=None):
  n=ui.picture(c,id,r,art(i)if i is not None else'');ui.prop(n,'WindowFlags','0xeec1b000','uint32','0x00002013');return n
 def text(c,id,r,font='GenSubHeader',align=0):
  n=ui.node(c,'Text',id,r);ui.prop(n,'WindowFlags','0xeec1b000','uint32','0x00002013');ui.prop(n,'TextFont','0xeec1b00e','uint32',hex(fonts[font]));ui.prop(n,'HorizontalAlign','0x6f43fccf','uint32',align);ui.prop(n,'VerticalAlign','0x6f43fcd0','uint32',1);ui.prop(n,'WordWrap','0x6f43fcd1','uint32',4);return n
 def button(c,id,r,i,toggle=False):
  n=ui.node(c,'Button',id,r);d=n.find("prop[@name='ButtonDrawable']/object");images=d.find("prop[@name='Image']")
  for v,frame in zip(images,[1,0,2,3,2,2,2,3]):v.set('key',ui.imagekey(art(i,frame)))
  ui.prop(d,'ScaleType','0xef3c000a','uint32',1);ui.prop(n,'ButtonType','0xeec1d003','uint32',2 if toggle else 1);return n
 g=E.Element('graph',{'class':'Layout','type':'Layout'});root=ui.node(g,'Dialog',0,(0,0,373,332));root.set('id','0x00000001');c=E.SubElement(root,'prop',name='Children',propid='0xeec1b00b',type='object',count='0')
 for id,r in [(0xf1,(28,106,128,206)),(0xf2,(24,210,346,275))]:
  n=ui.node(c,'Window',id,r);ui.prop(n,'FillColor','0xeec1b006','uint32','0xff6da5b6');ui.prop(n,'WindowFlags','0xeec1b000','uint32','0x00002013')
 pic(c,0xf0,(0,0,373,332),0xabba2550);pic(c,4,(34,112,124,202));text(c,8,(36,24,323,60),'GenHeader',1)
 rects=[(143,111,243,163),(150,84,240,162),(175,74,245,158),(211,72,261,157),(231,72,291,158),(234,88,314,159),(232,116,322,162)]
 for n,r in enumerate(rects):button(c,0x10+n,r,(0xabba2505,0xabba2510,0xabba2515,0xabba2520,0xabba2525,0xabba2530,0xabba2535)[n],True)
 for n,i in enumerate((0xabba2600,0xabba2603,0xabba2604,0xabba2605,0xabba2608,0xabba2609,0xabba2610,0xabba2598)):pic(c,0x20+n,(216,128,256,169),i)
 pic(c,0xf3,(138,172,329,199),0xabba2555);text(c,6,(136,168,331,205),'GenButton',1)
 text(c,5,(42,219,203,264));text(c,7,(195,219,285,264));button(c,3,(288,223,328,261),0xabba2665,True)
 text(c,9,(31,219,164,264),'GenSubHeader',2);pic(c,0xf4,(166,227,249,258),0xe9f50595)
 edit=ui.node(c,'Window',0xa,(169,232,249,253));edit.set('cls','TextEdit');edit.set('clsid','0x6f42b4f0');ui.prop(edit,'WindowFlags','0xeec1b000','uint32','0x0000200b');ui.prop(edit,'TextFont','0xeec1b00e','uint32',hex(fonts['GenSubHeader']));ui.prop(edit,'TextEditFlags','0x0ff11730','uint32',0);ui.prop(edit,'Wrap Mode','0x0ff11734','uint32',0);ui.prop(edit,'Max Text Length','0x0ff11735','int32',6)
 colors=E.SubElement(edit,'prop',name='Text Colors',propid='0x0ff11731',type='uint32',count='8')
 for color in ('0xff050671','0x00000000','0xff050671','0x00000000','0xffffffff','0xff050671','0xff050671','0xff050671'):E.SubElement(colors,'value').text=color
 button(c,0xb,(252,230,272,244),0xe9f50605);button(c,0xc,(252,242,272,256),0xe9f50600)
 button(c,1,(121,279,161,319),0xac76e005);button(c,2,(201,279,241,319),0xac76e000)
 c.set('count',str(len(c)));c[:]=list(reversed(list(c)));E.indent(g);p=folder/(NAME+'.xml');E.ElementTree(g).write(p,encoding='utf-8',xml_declaration=True)
 resources.append(dict(type=0x025c95b6,group=0,instance=fnv(NAME),file=p.relative_to(O).as_posix(),sha256=sha(p),name=NAME))
 (O/'ui_manifest.json').write_text(json.dumps(dict(version='0.30.14',source_layout='ABBA3900 price panel',size=[373,332],base=ROOT,resources=resources),indent=2),encoding='utf8')
 # New authoring path; original percentage-price layout and snapshots stay intact.
 dest=B/'ui/pricing/ticket/layouts/source';dest.mkdir(parents=True,exist_ok=True);(dest/p.name).write_bytes(p.read_bytes())
 print('Ticket price layout/art:',len(resources),'resources; original 373x332 object-price panel')
if __name__=='__main__':main()
