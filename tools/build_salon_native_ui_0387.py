"""Native "Cambiar apariencia" window: the salon appearance editor rebuilt with TS3 art.

User request (8/12/2026): like the pet purchase window (PetShop.NativeSelect), a new native,
nice, well integrated window for "Cambiar apariencia". Same composition as the pet window
(712x536, two blue panels sharing top and bottom, title glow, accept/cancel in the frame bulge)
and the SAME relative control IDs as Elanvr.OpenForBusiness.SalonAppearance, so
SalonAppearanceDialog drives both layouts with one controller. Every image is installed
TS3 artwork referenced by key; native objects are deep-copied from the game's layouts:
- frame, title glow, blue panels, white card: SetHoursDialog / HUDPetAdoptionDialog (as pets)
- preview: HUDPetAdoptionEntry thumbnail plate behind the 3D scene; CAS camera puck
  (CABPuck petals + the approved chrome ring of the pet window, already in the package)
- categories: the CAS Physical tab buttons (Sims3IconButton, 50x50) as vertical folder tabs
  with TS3's own white CAS icons (hair, facial details, glasses, costume makeup, eyebrows,
  body hair, beard)
- hair dyes: CAS hair colour preset swatch (HairColorPresetGridItem shell, colour layers
  tinted with the dye, frame states)
- makeup / body-hair zone: ItemGrid arrows around the zone name; remove: CAS Delete glass
- tiles: HUDPetAdoptionEntry tile with the part thumbnail; pages: ItemGrid arrows
No authored art. Controls new to this window: 0x32 (previous zone), 0x33 (zone name),
0x09 (customer name under the title; 0x44 is the eyebrows tab), 0x72 / 0x73 (rotate petals).

Writes D:/TS3_Modding_Build/OFB/salon_native_ui_0_38_7/{layout xml, manifest.json} and
ui/salon/layouts/source/ (copy of the layout).
"""
from pathlib import Path
import sys,json,hashlib,copy,re,xml.etree.ElementTree as E
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B/'tools'),str(B)]
import build_business_layouts as ui
import build_business_schedule_ui_0381 as sched
from package_mod import fnv
O=Path('D:/TS3_Modding_Build/OFB/salon_native_ui_0_38_7')
# 0.38.8 (user 8/12): the frame's light interior ends 25 px before the right edge (11 px rim + 14 px
# drop shadow of DialogDrawable dc8f5eacd111df99) but only 12 px after the left one; panels at W-22
# touched the right rim. build_native_margins_0388.py sets MARGIN_FIX: right panel ends at W-35.
MARGIN_FIX=False;VERSION='0.38.7'
PORT=B/'ui/salon/layouts/Elanvr.OpenForBusiness.SalonAppearance.xml';PORT_ROOT=0xd0fbc000
ROOT=0xD0FD4000;NAME='Elanvr.OpenForBusiness.SalonAppearance.NativeSelect'
W,H=712,536
NAVY='0xff0b246e';TITLE='0xff004479';REGULAR='0x062ead04';BOLD10='0x062eae06';BOLD11='0x062eae08'
DYES=['0xff191616','0xff563223','0xffd5b367','0xff8d3b25','0xffb3b3b3']  # SalonAppearanceDialog.Dyes
# Category icons (white 32 px CAS icons): hair, facial details, glasses, costume makeup, eyebrows,
# body hair, beard - the order of SalonAppearanceDialog.Bodies. Glasses: the icon of CAS's click-on-Sim
# glasses panel (CASClickOnSim); the older CAS glasses icon ecbb0dd43cf5d60d is deleted by DeltaBuild0
# (bench 8/12: the tab drew no icon).
ICONS=['5ad9998ca3b21f46','24411cc1f423b745','5935416cfcdf0d6c','7a5d9f3c3c6a9624','e1e283ba59c66f12','1172d8c7f66881ff','3847bf707b722ed2']
RING='%016x'%fnv('Elanvr.OFB.PetNative0385.camera_ring')
def sha(p):return hashlib.sha256(Path(p).read_bytes()).hexdigest()
own=sched.own_prop
def cid(o):p=own(o,'ControlID');return int(p.get('value'),0)if p is not None else None
def comment(o):p=own(o,'Comment');return(p.get('value')or'')if p is not None else''
def set_icon(o,key):o.find(".//object[@cls='IconDrawable']/prop[@name='Image']").set('key',ui.imagekey(key));return o
def main():
 O.mkdir(parents=True,exist_ok=True);port=E.parse(PORT)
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
 TILE=[full(k,'HUDPetAdoptionEntry')for k in('5308a4fe','5308a4fe','d5e78466','91c7e498','91c7e498','5308a4fe','91c7e498','91c7e498')]
 PLATE=full('bd966270','HUDPetAdoptionEntry')
 BLUE=full('c23fc72b','HUDPetAdoptionDialog');WHITE=full('35fd137c','HUDPetAdoptionDialog')
 SMOOTH=(.333333343,.05,.333333343,.05)
 PT,PB=96,H-74;LX0,LX1,RX0,RX1=22,262,270,W-35 if MARGIN_FIX else W-22
 # Back to front (reversed at the end: TS3 draws the first child on top).
 # Title glow: title and the customer's name under it.
 panel(0,(150,2,W-150,54),full('54c62bb0','HUDPetAdoptionDialog'))
 text(8,(170,6,W-170,32),1,BOLD11,TITLE);text(9,(170,29,W-170,49),1,REGULAR,TITLE)
 # Left: the 3D preview (portrait, a whole adult fits) on the thumbnail plate, the camera puck under it.
 panel(0x700,(LX0,PT,LX1,PB),BLUE,SMOOTH)
 panel(0x705,(32,PT+10,LX1-10,PB-94),PLATE,.3)
 from_port(0x50,(36,PT+14,LX1-14,PB-98));from_port(0x58,(36,PT+14,LX1-14,PB-98))
 puck=sched.native_layout('CABPuck');pcx,pcy=(LX0+LX1)//2,PB-46
 panel(0x806,(pcx-43,pcy-43,pcx+41,pcy+41),RING,0,1)
 x0,y0=pcx-36,pcy-36
 # Zoom in = face (0x70), zoom out = whole body (0x71), as TS3's CAS puck; rotate 0x72 / 0x73.
 for id,name in((0x70,'Zoom in'),(0x71,'Zoom Out'),(0x72,'Rotate Left'),(0x73,'RotateRight')):
  o=copy.deepcopy(next(x for x in puck.iter('object')if comment(x)==name and'Button'in x.get('cls')));a=[float(v)for v in own(o,'Area').get('value').split(',')]
  place(o,id,(x0+a[0]-13,y0+a[1]-48,x0+a[2]-13,y0+a[3]-48))
 panel(0,(pcx-6,pcy-6,pcx+6,pcy+6),full('b3c22355','CABPuck'),0,1)
 # Right: category heading, the seven CAS category tabs tucked under the white card's left
 # edge (the selected one is brought in front of the card in code: open folder), the card.
 panel(0x701,(RX0,PT,RX1,PB),BLUE,SMOOTH)
 text(7,(330,PT+10,RX1-10,PT+38),1,BOLD11,TITLE)
 for n,icon in enumerate(ICONS):
  place(set_icon(first('CASPhysical',lambda o:comment(o)=='Hair'and o.get('cls')=='Sims3IconButton'),icon),0x40+n,(278,PT+44+n*44,328,PT+94+n*44))
 CX0,CY0,CX1,CY1=320,PT+40,RX1-10,PB-8
 panel(0x800,(CX0,CY0,CX1,CY1),WHITE)
 # Tools row. Hair: five dye swatches (TS3 hair colour preset: shell + colour layers tinted with the
 # dye under the frame-state button). Makeup / body hair: < zone name >. Always: remove (CAS Delete).
 # Native stacking, back to front: light tile (the item's normal state), base colour (Color 1),
 # Color 3, Color 4, the Color 2 streaks, the hair shading shell; the button on top draws only the
 # hover / selected outlines of the item's states (their interiors are transparent).
 h=lambda k:full(k,'HairColorPresetGridItem')
 STACK=[(h('14a742f2'),0,58,None),(h('ec193c6a'),-1,59,1),(h('a05f735c'),-1,59,1),(h('185d684a'),-1,59,1),(h('f4929321'),1,57,1),(h('1e78354c'),0,58,None)]
 FRAME=['',h('104c8d4e'),h('104c8d4e'),h('22ceca06'),h('22ceca06'),'',h('22ceca06'),h('22ceca06')]
 S=44;k=S/58
 for n,dye in enumerate(DYES):
  x=334+n*50;y=CY0+8
  box=panel(0x90+n,(x,y,x+S,y+S),'');c.remove(box);bk=E.SubElement(box,'prop',name='Children',propid='0xeec1b00b',type='object')
  for key,a,b,tinted in STACK:
   w=panel(0,(round(a*k,2),round(a*k,2),round(b*k,2),round(b*k,2)),key,0,1,dye if tinted else None);c.remove(w);bk.append(w)
  bk[:]=list(reversed(list(bk)));bk.set('count',str(len(bk)));c.append(box)
  button(0x80+n,(x,y,x+S,y+S),FRAME,0,1)
 arrows=sched.native_layout('ItemGrid')
 def arrow(name):return copy.deepcopy(next(x for x in arrows.iter('object')if comment(x)==name and x.get('cls')=='Button'))
 ry=CY0+8+S//2
 ZR=CX1-44 if MARGIN_FIX else 632  # 0.38.8: the zone row ends 4 px before the Delete glass (CX1-40)
 place(arrow('Scroll left'),0x32,(334,ry-11,356,ry+12));text(0x33,(360,ry-14,ZR-26,ry+14),1,BOLD10,TITLE);place(arrow('Scroll right'),0x30,(ZR-22,ry-11,ZR,ry+12))
 place(first('CASMakeup',lambda o:comment(o)=='Delete'and o.get('cls')=='Sims3IconButton'),0x31,(CX1-40,ry-16,CX1-8,ry+16))
 # Twelve tiles, 4 x 3, then the pager (0.38.8 margin fix: the 322 px grid centred in the card).
 GX=CX0+((CX1-CX0)-322)//2 if MARGIN_FIX else 339
 for n in range(12):
  x=GX+(n%4)*82;y=CY0+58+(n//4)*76
  button(0x100+n,(x,y,x+76,y+72),TILE,.3);picture(0x120+n,(x+6,y+4,x+70,y+68))
 pager=[place(arrow('Scroll left'),3,(GX,CY1-30,GX+22,CY1-7)),text(6,(GX+26,CY1-31,GX+296,CY1-6),1,REGULAR),place(arrow('Scroll right'),4,(GX+300,CY1-30,GX+322,CY1-7))]
 # ItemGrid's arrows are authored hidden (flags 0x200a; its grid shows them): visible here.
 for o in pager[::2]:f=own(o,'WindowFlags');f.set('value','0x%08x'%(int(f.get('value'),0)|1))
 place(sched.cancel(),2,(W-94,H-56,W-65,H-27));place(sched.accept(),1,(W-69,H-70,W-13,H-14))
 # TS3 radios (ButtonType 3) clear each other and stop drawing the selection (pet window,
 # bench 7/12): the dialog sets every selection itself, so they become toggles.
 for o in c.iter('object'):
  t=own(o,'ButtonType')
  if t is not None and t.get('value')=='3':t.set('value','2')
 # The card's controls live inside it (relative areas), like the pet window's pages.
 card=next(o for o in c if cid(o)==ROOT+0x800);bx,by=CX0,CY0
 inside=set(range(0x80,0x85))|set(range(0x90,0x95))|{0x30,0x31,0x32,0x33,3,4,6}|set(range(0x100,0x10c))|set(range(0x120,0x12c))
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
 src=B/'ui/salon/layouts/source';src.mkdir(parents=True,exist_ok=True);(src/dest.name).write_bytes(dest.read_bytes())
 # Every control the controller touches exists (old window's IDs + the native additions).
 old=[cid(o)-PORT_ROOT for o in port.iter('object')if cid(o)is not None and PORT_ROOT<cid(o)<PORT_ROOT+0x1000]
 missing=sorted(set(old)-set(order)-{0x702});assert not missing,[hex(m)for m in missing]
 for extra in(0x32,0x33,9,0x72,0x73):assert extra in order,hex(extra)
 # Every image the layout uses is installed TS3 art or the pet window's ring (already shipped).
 import native_image_index as nii
 idx=nii.index();used=sorted(set(re.findall(r'2f7d0004:[0-9a-f]{8}:([0-9a-f]{16})',E.tostring(g,encoding='unicode'))))
 unknown=[u for u in used if u not in idx and u!=RING];assert not unknown,unknown
 (O/'manifest.json').write_text(json.dumps(dict(version=VERSION,layout=NAME,size=[W,H],base=ROOT,controls=len(order),images=len(used),resources=resources),indent=1),encoding='utf8')
 print('Native salon layout:',len(order),'controls,',len(used),'images;',resources[0]['sha256'][:12])
if __name__=='__main__':main()
