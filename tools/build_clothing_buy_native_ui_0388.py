"""Native "Comprar ropa" window: the clothing store purchase window rebuilt with TS3 art.

User request (8/12/2026): like the pet purchase window and the salon window, a native, nice,
well integrated "Comprar ropa". Same family (712x536, two blue panels sharing top and bottom,
title glow, accept/cancel in the frame bulge) and the SAME relative control IDs as
Elanvr.OpenForBusiness.ClothingBuy, so ClothingCollectionDialog drives both layouts with one
controller (only the Buy kind opens the native window; Try / Style keep theirs). Every image is
installed TS3 artwork referenced by key; native objects are deep-copied from the game's layouts:
- frame, title glow, blue panels, white card, tiles, preview plate: as the pet / salon windows
- preview: the 3D scene on the HUDPetAdoptionEntry plate; CAS camera puck (approved ring)
- store / cart: icon tabs on the right panel's top edge, the adoption dialog's skewer tabs (as the
  pet window's steps) with CAS's everyday-clothing icon and Buy mode's cart; cart count | total
  centred on the panel head; add to cart / remove: the TS3 shop window's text buttons
- garment type: CAS clothing category buttons (tops, bottoms, outfits, shoes)
- gender / age filter: CAS basics buttons (female, male, toddler, child, teen, adult, elder)
- stock: the TS3 fill bar (TableTextAndMeter) over a translucent copy of itself; pages: ItemGrid arrows
No authored art, no CAS frames. Controls new to this window: 0x23 (shoes: TS2 reached them by
pressing bottoms twice), 0x58 (3D loading text), 0x61 (page n / m), 0x70-0x73 (camera puck).
The TS2 page slider (0x60) and the second tile set (0x140 / 0x200: TS2 tall tiles) are gone.

Writes D:/TS3_Modding_Build/OFB/clothing_buy_native_ui_0_38_8/{layout xml, manifest.json} and
ui/clothing/buy/layouts/source/ (copy of the layout).
"""
from pathlib import Path
import sys,json,hashlib,copy,re,xml.etree.ElementTree as E
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B/'tools'),str(B)]
import build_business_layouts as ui
import build_business_schedule_ui_0381 as sched
from package_mod import fnv
O=Path('D:/TS3_Modding_Build/OFB/clothing_buy_native_ui_0_38_8')
# The shipped ClothingBuy layout (0.38.7 release): its 0x50 is the SceneMgrWindow the 3D preview needs
# (the copies under ui/clothing/buy/layouts/ predate the 0.26 preview and still hold a plain Window).
RELEASE=Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.38.7/Elanvr_OpenForBusiness_TS3.package')
RELEASE_SHA='d443867d4df986e293a8be1e32453972d758110012fbc428efeeda4a4c3bac89';PORT_ROOT=0xd0fb9000
def shipped_port():
 import dbpf
 assert hashlib.sha256(RELEASE.read_bytes()).hexdigest()==RELEASE_SHA,'0.38.7 release changed'
 es=dbpf.read_index(str(RELEASE));e,=[e for e in es if e[0]==0x025c95b6 and e[2]==fnv('Elanvr.OpenForBusiness.ClothingBuy')]
 return E.ElementTree(E.fromstring(dbpf.read_resource(str(RELEASE),e).decode('utf-8-sig')))
