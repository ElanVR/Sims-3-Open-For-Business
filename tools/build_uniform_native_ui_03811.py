"""Native "Planificar uniforme de trabajo" window: the employee uniform planner rebuilt with TS3 art (0.38.11).

User request (8/12/2026, after the native clothing windows and the 0.38.10 thumbnail fix): "ahora haz lo
mismo con la interfaz de Planificar Uniforme de Trabajo". Same family as the pet, salon and clothing
windows (712x536, two blue panels sharing top and bottom, title glow, accept / cancel in the frame bulge,
right panel ending at W-35) and the SAME relative control IDs as Elanvr.OpenForBusiness.Uniform, so
BusinessUniformDialog keeps one controller. TS2 skeleton kept (EP3 ABBA6500): the Sim on the left, the
create / saved switch at the top of the right side, the seven outfit categories as a vertical column of
tabs at the left of the grid, the garment type, save and delete over the grid. Every image is installed
TS3 artwork referenced by key (plus the camera ring already in the package); native objects are
deep-copied from the game's layouts, with patterns the user already approved in other windows:
- frame, title glow, blue panels, white card, tiles, preview plate: as the salon / clothing windows
- title and the employee (or uniform) name under it: as the salon's customer name
- preview: the 3D scene on the HUDPetAdoptionEntry plate and the CAS camera puck (approved ring)
- create / saved: the adoption dialog's skewer tabs on the right panel's top left edge (as Buy's store / cart)
  with CAS's everyday-clothing icon and CAS's save icon
- outfit categories: CAS Physical tab buttons as vertical folder tabs (as the salon), with TS3's own white
  CAS icons: hair, everyday, formal, underwear (see UNDERWEAR), sleepwear, swimwear, athletic;
  in Saved the column is hidden and BusinessUniformDialog stretches the card over it (40 px)
- garment type: CAS clothing category buttons (tops, bottoms, outfits, shoes; TS2 reached shoes by
  pressing bottoms twice, approved on its own button in the clothing windows)
- save / delete: CAS clothing panel's own Save and Delete glass buttons
- tiles 4 x 3 (square, as the salon); pages: ItemGrid arrows and "n / m" (TS2 slider 0x60 gone)
No authored art, no CAS frames. Controls new to this window (the name stays 0x07, as TS2):
0x23 (shoes), 0x34 (tab container), 0x58 (3D loading text), twelve tiles 0x100-0x10B / 0x120-0x12B.

Writes D:/TS3_Modding_Build/OFB/uniform_native_ui_0_38_11/{layout xml, manifest.json} and
ui/employees/uniforms/layouts/source/ (copy of the layout).
"""
from pathlib import Path
import sys,json,hashlib,copy,re,xml.etree.ElementTree as E
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B/'tools'),str(B)]
import build_business_layouts as ui
import build_business_schedule_ui_0381 as sched
from package_mod import fnv
O=Path('D:/TS3_Modding_Build/OFB/uniform_native_ui_0_38_11')
# The shipped TS2-port layout (0.38.10 release): its 0x50 is the SceneMgrWindow the 3D preview needs.
RELEASE=Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.38.10/Elanvr_OpenForBusiness_TS3.package')
RELEASE_SHA='369a01325d8c3ae0e81bc7e6ea0c37ff4544d8b67ebe206683a630a21b2e9c37';PORT_ROOT=0xd0fba000
ROOT=0xD0FD9000;NAME='Elanvr.OpenForBusiness.Uniform.NativeSelect';VERSION='0.38.11'
W,H=712,536
NAVY='0xff0b246e';TITLE='0xff004479';REGULAR='0x062ead04';BOLD10='0x062eae06';BOLD11='0x062eae08'
RING='%016x'%fnv('Elanvr.OFB.PetNative0385.camera_ring')
# Category icons (white 32 px CAS icons) in BusinessUniformDialog.Categories order. TS3's CAS has no
# underwear category and no underwear icon: the user chose the swimwear icon (8/12/2026: "Icono de bañador de TS3").
HAIR,EVERYDAY,FORMAL,SLEEP,SWIM,ATHLETIC='5ad9998ca3b21f46','7b8b12ed7c11fe3a','f7b61e9d63b6292a','55560e9cfc1058a1','450f4529e695124a','17111989125ac0a1'
UNDERWEAR=SWIM
ICONS=[HAIR,EVERYDAY,FORMAL,UNDERWEAR,SLEEP,SWIM,ATHLETIC]
SAVE='9cdfe20dc5f7e33d'  # CASClothingCategory "Save" icon: the saved-uniforms tab
def sha(p):return hashlib.sha256(Path(p).read_bytes()).hexdigest()
own=sched.own_prop
def cid(o):p=own(o,'ControlID');return int(p.get('value'),0)if p is not None else None
def comment(o):p=own(o,'Comment');return(p.get('value')or'')if p is not None else''
def set_icon(o,key):o.find(".//object[@cls='IconDrawable']/prop[@name='Image']").set('key',ui.imagekey(key));return o
def shipped_port():
 import dbpf
 assert hashlib.sha256(RELEASE.read_bytes()).hexdigest()==RELEASE_SHA,'0.38.10 release changed'
 es=dbpf.read_index(str(RELEASE));e,=[e for e in es if e[0]==0x025c95b6 and e[2]==fnv('Elanvr.OpenForBusiness.Uniform')]
 return E.ElementTree(E.fromstring(dbpf.read_resource(str(RELEASE),e).decode('utf-8-sig')))
