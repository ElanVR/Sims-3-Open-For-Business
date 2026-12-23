"""Native "Probarse ropa" and "Cambiar estilo de vestir" windows, rebuilt with TS3 art (0.38.9).

User request (8/12/2026, after the native "Comprar ropa" 0.38.8): "ahora quiero que hagas lo mismo con
la interfaz de 'Probarse Ropa' y 'Cambiar estilo de vestir'". Same family as the pet, salon and clothing
purchase windows (title glow, blue panels, white card, accept / cancel in the frame bulge, panels ending
at W-35 so the frame's light interior leaves 10 px on both sides) and the SAME relative control IDs as
Elanvr.OpenForBusiness.ClothingTry / ClothingStyle, so ClothingCollectionDialog keeps one controller.
TS2 skeleton kept: Try has no 3D preview (the Sim tries the clothes on in the world), Style shows the
Sim on the left. Every image is installed TS3 artwork referenced by key (plus the camera ring already
in the package); native objects are deep-copied from the game's layouts:
- frame, title glow, blue panels, white card, tiles, preview plate: as the clothing purchase window
- garment type: CAS clothing category buttons (tops, bottoms, outfits, shoes: TS2 reached shoes by
  pressing bottoms twice, as the purchase window already shows them on their own button)
- Style: the 3D scene on the HUDPetAdoptionEntry plate and the CAS camera puck (approved ring)
- pages: ItemGrid arrows and "n / m" (the TS2 page slider 0x60 and tall tiles 0x140 / 0x200 are gone)
No authored art, no CAS frames. Controls new to these windows: 0x23 (shoes), 0x61 (page n / m);
Style also 0x70-0x73 (camera puck) and twelve tiles (0x100-0x10B / 0x120-0x12B, 4 x 3).

Writes D:/TS3_Modding_Build/OFB/clothing_try_style_native_ui_0_38_9/{two layout xml, manifest.json}
and ui/clothing/{try_on,change_style}/layouts/source/ (copies of the layouts).
"""
from pathlib import Path
import sys,json,hashlib,copy,re,xml.etree.ElementTree as E
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B/'tools'),str(B)]
import build_business_layouts as ui
import build_business_schedule_ui_0381 as sched
from package_mod import fnv
O=Path('D:/TS3_Modding_Build/OFB/clothing_try_style_native_ui_0_38_9')
# The shipped TS2-port layouts (0.38.8 release): Style's 0x50 is the SceneMgrWindow the 3D preview needs.
RELEASE=Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.38.8/Elanvr_OpenForBusiness_TS3.package')
RELEASE_SHA='d9a7af09f1b7b5e9c347029f45b62635a92ffec5659de0d9b23872d1a6ad9746';PORT_ROOT=0xd0fb9000
NAVY='0xff0b246e';TITLE='0xff004479';REGULAR='0x062ead04';BOLD10='0x062eae06';BOLD11='0x062eae08'
RING='%016x'%fnv('Elanvr.OFB.PetNative0385.camera_ring')
# kind -> (root, size, source folder); Try: compact card only; Style: preview + card (as the purchase window).
KINDS={'Try':(0xD0FD7000,(466,432),'try_on'),'Style':(0xD0FD8000,(712,536),'change_style')}
def sha(p):return hashlib.sha256(Path(p).read_bytes()).hexdigest()
own=sched.own_prop
def cid(o):p=own(o,'ControlID');return int(p.get('value'),0)if p is not None else None
def comment(o):p=own(o,'Comment');return(p.get('value')or'')if p is not None else''
def shipped_ports():
 import dbpf
 assert hashlib.sha256(RELEASE.read_bytes()).hexdigest()==RELEASE_SHA,'0.38.8 release changed'
 es=dbpf.read_index(str(RELEASE));out={}
 for kind in KINDS:
  e,=[e for e in es if e[0]==0x025c95b6 and e[2]==fnv('Elanvr.OpenForBusiness.Clothing'+kind)]
  out[kind]=E.ElementTree(E.fromstring(dbpf.read_resource(str(RELEASE),e).decode('utf-8-sig')))
 return out
