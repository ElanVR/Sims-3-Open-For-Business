"""Alternate pet purchase window: the TS2 four-page editor rebuilt with native TS3 art.

User request (7/12/2026): instead of correcting the converted TS2 skin, replicate the
original window as faithfully and nicely as possible but with The Sims 3's own assets,
as an ALTERNATE window (the ported one stays as it is).

Same arrangement as TS2 (left: name / age / gender and the 3D preview with its camera
control; four vertical step tabs; right: species, heading and the page) and the SAME
relative control IDs as Elanvr.OpenForBusiness.PetShop.Select, so PetSelectionDialog
drives both layouts with one controller. Every native object is deep-copied from the
game's own layouts at build time and every image is a reference to installed artwork:
- root modal frame, title glow, accept check / cancel X: SetHoursDialog/AcceptCancelDialog
- panels: CAPBasics name panel 99f7748c, CAS side panel 57b55d94, grid inset ef88dbcf
- age / gender: CAPBasics pet buttons (adult/elder dog and cat icons, female/male)
- step tabs: CAPPetSheet Breed / Coat / Shape / Character buttons (dog and cat icons)
- species: CAPBreeds little/big dog toggles (+ the CAPBasics cat icon)
- breed and marking tiles: HUDPetAdoptionEntry pet tile + thumbnail plate
- camera: CAS camera puck (CABPuck) zoom in/out + rotate left/right petals, the chrome ring of
  the puck hub (clipped) and the chrome centre nub
- page arrows: ItemGrid scroll arrows; sliders: Enrollment's slider (groove + plumbob thumb)
- coat: CAPPeltLayerItem colour frame; the layer list as a picker table (ObjectListPicker frame,
  TableContainer row colours and vertical Scrollbar, TableTextWithBackground highlight);
  CAPCCMAdvanced new/remove layer glass buttons, the same glass with EditTownPlaceDialog's
  white arrows for move up/down
- preview: the HUDPetAdoptionEntry thumbnail plate behind the 3D scene
v7 (7/12): one composition 712x536 - left and right blue panels share top and bottom, the
price under the title, muted name placeholder, morph rows labelled, 6-row layer table.
- body: CAPFBDBasic section tabs (Face & Body, Body, Face, Eyes, Snout, Ears) as vertical folder tabs
- personality: TS3 zodiac signs (sign_<Sign>), trait-panel glow, small round option dots
The only authored art: five white fur-type glyphs (TS3 has no fur-type icons) drawn in
the native white icon style, tinted by the IconDrawable state colours like CAS icons;
and the cat variants of the age / tab / section buttons are separate controls
(ROOT+0x1000+id) that the dialog shows instead of the dog ones for cats.

Writes D:/TS3_Modding_Build/OFB/pet_native_ui_0_38_5/{Elanvr.OpenForBusiness.PetShop.NativeSelect.xml,
fur pictures, manifest.json} and ui/pets/layouts/source/ (copy of the layout).
"""
from pathlib import Path
import sys,json,hashlib,copy,math,xml.etree.ElementTree as E
from PIL import Image,ImageDraw,ImageFilter
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B/'tools'),str(B)]
import build_business_layouts as ui
import build_business_schedule_ui_0381 as sched
from package_mod import fnv
O=Path('D:/TS3_Modding_Build/OFB/pet_native_ui_0_38_5')
# 0.38.8 (user 8/12): the frame's light interior ends 25 px before the right edge (11 px rim + 14 px
# drop shadow of DialogDrawable dc8f5eacd111df99) but only 12 px after the left one; panels at W-22
# touched the right rim. build_native_margins_0388.py sets MARGIN_FIX: right panel ends at W-35.
MARGIN_FIX=False;VERSION='0.38.5'
PORT=Path('D:/TS3_Modding_Build/OFB/pet_buy_ui_0_32_3/ui/Elanvr.OpenForBusiness.PetShop.Select.xml');PORT_ROOT=0xd0fcb000
ROOT=0xD0FCE000;NAME='Elanvr.OpenForBusiness.PetShop.NativeSelect';TWIN=0x1000
W,H=712,536;RIGHT,BOTTOM=32,73
NAVY='0xff0b246e';TITLE='0xff004479';REGULAR='0x062ead04';BOLD10='0x062eae06';BOLD11='0x062eae08'
SIGNS='Aries Taurus Gemini Cancer Leo Virgo Libra Scorpio Sagittarius Capricorn Aquarius Pisces'.split()
def f64(s):
 h=0xcbf29ce484222325
 for c in s.lower().encode():h=(h*0x100000001b3)&0xffffffffffffffff;h^=c
 return '%016x'%h
