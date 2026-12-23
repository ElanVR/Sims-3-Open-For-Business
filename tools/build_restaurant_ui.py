"""Translate the TS2 select-items restaurant menu planner into isolated TS3 UI.

The original game fills ABBA4750's two item lists, thumbnail and skill area in
native code. Its association with Plan Menu is inferred from those controls and
the restaurant-menu BHAV arrays; the SimAntics dialog call itself is recorded
separately. Geometry/art are read from the user's installed TS2, never generated.
"""
from pathlib import Path
import sys,io,json,hashlib,copy,struct,xml.etree.ElementTree as E
from PIL import Image
B=Path(__file__).resolve().parents[1];sys.path.insert(0,str(B))
from package_mod import fnv
from ts2_reader import Package
from extract_ts2_ui_assets import parse,walk
import build_business_layouts as UI
UI.ROOT=0xD0FB3000
ROOT=UI.ROOT;OUT=B/'local_ts3_restaurant/ui';OUT.mkdir(parents=True,exist_ok=True)
GAME=Path('D:/SteamLibrary/steamapps/common/The Sims 2 Legacy Collection')

def main():
 packages=[Package(GAME/p/'TSData/Res/UI/ui.package')for p in('EP3','EP2','EP9','Base')]
 index={}
 for package in reversed(packages):
  for entry in package.entries:index[entry[:3]]=(package,entry)
 p,e=index[(0,0xa99d8a11,0xabba4750)];source=p.read(e);nodes=parse(source)
 fonts=json.loads((B/'local_ts2_ui/font/resources.json').read_text())['styles']
 resources=[];assets={};image_by_key={};shapes=[]
 def art(instance,group=0x499db772,frame=None,frames=4):
  identity=(group,instance,frame)
  if identity in assets:return assets[identity]
  package,entry=index[(0x856ddbac,group,instance)];raw=package.read(entry);im=Image.open(io.BytesIO(raw)).convert('RGBA')
  if frame is not None:
   if im.width%frames:raise ValueError('Original state strip width not divisible by frame count')
   width=im.width//frames;im=im.crop((width*frame,0,width*(frame+1),im.height))
  key=fnv(f'Elanvr.OpenForBusiness.Restaurant.UI.{group:08x}.{instance:08x}.'+('whole'if frame is None else str(frame)))
  file=f'{key:016x}.png';im.save(OUT/file)
  info=dict(type=0x2f7d0004,group=0,instance=key,file=file,sha256=hashlib.sha256((OUT/file).read_bytes()).hexdigest(),source=dict(package=str(package.path),tgi=list(entry[:3]),sha256=hashlib.sha256(raw).hexdigest(),frame=frame),size=list(im.size))
  resources.append(info);assets[identity]=key;image_by_key[key]=im;return key
 def graphic(children,control,rect,instance=None,frame=None,frames=4):
  key=''if instance is None else f'{art(instance,frame=frame,frames=frames):016x}';o=UI.picture(children,control,rect,key);UI.prop(o,'WindowFlags','0xeec1b000','uint32','0x2013');return o
 def text(children,control,rect,caption='',font='GenBodyMedium',center=False):
  o=UI.node(children,'Text',control,rect,caption);UI.prop(o,'TextFont','0xeec1b00e','uint32',hex(fonts[font]));UI.prop(o,'TextColor','0x6f43fccd','uint32','0xff050671');UI.prop(o,'WindowFlags','0xeec1b000','uint32','0x2013');UI.prop(o,'WordWrap','0x6f43fcd1','uint32',4);UI.prop(o,'Overflow','0x6f43fcd2','uint32',1)
  if center:UI.prop(o,'HorizontalAlign','0x6f43fccf','uint32',1)
  return o
 def button(children,control,rect,instance):
  o=UI.node(children,'Button',control,rect);o.remove(o.find("prop[@name='ButtonDrawable']"));drawable=E.SubElement(E.SubElement(o,'prop',name='ButtonDrawable',propid='0xeec1b007',type='object'),'object',cls='StdDrawable',clsid='0xb03c196f');images=E.SubElement(drawable,'prop',name='Image',propid='0x0f3ac75e',type='image',count='8')
  for frame in(1,0,2,3,2,2,2,3):E.SubElement(images,'value',type='image',key=f'2f7d0004:00000000:{art(instance,frame=frame):016x}')
  UI.prop(drawable,'ScaleType','0xef3c000a','uint32',1);return o
 def edge(children,control,rect):
  o=UI.node(children,'Window',control,rect);drawable=E.SubElement(E.SubElement(o,'prop',name='FillDrawable',propid='0xeec1b007',type='object'),'object',cls='StdDrawable',clsid='0xb03c196f');images=E.SubElement(drawable,'prop',name='Image',propid='0x0f3ac75e',type='image',count='8')
  for n in range(8):E.SubElement(images,'value',type='image',key=f'2f7d0004:00000000:{art(0xccc30132):016x}')
  UI.prop(drawable,'ScaleType','0xef3c000a','uint32',2);UI.prop(drawable,'ScaleFactor','0xef3c000b','pointf','1,1');borders=E.SubElement(E.SubElement(drawable,'prop',name='ScaleArea',propid='0xef3c000c',type='struct'),'struct',cls='Borders',clsid='Borders')
  for n,name in enumerate(('Left','Top','Right','Bottom'),1):UI.prop(borders,name,str(n),'float',.25)
  UI.prop(o,'WindowFlags','0xeec1b000','uint32','0x2013');return o
 def scrollbar(children,control,rect):
  o=E.SubElement(children,'object',cls='VerticalScrollbar',clsid='0x8ef37d6d')
  for name,pid,kind,value in [('WindowFlags','0xeec1b000','uint32','0x200b'),('ControlID','0xeec1b001','uint32',hex(ROOT+control)),('Area','0xeec1b005','rectf',','.join(map(str,rect))),('ShadeColor','0xeec1b004','uint32','0xffffffff'),('SoundGroup','0xeec1b010','uint32',1),('ScrollbarFlags','0xeec1c009','uint32',0),('Value','0xeec1c001','int32',0),('MinValue','0xeec1c002','int32',0),('TopBoundValue','0xeec1c003','int32',8),('VisibleRange','0xeec1c004','int32',8),('PageOverlap','0xeec1c005','int32',0),('ArrowDelta','0xeec1c006','int32',1),('MinThumbSize','0xeec1c008','int32',18)]:UI.prop(o,name,pid,kind,value)
  # Native seven components: Background, DecArrow, DecArea, Thumb,
  # ThumbContainer, IncArea, IncArrow. TS2's planner uses an arrowless track.
  drawable=E.SubElement(E.SubElement(o,'prop',name='ScrollbarDrawable',propid='0xeec1b007',type='object'),'object',cls='ScrollbarMultiDrawable',clsid='0xb03c197f');parts=E.SubElement(drawable,'prop',name='Drawables',propid='0x0f3ac75f',type='object',count='7')
  for component in range(7):
   if component not in(3,4):E.SubElement(parts,'value',type='object');continue
   d=E.SubElement(parts,'object',cls='StdDrawable',clsid='0xb03c196f');images=E.SubElement(d,'prop',name='Image',propid='0x0f3ac75e',type='image',count='8')
   for n in range(8):
    key=art(0xa9591040,frame=(1,0,2,3,2,2,2,3)[n]) if component==3 else art(0xa9591035)
    E.SubElement(images,'value',type='image',key=f'2f7d0004:00000000:{key:016x}')
   UI.prop(d,'ScaleType','0xef3c000a','uint32',2);UI.prop(d,'ScaleFactor','0xef3c000b','pointf','1,1');borders=E.SubElement(E.SubElement(d,'prop',name='ScaleArea',propid='0xef3c000c',type='struct'),'struct',cls='Borders',clsid='Borders')
   for n,name in enumerate(('Left','Top','Right','Bottom'),1):UI.prop(borders,name,str(n),'float',.25)
  return o
 graph=E.Element('graph',{'class':'Layout','type':'Layout'});root=UI.node(graph,'Dialog',0,(0,0,555,433));root.set('id','0x00000001');children=E.SubElement(root,'prop',name='Children',propid='0xeec1b00b',type='object',count='0')
 under=UI.node(children,'Window',0x600,(22,40,527,382));UI.prop(under,'FillColor','0xeec1b006','uint32','0xff6da5b6');UI.prop(under,'WindowFlags','0xeec1b000','uint32','0x2013');graphic(children,0x601,(0,0,555,433),0xabba6100)
 edge(children,0x602,(27,96,213,273));edge(children,0x603,(311,96,497,273));edge(children,0x604,(185,288,476,359));graphic(children,0x605,(103,288,173,358),0xabba6105);graphic(children,0x50,(103,288,173,358))
 text(children,8,(22,19,529,57),'Planificar menú','GenHeader',True);text(children,9,(31,71,237,101),'Platos disponibles','GenSubHeader',True);text(children,10,(313,71,519,101),'Menú actual','GenSubHeader',True)
 for side,base,x,end in[(0,0x100,33,211),(1,0x140,318,495)]:
  for row in range(8):
   y=104+20*row;o=UI.node(children,'Button',base+row,(x,y,end,y+20));o.remove(o.find("prop[@name='ButtonDrawable']"));UI.prop(o,'FillColor','0xeec1b006','uint32','0x00000000');UI.prop(o,'ButtonType','0xeec1d003','uint32',2)
   text(children,base+0x20+row,(x+5,y,end-1,y+20),'')
 scrollbar(children,0x30,(213,104,233,274));scrollbar(children,0x31,(497,104,517,274))
 text(children,0x51,(190,295,467,325),'');text(children,0x52,(192,325,283,345),'Cocina:')
 graphic(children,0x606,(286,327,365,340),0xab201940)
 for cell in range(10):graphic(children,0x80+cell,(286+cell*8,327,294+cell*8,340),0xab201945,frame=0,frames=10)
 graphic(children,0x607,(285,327,365,341),0xab201935)
 button(children,3,(244,122,304,164),0xa9591021);button(children,4,(244,166,304,208),0xa9591020);button(children,1,(216,380,256,420),0xac76e005);button(children,2,(296,380,336,420),0xac76e000)
 children.set('count',str(len(children)));children[:]=list(reversed(list(children)));E.indent(graph);filename='Elanvr.OpenForBusiness.RestaurantMenu.xml';E.ElementTree(graph).write(OUT/filename,encoding='utf-8',xml_declaration=True)
 layoutkey=fnv('Elanvr.OpenForBusiness.RestaurantMenu');resources.append(dict(type=0x025c95b6,group=0,instance=layoutkey,file=filename,sha256=hashlib.sha256((OUT/filename).read_bytes()).hexdigest(),name='Elanvr.OpenForBusiness.RestaurantMenu'))
 sourcefile='Original_ABBA4750.txt';(OUT/sourcefile).write_bytes(source)
 schema=dict(base=ROOT,width=555,height=433,accept=1,cancel=2,add=3,remove=4,title=8,available_heading=9,included_heading=10,left_buttons=list(range(0x100,0x108)),left_labels=list(range(0x120,0x128)),right_buttons=list(range(0x140,0x148)),right_labels=list(range(0x160,0x168)),left_scroll=0x30,right_scroll=0x31,thumbnail=0x50,selection_info=0x51,cooking_caption=0x52,skill_pills=list(range(0x80,0x8a)))
 manifest=dict(resources=resources,control_schema=schema,source=dict(package=str(p.path),tgi=list(e[:3]),sha256=hashlib.sha256(source).hexdigest(),file=sourcefile),binding_evidence='ABBA4750 is the native dual-list item selector with Add/Remove, selected object thumbnail and skill bar. Restaurant-menu BHAV supplies food GUID, inclusion and skill arrays. Exact C++ dialog-to-layout binding is inferred, not decompiled.',font_policy='Reuses already packaged original TS2 font styles; does not rewrite them.',status='Static resource validation complete; interactive TS3 validation pending.')
 (OUT/'manifest.json').write_text(json.dumps(manifest,indent=2),encoding='utf8')
 print(json.dumps(dict(resources=len(resources),layout=f'{layoutkey:016x}',controls=len(children))))
if __name__=='__main__':main()