def build(kind,port):
 ROOT,(W,H),folder=KINDS[kind];NAME='Elanvr.OpenForBusiness.Clothing%s.NativeSelect'%kind;style=kind=='Style'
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
 TILE=[full(k,'HUDPetAdoptionEntry')for k in('5308a4fe','5308a4fe','d5e78466','91c7e498','91c7e498','5308a4fe','91c7e498','91c7e498')]
 PLATE=full('bd966270','HUDPetAdoptionEntry')
 BLUE=full('c23fc72b','HUDPetAdoptionDialog');WHITE=full('35fd137c','HUDPetAdoptionDialog')
 SMOOTH=(.333333343,.05,.333333343,.05)
 # Frame interior: light from x=12 to W-25 (DialogDrawable rim + shadow); panels keep 10 px of frame on
 # both sides (LX0=22, RX1=W-35), as the purchase window. No tabs above the card: panels start at 66.
 PT,PB=66,H-74;LX0,LX1=22,262;RX0=LX1+8 if style else 22;RX1=W-35
 # Back to front (reversed at the end: TS3 draws the first child on top).
 gm=max(60,(W-412)//2)
 panel(0,(gm,2,W-gm,54),full('54c62bb0','HUDPetAdoptionDialog'))
 text(8,(gm+20,6,W-gm-20,48),1,BOLD11,TITLE)
 if style:
  # Left: the 3D preview on the thumbnail plate, the camera puck under it (as the purchase window).
  panel(0x700,(LX0,PT,LX1,PB),BLUE,SMOOTH)
  panel(0x705,(LX0+10,PT+10,LX1-10,PB-94),PLATE,.3)
  scene=from_port(0x50,(LX0+14,PT+14,LX1-14,PB-98));assert scene.get('cls')=='SceneMgrWindow',scene.get('cls')
  text(0x58,(LX0+14,PT+14,LX1-14,PB-98),1,REGULAR)
  puck=sched.native_layout('CABPuck');pcx,pcy=(LX0+LX1)//2,PB-46
  panel(0x806,(pcx-43,pcy-43,pcx+41,pcy+41),RING,0,1)
  x0,y0=pcx-36,pcy-36
  for id,name in((0x70,'Zoom in'),(0x71,'Zoom Out'),(0x72,'Rotate Left'),(0x73,'RotateRight')):
   o=copy.deepcopy(next(x for x in puck.iter('object')if comment(x)==name and'Button'in x.get('cls')));a=[float(v)for v in own(o,'Area').get('value').split(',')]
   place(o,id,(x0+a[0]-13,y0+a[1]-48,x0+a[2]-13,y0+a[3]-48))
  panel(0,(pcx-6,pcy-6,pcx+6,pcy+6),full('b3c22355','CABPuck'),0,1)
 panel(0x701,(RX0,PT,RX1,PB),BLUE,SMOOTH)
 CX0,CY0,CX1,CY1=RX0+10,PT+10,RX1-10,PB-8
 panel(0x800,(CX0,CY0,CX1,CY1),WHITE)
 # Card, row 1: garment type (CAS clothing categories).
 cats=sched.native_layout('CASClothingCategory')
 for n,name in enumerate(('TOPS','BOTTOMS','OUTFITS','SHOES')):
  o=copy.deepcopy(next(x for x in cats.iter('object')if comment(x)==name and x.get('cls')=='Sims3IconButton'))
  place(o,0x20+n,(CX0+10+n*40,CY0+8,CX0+52+n*40,CY0+50))
 # Tiles, 4 columns (Try 2 rows, Style 3 rows), centred in the card.
 rows=3 if style else 2;gx=CX0+((CX1-CX0)-(4*86+3*8))//2
 for n in range(4*rows):
  x=gx+(n%4)*94;y=CY0+58+(n//4)*94
  button(0x100+n,(x,y,x+86,y+86),TILE,.3);picture(0x120+n,(x+6,y+5,x+80,y+79))
 assert CY0+58+rows*94-8<=CY1-34,('tiles reach the pager',kind)
 # Footer: pages (ItemGrid arrows, n / m).
 fy=CY1-26
 arrows=sched.native_layout('ItemGrid')
 def arrow(name):return copy.deepcopy(next(x for x in arrows.iter('object')if comment(x)==name and x.get('cls')=='Button'))
 pager=[place(arrow('Scroll left'),3,(CX1-118,fy,CX1-96,fy+23)),text(0x61,(CX1-94,fy,CX1-34,fy+23),1,REGULAR),place(arrow('Scroll right'),4,(CX1-32,fy,CX1-10,fy+23))]
 for o in pager[::2]:f=own(o,'WindowFlags');f.set('value','0x%08x'%(int(f.get('value'),0)|1))
 place(sched.cancel(),2,(W-94,H-56,W-65,H-27));place(sched.accept(),1,(W-69,H-70,W-13,H-14))
 # TS3 radios (ButtonType 3) clear each other and stop drawing the selection: the dialog sets every selection.
 for o in c.iter('object'):
  t=own(o,'ButtonType')
  if t is not None and t.get('value')=='3':t.set('value','2')
 # The card's controls live inside it (relative areas), like the other native windows.
 card=next(o for o in c if cid(o)==ROOT+0x800);bx,by=CX0,CY0
 inside=set(range(0x20,0x24))|{3,4,0x61}|set(range(0x100,0x100+4*rows))|set(range(0x120,0x120+4*rows))
 kids=E.SubElement(card,'prop',name='Children',propid='0xeec1b00b',type='object')
 for o in list(c):
  i=cid(o)
  if i is None or i-ROOT not in inside:continue
  a=[float(v)for v in own(o,'Area').get('value').split(',')];own(o,'Area').set('value',','.join('%g'%v for v in(a[0]-bx,a[1]-by,a[2]-bx,a[3]-by)))
  c.remove(o);kids.append(o)
 kids[:]=list(reversed(list(kids)));kids.set('count',str(len(kids)))
 order=[cid(o)-ROOT for o in c.iter('object')if cid(o)is not None and ROOT<cid(o)<ROOT+0x2000]
 c.set('count',str(len(c)));c[:]=list(reversed(list(c)));E.indent(g);dest=O/(NAME+'.xml');E.ElementTree(g).write(dest,encoding='utf-8',xml_declaration=True)
 src=B/'ui/clothing'/folder/'layouts/source';src.mkdir(parents=True,exist_ok=True);(src/dest.name).write_bytes(dest.read_bytes())
 # Every control the controller touches exists (old window's IDs + the native additions), except the
 # TS2 slider, the TS2 frame panels and the TS2 tall tile set, which the native branch never reaches.
 old=[cid(o)-PORT_ROOT for o in port.iter('object')if cid(o)is not None and PORT_ROOT<cid(o)<PORT_ROOT+0x1000]
 gone={0x60,0x702,0x703}|set(range(0x140,0x148))|set(range(0x200,0x208))|({0x700}if not style else set())
 missing=sorted(set(old)-set(order)-gone);assert not missing,(kind,[hex(m)for m in missing])
 for extra in(0x23,0x61)+((0x58,0x70,0x71,0x72,0x73)if style else()):assert extra in order,(kind,hex(extra))
 assert len(order)==len(set(order)),'duplicate ControlID'
 import native_image_index as nii
 idx=nii.index();used=sorted(set(re.findall(r'2f7d0004:[0-9a-f]{8}:([0-9a-f]{16})',E.tostring(g,encoding='unicode'))))
 unknown=[u for u in used if u not in idx and u!=RING];assert not unknown,unknown
 return dict(type=0x025c95b6,group=0,instance=fnv(NAME),file=dest.name,sha256=sha(dest),name=NAME,replaces_sha256=None,size=[W,H],base=ROOT,controls=len(order),images=len(used),tiles=4*rows)
def main():
 O.mkdir(parents=True,exist_ok=True);ports=shipped_ports();resources=[build(kind,ports[kind])for kind in KINDS]
 (O/'manifest.json').write_text(json.dumps(dict(version='0.38.9',layouts=[r['name']for r in resources],resources=resources),indent=1),encoding='utf8')
 for r in resources:print(r['name'],r['size'],r['controls'],'controls,',r['images'],'images,',r['tiles'],'tiles;',r['sha256'][:12])
if __name__=='__main__':main()