ROOT=0xD0FD6000;NAME='Elanvr.OpenForBusiness.ClothingBuy.NativeSelect'
W,H=712,536
NAVY='0xff0b246e';TITLE='0xff004479';REGULAR='0x062ead04';BOLD10='0x062eae06';BOLD11='0x062eae08'
RING='%016x'%fnv('Elanvr.OFB.PetNative0385.camera_ring')
def sha(p):return hashlib.sha256(Path(p).read_bytes()).hexdigest()
own=sched.own_prop
def cid(o):p=own(o,'ControlID');return int(p.get('value'),0)if p is not None else None
def comment(o):p=own(o,'Comment');return(p.get('value')or'')if p is not None else''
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
 def panel(id,r,image,border=.333333343,scale=2,shade=None):
  n=ui.node(c,'Window',id,r);ui.prop(n,'WindowFlags','0xeec1b000','uint32','0x00002013');ui.prop(n,'FillColor','0xeec1b006','uint32','0x00000000')
  if shade:ui.prop(n,'ShadeColor','0xeec1b004','uint32',shade)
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
 FILL=full('4110c3fe','TableTextAndMeter')
 SMOOTH=(.333333343,.05,.333333343,.05)
 # Frame interior (DialogDrawable dc8f5eacd111df99, 315 px, borders drawn 1:1): light from x=12 on the
 # left, to W-25 on the right (11 px rim + 14 px drop shadow). Both panels keep 10 px of frame:
 # LX0=22, RX1=W-35 (user 8/12: the pet / salon windows used W-22 and touched the right rim).
 PT,PB=96,H-74;LX0,LX1,RX0,RX1=22,262,270,W-35
 # Back to front (reversed at the end: TS3 draws the first child on top).
 panel(0,(150,2,W-150,54),full('54c62bb0','HUDPetAdoptionDialog'))
 text(8,(170,6,W-170,48),1,BOLD11,TITLE)
 # Left: the 3D preview (portrait, a whole adult fits) on the thumbnail plate, the camera puck under it.
 panel(0x700,(LX0,PT,LX1,PB),BLUE,SMOOTH)
 panel(0x705,(32,PT+10,LX1-10,PB-94),PLATE,.3)
 scene=from_port(0x50,(36,PT+14,LX1-14,PB-98));assert scene.get('cls')=='SceneMgrWindow',scene.get('cls')
 text(0x58,(36,PT+14,LX1-14,PB-98),1,REGULAR)
 puck=sched.native_layout('CABPuck');pcx,pcy=(LX0+LX1)//2,PB-46
 panel(0x806,(pcx-43,pcy-43,pcx+41,pcy+41),RING,0,1)
 x0,y0=pcx-36,pcy-36
 for id,name in((0x70,'Zoom in'),(0x71,'Zoom Out'),(0x72,'Rotate Left'),(0x73,'RotateRight')):
  o=copy.deepcopy(next(x for x in puck.iter('object')if comment(x)==name and'Button'in x.get('cls')));a=[float(v)for v in own(o,'Area').get('value').split(',')]
  place(o,id,(x0+a[0]-13,y0+a[1]-48,x0+a[2]-13,y0+a[3]-48))
 panel(0,(pcx-6,pcy-6,pcx+6,pcy+6),full('b3c22355','CABPuck'),0,1)
 # Right: page panel, store / cart tabs on its top edge, totals on its head, the white card.
 panel(0x701,(RX0,PT,RX1,PB),BLUE,SMOOTH)
 CX0,CY0,CX1,CY1=RX0+10,PT+40,RX1-10,PB-8
 # Store / cart: the adoption dialog's skewer tabs (TabContainer 0x34, tabs 0x30 / 0x31) standing on
 # the panel's top edge, as the pet window's steps; icons: CAS everyday clothing, Buy mode cart.
 adoption=sched.native_layout('HUDPetAdoptionDialog')
 box=copy.deepcopy(next(x for x in adoption.iter('object')if x.get('cls')=='TabContainer'));kids=own(box,'Children');proto=kids.findall('object')[0]
 for k in list(kids):kids.remove(k)
 for name in('TooltipText','Comment'):
  q=own(box,name)
  if q is not None:box.remove(q)
 ui.prop(box,'ControlID','0xeec1b001','uint32',hex(ROOT+0x34));ui.prop(box,'Area','0xeec1b005','rectf','%d,%d,%d,%d'%(RX0+12,PT-38,RX0+112,PT+11))
 for n,icon in enumerate(('7b8b12ed7c11fe3a','3be3894f75d3274f')):
  t=copy.deepcopy(proto)
  for name in('TooltipText','Comment'):
   q=own(t,name)
   if q is not None:t.remove(q)
  ui.prop(t,'ControlID','0xeec1b001','uint32',hex(ROOT+0x30+n));ui.prop(t,'Area','0xeec1b005','rectf','%d,0,%d,42'%(n*50,n*50+50));own(t,'Icon').set('key',ui.imagekey(icon))
  kids.append(t)
 kids.set('count',str(len(kids)));c.append(box)
 # Cart totals centred on the panel's head: count | total (the TS3 shop window's divider between).
 mid=(RX0+RX1)//2
 text(6,(RX0+10,PT+8,mid-8,PT+36),2,BOLD11,TITLE);panel(0,(mid,PT+12,mid+1,PT+32),full('ce94bff5','Shop'),0,1);text(7,(mid+9,PT+8,RX1-10,PT+36),0,BOLD11,TITLE)
 panel(0x800,(CX0,CY0,CX1,CY1),WHITE)
 # Card, row 1: garment type (CAS clothing categories), add to cart / remove (TS3 shop text buttons).
 cats=sched.native_layout('CASClothingCategory')
 for n,name in enumerate(('TOPS','BOTTOMS','OUTFITS','SHOES')):
  o=copy.deepcopy(next(x for x in cats.iter('object')if comment(x)==name and x.get('cls')=='Sims3IconButton'))
  place(o,0x20+n,(CX0+10+n*40,CY0+8,CX0+52+n*40,CY0+50))
 place(by_comment('Shop','Add 1'),0x32,(CX0+200,CY0+12,CX1-10,CY0+46));place(by_comment('Shop','Clear List  button'),0x33,(CX0+200,CY0+12,CX1-10,CY0+46))
 # Row 2: gender and age (CAS basics); adult covers young adult, as the TS2 filter.
 for n,name in enumerate(('Female','Male','Toddler','Child','Teen','Adult','Elder')):
  x=CX0+10+n*40+(14 if n>1 else 0)
  place(by_comment('CASBasics',name),0x40+n,(x,CY0+52,x+42,CY0+94))
 # Eight tiles, 4 x 2, centred in the card.
 gx=CX0+((CX1-CX0)-(4*86+3*8))//2
 for n in range(8):
  x=gx+(n%4)*94;y=CY0+104+(n//4)*94
  button(0x100+n,(x,y,x+86,y+86),TILE,.3);picture(0x120+n,(x+6,y+5,x+80,y+79))
 # Footer: store stock (TS3 fill bar; hidden with public prices), pages.
 fy=CY1-26
 panel(0x80,(CX0+10,fy,CX0+200,fy+22),'')
 text(0x81,(CX0+12,fy,CX0+92,fy+22),0,REGULAR);text(0x82,(CX0+92,fy,CX0+118,fy+22),1,BOLD10,TITLE)
 # Track: the same TS3 fill bar, navy and translucent (the empty part of the meter). The bar image is
 # 128x32 with the band in rows 11-23: kept at (almost) its own height and sliced only at the round
 # ends (bench 8/12: squeezed to 12 px with 9-slice top/bottom borders it drew nothing).
 panel(0x84,(CX0+122,fy-4,CX0+198,fy+26),FILL,(.06,0,.06,0),shade='0x400b246e');panel(0x83,(CX0+122,fy-4,CX0+198,fy+26),FILL,(.06,0,.06,0))
 arrows=sched.native_layout('ItemGrid')
 def arrow(name):return copy.deepcopy(next(x for x in arrows.iter('object')if comment(x)==name and x.get('cls')=='Button'))
 pager=[place(arrow('Scroll left'),3,(CX1-118,fy,CX1-96,fy+23)),text(0x61,(CX1-94,fy,CX1-34,fy+23),1,REGULAR),place(arrow('Scroll right'),4,(CX1-32,fy,CX1-10,fy+23))]
 for o in pager[::2]:f=own(o,'WindowFlags');f.set('value','0x%08x'%(int(f.get('value'),0)|1))
 place(sched.cancel(),2,(W-94,H-56,W-65,H-27));place(sched.accept(),1,(W-69,H-70,W-13,H-14))
 # TS3 radios (ButtonType 3) clear each other and stop drawing the selection (pet window,
 # bench 7/12): the dialog sets every selection itself, so they become toggles.
 for o in c.iter('object'):
  t=own(o,'ButtonType')
  if t is not None and t.get('value')=='3':t.set('value','2')
 # The card's controls live inside it (relative areas), like the pet / salon windows.
 card=next(o for o in c if cid(o)==ROOT+0x800);bx,by=CX0,CY0
 inside=set(range(0x20,0x24))|{0x32,0x33,3,4,0x61}|set(range(0x40,0x47))|set(range(0x80,0x85))|set(range(0x100,0x108))|set(range(0x120,0x128))
 kids=E.SubElement(card,'prop',name='Children',propid='0xeec1b00b',type='object')
 for o in list(c):
  i=cid(o)
  if i is None or i-ROOT not in inside:continue
  a=[float(v)for v in own(o,'Area').get('value').split(',')];own(o,'Area').set('value',','.join('%g'%v for v in(a[0]-bx,a[1]-by,a[2]-bx,a[3]-by)))
  c.remove(o);kids.append(o)
 kids[:]=list(reversed(list(kids)));kids.set('count',str(len(kids)))
 order=[cid(o)-ROOT for o in c.iter('object')if cid(o)is not None and ROOT<cid(o)<ROOT+0x2000]
 c.set('count',str(len(c)));c[:]=list(reversed(list(c)));E.indent(g);dest=O/(NAME+'.xml');E.ElementTree(g).write(dest,encoding='utf-8',xml_declaration=True)
 resources=[dict(type=0x025c95b6,group=0,instance=fnv(NAME),file=dest.name,sha256=sha(dest),name=NAME,replaces_sha256=None)]
 src=B/'ui/clothing/buy/layouts/source';(src/dest.name).write_bytes(dest.read_bytes())
 # Every control the Buy controller touches exists (old window's IDs + the native additions),
 # except the TS2 slider and second tile set, which the native branch never reaches.
 old=[cid(o)-PORT_ROOT for o in port.iter('object')if cid(o)is not None and PORT_ROOT<cid(o)<PORT_ROOT+0x1000]
 gone={0x60,0x702}|set(range(0x140,0x148))|set(range(0x200,0x208))
 missing=sorted(set(old)-set(order)-gone);assert not missing,[hex(m)for m in missing]
 for extra in(0x23,0x58,0x61,0x70,0x71,0x72,0x73):assert extra in order,hex(extra)
 assert len(order)==len(set(order)),'duplicate ControlID'
 import native_image_index as nii
 idx=nii.index();used=sorted(set(re.findall(r'2f7d0004:[0-9a-f]{8}:([0-9a-f]{16})',E.tostring(g,encoding='unicode'))))
 unknown=[u for u in used if u not in idx and u!=RING];assert not unknown,unknown
 (O/'manifest.json').write_text(json.dumps(dict(version='0.38.8',layout=NAME,size=[W,H],base=ROOT,controls=len(order),images=len(used),resources=resources),indent=1),encoding='utf8')
 print('Native clothing purchase layout:',len(order),'controls,',len(used),'images;',resources[0]['sha256'][:12])
if __name__=='__main__':main()
