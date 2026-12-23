"""0.40.0 pet purchase window with everything the TS3 pet CAS does (user 20/12/2026: "adapta la ui que ya tenemos para
que sea capaz de hacer todo lo que se puede hacer en el CAS de mascotas y quita las funcionalidades que no tengan
equivalente directo en ts3"). Design notes: docs/MASCOTAS_CAS_COMPLETO_0_40_0.md.

Same window as 0.38.5 (Elanvr.OpenForBusiness.PetShop.NativeSelect, ROOT 0xD0FCE000, same frame, blue panels, white
insets, native tabs on the page, camera ring, accept / cancel in the frame bulge), larger (900x640) for the CAS pages.
Controls are copied from the game's own CAS pet layouts (CAPBasics, CAPBreeds, CAPCCMBasic, CAPCoat, CAPFurShapes,
CAPCCMAdvanced, CAPFBDBasic, CAPFaceBody, CAPEyes, CAPSnout, CAPCharacter, CAPPetSheet, CASPuck, CASHair) without their
CAS frames (user rule: CAS frames only in CAS). Removed: zodiac wheel, TS2 personality axes, fixed palette, TS2 fur
glyphs, tail section, "Create a dog/cat" tile, layer table (now the native layer grid).
Also writes Elanvr.OpenForBusiness.PetColor (single / multi colour picker on the modal frame: CASCompositor's four
colour buttons, the ColorPicker, swatches / wheel tabs and Save).
Output: D:/TS3_Modding_Build/OFB/pet_cas_ui_0_40_0/{layouts, manifest.json}; copy in ui/pets/layouts/source/.
"""
from pathlib import Path
import sys,json,hashlib,copy,re,xml.etree.ElementTree as E
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B/'tools'),str(B)]
import build_business_layouts as ui
import build_business_schedule_ui_0381 as sched
import build_cas_parity_ui_0396 as cp
from package_mod import fnv
O=Path('D:/TS3_Modding_Build/OFB/pet_cas_ui_0_40_0')
PREV=Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.39.8/Elanvr_OpenForBusiness_TS3.package')
from dbpf import read_index,read_resource
PORT=Path('D:/TS3_Modding_Build/OFB/pet_buy_ui_0_32_3/ui/Elanvr.OpenForBusiness.PetShop.Select.xml');PORT_ROOT=0xd0fcb000
ROOT=0xD0FCE000;NAME='Elanvr.OpenForBusiness.PetShop.NativeSelect';TWIN=0x1000
W,H=900,640;PT,PB=96,566;LX0,LX1,RX0,RX1=22,300,310,865
NAVY='0xff0b246e';TITLE='0xff004479';REGULAR='0x062ead04';BOLD10='0x062eae06';BOLD11='0x062eae08'
RING='%016x'%fnv('Elanvr.OFB.PetNative0385.camera_ring')
own=sched.own_prop
def cid(o):p=own(o,'ControlID');return int(p.get('value'),0)if p is not None else None
def comment(o):p=own(o,'Comment');return(p.get('value')or'')if p is not None else''
def area(o):return[float(v)for v in own(o,'Area').get('value').split(',')]
def set_area(o,a):ui.prop(o,'Area','0xeec1b005','rectf',','.join('%g'%v for v in a))
def sha(p):return hashlib.sha256(Path(p).read_bytes()).hexdigest()
def nat(layout,test,index=0):
 hits=[x for x in sched.native_layout(layout).iter('object')if test(x)];return copy.deepcopy(hits[index])
def by_id(layout,i,cls=None,index=0):return nat(layout,lambda o:cid(o)==i and(cls is None or o.get('cls')==cls),index)
def by_comment(layout,text,cls=None,index=0):return nat(layout,lambda o:comment(o)==text and(cls is None or cls in(o.get('cls')or'')),index)
keys={}
def full(prefix,layout):
 if prefix in keys:return keys[prefix]
 s=E.tostring(sched.native_layout(layout),encoding='unicode');m=sorted(set(re.findall(r'2f7d0004:[0-9a-f]{8}:(%s[0-9a-f]{%d})'%(prefix,16-len(prefix)),s)))
 assert len(m)==1,(prefix,layout,m);keys[prefix]=m[0];return m[0]
def icon_of(o):
 i=o.find(".//object[@cls='IconDrawable']/prop[@name='Image']");return i.get('key').split(':')[-1]if i is not None else None
def set_icon(o,key):o.find(".//object[@cls='IconDrawable']/prop[@name='Image']").set('key',ui.imagekey(key));return o