def main():
 O.mkdir(parents=True,exist_ok=True);port=shipped_port()
 ui.ROOT=ROOT;g,c=ui.layout(NAME,0,W,H,dialog=True);sched.native_root(g.find('object'))
 def place(o,id,area):
  sched.ROOT=ROOT;o=sched.adopt(c,o,id,area);g2=own(o,'ButtonGroupID')
  if g2 is not None:g2.set('value','0')
  return o
 def text(id,r,align=0,font=REGULAR,color=NAVY):
  n=ui.node(c,'Text',id,r);ui.prop(n,'HorizontalAlign','0x6f43fccf','uint32',align);ui.prop(n,'VerticalAlign','0x6f43fcd0','uint32',1)
  ui.prop(n,'TextFont','0xeec1b00e','uint32',font);ui.prop(n,'TextColor','0x6f43fccd','uint32',color);ui.prop(n,'WindowFlags','0xeec1b000','uint32','0x2013')
  ui.prop(n,'WordWrap','0x6f43fcd1','uint32',0);ui.prop(n,'Overflow','0x6f43fcd2','uint32',2);return n
 def panel(id,r,image,border=.333333343,scale=2):
  n=ui.node(c,'Window',id,r);ui.prop(n,'WindowFlags','0xeec1b000','uint32','0x00002013');ui.prop(n,'FillColor','0xeec1b006','uint32','0x00000000')
  p=E.SubElement(n,'prop',name='FillDrawable',propid='0xeec1b007',type='object');d=E.SubElement(p,'object',cls='StdDrawable',clsid='0xb03c196f')
  p=E.SubElement(d,'prop',name='Image',propid='0x0f3ac75e',type='image',count='8')
  for k in range(8):E.SubElement(p,'value',type='image',key=ui.imagekey(image)if k==0 and image else'')
  ui.prop(d,'ScaleType','0xef3c000a','uint32',scale);ui.prop(d,'ScaleFactor','0xef3c000b','pointf','1,1')
  p=E.SubElement(d,'prop',name='ScaleArea',propid='0xef3c000c',type='struct');s=E.SubElement(p,'struct',cls='Borders',clsid='Borders')
  b=border if isinstance(border,tuple)else(border,)*4
  for k,side in enumerate(('Left','Top','Right','Bottom'),1):ui.prop(s,side,str(k),'float',b[k-1])
  return n
 def picture(id,r,key=''):n=ui.picture(c,id,r,key);ui.prop(n,'WindowFlags','0xeec1b000','uint32','0x2013');return n
 def button(id,r,states,border=.333333343,scale=2):
  n=ui.node(c,'Button',id,r);n.remove(own(n,'ButtonDrawable'));ui.prop(n,'Caption','0xeec1b00a','string','')
  p=E.SubElement(n,'prop',name='ButtonDrawable',propid='0xeec1b007',type='object');d=E.SubElement(p,'object',cls='StdDrawable',clsid='0xb03c196f')
  images=E.SubElement(d,'prop',name='Image',propid='0x0f3ac75e',type='image',count='8')
  for k in range(8):E.SubElement(images,'value',type='image',key=ui.imagekey(states[k])if states[k]else'')
  ui.prop(d,'ScaleType','0xef3c000a','uint32',scale);ui.prop(d,'ScaleFactor','0xef3c000b','pointf','1,1')
  q=E.SubElement(d,'prop',name='ScaleArea',propid='0xef3c000c',type='struct');s=E.SubElement(q,'struct',cls='Borders',clsid='Borders')
  b=border if isinstance(border,tuple)else(border,)*4
  for k,side in enumerate(('Left','Top','Right','Bottom'),1):ui.prop(s,side,str(k),'float',b[k-1])
  ui.prop(n,'ButtonType','0xeec1d003','uint32',2);ui.prop(n,'SoundGroup','0xeec1b010','uint32',2);return n
 def from_port(id,area):
  o=copy.deepcopy(next(x for x in port.iter('object')if cid(x)==PORT_ROOT+id));ui.prop(o,'ControlID','0xeec1b001','uint32',hex(ROOT+id));ui.prop(o,'Area','0xeec1b005','rectf',','.join(map(str,area)));c.append(o);return o
 keys={}
 def full(prefix,layout):
  if prefix in keys:return keys[prefix]
  s=E.tostring(sched.native_layout(layout),encoding='unicode');m=sorted(set(re.findall(r'2f7d0004:[0-9a-f]{8}:(%s[0-9a-f]{%d})'%(prefix,16-len(prefix)),s)))
  assert len(m)==1,(prefix,layout,m);keys[prefix]=m[0];return m[0]
 def first(layout,test):return copy.deepcopy(next(x for x in sched.native_layout(layout).iter('object')if test(x)))
 def by_comment(layout,name,cls='Sims3IconButton'):return first(layout,lambda o:comment(o)==name and o.get('cls')==cls)
 TILE=[full(k,'HUDPetAdoptionEntry')for k in('5308a4fe','5308a4fe','d5e78466','91c7e498','91c7e498','5308a4fe','91c7e498','91c7e498')]
 PLATE=full('bd966270','HUDPetAdoptionEntry')
 BLUE=full('c23fc72b','HUDPetAdoptionDialog');WHITE=full('35fd137c','HUDPetAdoptionDialog')
 SMOOTH=(.333333343,.05,.333333343,.05)
 PT,PB=96,H-74;LX0,LX1,RX0,RX1=22,262,270,W-35
 # Back to front (reversed at the end: TS3 draws the first child on top).
 # Title glow: title and the employee / uniform name under it (TS2 showed the name under the Sim).
 panel(0,(150,2,W-150,54),full('54c62bb0','HUDPetAdoptionDialog'))
 text(8,(170,6,W-170,32),1,BOLD11,TITLE);text(7,(170,29,W-170,49),1,REGULAR,TITLE)
 # Left: the 3D preview on the thumbnail plate, the camera puck under it.
 panel(0x700,(LX0,PT,LX1,PB),BLUE,SMOOTH)
 panel(0x705,(LX0+10,PT+10,LX1-10,PB-94),PLATE,.3)
 scene=from_port(0x50,(LX0+14,PT+14,LX1-14,PB-98));assert scene.get('cls')=='SceneMgrWindow',scene.get('cls')
 text(0x58,(LX0+14,PT+14,LX1-14,PB-98),1,REGULAR)
 puck=sched.native_layout('CABPuck');pcx,pcy=(LX0+LX1)//2,PB-46
 panel(0x806,(pcx-43,pcy-43,pcx+41,pcy+41),RING,0,1)
 x0,y0=pcx-36,pcy-36
 # Zoom in = detail (0x70), zoom out = whole body (0x71), rotate 0x72 / 0x73, as the other native windows.
 for id,name in((0x70,'Zoom in'),(0x71,'Zoom Out'),(0x72,'Rotate Left'),(0x73,'RotateRight')):
  o=copy.deepcopy(next(x for x in puck.iter('object')if comment(x)==name and'Button'in x.get('cls')));a=[float(v)for v in own(o,'Area').get('value').split(',')]
  place(o,id,(x0+a[0]-13,y0+a[1]-48,x0+a[2]-13,y0+a[3]-48))
 panel(0,(pcx-6,pcy-6,pcx+6,pcy+6),full('b3c22355','CABPuck'),0,1)
 # Right: the page panel, create / saved tabs on its top edge, the categories under the card's left edge.
 panel(0x701,(RX0,PT,RX1,PB),BLUE,SMOOTH)
 adoption=sched.native_layout('HUDPetAdoptionDialog')
 box=copy.deepcopy(next(x for x in adoption.iter('object')if x.get('cls')=='TabContainer'));kids=own(box,'Children');proto=kids.findall('object')[0]
 for k in list(kids):kids.remove(k)
 for name in('TooltipText','Comment'):
  q=own(box,name)
  if q is not None:box.remove(q)
 # Create / saved on the panel's top left edge, as the other native windows (user 8/12: "por qué las tabs
 # están a la derecha y no a la izquierda como las otras UI?"; TS2 had them at the top right).
 ui.prop(box,'ControlID','0xeec1b001','uint32',hex(ROOT+0x34));ui.prop(box,'Area','0xeec1b005','rectf','%d,%d,%d,%d'%(RX0+12,PT-38,RX0+112,PT+11))
 for n,icon in enumerate((EVERYDAY,SAVE)):
  t=copy.deepcopy(proto)
  for name in('TooltipText','Comment'):
   q=own(t,name)
   if q is not None:t.remove(q)
  ui.prop(t,'ControlID','0xeec1b001','uint32',hex(ROOT+0x30+n));ui.prop(t,'Area','0xeec1b005','rectf','%d,0,%d,42'%(n*50,n*50+50));own(t,'Icon').set('key',ui.imagekey(icon))
  kids.append(t)
 kids.set('count',str(len(kids)));c.append(box)
 for n,icon in enumerate(ICONS):
  place(set_icon(first('CASPhysical',lambda o:comment(o)=='Hair'and o.get('cls')=='Sims3IconButton'),icon),0x40+n,(278,PT+44+n*44,328,PT+94+n*44))
 CX0,CY0,CX1,CY1=320,PT+40,RX1-10,PB-8
 assert PT+94+6*44<=CY1,'category tabs below the card'
 panel(0x800,(CX0,CY0,CX1,CY1),WHITE)
 # Card, row 1: garment type (CAS clothing categories); save (create mode) / delete (saved mode) at the
 # right end, the CAS clothing panel's own glass buttons, in the same place (one is shown at a time).
 cats=sched.native_layout('CASClothingCategory')
 for n,name in enumerate(('TOPS','BOTTOMS','OUTFITS','SHOES')):
  o=copy.deepcopy(next(x for x in cats.iter('object')if comment(x)==name and x.get('cls')=='Sims3IconButton'))
  place(o,0x20+n,(CX0+10+n*40,CY0+8,CX0+52+n*40,CY0+50))
 ry=CY0+29
 place(by_comment('CASClothingCategory','Save'),0x32,(CX1-44,ry-16,CX1-12,ry+16))
 place(by_comment('CASClothingCategory','Delete'),0x33,(CX1-44,ry-16,CX1-12,ry+16))
 # Twelve tiles, 4 x 3, then the pager (as the salon).
 GX=CX0+((CX1-CX0)-322)//2
 for n in range(12):
  x=GX+(n%4)*82;y=CY0+58+(n//4)*76
  button(0x100+n,(x,y,x+76,y+72),TILE,.3);picture(0x120+n,(x+6,y+4,x+70,y+68))
 assert CY0+58+3*76-4<=CY1-34,'tiles reach the pager'
 arrows=sched.native_layout('ItemGrid')
 def arrow(name):return copy.deepcopy(next(x for x in arrows.iter('object')if comment(x)==name and x.get('cls')=='Button'))
 pager=[place(arrow('Scroll left'),3,(GX,CY1-30,GX+22,CY1-7)),text(6,(GX+26,CY1-31,GX+296,CY1-6),1,REGULAR),place(arrow('Scroll right'),4,(GX+300,CY1-30,GX+322,CY1-7))]
 for o in pager[::2]:f=own(o,'WindowFlags');f.set('value','0x%08x'%(int(f.get('value'),0)|1))
 place(sched.cancel(),2,(W-94,H-56,W-65,H-27));place(sched.accept(),1,(W-69,H-70,W-13,H-14))
 # TS3 radios (ButtonType 3) clear each other and stop drawing the selection: the dialog sets every selection.
 for o in c.iter('object'):
  t=own(o,'ButtonType')
  if t is not None and t.get('value')=='3':t.set('value','2')
 # The card's controls live inside it (relative areas), like the other native windows.
 card=next(o for o in c if cid(o)==ROOT+0x800);bx,by=CX0,CY0
 inside=set(range(0x20,0x24))|{0x32,0x33,3,4,6}|set(range(0x100,0x10c))|set(range(0x120,0x12c))
 kids=E.SubElement(card,'prop',name='Children',propid='0xeec1b00b',type='object')
 for o in list(c):
  i=cid(o)
  if i is None or i-ROOT not in inside:continue
  a=[float(v)for v in own(o,'Area').get('value').split(',')];own(o,'Area').set('value',','.join('%g'%v for v in(a[0]-bx,a[1]-by,a[2]-bx,a[3]-by)))
  c.remove(o);kids.append(o)
 kids[:]=list(reversed(list(kids)));kids.set('count',str(len(kids)))
 order=[cid(o)-ROOT for o in c.iter('object')if cid(o)is not None and ROOT<cid(o)<ROOT+0x2000]
 c.set('count',str(len(c)));c[:]=list(reversed(list(c)));E.indent(g);dest=O/(NAME+'.xml');E.ElementTree(g).write(dest,encoding='utf-8',xml_declaration=True)
 src=B/'ui/employees/uniforms/layouts/source';src.mkdir(parents=True,exist_ok=True);(src/dest.name).write_bytes(dest.read_bytes())
 # Every control the controller touches exists (old window's IDs + the native additions), except the
 # TS2 slider and the TS2 right frame panel, which the native branch never reaches.
 old=[cid(o)-PORT_ROOT for o in port.iter('object')if cid(o)is not None and PORT_ROOT<cid(o)<PORT_ROOT+0x1000]
 missing=sorted(set(old)-set(order)-{0x60,0x702});assert not missing,[hex(m)for m in missing]
 for extra in(0x23,0x34,0x58)+tuple(range(0x109,0x10c))+tuple(range(0x129,0x12c)):assert extra in order,hex(extra)
 assert len(order)==len(set(order)),'duplicate ControlID'
 import native_image_index as nii
 idx=nii.index();used=sorted(set(re.findall(r'2f7d0004:[0-9a-f]{8}:([0-9a-f]{16})',E.tostring(g,encoding='unicode'))))
 unknown=[u for u in used if u not in idx and u!=RING];assert not unknown,unknown
 r=dict(type=0x025c95b6,group=0,instance=fnv(NAME),file=dest.name,sha256=sha(dest),name=NAME,replaces_sha256=None)
 (O/'manifest.json').write_text(json.dumps(dict(version=VERSION,layout=NAME,size=[W,H],base=ROOT,controls=len(order),images=len(used),underwear_icon=UNDERWEAR,resources=[r]),indent=1),encoding='utf8')
 print('Native uniform layout:',len(order),'controls,',len(used),'images;',r['sha256'][:12])
if __name__=='__main__':main()
