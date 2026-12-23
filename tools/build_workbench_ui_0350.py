"""Port the ABBA2000 customization dialog and its original two-row geometry."""
from pathlib import Path
import sys,json,io,re,copy,hashlib,xml.etree.ElementTree as ET
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B/'tools'),str(B)]
from PIL import Image,ImageDraw
from ts2_reader import Package
from extract_ts2_ui_assets import parse,walk
from research_workbenches_0350 import O,GAME,dump
from package_mod import fnv
import build_business_layouts as ui
ROOT=0xD0FD2000;NAME='Elanvr.OpenForBusiness.Workbench.Customize';OUT=O/'ui'
def sha(p):return hashlib.sha256(Path(p).read_bytes()).hexdigest()
def main():
 OUT.mkdir(exist_ok=True);raw=O/'research/ui/EP3_A99D8A11_00000000ABBA2000.txt';nodes=parse(raw.read_bytes());references=set()
 for c in walk(nodes):
  match=re.fullmatch(r'\{([0-9a-fA-F]+),([0-9a-fA-F]+)\}',c['attrs'].get('image',''))
  if match:references.add(tuple(int(v,16)for v in match.groups()))
 # The checkmark sheet belongs only to Accept. Use the original Pets empty
 # thumbnail frame for color cells, so translucent products have no glyph
 # showing through their thumbnail. No global artwork is overridden.
 references.add((0x499DB772,0xFEEDCC93))
 packages=[Package(GAME/ep/'TSData/Res/UI/ui.package')for ep in ['Base','EP3','EP4']];index={e[:3]:(p,e)for p in packages for e in p.entries};original={};resources=[]
 for g,i in sorted(references):
  pp,e=index[0x856ddbac,g,i];data=pp.read(e);im=Image.open(io.BytesIO(data)).convert('RGBA');im.putdata([(r,g,b,0 if(r,g,b)==(255,0,255)else a)for r,g,b,a in im.getdata()]);p=OUT/('original_%08X.png'%i);im.save(p);original[i]=dict(file=p.name,original_group=g,original_instance=i,source=str(pp.path),source_sha256=hashlib.sha256(data).hexdigest(),dimensions=list(im.size))
 cache={}
 def art(i,frame=None,size=None,edge=0):
  spec=(i,frame,size,edge)
  if spec in cache:return cache[spec]
  im=Image.open(OUT/original[i]['file']).convert('RGBA')
  if frame is not None:
   assert im.width%4==0;w=im.width//4;im=im.crop((frame*w,0,(frame+1)*w,im.height))
  if size and im.size!=size:
   edge=min(edge,(im.width-1)//2,(im.height-1)//2)
   if edge:
    w,h=im.size;tw,th=size;result=Image.new('RGBA',size);sx=[0,edge,w-edge,w];sy=[0,edge,h-edge,h];dx=[0,edge,tw-edge,tw];dy=[0,edge,th-edge,th]
    for y in range(3):
     for x in range(3):result.paste(im.crop((sx[x],sy[y],sx[x+1],sy[y+1])).resize((dx[x+1]-dx[x],dy[y+1]-dy[y]),Image.Resampling.NEAREST),(dx[x],dy[y]))
    im=result
   else:im=im.resize(size,Image.Resampling.LANCZOS)
  key=fnv('Elanvr.OFB.Workbench0350.Art.'+repr(spec));p=OUT/('%016X.png'%key);im.save(p);resources.append(dict(type=0x2f7d0004,group=0,instance=key,file=p.name,sha256=sha(p),size=p.stat().st_size,source_image=i,frame=frame,dimensions=list(im.size)));cache[spec]=f'{key:016x}';return cache[spec]
 ui.ROOT=ROOT;graph=ET.Element('graph',{'class':'Layout','type':'Layout'});root=ui.node(graph,'Dialog',0,(0,0,373,494));root.set('id','0x00000001');children=ET.SubElement(root,'prop',name='Children',propid='0xeec1b00b',type='object');order=[]
 def picture(id,rect,i=None,key=None,size=None,edge=0):
  n=ui.picture(children,id,rect,key or(art(i,size=size,edge=edge)if i else''));ui.prop(n,'WindowFlags','0xeec1b000','uint32','0x2013');return n
 def button(id,rect,i,toggle=False):
  n=ui.node(children,'Button',id,rect);n.remove(n.find("prop[@name='ButtonDrawable']"));p=ET.SubElement(n,'prop',name='ButtonDrawable',propid='0xeec1b007',type='object');d=ET.SubElement(p,'object',cls='StdDrawable',clsid='0xb03c196f');images=ET.SubElement(d,'prop',name='Image',propid='0x0f3ac75e',type='image',count='8')
  for frame in [0,1,2,3,2,2,2,3]:ET.SubElement(images,'value',type='image',key='2f7d0004:00000000:'+art(i,frame))
  ui.prop(d,'ScaleType','0xef3c000a','uint32',2);ui.prop(n,'ButtonType','0xeec1d003','uint32',2 if toggle else 1);return n
 def text(id,rect,font='0x062eae06'):
  n=ui.node(children,'Text',id,rect);ui.prop(n,'TextFont','0xeec1b00e','uint32',font);ui.prop(n,'WindowFlags','0xeec1b000','uint32','0x2013');return n
 picture(0x700,(17,279,357,439),0xa9b30210,size=(340,160),edge=16);picture(0x701,(0,0,373,494),0xabba5004);picture(0x702,(0,0,373,432),0xabba5001)
 picture(0x703,(17,61,352,111),0xccb00235,size=(335,50),edge=16);picture(0x704,(17,131,352,257),0xccb00235,size=(335,126),edge=16)
 text(8,(29,24,339,56),'0x062eae08');text(9,(36,294,336,356));button(1,(125,443,165,483),0xac76e005);button(2,(205,443,245,483),0xac76e000)
 edit=ET.parse(B/'ui/pricing/ticket/layouts/source/Elanvr.OpenForBusiness.TicketPrice.xml').find(".//object[@cls='TextEdit']")
 for id,rect,length,multiline in [(0x20,(28,74,341,106),64,False),(0x21,(29,137,342,250),512,True)]:
  n=copy.deepcopy(edit);ui.prop(n,'ControlID','0xeec1b001','uint32',hex(ROOT+id));ui.prop(n,'Area','0xeec1b005','rectf',','.join(map(str,rect)));ui.prop(n,'TextFont','0xeec1b00e','uint32','0x062eae00');ui.prop(n,'Max Text Length','0x0ff11735','int32',length);children.append(n)
 # Rows match the original five-column, one-row swatch templates. The
 # native thumbnail key contains the actual preset ID, never atlas pixels.
 for row in range(2):
  y=301+row*63;button(0x30+row*2,(39,y+9,59,y+41),0xac76d990);button(0x31+row*2,(307,y+8,327,y+40),0xac76d995)
  for col in range(5):
   x=59+col*50;button(0x100+row*5+col,(x,y,x+50,y+51),0xfeedcc93,True);picture(0x120+row*5+col,(x+2,y+2,x+48,y+49))
 rows=[]
 for n in children:
  id=int(n.find("prop[@name='ControlID']").get('value'),0);rect=list(map(float,n.find("prop[@name='Area']").get('value').split(',')));rows.append(dict(id=id,relative_id=id-ROOT,cls=n.get('cls'),area=rect));order.append(id-ROOT)
 children[:]=reversed(list(children));children.set('count',str(len(children)));ET.indent(graph);p=OUT/(NAME+'.xml');ET.ElementTree(graph).write(p,encoding='utf8',xml_declaration=True);resources.append(dict(type=0x025c95b6,group=0,instance=fnv(NAME),file=p.name,sha256=sha(p),size=p.stat().st_size))
 dump(OUT/'manifest.json',dict(version='0.35.0',source_layout='00000000:A99D8A11:ABBA2000',source_sha256=sha(raw),dimensions=[373,494],single_row_dimensions=[373,432],root=ROOT,layout=NAME,controls=rows,drawing_order=order,original_art=original,resources=resources,native_render_verified=False));print('ABBA2000 customization:',len(rows),'controls;',len(resources),'resources')
if __name__=='__main__':main()