def pet_window():
 ui.ROOT=ROOT;g,c=ui.layout(NAME,0,W,H,dialog=True);sched.native_root(g.find('object'));port=E.parse(PORT)
 def place(o,id,r,keep_children=False):
  """A native control with our ControlID / Area (tooltips, captions, comments and anchors dropped; with
  keep_children its inner windows stay, their own ids kept unless renumbered by the caller)."""
  if keep_children:
   o.attrib.pop('id',None)
   for n in('TooltipText','Comment','Caption','WinProcs'):
    p=own(o,n)
    if p is not None:o.remove(p)
   ui.prop(o,'ControlID','0xeec1b001','uint32',hex(ROOT+id));set_area(o,r);c.append(o)
  else:sched.ROOT=ROOT;o=sched.adopt(c,o,id,r)
  # Native CAS shows some of these by code (dice, Advanced, Return): ours start visible, the controller hides views.
  f=own(o,'WindowFlags')
  if f is not None:f.set('value','0x%08x'%(int(f.get('value'),16)|1))
  return cp.toggles(o)
 def twin(o,id,r):return place(o,TWIN+id,r)
 def text(id,r,align=0,font=REGULAR,color=NAVY,wrap=False):
  n=ui.node(c,'Text',id,r);ui.prop(n,'HorizontalAlign','0x6f43fccf','uint32',align);ui.prop(n,'VerticalAlign','0x6f43fcd0','uint32',1)
  ui.prop(n,'TextFont','0xeec1b00e','uint32',font);ui.prop(n,'TextColor','0x6f43fccd','uint32',color);ui.prop(n,'WindowFlags','0xeec1b000','uint32','0x2013')
  ui.prop(n,'WordWrap','0x6f43fcd1','uint32',5 if wrap else 0);ui.prop(n,'Overflow','0x6f43fcd2','uint32',2);return n
 def panel(id,r,image,border=.333333343,scale=2,flags='0x00002013'):
  n=ui.node(c,'Window',id,r);ui.prop(n,'WindowFlags','0xeec1b000','uint32',flags);ui.prop(n,'FillColor','0xeec1b006','uint32','0x00000000')
  p=E.SubElement(n,'prop',name='FillDrawable',propid='0xeec1b007',type='object');d=E.SubElement(p,'object',cls='StdDrawable',clsid='0xb03c196f')
  p=E.SubElement(d,'prop',name='Image',propid='0x0f3ac75e',type='image',count='8')
  for k in range(8):E.SubElement(p,'value',type='image',key=ui.imagekey(image)if k==0 and image else'')
  ui.prop(d,'ScaleType','0xef3c000a','uint32',scale);ui.prop(d,'ScaleFactor','0xef3c000b','pointf','1,1')
  p=E.SubElement(d,'prop',name='ScaleArea',propid='0xef3c000c',type='struct');s=E.SubElement(p,'struct',cls='Borders',clsid='Borders')
  b=border if isinstance(border,tuple)else(border,)*4
  for k,side in enumerate(('Left','Top','Right','Bottom'),1):ui.prop(s,side,str(k),'float',b[k-1])
  return n
 def picture(id,r,key=''):n=ui.picture(c,id,r,key);ui.prop(n,'WindowFlags','0xeec1b000','uint32','0x2013');return n
 def from_port(id,r,newid=None):
  o=copy.deepcopy(next(x for x in port.iter('object')if cid(x)==PORT_ROOT+id));ui.prop(o,'ControlID','0xeec1b001','uint32',hex(ROOT+(id if newid is None else newid)));set_area(o,r);c.append(o);return o
 def slider(id,r):
  o=by_comment('Enrollment','Course Load','Slider');o=place(o,id,r)
  for name,value in(('MinValue',0),('MaxValue',100),('Value',0)):own(o,name).set('value',str(value))
  return o
 def grid(layout,i,id,r,cols,rows,cell=None):
  o=place(by_id(layout,i,'ItemGrid'),id,r);ui.prop(o,'VisibleCols','0x05820900','uint32',str(cols));ui.prop(o,'VisibleRows','0x05820901','uint32',str(rows))
  if cell:ui.prop(o,'CellArea','0x05820902','pointf','%g,%g'%cell)
  return o
 BLUE=full('c23fc72b','HUDPetAdoptionDialog');WHITE=full('35fd137c','HUDPetAdoptionDialog');PLATE=full('bd966270','HUDPetAdoptionEntry')
 SMOOTH=(.333333343,.05,.333333343,.05)
 # ---- frame: title glow, title and price
 panel(0,(190,2,W-190,54),full('54c62bb0','HUDPetAdoptionDialog'))
 text(8,(210,6,W-210,32),1,BOLD11,TITLE);text(0x44,(210,29,W-210,49),1,REGULAR,TITLE)
 # ---- left panel: first / last name (CAPBasics), random name, the 3D view, undo / redo + the three dice,
 # age | camera ring | sex
 panel(0x700,(LX0,PT,LX1,PB),BLUE,SMOOTH)
 panel(0x704,(32,PT+10,248,PT+40),WHITE);text(0x45,(44,PT+13,240,PT+38),0,REGULAR,'0xff8a97ad');from_port(0x40,(42,PT+15,244,PT+39))
 panel(0x706,(32,PT+44,248,PT+74),WHITE);text(0x46,(44,PT+47,240,PT+72),0,REGULAR,'0xff8a97ad');from_port(0x40,(42,PT+49,244,PT+73),0x41)
 place(by_comment('CAPBasics','Randomize Name'),0x47,(252,PT+21,292,PT+61))
 panel(0x705,(32,PT+80,290,PB-142),PLATE,.3)
 from_port(0x50,(36,PT+84,286,PB-146));from_port(0x58,(36,PT+84,286,PB-146))
 place(by_comment('CASPuck','Undo',None,0),0x34,(32,PB-134,76,PB-107));place(by_comment('CASPuck','Redo',None,0),0x35,(78,PB-134,122,PB-107))
 for k,(cm,id)in enumerate((('Randomize Sim',0x36),('Randomize Face',0x37),('Randomize Coat',0x38))):
  x=184+k*36;place(by_comment('CAPPetSheet',cm),id,(x,PB-137,x+34,PB-103))
 puck=sched.native_layout('CABPuck');pcx,pcy=(LX0+LX1)//2,PB-46
 panel(0x806,(pcx-43,pcy-43,pcx+41,pcy+41),RING,0,1);x0,y0=pcx-36,pcy-36
 for id,t in((0x72,'Zoom in'),(0x73,'Zoom Out'),(0x70,'Rotate Left'),(0x71,'RotateRight')):
  o=copy.deepcopy(next(x for x in puck.iter('object')if comment(x)==t and'Button'in x.get('cls')));a=area(o)
  place(o,id,(x0+a[0]-13,y0+a[1]-48,x0+a[2]-13,y0+a[3]-48))
 panel(0,(pcx-6,pcy-6,pcx+6,pcy+6),full('b3c22355','CABPuck'),0,1)
 place(by_comment('CAPBasics','Adult',None,0),0x32,(32,pcy-20,72,pcy+20));place(by_comment('CAPBasics','Elder',None,0),0x33,(74,pcy-20,114,pcy+20))
 twin(by_comment('CAPBasics','Adult',None,1),0x32,(32,pcy-20,72,pcy+20));twin(by_comment('CAPBasics','Elder',None,1),0x33,(74,pcy-20,114,pcy+20))
 place(by_comment('CAPBasics','Female'),0x31,(208,pcy-20,248,pcy+20));place(by_comment('CAPBasics','Male'),0x30,(250,pcy-20,290,pcy+20))
 # ---- right panel: five native tabs (breed, coat, shape, accessories, personality), heading, species
 panel(0x701,(RX0,PT,RX1,PB),BLUE,SMOOTH)
 adoption=sched.native_layout('HUDPetAdoptionDialog')
 def tabs(id,icons):
  box=copy.deepcopy(next(x for x in adoption.iter('object')if x.get('cls')=='TabContainer'));kids=own(box,'Children');proto=kids.findall('object')[0]
  for k in list(kids):kids.remove(k)
  ui.prop(box,'ControlID','0xeec1b001','uint32',hex(ROOT+id));set_area(box,(RX0+12,PT-38,RX0+262,PT+11))
  for n,icon in enumerate(icons):
   t=copy.deepcopy(proto)
   for name in('TooltipText','Comment'):
    p=own(t,name)
    if p is not None:t.remove(p)
   ui.prop(t,'ControlID','0xeec1b001','uint32',hex(ROOT+(id&~0xff)+0x80+n));set_area(t,(n*50,0,n*50+50,42));own(t,'Icon').set('key',ui.imagekey(icon))
   kids.append(t)
  kids.set('count',str(len(kids)));c.append(box)
 acc='bcc6ac3a08476996'  # CAPPetSheet Accessories tab art (normal state)
 tabs(0x90,[full('2e688a2e','CAPFBDBasic'),full('6dd5be97','CAPCCMAdvanced'),full('b9a091a6','CAPFBDBasic'),acc,full('ca049f2d','CAPCharacter')])
 tabs(TWIN+0x90,[full('1adaf89f','CAPFBDBasic'),full('6dd5be97','CAPCCMAdvanced'),full('c5dddfed','CAPFBDBasic'),acc,full('ca049f2d','CAPCharacter')])
 text(0x42,(RX0+10,PT+13,RX1-120,PT+41),1,BOLD11,TITLE)
 little=by_comment('CAPBreeds','Little Dog');big=by_comment('CAPBreeds','Big Dog');cat=copy.deepcopy(little);set_icon(cat,full('e069c79b','CAPBasics'))
 species=panel(0x805,(RX1-106,PT+6,RX1-6,PT+36),'');c.remove(species);sk=E.SubElement(species,'prop',name='Children',propid='0xeec1b00b',type='object')
 for o,id,x in((little,0x21,4),(big,0x20,36),(cat,0x22,68)):
  for s in o.iter('prop'):
   if s.get('name')=='Scale'and o is not cat:s.set('value','%g'%(float(s.get('value'))*30/42))
  place(o,id,(x,0,x+30,30));c.remove(o);sk.append(o)
 sk[:]=list(reversed(list(sk)));sk.set('count',str(len(sk)));c.append(species)
 BX0,BY0,BX1,BY1=RX0+10,PT+40,RX1-10,PB-8
 for page in range(5):panel(0x800+page,(BX0,BY0,BX1,BY1),WHITE)
 # ---- page 0: breeds (CAPBreeds grid: thumbnails, name in the tooltip)
 grid('CAPBreeds',0xb5b95102,0x100,(BX0+8,BY0+8,BX1-8,BY1-8),3,3)
 # ---- page 1: coat. Left: CAPCCMBasic Coat / Fur Shape buttons; views 0x2e0 coat, 0x2e1 fur shape, 0x2e2 advanced.
 place(by_id('CAPCCMBasic',0x5db9c03,'Sims3IconButton'),0x200,(BX0+6,BY0+6,BX0+56,BY0+56));place(by_id('CAPCCMBasic',0x5db9c06,'Sims3IconButton'),0x201,(BX0+6,BY0+54,BX0+56,BY0+104))
 VX=BX0+62
 text(0x219,(VX+4,BY0+6,BX1-40,BY0+26),0,BOLD10);place(by_id('CAPCoat',0x5dbb90f),0x211,(BX1-36,BY0+4,BX1-8,BY0+32))
 grid('CAPCoat',0x5dbcf21,0x210,(VX,BY0+32,BX1-6,BY0+212),4,1)
 place(by_id('CAPCoat',0x5dbcf32),0x212,(BX1-108,BY0+216,BX1-76,BY0+248));place(by_id('CAPCoat',0x5dbcf31),0x213,(BX1-74,BY0+216,BX1-42,BY0+248));place(by_id('CAPCoat',0x5dbb90c),0x214,(BX1-40,BY0+216,BX1-8,BY0+248))
 text(0x21a,(VX+4,BY0+250,BX1-40,BY0+270),0,BOLD10)
 grid('CAPCoat',0x5dbcf22,0x215,(VX,BY0+272,BX1-44,BY0+368),8,2)
 place(by_id('CAPCoat',0x5dbb950),0x216,(BX1-38,BY0+274,BX1-6,BY0+306));place(by_id('CAPCoat',0x5dbb903),0x217,(BX1-38,BY0+310,BX1-6,BY0+342))
 place(by_id('CAPCoat',0x5dbb90d),0x218,(BX1-236,BY1-50,BX1-6,BY1-6))
 grid('CAPFurShapes',0x6dbcf21,0x220,(VX,BY0+6,BX1-6,BY1-56),5,2)
 place(by_id('CAPFurShapes',0x6dbb90d),0x221,(BX1-236,BY1-50,BX1-6,BY1-6))
 # Advanced coat (CAPCCMAdvanced): layers / blends / coats modes and the return button (CASPuck).
 adv='CAPCCMAdvanced'
 place(by_id(adv,0xbdfa014,'Sims3IconButton'),0x230,(BX0+6,BY0+4,BX0+44,BY0+37));place(by_id(adv,0xbdfa013,'Sims3IconButton'),0x231,(BX0+46,BY0+4,BX0+84,BY0+37));place(by_id(adv,0xbdfa012,'Sims3IconButton'),0x232,(BX0+86,BY0+4,BX0+124,BY0+37))
 text(0x23f,(BX0+132,BY0+8,BX1-60,BY0+34),0,BOLD10)
 place(by_comment('CASPuck','Return to CAP Basic'),0x233,(BX1-50,BY0+2,BX1-6,BY0+45))
 # layers mode (0x2e3): native layer grid (CAPPeltLayerItem / CAPBasePeltLayerItem cells), new / copy / remove,
 # move up / down (TS3 white arrows on the same glass), layer colour presets + colour + delete, opacity, rotation;
 # right: markings / regions browser, custom filter, region buttons and the marking map (rug + square).
 LY=BY0+44
 grid(adv,0xbdfa101,0x240,(BX0+6,LY,BX0+236,LY+222),1,3,(212,66))
 place(by_id(adv,0xbdfa10f),0x241,(BX0+8,LY+228,BX0+36,LY+256));place(sched.copy_button(),0x242,(BX0+38,LY+228,BX0+66,LY+256));place(by_id(adv,0xbdfa103),0x243,(BX0+68,LY+228,BX0+96,LY+256))
 def glass(icon):
  o=by_id(adv,0xbdfa10f);set_icon(o,icon);s=o.find(".//object[@cls='IconDrawable']/prop[@name='Scale']");s.set('value','%g'%(float(s.get('value'))*.4));return o
 place(glass(full('c6fb5bc7','EditTownPlaceDialog')),0x244,(BX0+104,LY+228,BX0+132,LY+256));place(glass(full('71856d48','EditTownPlaceDialog')),0x245,(BX0+134,LY+228,BX0+162,LY+256))
 grid(adv,0xbdfa105,0x246,(BX0+6,LY+262,BX0+206,LY+318),6,1)
 place(by_id(adv,0xbdfa106),0x247,(BX0+210,LY+262,BX0+235,LY+287));place(by_id(adv,0xbdfa107),0x248,(BX0+210,LY+290,BX0+235,LY+315))
 text(0x25e,(BX0+8,LY+322,BX0+86,LY+346),0,BOLD10);slider(0x264,(BX0+86,LY+322,BX0+236,LY+347))
 text(0x25f,(BX0+8,LY+350,BX0+86,LY+374),0,BOLD10);slider(0x265,(BX0+86,LY+350,BX0+236,LY+375))
 MX=BX0+250
 place(by_id(adv,0xbdfa010,'Sims3IconButton'),0x249,(MX,LY,MX+38,LY+33));place(by_id(adv,0xbdfa011,'Sims3IconButton'),0x24a,(MX+40,LY,MX+78,LY+33));place(by_id(adv,0xbdfa004),0x24b,(BX1-34,LY+2,BX1-6,LY+30))
 grid(adv,0xbdfa005,0x24c,(MX,LY+36,BX1-6,LY+196),4,2)
 # marking map: the species' rug inside the pelt limits and the movable square (CAPCCMAdvanced Marking Map);
 # region buttons (Head, Chest, Belly, Back, Tail, four legs, Full Body) as TS3 text buttons.
 lim=(MX+50,LY+200,MX+50+170,LY+370)
 panel(0x266,(lim[0]-6,lim[1]-4,lim[2]+6,lim[3]+4),PLATE,.3)
 picture(0x267,lim,'84a4ffcf4e4e7152');picture(0x268,lim,'e5332660cea829b7')
 panel(0x269,(lim[0]+40,lim[1]+40,lim[0]+90,lim[1]+90),'79a2d85ca2b8e569',.3,2,'0x00002003')
 for n in range(10):
  x=MX+(n%2)*138;y=LY+204+(n//2)*32
  o=place(cp.native('SetHoursDialog',lambda o:sched.is_button(o)and sched.control(o)==4),0x250+n,(x,y,x+24,y+24));text(0x2c0+n,(x+28,y,x+136,y+24),0,REGULAR)
 # blends mode (0x2e4): fur blend grid (CAPFurBlendItem: thumbnail + slider), total, density, curl size, curls.
 grid(adv,0xbdfa115,0x270,(BX0+6,LY,BX1-6,LY+230),6,2,(80,112))
 for k,id in enumerate((0x271,0x273,0x275,0x277)):
  x=BX0+8+(k%2)*262;y=LY+244+(k//2)*58;text(id+1,(x,y,x+250,y+20),0,BOLD10);slider(id,(x,y+22,x+250,y+47))
 # coats mode (0x2e5): coats grid, filter, delete / share / save.
 grid(adv,0xbdfa117,0x280,(BX0+6,LY,BX1-6,LY+300),4,2)
 place(by_id(adv,0xbdfa004),0x281,(BX1-34,LY+306,BX1-6,LY+334));place(by_id(adv,0xbdfa003),0x282,(BX1-130,LY+306,BX1-102,LY+334))
 place(by_id(adv,0xbdfa002),0x283,(BX1-98,LY+306,BX1-70,LY+334));place(by_id(adv,0xbdfa001),0x284,(BX1-66,LY+306,BX1-38,LY+334))
 # ---- page 2: shape. CAPFBDBasic section buttons (dog / cat icon sets), presets grid (CAPFaceBody), eye colours
 # (CAPEyes), nose colour (CAPSnout), Advanced (CAPFBDAdvanced region buttons + CASBodySlider grid).
 fbd=sched.native_layout('CAPFBDBasic')
 def section(window_id,name):
  win=next(x for x in fbd.iter('object')if cid(x)==window_id);return copy.deepcopy(next(x for x in win.iter('object')if comment(x)==name))
 for n,name in enumerate(('Face & Body','Body','Face','Eyes','Snout','Ears')):
  r=(BX0+6,BY0+6+n*48,BX0+56,BY0+56+n*48);place(section(0x40f22202,name),0x300+n,r);twin(section(0x40f22203,name),0x300+n,r)
 text(0x30f,(VX+4,BY0+6,BX1-8,BY0+26),0,BOLD10)
 grid('CAPFaceBody',0x218491f2,0x310,(VX,BY0+30,BX1-6,BY0+258),4,2)
 text(0x316,(VX+4,BY0+264,BX1-40,BY0+284),0,BOLD10)
 grid('CAPEyes',0x9d82e72,0x312,(VX,BY0+288,BX1-44,BY0+378),6,1)
 place(by_id('CAPEyes',0x9d82e74),0x313,(BX1-38,BY0+288,BX1-6,BY0+320));place(by_id('CAPEyes',0x9d82e73),0x314,(BX1-38,BY0+324,BX1-6,BY0+356))
 snout=by_id('CAPSnout',0x8aa8b216,'Slider');place(snout,0x315,(VX+20,BY0+300,BX1-20,BY0+345))
 picture(0x318,(VX+30,BY0+346,BX1-30,BY0+360))
 place(by_id('CAPFaceBody',0x218491f3),0x311,(BX1-236,BY1-50,BX1-6,BY1-6))
 # advanced: region buttons (left column), region name, slider grid; return
 for n in range(9):  # native Neck (0x800) is a hidden button without text: not offered
  y=BY0+48+n*32;place(cp.native('SetHoursDialog',lambda o:sched.is_button(o)and sched.control(o)==4),0x320+n,(BX0+8,y,BX0+32,y+24));text(0x330+n,(BX0+36,y,BX0+150,y+24),0,REGULAR)
 text(0x32c,(BX0+160,BY0+10,BX1-60,BY0+36),0,BOLD10)
 grid('CAPFBDAdvanced',0x3cf2661,0x32a,(BX0+156,BY0+44,BX1-6,BY1-6),1,5)
 place(by_comment('CASPuck','Return to CAP Basic'),0x32b,(BX1-50,BY0+2,BX1-6,BY0+45))
 # ---- page 3: accessories (collars) + Create a Style (CASHair design button)
 text(0x401,(BX0+12,BY0+6,BX1-8,BY0+26),0,BOLD10)
 grid('CAPCoat',0x5dbcf21,0x400,(BX0+6,BY0+30,BX1-6,BY1-56),4,3)
 place(cp.design_button(),0x402,(BX1-48,BY1-50,BX1-6,BY1-8))
 # ---- page 4: personality (CAPCharacter): traits, voice, biography
 ch='CAPCharacter'
 text(0x50b,(BX0+12,BY0+8,BX1-12,BY0+28),0,BOLD10)
 for n in range(3):x=BX0+150+n*56;place(by_comment(ch,'Traits Slot %d'%(n+1)),0x500+n,(x,BY0+36,x+48,BY0+84))
 place(by_comment(ch,'Add Traits'),0x503,(BX0+150,BY0+92,BX0+178,BY0+120));text(0x504,(BX0+182,BY0+92,BX0+420,BY0+120),0,BOLD10)
 place(by_comment(ch,'Randomize Traits'),0x505,(BX0+330,BY0+40,BX0+372,BY0+82))
 text(0x508,(BX0+12,BY0+140,BX1-12,BY0+160),0,BOLD10)
 place(by_comment(ch,'v1'),0x506,(BX0+30,BY0+170,BX0+68,BY0+208));slider(0x507,(BX0+80,BY0+176,BX1-40,BY0+201))
 text(0x50a,(BX0+12,BY0+228,BX1-12,BY0+248),0,BOLD10)
 panel(0x50c,(BX0+10,BY0+252,BX1-10,BY1-10),'766f8cac65af1d8e',.2)
 place(by_comment(ch,'Bio','TextEdit'),0x509,(BX0+18,BY0+258,BX1-18,BY1-16))
 # ---- accept / cancel in the frame bulge
 sched.ROOT=ROOT;place(sched.cancel(),2,(W-94,H-56,W-65,H-27));place(sched.accept(),1,(W-69,H-70,W-13,H-14))
 for o in c.iter('object'):cp.toggles(o)
 # ---- nesting (deepest first): every control into its view / page box, areas relative to the container
 def nest(container,ids):
  box=next(o for o in c.iter('object')if cid(o)==ROOT+container);bx,by=area(box)[:2]
  kids=own(box,'Children')
  if kids is None:kids=E.SubElement(box,'prop',name='Children',propid='0xeec1b00b',type='object')
  for o in list(c):
   i=cid(o)
   if i is None or i-ROOT not in ids:continue
   a=area(o);set_area(o,(a[0]-bx,a[1]-by,a[2]-bx,a[3]-by));c.remove(o);kids.append(o)
  kids.set('count',str(len(kids)))
 def view(id,r):p=panel(id,r,'');return p
 view(0x2e0,(BX0,BY0,BX1,BY1));view(0x2e1,(BX0,BY0,BX1,BY1));view(0x2e2,(BX0,BY0,BX1,BY1))
 view(0x2e3,(BX0,BY0,BX1,BY1));view(0x2e4,(BX0,BY0,BX1,BY1));view(0x2e5,(BX0,BY0,BX1,BY1));view(0x2e6,(BX0,BY0,BX1,BY1));view(0x2e7,(BX0,BY0,BX1,BY1))
 view(0x3e4,(BX0,BY0,BX0+60,BY1))  # section column: one window hides all six (and their cat twins)
 view(0x3e0,(BX0,BY0,BX1,BY1));view(0x3e1,(BX0,BY0,BX1,BY1));view(0x3e2,(BX0,BY0,BX1,BY1));view(0x3e3,(BX0,BY0,BX1,BY1))
 nest(0x266,{0x267,0x268,0x269})
 nest(0x2e6,{0x266})                                   # marking map
 nest(0x2e7,set(range(0x250,0x25a))|set(range(0x2c0,0x2ca)))   # region buttons
 nest(0x2e3,set(range(0x240,0x24d))|{0x25e,0x25f,0x264,0x265,0x2e6,0x2e7})
 nest(0x2e4,set(range(0x270,0x279)))
 nest(0x2e5,set(range(0x280,0x285)))
 nest(0x2e2,{0x230,0x231,0x232,0x233,0x23f,0x2e3,0x2e4,0x2e5})
 nest(0x2e0,set(range(0x210,0x219))|{0x219,0x21a})
 nest(0x2e1,{0x220,0x221})
 nest(0x3e2,{0x312,0x313,0x314,0x316})                 # eye colours
 nest(0x3e3,{0x315,0x318})                             # nose colour
 nest(0x3e0,{0x30f,0x310,0x311,0x3e2,0x3e3})
 nest(0x3e1,set(range(0x320,0x32d))|set(range(0x330,0x33a)))
 nest(0x3e4,set(range(0x300,0x306))|{TWIN+n for n in range(0x300,0x306)})
 pages={0:{0x100},1:{0x200,0x201,0x2e0,0x2e1,0x2e2},2:{0x3e4,0x3e0,0x3e1},3:{0x400,0x401,0x402},4:set(range(0x500,0x50d))}
 for p,ids in pages.items():nest(0x800+p,ids)
 # TS3 draws the first child on top: reverse every children list (authored back to front).
 for o in g.iter('object'):
  k=own(o,'Children')
  if o.get('cls')=='TabContainer':continue  # tabs are laid out left to right in list order
  if k is not None and any(cid(x)is not None and cid(x)>=ROOT for x in k.findall('object')):k[:]=list(reversed(list(k)));k.set('count',str(len(k.findall('object'))))
 c.set('count',str(len(c)))  # the loop above already reversed the root list
 # Native grids lay out VisibleCols columns whatever their width: keep only the columns that fit (no clipped column).
 for o in g.iter('object'):
  if o.get('cls')!='ItemGrid':continue
  w=area(o);cw=[float(v)for v in own(o,'CellArea').get('value').split(',')];cpad=[float(v)for v in own(o,'CellPadding').get('value').split(',')];gp=[float(v)for v in own(o,'GridPadding').get('value').split(',')]
  hs=own(o,'HorizontalScrolling').get('value')=='True';room=(w[2]-w[0])-gp[0]-gp[2]-(0 if hs else 20);fit=max(1,int(room//(cw[0]+cpad[0]+cpad[2])))
  vc=own(o,'VisibleCols')
  if int(vc.get('value'))>fit:vc.set('value',str(fit))
 ids={cid(o)-ROOT for o in g.iter('object')if cid(o)is not None and ROOT<=cid(o)<ROOT+0x2000}
 return g,ids

def pet_colour():
 """Colour window of the pet pages (coat colour, layer colours, eye colours): CASCompositor's colour buttons 0x60-0x63
 / swatches 0x68-0x6b, its ColorPicker 0x29, CASHairAdvanced's swatches / wheel tabs 0x22 / 0x23 and Save 0x30."""
 NAME2='Elanvr.OpenForBusiness.PetColor';R=0xD0FD5400;W2,H2=380,560
 g,c,panel,_=cp.frame(NAME2,R,W2,H2)
 comp=sched.native_layout('CASCompositor')
 def grab(test):return copy.deepcopy(next(x for x in comp.iter('object')if test(x)))
 def strip(o):
  for n in('WinProcs','Comment'):
   p=own(o,n)
   if p is not None:o.remove(p)
 grp=grab(lambda o:cid(o)==0x12040)
 for x in grp.iter('object'):
  i=cid(x)
  if i in range(0x1202a,0x1202e):ui.prop(x,'ControlID','0xeec1b001','uint32',hex(R+0x60+i-0x1202a))
  if i in range(0x1203a,0x1203e):ui.prop(x,'ControlID','0xeec1b001','uint32',hex(R+0x68+i-0x1203a))
 strip(grp);ui.prop(grp,'ControlID','0xeec1b001','uint32',hex(R+0x6f));set_area(grp,(115,78,265,110));cp.toggles(grp);c.append(grp)
 hair=sched.native_layout('CASHairAdvanced')
 for k,id in enumerate((0x22,0x23)):
  o=copy.deepcopy(next(x for x in hair.iter('object')if cid(x)==id and x.get('cls')=='Sims3IconButton'));a=area(o);w,h=a[2]-a[0],a[3]-a[1]
  strip(o);ui.prop(o,'ControlID','0xeec1b001','uint32',hex(R+id));set_area(o,(150+k*44,124,150+k*44+w,124+h));cp.toggles(o);c.append(o)
 pick=grab(lambda o:cid(o)==0x1200b and o.get('cls')=='ColorPicker');strip(pick)
 ui.prop(pick,'ControlID','0xeec1b001','uint32',hex(R+0x29));set_area(pick,(90,176,289,381));c.append(pick)
 o=grab(lambda o:cid(o)==0x12014);strip(o);ui.prop(o,'ControlID','0xeec1b001','uint32',hex(R+0x30));set_area(o,(178,400,199,420));cp.toggles(o);c.append(o)
 sched.ROOT=R;sched.adopt(c,sched.cancel(),2,(W2-94,H2-56,W2-65,H2-27));sched.adopt(c,sched.accept(),1,(W2-69,H2-70,W2-13,H2-14))
 for o in c.iter('object'):cp.toggles(o)
 c.set('count',str(len(c)));c[:]=list(reversed(list(c)))
 ids={cid(o)-R for o in g.iter('object')if cid(o)is not None and R<=cid(o)<R+0x1000}
 for need in[1,2,8,0x22,0x23,0x29,0x30]+list(range(0x60,0x64))+list(range(0x68,0x6c)):assert need in ids,hex(need)
 return NAME2,g

REQUIRED=[1,2,8,0x20,0x21,0x22,0x30,0x31,0x32,0x33,0x34,0x35,0x36,0x37,0x38,0x40,0x41,0x42,0x44,0x45,0x46,0x47,0x50,0x58,0x70,0x71,0x72,0x73,0x90]+list(range(0x80,0x85))+[0x100]+list(range(0x200,0x202))+list(range(0x210,0x21b))+[0x220,0x221]+list(range(0x230,0x234))+list(range(0x240,0x24d))+list(range(0x250,0x25a))+[0x25e,0x25f]+list(range(0x264,0x26a))+list(range(0x270,0x279))+list(range(0x280,0x285))+list(range(0x2c0,0x2ca))+list(range(0x2e0,0x2e8))+list(range(0x300,0x306))+[0x30f,0x310,0x311,0x312,0x313,0x314,0x315,0x316,0x318]+list(range(0x320,0x329))+[0x32a,0x32b,0x32c]+list(range(0x330,0x339))+[0x3e0,0x3e1,0x3e2,0x3e3,0x400,0x401,0x402]+list(range(0x500,0x50d))+list(range(0x800,0x805))+[0x805]

def main():
 O.mkdir(parents=True,exist_ok=True);out=[]
 import native_image_index as nii
 idx=nii.index()
 g,ids=pet_window()
 missing=[hex(i)for i in REQUIRED if i not in ids];assert not missing,missing
 for i in(0x32,0x33,0x90,0x300,0x301,0x302,0x303,0x304,0x305):assert TWIN+i in ids,hex(TWIN+i)
 for name,graph in[(NAME,g),pet_colour()]:
  E.indent(graph);dest=O/(name+'.xml');E.ElementTree(graph).write(dest,encoding='utf-8',xml_declaration=True)
  used=sorted(set(re.findall(r'2f7d0004:[0-9a-f]{8}:([0-9a-f]{16})',dest.read_text(encoding='utf8'))))
  unknown=[u for u in used if u not in idx and u!=RING];assert not unknown,(name,unknown)
  base=[e for e in read_index(str(PREV),raw_keys=True)if e[0]==0x025c95b6 and e[2]==fnv(name)]
  old=hashlib.sha256(read_resource(str(PREV),base[0],raw_keys=True)).hexdigest()if base else None
  out.append(dict(type=0x025c95b6,group=0,instance=fnv(name),file=dest.name,sha256=sha(dest),name=name,images=len(used),replaces_sha256=old))
  src=B/'ui/pets/layouts/source';src.mkdir(parents=True,exist_ok=True);(src/dest.name).write_bytes(dest.read_bytes())
  print(name,len(used),'images',out[-1]['sha256'][:12])
 (O/'manifest.json').write_text(json.dumps(dict(version='0.40.0',layout=NAME,size=[W,H],base=ROOT,twin_offset=TWIN,resources=out),indent=1),encoding='utf8')
if __name__=='__main__':main()