def sha(p):return hashlib.sha256(Path(p).read_bytes()).hexdigest()
own=sched.own_prop
def cid(o):p=own(o,'ControlID');return int(p.get('value'),0)if p is not None else None
def native(layout,match):return sched.native(layout,match)
def comment(o):p=own(o,'Comment');return(p.get('value')or'')if p is not None else''
def by_comment(layout,text,cls=None):return native(layout,lambda o:comment(o)==text and(cls is None or o.get('cls')==cls))
def by_id(layout,id):return native(layout,lambda o:cid(o)==id)
def icon_key(o):
 i=o.find(".//object[@cls='IconDrawable']/prop[@name='Image']");return i
def set_icon(o,key):icon_key(o).set('key',ui.imagekey(key));return o
def main():
 O.mkdir(parents=True,exist_ok=True);RES.clear();RING=ring();FUR=[glyph(n,f)for n,f in(('smooth',smooth),('shaggy',shaggy),('loose',loose),('fluffy',fluffy),('curly',curly))];TAIL=glyph('tail',tail)
 resources=RES;port=E.parse(PORT)
 ui.ROOT=ROOT;g,c=ui.layout(NAME,0,W,H,dialog=True);sched.native_root(g.find('object'))
 def place(o,id,area):
  """Native control with our ControlID/Area (schedule 0.38.1 adopt: no captions, tooltips,
  children or anchors; GlowModulate kept for the native hover glow)."""
  sched.ROOT=ROOT;o=sched.adopt(c,o,id,area);g2=own(o,'ButtonGroupID')
  if g2 is not None:g2.set('value','0')
  return o
 def twin(o,id,area):return place(o,TWIN+id,area)
 def text(id,r,align=0,font=REGULAR,color=NAVY):
  n=ui.node(c,'Text',id,r);ui.prop(n,'HorizontalAlign','0x6f43fccf','uint32',align);ui.prop(n,'VerticalAlign','0x6f43fcd0','uint32',1)
  ui.prop(n,'TextFont','0xeec1b00e','uint32',font);ui.prop(n,'TextColor','0x6f43fccd','uint32',color);ui.prop(n,'WindowFlags','0xeec1b000','uint32','0x2013')
  ui.prop(n,'WordWrap','0x6f43fcd1','uint32',5 if align==1 and r[3]-r[1]>30 else 0);ui.prop(n,'Overflow','0x6f43fcd2','uint32',2);return n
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
 def button(id,r,states,toggle=True,border=.333333343,scale=2,icon=None,colors=None):
  """Plain native-art button (StdDrawable with the 8 TS3 control states), optionally with
  an IconDrawable over it, tinted per state like the CAS icon buttons."""
  n=ui.node(c,'Button',id,r);n.remove(own(n,'ButtonDrawable'));ui.prop(n,'Caption','0xeec1b00a','string','')
  p=E.SubElement(n,'prop',name='ButtonDrawable',propid='0xeec1b007',type='object')
  if icon:
   m=E.SubElement(p,'object',cls='IconButtonMultiDrawable',clsid='0xb03c197f');ds=E.SubElement(m,'prop',name='Drawables',propid='0x0f3ac75f',type='object',count='3')
   d=E.SubElement(ds,'object',cls='StdDrawable',clsid='0xb03c196f')
  else:d=E.SubElement(p,'object',cls='StdDrawable',clsid='0xb03c196f')
  images=E.SubElement(d,'prop',name='Image',propid='0x0f3ac75e',type='image',count='8')
  for k in range(8):E.SubElement(images,'value',type='image',key=ui.imagekey(states[k])if states[k]else'')
  ui.prop(d,'ScaleType','0xef3c000a','uint32',scale);ui.prop(d,'ScaleFactor','0xef3c000b','pointf','1,1')
  q=E.SubElement(d,'prop',name='ScaleArea',propid='0xef3c000c',type='struct');s=E.SubElement(q,'struct',cls='Borders',clsid='Borders')
  b=border if isinstance(border,tuple)else(border,)*4
  for k,side in enumerate(('Left','Top','Right','Bottom'),1):ui.prop(s,side,str(k),'float',b[k-1])
  if icon:
   i=E.SubElement(ds,'object',cls='IconDrawable',clsid='0xbf7bfe30');E.SubElement(i,'prop',name='Image',propid='0x4f3c4a26',type='image',key=ui.imagekey(icon))
   ui.prop(i,'AlignmentHorizontal','0x4f3c4a29','uint32',3);ui.prop(i,'AlignmentVertical','0x4f3c4a28','uint32',3);ui.prop(i,'ImageDrawableFlags','0x4f3c4a27','uint32','0x00000003');ui.prop(i,'Scale','0x4f3c4a2a','float',1)
   sc=E.SubElement(i,'prop',name='StateColors',propid='0x4f3c4a2b',type='uint32',count='8')
   for v in colors or['0xff002d74','0xff808fa9','0xff002d74','0xffffffff','0xffffffff','0xff808fa9','0xffffffff','0xff002d74']:E.SubElement(sc,'value').text=v
   E.SubElement(ds,'value',type='object')
  ui.prop(n,'ButtonType','0xeec1d003','uint32',2 if toggle else 1);ui.prop(n,'SoundGroup','0xeec1b010','uint32',2);return n
 def from_port(id,area,newid=None):
  """Native windows the port already used (3D scene, fallback, slider, name TextEdit)."""
  o=copy.deepcopy(next(x for x in port.iter('object')if cid(x)==PORT_ROOT+id));ui.prop(o,'ControlID','0xeec1b001','uint32',hex(ROOT+(id if newid is None else newid)));ui.prop(o,'Area','0xeec1b005','rectf',','.join(map(str,area)));c.append(o);return o
 enrollment=sched.native_layout('Enrollment')
 def slider(id,area):
  """TS3's own slider (Enrollment 'Course Load'): glowing groove and the blue plumbob
  crystal thumb (user: the converted square thumb looked awful). Range set in code."""
  o=copy.deepcopy(next(x for x in enrollment.iter('object')if x.get('cls')=='Slider'and comment(x)=='Course Load'))
  o=place(o,id,area)
  for name,value in(('MinValue',0),('MaxValue',100),('Value',0)):own(o,name).set('value',str(value))
  return o
 # Full instance ids of the native state images, resolved from the game's layouts.
 keys={}
 def full(prefix,layout):
  if prefix in keys:return keys[prefix]
  import re
  s=E.tostring(sched.native_layout(layout),encoding='unicode');m=sorted(set(re.findall(r'2f7d0004:[0-9a-f]{8}:(%s[0-9a-f]{%d})'%(prefix,16-len(prefix)),s)))
  assert len(m)==1,(prefix,layout,m);keys[prefix]=m[0];return m[0]
 TILE=[full(k,'HUDPetAdoptionEntry')for k in('5308a4fe','5308a4fe','d5e78466','91c7e498','91c7e498','5308a4fe','91c7e498','91c7e498')]
 PLATE=full('bd966270','HUDPetAdoptionEntry')
 SWATCH=[full(k,'CAPPeltLayerItem')if k else''for k in('6e7af048','6e7af048','0202989e','941515f1','941515f1','6e7af048','941515f1','941515f1')]
 ROW=[full(k,'CAPPeltLayerItem')for k in('bc42f915','b19de73b','b19deb3b','b19de23b','b19de23b','b19de73b','b0024879','b19de23b')]
 DOT=[full(k,'CAPPeltLayerItem')for k in('ecc9eb55','ecc9eb55','443324ea','443327ea','443327ea','ecc9eb55','443327ea','443327ea')]
 # Back to front (reversed at the end: TS3 draws the first child on top).
 # v5 (user: age/gender alone on the name card, species beside the page heading, nicer coat /
 # body / personality pages). v4: a composition of its own (user: don't copy the TS2 geometry, make it fit and look nice).
 # No CAS frames (CAS frames only fit CAS): surfaces are the blue inner panel (c23fc72b), the
 # white grid inset (35fd137c) and the skewer tabs of HUDPetAdoptionDialog; controls are native
 # TS3 buttons. Left: identity panel (species, age, gender, name), clean preview, camera puck
 # under it. Right: the four steps as real native tabs on top of the page panel.
 BLUE=full('c23fc72b','HUDPetAdoptionDialog');WHITE=full('35fd137c','HUDPetAdoptionDialog')
 adoption=sched.native_layout('HUDPetAdoptionDialog')
 picker=sched.native_layout('AdoptionPickerDialog')
 def radio():return copy.deepcopy(next(x for x in picker.iter('object')if x.get('cls')=='Button'and cid(x)==2))
 OUTLINE=['','',full('104c8d4e','CAPPeltLayerItem'),full('22ceca06','CAPPeltLayerItem'),full('22ceca06','CAPPeltLayerItem'),'',full('22ceca06','CAPPeltLayerItem'),full('22ceca06','CAPPeltLayerItem')]
 basics='CAPBasics'
 def pet_button(comment_text,index=0):
  hits=[o for o in sched.native_layout(basics).iter('object')if comment(o)==comment_text and o.get('cls')=='Sims3IconButton']
  return copy.deepcopy(hits[index])
 def tabs(id,r,icons):
  """Native TabContainer of SkewerTabControls (adoption dialog), tab n = ControlID 0x80+n."""
  box=copy.deepcopy(next(x for x in adoption.iter('object')if x.get('cls')=='TabContainer'));kids=own(box,'Children');proto=kids.findall('object')[0]
  for k in list(kids):kids.remove(k)
  ui.prop(box,'ControlID','0xeec1b001','uint32',hex(ROOT+id));ui.prop(box,'Area','0xeec1b005','rectf',','.join(map(str,r)))
  for n,icon in enumerate(icons):
   t=copy.deepcopy(proto)
   for name in('TooltipText','Comment'):
    p=own(t,name)
    if p is not None:t.remove(p)
   ui.prop(t,'ControlID','0xeec1b001','uint32',hex(ROOT+(id&~0xff)+0x80+n if id>=TWIN else ROOT+0x80+n));ui.prop(t,'Area','0xeec1b005','rectf','%d,0,%d,42'%(n*50,n*50+50));own(t,'Icon').set('key',ui.imagekey(icon))
   kids.append(t)
  kids.set('count',str(len(kids)));c.append(box);return box
 # v7 (user, 7/12, "apply all"): one composition, ~8% smaller (774x580 -> 712x536). Both columns are
 # blue panels sharing top (PT) and bottom (PB); the price sits under the title.
 PT,PB=96,H-74;LX0,LX1,RX0,RX1=22,312,322,W-22
 # Title and price on the native title glow.
 panel(0,(150,2,W-150,54),full('54c62bb0','HUDPetAdoptionDialog'))
 text(8,(170,6,W-170,32),1,BOLD11,TITLE);text(0x44,(170,29,W-170,49),1,REGULAR,TITLE)
 # v6 (user, 7/12): the blue panel is a 252 px vertical gradient; thin top/bottom borders keep it
 # continuous on any height (1/3 borders drew a seam).
 SMOOTH=(.333333343,.05,.333333343,.05)
 # Left panel: name field (muted placeholder 0x45 behind the edit), the 3D preview on the
 # light-blue thumbnail plate of the breed tiles, and under it age | camera puck | gender.
 panel(0x700,(LX0,PT,LX1,PB),BLUE,SMOOTH)
 panel(0x704,(32,PT+10,302,PT+44),WHITE)
 text(0x45,(50,PT+15,290,PT+41),0,REGULAR,'0xff8a97ad');from_port(0x40,(46,PT+19,290,PT+43))
 panel(0x705,(32,PT+50,302,PB-94),PLATE,.3)
 from_port(0x50,(36,PT+54,298,PB-98));from_port(0x58,(36,PT+54,298,PB-98))
 # The CAS camera puck: chrome ring cut out of the CAS puck hub (approved, no plate halo), the
 # four petals and the chrome centre nub as in CABPuck.
 puck=sched.native_layout('CABPuck');pcx,pcy=(LX0+LX1)//2,PB-46
 panel(0x806,(pcx-43,pcy-43,pcx+41,pcy+41),RING,0,1)
 x0,y0=pcx-36,pcy-36
 for id,text_ in((0x72,'Zoom in'),(0x73,'Zoom Out'),(0x70,'Rotate Left'),(0x71,'RotateRight')):
  o=copy.deepcopy(next(x for x in puck.iter('object')if comment(x)==text_ and'Button'in x.get('cls')));a=[float(v)for v in own(o,'Area').get('value').split(',')]
  place(o,id,(x0+a[0]-13,y0+a[1]-48,x0+a[2]-13,y0+a[3]-48))
 panel(0,(pcx-6,pcy-6,pcx+6,pcy+6),full('b3c22355','CABPuck'),0,1)
 place(pet_button('Adult',0),0x32,(32,pcy-20,72,pcy+20));place(pet_button('Elder',0),0x33,(74,pcy-20,114,pcy+20))
 twin(pet_button('Adult',1),0x32,(32,pcy-20,72,pcy+20));twin(pet_button('Elder',1),0x33,(74,pcy-20,114,pcy+20))
 place(pet_button('Female'),0x31,(220,pcy-20,260,pcy+20));place(pet_button('Male'),0x30,(262,pcy-20,302,pcy+20))
 # Right: page panel with the step tabs on its top edge (dog / cat icon sets), heading, page inset.
 panel(0x701,(RX0,PT,RX1,PB),BLUE,SMOOTH)
 tabs(0x90,(RX0+12,PT-38,RX0+212,PT+11),[full('2e688a2e','CAPFBDBasic'),full('6dd5be97','CAPCCMAdvanced'),full('b9a091a6','CAPFBDBasic'),full('ca049f2d','CAPCharacter')])
 tabs(TWIN+0x90,(RX0+12,PT-38,RX0+212,PT+11),[full('1adaf89f','CAPFBDBasic'),full('6dd5be97','CAPCCMAdvanced'),full('c5dddfed','CAPFBDBasic'),full('ca049f2d','CAPCharacter')])
 # Heading centred over the page (TS3 draws the single line ~7 px above the box centre).
 text(0x42,(RX0+10,PT+13,RX1-10,PT+41),1,BOLD11,TITLE)
 # Species: small toggles, only on the breed tab (their own container 0x805, hidden in code).
 breeds=sched.native_layout('CAPBreeds')
 little=copy.deepcopy(next(x for x in breeds.iter('object')if comment(x)=='Little Dog'));big=copy.deepcopy(next(x for x in breeds.iter('object')if comment(x)=='Big Dog'))
 cat=copy.deepcopy(little);set_icon(cat,full('e069c79b','CAPBasics'))
 species=panel(0x805,(RX1-106,PT+6,RX1-6,PT+36),'');c.remove(species);sk=E.SubElement(species,'prop',name='Children',propid='0xeec1b00b',type='object')
 for o,id,x in((little,0x21,4),(big,0x20,36),(cat,0x22,68)):
  for s in o.iter('prop'):
   if s.get('name')=='Scale'and o is not cat:s.set('value','%g'%(float(s.get('value'))*30/42))
  place(o,id,(x,0,x+30,30));c.remove(o);sk.append(o)
 sk[:]=list(reversed(list(sk)));sk.set('count',str(len(sk)));c.append(species)
 for page in range(4):panel(0x800+page,(RX0+10,PT+40,RX1-10,PB-8),WHITE if page!=2 else'')
 arrows=sched.native_layout('ItemGrid')
 fbd=sched.native_layout('CAPFBDBasic')
 def section(window_id,comment_text):
  win=next(x for x in fbd.iter('object')if cid(x)==window_id);return copy.deepcopy(next(x for x in win.iter('object')if comment(x)==comment_text))
 def arrow(name):return copy.deepcopy(next(x for x in arrows.iter('object')if comment(x)==name and x.get('cls')=='Button'))
 # Page 1: 2x2 breed tiles; native pickers page with the arrows alone (the slider 0x60 stays
 # in the layout for the controller, hidden in code).
 for n in range(4):
  x=342+(n%2)*168;y=144+(n//2)*142
  button(0x100+n,(x,y,x+160,y+136),TILE,True,.3)
  panel(0x180+n,(x+10,y+8,x+150,y+106),PLATE,.3);picture(0x120+n,(x+12,y+10,x+148,y+104))
  text(0x140+n,(x+6,y+106,x+154,y+134),1,BOLD10)
 place(arrow('Scroll left'),3,(342,427,364,450));place(arrow('Scroll right'),4,(648,427,670,450));slider(0x60,(370,426,642,451))
 # Page 2: colour and fur type on one plate (0x2f0), the layer table with its tool column, then
 # the help / opacity.
 panel(0x2f0,(342,142,670,228),PLATE,.3)
 for n in range(5):
  x=380+n*46;picture(0x280+n,(x+3,149,x+33,179));button(0x200+n,(x,146,x+36,182),OUTLINE,True,.3)
 place(arrow('Scroll right'),0x205,(612,152,634,177))
 for n in range(5):
  x=388+n*50;place(set_icon(section(0x40f22202,'Body'),FUR[n]),0x210+n,(x,188,x+36,224))
 layers=sched.native_layout('CAPCCMAdvanced')
 def layer_button(text_):return copy.deepcopy(next(x for x in layers.iter('object')if comment(x)==text_))
 # The layer list is a TS3 picker table: ObjectListPicker frame (1d22a854) and white list
 # (766f8cac), header row (Nombre | Opacidad), column rule, TableContainer's alternate row colour
 # (0xffd2ebf7), hairlines, the selected row drawn with TableTextWithBackground's highlight bar
 # tinted blue (ShadeColor), five rows (base + 4 layers; six left the help text no room) and the table's own vertical Scrollbar
 # (TableContainer 'Table vertical scrollbar', 0x293; the old horizontal slider 0x290 is hidden).
 def fill(id,r,color):
  n=panel(id,r,'',0,1);own(n,'FillColor').set('value',color);return n
 TOP,RH,ROWS=255,21,5;RL,RR,COL=346,616,536
 BOT=TOP+ROWS*RH
 panel(0x2f1,(342,234,638,BOT+3),'1d22a854c78c91b3',.15);panel(0x2f2,(345,254,635,BOT),'766f8cac65af1d8e',.2)
 text(0x2f3,(354,236,COL-2,254),0,BOLD10);text(0x2f4,(COL+2,236,RR,254),1,BOLD10)
 for k,n in enumerate((1,3)):fill((0x2f5,0x2f6)[k],(RL,TOP+n*RH,RR,TOP+(n+1)*RH),'0xffd2ebf7')
 for k,n in enumerate((1,2,3,4)):fill((0x2f8,0x2f9,0x2fa,0x2fc)[k],(RL+2,TOP+n*RH,RR-2,TOP+n*RH+1),'0x30002040')
 rule=panel(0x2f7,(COL,238,COL+1,BOT),'ce94bff5e22d1622',0,1);own(rule,'FillColor').set('value','0xff002040')
 HL='1640a5fa6c61e484';SEL=['','','','',HL,'',HL,HL]
 for n in range(ROWS):
  y=TOP+n*RH;b=button(0x220+n,(RL,y,RR,y+RH),SEL,True,0,1);ui.prop(b,'ShadeColor','0xeec1b004','uint32','0xff9dc0ec')
  text(0x240+n,(354,y,COL-2,y+RH),0,BOLD10);text(0x248+n,(COL+2,y,RR,y+RH),1,REGULAR)
 table=sched.native_layout('TableContainer')
 bar=place(copy.deepcopy(next(x for x in table.iter('object')if x.get('cls')=='Scrollbar'and comment(x)=='Table vertical scrollbar')),0x293,(619,255,634,BOT-1))
 own(bar,'WindowFlags').set('value','0x0000000b')
 # Layer tools: the four in CAS's round glass style (CAPCCMAdvanced New / Remove Layer); move up /
 # down are the same glass button with TS3's white up / down arrows (EditTownPlaceDialog
 # positioning glyphs c6fb5bc7 / 71856d48, drawn at the size of the '+' glyph).
 def glass(icon):
  o=layer_button('New Layer');set_icon(o,icon);s=o.find(".//object[@cls='IconDrawable']/prop[@name='Scale']");s.set('value','%g'%(float(s.get('value'))*.4));return o
 place(layer_button('New Layer'),0x230,(642,234,670,262));place(glass(full('c6fb5bc7','EditTownPlaceDialog')),0x231,(642,266,670,294))
 place(glass(full('71856d48','EditTownPlaceDialog')),0x232,(642,298,670,326));place(layer_button('Remove Layer'),0x233,(642,330,670,358))
 slider(0x290,(394,390,618,415))
 # Help: TS3 draws wrapped, centred text from the middle of its box downwards (top alignment
 # dropped the wrapping), so the box is centred where the first line goes.
 text(0x285,(340,BOT+2,672,BOT+34),1,REGULAR)
 text(0x292,(342,BOT+6,670,BOT+26),1,BOLD10);slider(0x291,(394,BOT+28,618,BOT+53))
 # Marking browser (palette, fur types, layer list and tools hide while it is open; '+' closes it).
 for n in range(9):
  x=389+n%3*80;y=144+n//3*72;button(0x250+n,(x,y,x+74,y+68),TILE,True,.3);picture(0x270+n,(x+6,y+4,x+68,y+64))
 place(arrow('Scroll left'),0x261,(396,362,418,385));place(arrow('Scroll right'),0x262,(594,362,616,385));slider(0x260,(424,361,588,386))
 text(0x263,(360,392,652,424),1,BOLD10)
 # Page 3: the CAPFBDBasic section buttons as vertical folder tabs tucked under the left edge of
 # the page's white card (0x3e0, authored after them, so on top); the dialog brings the selected
 # tab in front of the card, which reads as the open folder.
 for n,name in enumerate(('Face & Body','Body','Face','Eyes','Snout','Ears',None)):
  r=(332,140+n*44,382,190+n*44)
  # Known (bench 7/12): the dog Face tab shows its frame but no icon; a byte copy of its native PNG
  # under our own key drew nothing either, so the cause is not the image (pending).
  if name:place(section(0x40f22202,name),0x300+n,r);twin(section(0x40f22203,name),0x300+n,r)
  else:place(set_icon(section(0x40f22202,'Body'),TAIL),0x300+n,r)
 panel(0x3e0,(374,136,680,454),WHITE)
 panel(0x380,(406,142,646,266),PLATE,.3);picture(0x330,(410,145,642,263))
 place(arrow('Scroll left'),0x341,(382,193,404,216));place(arrow('Scroll right'),0x342,(650,193,672,216));slider(0x340,(394,270,660,295))
 panel(0x3f0,(382,300,672,448),PLATE,.3)
 minus=sched.round_button('29dbe00f0a077ab0');plus=sched.round_button('8ba4b80a9a3e4e1e')
 # Each morph row: its name (section + number) over [-] slider [+].
 for n in range(3):
  y=304+n*48;text(0x328+n,(414,y-6,638,y+14),0,BOLD10)
  place(copy.deepcopy(minus),0x310+n*2,(388,y+20,412,y+44));place(copy.deepcopy(plus),0x311+n*2,(642,y+20,666,y+44));slider(0x320+n,(414,y+19,638,y+44))
 # Page 4: zodiac wheel (round TS3 buttons, chosen sign large in the middle) above the trait
 # radios on their own plate (0x4f0).
 cx,cy,rad=506,226,72
 for n,sg in enumerate(SIGNS):
  a=math.radians(-90+n*30);x=round(cx+rad*math.cos(a));y=round(cy+rad*math.sin(a))
  place(set_icon(pet_button('Female'),f64('sign_%s_sm'%sg)),0x450+n,(x-17,y-17,x+17,y+17))
  panel(0x481+n,(cx-27,cy-38,cx+27,cy+16),f64('sign_'+sg),0,1)
 text(0x470,(cx-58,cy+16,cx+58,cy+36),1,BOLD10)
 panel(0x4f0,(342,322,670,452),PLATE,.3)
 for r in range(5):
  y=328+r*24;panel(0x490+r,(cx,y+10,cx+1,y+11),'')
  for col,x in enumerate((cx-38,cx-11,cx+16)):place(radio(),0x400+r*3+col,(x,y,x+22,y+22))
  text(0x430+r*2,(350,y+1,cx-44,y+21),2,REGULAR);text(0x431+r*2,(cx+44,y+1,662,y+21),0,REGULAR)
 # Accept / cancel at the native frame's bottom-right bulge.
 place(sched.cancel(),2,(W-94,H-56,W-65,H-27));place(sched.accept(),1,(W-69,H-70,W-13,H-14))
 # 0.38.8 margin fix: the right panel and everything on it 13 px to the left (ends at W-35); the left
 # panel 13 px narrower: full-width rows end 13 px sooner, the gender pair moves 13 px, the camera
 # puck stays centred (7 px). Top-level areas only (page contents are placed relative to their page later).
 if MARGIN_FIX:
  for o in c:
   a=own(o,'Area');i=cid(o)
   if a is None or i in(ROOT+1,ROOT+2):continue
   x0,y0,x1,y1=[float(v)for v in a.get('value').split(',')];mid=(x0+x1)/2
   if x0>=RX0-4:x0,x1=x0-13,x1-13
   elif x1<=LX1+1:
    if x1-x0>=200:x1-=13
    elif mid>=200:x0,x1=x0-13,x1-13
    elif 120<=mid<=215:x0,x1=x0-7,x1-7
   a.set('value',','.join('%g'%v for v in(x0,y0,x1,y1)))
 # TS3 radio buttons (ButtonType 3) deselect the other radios of their group in the same parent
 # when clicked (a click on age cleared gender and the visible cat twin) and, given groups of their
 # own, stopped showing any selection (bench 7/12). The dialog sets every selection itself, so the
 # radios become toggle buttons like the colour swatches, whose selection always showed.
 for o in c.iter('object'):
  t=own(o,'ButtonType')
  if t is not None and t.get('value')=='3':t.set('value','2')
 # Each page's controls live inside that page's white inset (0x800+page), so a page change hides
 # one container like the native CAS panels do. Hiding the controls one by one left the clicked
 # ones drawn over the other pages (ghost icons, also with the real mouse).
 boxes={cid(o)-ROOT:o for o in c if cid(o)is not None and 0x800<=cid(o)-ROOT<=0x803}
 def page_of(i):
  j=i-TWIN if i>=TWIN else i
  if j in(3,4,0x60):return 0
  return (j>>8)-1 if 0x100<=j<=0x4ff else None
 for o in list(c):
  i=cid(o)
  if i is None or i==ROOT:continue
  page=page_of(i-ROOT)
  if page is None:continue
  box=boxes[0x800+page];bx,by=[float(v)for v in own(box,'Area').get('value').split(',')[:2]]
  a=[float(v)for v in own(o,'Area').get('value').split(',')];own(o,'Area').set('value',','.join('%g'%v for v in(a[0]-bx,a[1]-by,a[2]-bx,a[3]-by)))
  kids=own(box,'Children')
  if kids is None:kids=E.SubElement(box,'prop',name='Children',propid='0xeec1b00b',type='object')
  c.remove(o);kids.append(o)
 # Inside the coat page the marking browser (0x2e0) and the colour/fur/layer view (0x2e1) are
 # two containers the dialog swaps, for the same reason (a picked marking tile stayed drawn).
 coat=boxes[0x801];ck=own(coat,'Children');cw=[float(v)for v in own(coat,'Area').get('value').split(',')]
 bin_ids=set(range(0x250,0x264))|set(range(0x270,0x279))
 view_ids=set(range(0x200,0x206))|set(range(0x210,0x215))|set(range(0x220,0x226))|set(range(0x231,0x234))|set(range(0x240,0x24e))|set(range(0x280,0x286))|set(range(0x290,0x294))|set(range(0x2f0,0x2fe))
 for sub,ids in((0x2e1,view_ids),(0x2e0,bin_ids)):
  w=panel(sub,(0,0,cw[2]-cw[0],cw[3]-cw[1]),'');c.remove(w);wk=E.SubElement(w,'prop',name='Children',propid='0xeec1b00b',type='object')
  for o in list(ck):
   if cid(o)is not None and cid(o)-ROOT in ids:ck.remove(o);wk.append(o)
  wk.set('count',str(len(wk)));ck.append(w)
 for sub in(0x2e0,0x2e1):
  w=next(o for o in ck if cid(o)==ROOT+sub);wk=own(w,'Children');wk[:]=list(reversed(list(wk)))
 for box in boxes.values():
  kids=own(box,'Children');kids[:]=list(reversed(list(kids)));kids.set('count',str(len(kids)))
 order=[cid(o)-ROOT for o in c.iter('object')if cid(o)is not None and ROOT<cid(o)<ROOT+0x2000]
 c.set('count',str(len(c)));c[:]=list(reversed(list(c)));E.indent(g);dest=O/(NAME+'.xml');E.ElementTree(g).write(dest,encoding='utf-8',xml_declaration=True)
 resources.insert(0,dict(type=0x025c95b6,group=0,instance=fnv(NAME),file=dest.name,sha256=sha(dest),name=NAME,replaces_sha256=None))
 src=B/'ui/pets/layouts/source';src.mkdir(parents=True,exist_ok=True);(src/dest.name).write_bytes(dest.read_bytes())
 required=json.loads((PORT.parent/'contract.json').read_text(encoding='utf8'))['drawing_order']
 missing=sorted(set(required)-set(order));assert not missing,[hex(m)for m in missing]
 twins=sorted(i-TWIN for i in order if i>=TWIN)
 (O/'manifest.json').write_text(json.dumps(dict(version=VERSION,layout=NAME,size=[W,H],base=ROOT,twin_offset=TWIN,twins=twins,resources=resources),indent=1),encoding='utf8')
 print('Native pet purchase layout:',len(order),'controls,',len(twins),'cat twins,',len(resources),'resources;',resources[0]['sha256'][:12])
# Authored fur-type glyphs (smooth, shaggy, loose, fluffy, curly) and a tail glyph: white
# strokes with the soft dark edge of TS3's white CAS icons; IconDrawable tints them.
def glyph(name,draw):
 S=4;im=Image.new('RGBA',(40*S,40*S));d=ImageDraw.Draw(im);draw(d,S)
 a=im.split()[3];shadow=Image.new('RGBA',im.size,(0,20,60,0));shadow.putalpha(a.filter(ImageFilter.GaussianBlur(3*S)).point(lambda v:int(v*.55)))
 out=Image.alpha_composite(shadow,im).resize((40,40),Image.Resampling.LANCZOS)
 key=fnv('Elanvr.OFB.PetNative0385.'+name);p=O/('%016x.png'%key);O.mkdir(parents=True,exist_ok=True);out.save(p)
 RES.append(dict(type=0x2f7d0004,group=0,instance=key,file=p.name,sha256=sha(p),authored_icon=name,dimensions=[40,40],replaces_sha256=None));return'%016x'%key
RES=[]
def ring():
 """TS3's chrome camera ring, cut from the CAS puck hub (DeltaBuild0 4b0071491527f81f): the
 pixels inside the ring's outer edge (fitted circle, 1 px soft edge), the frosted plate dropped."""
 import io;from build_business_schedule_ui_0381 import dbpf
 pkg='D:/The Sims 3 Ultimate Collection/The Sims 3/GameData/Shared/Packages/DeltaBuild0.package'
 e,=[e for e in dbpf.read_index(pkg)if e[0]==0x2f7d0004 and e[2]==0x4b0071491527f81f]
 hub=Image.open(io.BytesIO(dbpf.read_resource(pkg,e))).convert('RGBA');cx,cy,R=70.0,71.3,40.8
 out=Image.new('RGBA',(84,84))
 for y in range(84):
  for x in range(84):
   sx,sy=x+28,y+29;d=math.hypot(sx+.5-cx-.5,sy+.5-cy-.5);k=max(0.,min(1.,R+.5-d))
   if k>0:r,g,b,a=hub.getpixel((sx,sy));out.putpixel((x,y),(r,g,b,int(a*k)))
 key=fnv('Elanvr.OFB.PetNative0385.camera_ring');p=O/('%016x.png'%key);out.save(p)
 RES.append(dict(type=0x2f7d0004,group=0,instance=key,file=p.name,sha256=sha(p),derived_from='2f7d0004:00000000:4b0071491527f81f',dimensions=[84,84],replaces_sha256=None));return'%016x'%key
def strokes(d,S,lines,w=3):
 for l in lines:d.line([(x*S,y*S)for x,y in l],fill=(255,255,255,255),width=w*S,joint='curve')
def smooth(d,S):strokes(d,S,[[(9+i*6,31),(15+i*6,9)]for i in range(4)])
def shaggy(d,S):strokes(d,S,[[(8,y),(12,y-5),(16,y),(20,y-5),(24,y),(28,y-5),(32,y)]for y in(14,23,32)])
def loose(d,S):strokes(d,S,[[(7+t,y+4*math.sin(t/3.2))for t in range(0,27,2)]for y in(12,21,30)])
def fluffy(d,S):
 for x,y,r in((13,14,5),(26,13,6),(12,27,6),(26,27,5),(20,20,5)):d.ellipse([(x-r)*S,(y-r)*S,(x+r)*S,(y+r)*S],outline=(255,255,255,255),width=3*S)
def curly(d,S):
 for cx_,cy_ in((13,13),(27,13),(13,27),(27,27)):
  pts=[(cx_+(1+t*.55)*math.cos(t),cy_+(1+t*.55)*math.sin(t))for t in[i*.35 for i in range(28)]];strokes(d,S,[pts],2)
def tail(d,S):strokes(d,S,[[(8,32),(14,30),(20,26),(25,20),(28,14),(30,9),(33,7)]],4)
if __name__=='__main__':main()
