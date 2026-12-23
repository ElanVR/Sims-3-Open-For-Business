"""0.40.2 (user 20/12/2026: "Podrias hacer que se puedan crear cachorros?"): the 0.40.1 layout builder with the puppy /
kitten age button, built against the installed 0.40.1 package (every replaced resource names its 0.40.1 hash).
0.40.1 (user 20/12/2026: "mejora el UI y diselo de manera esttica y que se vea bien integrada"; after the first
foto review: "hay un montn de errores visuales"): same controls as 0.40.0, re-laid out. Collar tab silhouette (cut from
the CAPPetSheet Accessories art); coat / fur / shape section tabs attach to an inset plate as in CAS, the Advanced bar
bottom right of it; every grid is sized to whole native cells (native cell sizes kept: smaller cells overflow their art)
and centred; advanced coat page in a layer column (list + tool column, colours, opacity, rotation) and a marking column
(grid 2 x 2, 120 px map / region boxes) with nothing past the page; shape sliders on a plate; no repeated titles
(eye colour row "Cambiar color", nose colour titled, empty accessories subtitle).

0.40.0 pet purchase window with everything the TS3 pet CAS does (user 20/12/2026: "adapta la ui que ya tenemos para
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
O=Path('D:/TS3_Modding_Build/OFB/pet_cas_ui_0_40_2')
PREV=Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.40.1/Elanvr_OpenForBusiness_TS3.package')
from dbpf import read_index,read_resource
PORT=Path('D:/TS3_Modding_Build/OFB/pet_buy_ui_0_32_3/ui/Elanvr.OpenForBusiness.PetShop.Select.xml');PORT_ROOT=0xd0fcb000
ROOT=0xD0FCE000;NAME='Elanvr.OpenForBusiness.PetShop.NativeSelect';TWIN=0x1000
W,H=900,640;PT,PB=96,566;LX0,LX1,RX0,RX1=22,300,310,865
NAVY='0xff0b246e';TITLE='0xff004479';REGULAR='0x062ead04';BOLD10='0x062eae06';BOLD11='0x062eae08'
RING='%016x'%fnv('Elanvr.OFB.PetNative0385.camera_ring')
COLLAR_NAME='Elanvr.OFB.PetCas0401.collar_tab';COLLAR='%016x'%fnv(COLLAR_NAME);COLLAR_PNG=B/'ui/pets/art/collar_tab_32.png'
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
 place(by_comment('CASPuck','Undo',None,0),0x34,(30,PB-59,72,PB-32));place(by_comment('CASPuck','Redo',None,0),0x35,(74,PB-59,116,PB-32))
 for k,(cm,id)in enumerate((('Randomize Sim',0x36),('Randomize Face',0x37),('Randomize Coat',0x38))):
  x=184+k*36;place(by_comment('CAPPetSheet',cm),id,(x,PB-137,x+34,PB-103))
 puck=sched.native_layout('CABPuck');pcx,pcy=(LX0+LX1)//2,PB-46
 panel(0x806,(pcx-43,pcy-43,pcx+41,pcy+41),RING,0,1);x0,y0=pcx-36,pcy-36
 for id,t in((0x72,'Zoom in'),(0x73,'Zoom Out'),(0x70,'Rotate Left'),(0x71,'RotateRight')):
  o=copy.deepcopy(next(x for x in puck.iter('object')if comment(x)==t and'Button'in x.get('cls')));a=area(o)
  place(o,id,(x0+a[0]-13,y0+a[1]-48,x0+a[2]-13,y0+a[3]-48))
 panel(0,(pcx-6,pcy-6,pcx+6,pcy+6),full('b3c22355','CABPuck'),0,1)
 # ages (0.40.1): puppy / kitten (the Adult button with a smaller silhouette: TS3 CAS has no young-pet button, the game
 # makes young pets for adoption and births), adult, elder, in the row above the camera ring
 def young(o):
  for sc in o.iter('prop'):
   if sc.get('name')=='Scale'and sc.get('type')=='float':sc.set('value','%g'%(float(sc.get('value'))*.72))
  return o
 for k,(cm,id)in enumerate((('Adult',0x39),('Adult',0x32),('Elder',0x33))):
  r=(32+k*38,PB-137,68+k*38,PB-101)
  place(young(by_comment('CAPBasics',cm,None,0))if id==0x39 else by_comment('CAPBasics',cm,None,0),id,r)
  twin(young(by_comment('CAPBasics',cm,None,1))if id==0x39 else by_comment('CAPBasics',cm,None,1),id,r)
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
 acc=COLLAR  # white collar silhouette cut from the CAPPetSheet Accessories art (ui/pets/art/collar_tab_32.png)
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
 BX0,BY0,BX1,BY1=RX0+10,PT+40,RX1-10,PB-8;PW,PH=BX1-BX0,BY1-BY0
 def P(x0,y0,x1,y1):return(BX0+x0,BY0+y0,BX0+x1,BY0+y1)   # page-relative rectangle
 def fit(layout,i,id,x0,x1,y,cols,rows,cell=None,center=True):
  """Native grid sized to exactly cols x rows native cells (step = cell + padding, grid padding, 20 px scroll bar),
  centred between x0 and x1 (page coordinates)."""
  o=by_id(layout,i,'ItemGrid');v=lambda n:[float(t)for t in own(o,n).get('value').split(',')]
  cw=list(cell)if cell else v('CellArea');cp_=v('CellPadding');gp=v('GridPadding');hs=own(o,'HorizontalScrolling').get('value')=='True'
  w=gp[0]+gp[2]+cols*(cw[0]+cp_[0]+cp_[2])+(0 if hs else 20);h=gp[1]+gp[3]+rows*(cw[1]+cp_[1]+cp_[3])+(18 if hs else 0)
  x=x0+((x1-x0)-w)/2 if center else x0
  return grid(layout,i,id,P(x,y,x+w,y+h),cols,rows,cell)
 for page in range(5):panel(0x800+page,(BX0,BY0,BX1,BY1),WHITE)
 # Design (0.40.1): every page keeps an 8 px margin; CAS section tabs (Coat / Fur, the six shape sections) stand in a
 # column on the left and attach to an inset plate (as in CAS, where they hang off the panel); the Advanced bar sits
 # bottom right of the plate; grids are sized to whole native cells and centred.
 TABX=6;PLX=54   # tab column / plate left edge
 ADV=(PW-196,PH-50,PW-14,PH-8)
 # ---- page 0: breeds, 3 x 3 centred
 fit('CAPBreeds',0xb5b95102,0x100,0,PW,(PH-347)/2,3,3)
 # ---- page 1: coat. Tabs 0x200 / 0x201; views 0x2e0 coat, 0x2e1 fur shape, 0x2e2 advanced (whole page).
 place(by_id('CAPCCMBasic',0x5db9c03,'Sims3IconButton'),0x200,P(TABX,8,TABX+50,58));place(by_id('CAPCCMBasic',0x5db9c06,'Sims3IconButton'),0x201,P(TABX,56,TABX+50,106))
 panel(0x2e8,P(PLX,4,PW-4,PH-4),PLATE,.3)
 text(0x219,P(PLX+12,10,PW-160,34),0,BOLD10)
 for k,(i,id)in enumerate(((0x5dbcf32,0x212),(0x5dbcf31,0x213),(0x5dbb90c,0x214),(0x5dbb90f,0x211))):
  x=PW-142+k*32;place(by_id('CAPCoat',i),id,P(x,8,x+28,36))
 fit('CAPCoat',0x5dbcf21,0x210,PLX+2,PW-4,38,3,2)
 text(0x21a,P(PLX+12,266,PW-12,286),0,BOLD10)
 fit('CAPCoat',0x5dbcf22,0x215,PLX+8,PW-90,288,6,1,center=False)
 place(by_id('CAPCoat',0x5dbb950),0x216,P(PW-78,300,PW-46,332));place(by_id('CAPCoat',0x5dbb903),0x217,P(PW-42,300,PW-10,332))
 place(by_id('CAPCoat',0x5dbb90d),0x218,P(*ADV))
 panel(0x2e9,P(PLX,4,PW-4,PH-4),PLATE,.3)
 fit('CAPFurShapes',0x6dbcf21,0x220,PLX+2,PW-4,10,3,3)
 place(by_id('CAPFurShapes',0x6dbb90d),0x221,P(*ADV))
 # Advanced coat (CAPCCMAdvanced): mode buttons, title, return; the page is split in a layer column and a marking column.
 adv='CAPCCMAdvanced'
 for k,(i,id)in enumerate(((0xbdfa014,0x230),(0xbdfa013,0x231),(0xbdfa012,0x232))):x=8+k*40;place(by_id(adv,i,'Sims3IconButton'),id,P(x,6,x+38,39))
 text(0x23f,P(134,10,PW-60,36),0,BOLD10)
 place(by_comment('CASPuck','Return to CAP Basic'),0x233,P(PW-52,2,PW-8,45))
 # layers (0x2e3): layer list with its tool column, layer colours, opacity / rotation; right: markings / regions,
 # filter, marking grid, marking map (or the region boxes).
 grid(adv,0xbdfa101,0x240,P(8,50,196,284),1,4)
 for k,(o,id)in enumerate(((by_id(adv,0xbdfa10f),0x241),(sched.copy_button(),0x242),(by_id(adv,0xbdfa103),0x243))):place(o,id,P(204,52+k*32,232,80+k*32))
 def glass(icon):
  o=by_id(adv,0xbdfa10f);set_icon(o,icon);s=o.find(".//object[@cls='IconDrawable']/prop[@name='Scale']");s.set('value','%g'%(float(s.get('value'))*.4));return o
 place(glass(full('c6fb5bc7','EditTownPlaceDialog')),0x244,P(204,160,232,188));place(glass(full('71856d48','EditTownPlaceDialog')),0x245,P(204,192,232,220))
 grid(adv,0xbdfa105,0x246,P(8,292,172,326),6,1)
 place(by_id(adv,0xbdfa106),0x247,P(178,296,204,322));place(by_id(adv,0xbdfa107),0x248,P(208,296,234,322))
 text(0x25e,P(10,336,80,360),0,BOLD10);slider(0x264,P(82,336,240,361))
 text(0x25f,P(10,368,80,392),0,BOLD10);slider(0x265,P(82,368,240,393))
 MX=250
 place(by_id(adv,0xbdfa010,'Sims3IconButton'),0x249,P(MX+4,48,MX+42,81));place(by_id(adv,0xbdfa011,'Sims3IconButton'),0x24a,P(MX+44,48,MX+82,81));place(by_id(adv,0xbdfa004),0x24b,P(PW-36,50,PW-8,78))
 fit(adv,0xbdfa005,0x24c,MX,PW,86,2,2)
 lim=P(MX+88,292,MX+88+110,402)
 panel(0x266,(lim[0]-6,lim[1]-4,lim[2]+6,lim[3]+4),PLATE,.3)
 picture(0x267,lim,'84a4ffcf4e4e7152');picture(0x268,lim,'e5332660cea829b7')
 panel(0x269,(lim[0]+30,lim[1]+30,lim[0]+80,lim[1]+80),'79a2d85ca2b8e569',.3,2,'0x00002003')
 for n in range(10):
  x=MX+2+(n%2)*136;y=288+(n//2)*24
  place(cp.native('SetHoursDialog',lambda o:sched.is_button(o)and sched.control(o)==4),0x250+n,P(x,y,x+22,y+22));text(0x2c0+n,P(x+26,y,x+134,y+22),0,REGULAR)
 # blends (0x2e4): blend grid 6 x 2 centred, then total / density / curl size / curls in two columns.
 fit(adv,0xbdfa115,0x270,0,PW,48,6,2)
 for k,id in enumerate((0x271,0x273,0x275,0x277)):
  x=16+(k%2)*262;y=284+(k//2)*60;text(id+1,P(x,y,x+244,y+20),0,BOLD10);slider(id,P(x,y+22,x+244,y+47))
 # coats (0x2e5): 3 x 3 coats, filter / delete / share / save in a column.
 fit(adv,0xbdfa117,0x280,8,PW-40,48,3,3,center=False)
 for k,(i,id)in enumerate(((0xbdfa004,0x281),(0xbdfa003,0x282),(0xbdfa002,0x283),(0xbdfa001,0x284))):place(by_id(adv,i),id,P(PW-36,52+k*34,PW-8,80+k*34))
 # ---- page 2: shape. Section tabs (dog / cat icon sets) in view 0x3e4; view 0x3e0: plate, section name, presets
 # (3 rows; 2 with the eye / nose colour block), Advanced; view 0x3e1: region boxes, region name, sliders.
 fbd=sched.native_layout('CAPFBDBasic')
 def section(window_id,name):
  win=next(x for x in fbd.iter('object')if cid(x)==window_id);return copy.deepcopy(next(x for x in win.iter('object')if comment(x)==name))
 for n,name in enumerate(('Face & Body','Body','Face','Eyes','Snout','Ears')):
  r=P(TABX,8+n*48,TABX+50,58+n*48);place(section(0x40f22202,name),0x300+n,r);twin(section(0x40f22203,name),0x300+n,r)
 panel(0x3e5,P(PLX,4,PW-4,PH-4),PLATE,.3)
 text(0x30f,P(PLX+12,10,PW-12,34),0,BOLD10)
 fit('CAPFaceBody',0x218491f2,0x310,PLX+2,PW-4,36,3,3)
 text(0x316,P(PLX+12,280,PW-12,298),0,BOLD10)
 fit('CAPEyes',0x9d82e72,0x312,PLX+8,PW,300,2,1,center=False)
 place(by_id('CAPEyes',0x9d82e74),0x313,P(PLX+258,312,PLX+290,344));place(by_id('CAPEyes',0x9d82e73),0x314,P(PLX+294,312,PLX+326,344))
 text(0x319,P(PLX+12,280,PW-12,298),0,BOLD10)
 snout=by_id('CAPSnout',0x8aa8b216,'Slider');place(snout,0x315,P(PLX+24,302,PW-30,347))
 picture(0x318,P(PLX+34,348,PW-40,362))
 place(by_id('CAPFaceBody',0x218491f3),0x311,P(*ADV))
 # advanced: region boxes (left), region name + return, slider grid on a plate
 for n in range(9):  # native Neck (0x800) is a hidden button without text: not offered
  y=52+n*36;place(cp.native('SetHoursDialog',lambda o:sched.is_button(o)and sched.control(o)==4),0x320+n,P(14,y,38,y+24));text(0x330+n,P(44,y,156,y+24),0,REGULAR)
 panel(0x3e6,P(160,48,PW-4,PH-4),PLATE,.3)
 text(0x32c,P(160,12,PW-56,38),1,BOLD10)
 grid('CAPFBDAdvanced',0x3cf2661,0x32a,P(160+(PW-164-300)/2,54,160+(PW-164-300)/2+300,PH-10),1,6)
 place(by_comment('CASPuck','Return to CAP Basic'),0x32b,P(PW-52,2,PW-8,45))
 # ---- page 3: accessories: Create a Style top right, collars 3 x 3 centred
 text(0x401,P(14,10,PW-60,34),0,BOLD10)
 place(cp.design_button(),0x402,P(PW-46,4,PW-8,42))
 fit('CAPCoat',0x5dbcf21,0x400,0,PW,46,3,3)
 # ---- page 4: personality (CAPCharacter): traits, voice, biography
 ch='CAPCharacter'
 text(0x50b,(BX0+16,BY0+10,BX1-12,BY0+30),0,BOLD10)
 for n in range(3):x=BX0+24+n*60;place(by_comment(ch,'Traits Slot %d'%(n+1)),0x500+n,(x,BY0+38,x+52,BY0+90))
 place(by_comment(ch,'Randomize Traits'),0x505,(BX0+210,BY0+44,BX0+252,BY0+86))
 place(by_comment(ch,'Add Traits'),0x503,(BX0+26,BY0+98,BX0+54,BY0+126));text(0x504,(BX0+60,BY0+98,BX0+300,BY0+126),0,BOLD10)
 text(0x508,(BX0+16,BY0+142,BX1-12,BY0+162),0,BOLD10)
 place(by_comment(ch,'v1'),0x506,(BX0+24,BY0+168,BX0+62,BY0+206));slider(0x507,(BX0+74,BY0+175,BX0+360,BY0+200))
 text(0x50a,(BX0+16,BY0+218,BX1-12,BY0+238),0,BOLD10)
 panel(0x50c,(BX0+14,BY0+244,BX1-14,BY1-12),PLATE,.3)
 place(by_comment(ch,'Bio','TextEdit'),0x509,(BX0+24,BY0+252,BX1-24,BY1-20))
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
 view(0x3e4,(BX0,BY0,BX0+PLX+2,BY1))  # section column: one window hides all six (and their cat twins)
 view(0x3e0,(BX0,BY0,BX1,BY1));view(0x3e1,(BX0,BY0,BX1,BY1));view(0x3e2,(BX0,BY0,BX1,BY1));view(0x3e3,(BX0,BY0,BX1,BY1))
 nest(0x266,{0x267,0x268,0x269})
 nest(0x2e6,{0x266})                                   # marking map
 nest(0x2e7,set(range(0x250,0x25a))|set(range(0x2c0,0x2ca)))   # region buttons
 nest(0x2e3,set(range(0x240,0x24d))|{0x25e,0x25f,0x264,0x265,0x2e6,0x2e7})
 nest(0x2e4,set(range(0x270,0x279)))
 nest(0x2e5,set(range(0x280,0x285)))
 nest(0x2e2,{0x230,0x231,0x232,0x233,0x23f,0x2e3,0x2e4,0x2e5})
 nest(0x2e0,set(range(0x210,0x219))|{0x219,0x21a,0x2e8})
 nest(0x2e1,{0x220,0x221,0x2e9})
 nest(0x3e2,{0x312,0x313,0x314,0x316})                 # eye colours
 nest(0x3e3,{0x315,0x318,0x319})                             # nose colour
 nest(0x3e0,{0x3e5,0x30f,0x310,0x311,0x3e2,0x3e3})
 nest(0x3e1,set(range(0x320,0x32d))|set(range(0x330,0x33a))|{0x3e6})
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
  if not hs:
   rows=max(1,int(((w[3]-w[1])-gp[1]-gp[3])//(cw[1]+cpad[1]+cpad[3])));vr=own(o,'VisibleRows')
   if int(vr.get('value'))>rows:vr.set('value',str(rows))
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

REQUIRED=[1,2,8,0x20,0x21,0x22,0x30,0x31,0x32,0x33,0x34,0x35,0x36,0x37,0x38,0x39,0x40,0x41,0x42,0x44,0x45,0x46,0x47,0x50,0x58,0x70,0x71,0x72,0x73,0x90]+list(range(0x80,0x85))+[0x100]+list(range(0x200,0x202))+list(range(0x210,0x21b))+[0x220,0x221]+list(range(0x230,0x234))+list(range(0x240,0x24d))+list(range(0x250,0x25a))+[0x25e,0x25f]+list(range(0x264,0x26a))+list(range(0x270,0x279))+list(range(0x280,0x285))+list(range(0x2c0,0x2ca))+list(range(0x2e0,0x2e8))+list(range(0x300,0x306))+[0x30f,0x310,0x311,0x312,0x313,0x314,0x315,0x316,0x318,0x319,0x2e8,0x2e9,0x3e5,0x3e6]+list(range(0x320,0x329))+[0x32a,0x32b,0x32c]+list(range(0x330,0x339))+[0x3e0,0x3e1,0x3e2,0x3e3,0x400,0x401,0x402]+list(range(0x500,0x50d))+list(range(0x800,0x805))+[0x805]

def main():
 O.mkdir(parents=True,exist_ok=True);out=[]
 import native_image_index as nii
 idx=nii.index()
 g,ids=pet_window()
 missing=[hex(i)for i in REQUIRED if i not in ids];assert not missing,missing
 for i in(0x32,0x33,0x39,0x90,0x300,0x301,0x302,0x303,0x304,0x305):assert TWIN+i in ids,hex(TWIN+i)
 for name,graph in[(NAME,g),pet_colour()]:
  E.indent(graph);dest=O/(name+'.xml');E.ElementTree(graph).write(dest,encoding='utf-8',xml_declaration=True)
  used=sorted(set(re.findall(r'2f7d0004:[0-9a-f]{8}:([0-9a-f]{16})',dest.read_text(encoding='utf8'))))
  unknown=[u for u in used if u not in idx and u not in(RING,COLLAR)];assert not unknown,(name,unknown)
  base=[e for e in read_index(str(PREV),raw_keys=True)if e[0]==0x025c95b6 and e[2]==fnv(name)]
  old=hashlib.sha256(read_resource(str(PREV),base[0],raw_keys=True)).hexdigest()if base else None
  out.append(dict(type=0x025c95b6,group=0,instance=fnv(name),file=dest.name,sha256=sha(dest),name=name,images=len(used),replaces_sha256=old))
  src=B/'ui/pets/layouts/source';src.mkdir(parents=True,exist_ok=True);(src/dest.name).write_bytes(dest.read_bytes())
  print(name,len(used),'images',out[-1]['sha256'][:12])
 png=O/(COLLAR_NAME+'.png');png.write_bytes(COLLAR_PNG.read_bytes())
 cb=[e for e in read_index(str(PREV),raw_keys=True)if e[0]==0x2f7d0004 and e[2]==int(COLLAR,16)]
 out.append(dict(type=0x2f7d0004,group=0,instance=int(COLLAR,16),file=png.name,sha256=sha(png),name=COLLAR_NAME,replaces_sha256=hashlib.sha256(read_resource(str(PREV),cb[0],raw_keys=True)).hexdigest()if cb else None))
 (O/'manifest.json').write_text(json.dumps(dict(version='0.40.2',layout=NAME,size=[W,H],base=ROOT,twin_offset=TWIN,resources=out),indent=1),encoding='utf8')
if __name__=='__main__':main()
