"""0.39.6 native CAS parity in the ported CAS windows (user 19/12/2026: "Ok aplicalo todo").

Edits the layouts shipped in the 0.39.5 package (every later fix kept: margins, rename) and adds one:
- Elanvr.OpenForBusiness.SalonAppearance.NativeSelect (salon "Cambiar apariencia"), hair tools row: the five dye
  swatches shrink (44 -> 38 px) to make room for CAS's hair colour button (0x35, CASHair "Color") and hats silhouette
  (0x34, CASHair 0x05dbb906); makeup zone row: the zone name shrinks and CAS's makeup opacity slider (0x36,
  CASMakeup "Opacity", with its game-translated caption) sits before the Delete glass.
- Elanvr.OpenForBusiness.ClothingBuy.NativeSelect / ClothingStyle.NativeSelect: fifth garment tab 0x24, CAS's
  ACCESSORIES category (CASClothingCategory); Buy's add / remove buttons move 18 px right.
- Elanvr.OpenForBusiness.SalonHairColor (new): CAS's advanced hair colour window (CASHairAdvanced) on the native modal
  frame of our windows (CAS frames stay in CAS): hair diagram (region shells 0x40-0x43, channel buttons 0x24-0x27 with
  their leader lines and captions, fill swatches 0x44-0x47), swatches / wheel tabs 0x22 / 0x23, TS3's ColorPicker 0x29,
  accept 1 / cancel 2. No CAS mouse trap (it drives CASController's camera).
Only installed TS3 art is referenced. Writes D:/TS3_Modding_Build/OFB/cas_parity_ui_0_39_6/{layouts, manifest.json}.
"""
from pathlib import Path
import sys,json,hashlib,copy,re,xml.etree.ElementTree as E
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B/'tools'),str(B)]
import build_business_layouts as ui
import build_business_schedule_ui_0381 as sched
from package_mod import fnv
from dbpf import read_index,read_resource
O=Path('D:/TS3_Modding_Build/OFB/cas_parity_ui_0_39_6')
BASE=Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.39.5/Elanvr_OpenForBusiness_TS3.package')
# 0.39.7: layouts are still built from the 0.39.5 ones; replaces_sha256 names what they replace in the installed 0.39.6.
PREV=Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.39.7/Elanvr_OpenForBusiness_TS3.package')
LAYOUT=0x025c95b6
own=sched.own_prop
NAVY='0xff0b246e';TITLE='0xff004479';BOLD11='0x062eae08'
def cid(o):p=own(o,'ControlID');return int(p.get('value'),0)if p is not None else None
def comment(o):p=own(o,'Comment');return(p.get('value')or'')if p is not None else''
def area(o):return[float(v)for v in own(o,'Area').get('value').split(',')]
def set_area(o,a):own(o,'Area').set('value',','.join('%g'%v for v in a))
def sha(p):return hashlib.sha256(Path(p).read_bytes()).hexdigest()
_index=None
def shipped(name):
 global _index
 if _index is None:_index=read_index(str(BASE),raw_keys=True)
 e,=[e for e in _index if e[0]==LAYOUT and e[2]==fnv(name)]
 return E.fromstring(read_resource(str(BASE),e,raw_keys=True).decode('utf-8-sig'))
def find(root,id):return next(o for o in root.iter('object')if cid(o)==id)
def parent_of(root,child):
 for o in root.iter('object'):
  k=own(o,'Children')
  if k is not None and child in list(k):return k
 raise LookupError(cid(child))
def native(layout,test):return copy.deepcopy(next(x for x in sched.native_layout(layout).iter('object')if test(x)))
def toggles(o):
 # TS3 radios (ButtonType 3) clear each other and stop drawing the selection: the dialogs set it (as 0.38.7).
 for x in o.iter('object'):
  t=own(x,'ButtonType')
  if t is not None and t.get('value')=='3':t.set('value','2')
 g=own(o,'ButtonGroupID')
 if g is not None:g.set('value','0')
 return o
def adopt(root,o,id,a):sched.ROOT=root;return toggles(sched.adopt(E.Element('x'),o,id,a))
def put_front(kids,o):kids.insert(0,o);kids.set('count',str(len([x for x in kids if x.tag=='object'])))

def salon():
 NAME='Elanvr.OpenForBusiness.SalonAppearance.NativeSelect';ROOT=0xD0FD4000;g=shipped(NAME);card=find(g,ROOT+0x800);kids=own(card,'Children')
 # Dyes: 38 px swatches every 42 px (their tinted layers scale with them).
 S0,S=44,38
 for n in range(5):
  x=14+n*42;y=8+(S0-S)/2
  for id in(0x80+n,0x90+n):
   o=find(card,ROOT+id);set_area(o,(x,y,x+S,y+S))
  box=find(card,ROOT+0x90+n)
  for w in own(box,'Children').findall('object'):set_area(w,[round(v*S/S0,2)for v in area(w)])
 last=14+4*42+S;assert last==220,last
 hair=sched.native_layout('CASHair')
 colour=native('CASHair',lambda o:cid(o)==0x05dbb950)
 hats=native('CASHair',lambda o:cid(o)==0x05dbb906)
 put_front(kids,adopt(ROOT,colour,0x35,(228,14,260,46)))
 put_front(kids,adopt(ROOT,hats,0x34,(266,12,300,46)))
 # Create a Style for hats (hat view, dyes hidden) and glasses: CASHair's Design button.
 put_front(kids,adopt(ROOT,design_button(),0x37,(14,12,84,45)))
 # Makeup zone row: < name > then the opacity slider, then Delete (unchanged at 307).
 set_area(find(card,ROOT+0x33),(40,16,150,44));set_area(find(card,ROOT+0x30),(154,19,176,42))
 slider=native('CASMakeup',lambda o:cid(o)==0x096d7730)
 for n in('WinProcs','Comment'):
  p=own(slider,n)
  if p is not None:slider.remove(p)
 ui.prop(slider,'ControlID','0xeec1b001','uint32',hex(ROOT+0x36));set_area(slider,(186,24,302,48))
 label=own(slider,'Children').find('object');set_area(label,(0,-16,116,-2))
 put_front(kids,slider)
 assert own(find(card,ROOT+0x31),'Area').get('value')=='307,14,339,46'
 return NAME,g

def clothing(kind):
 NAME='Elanvr.OpenForBusiness.Clothing%s.NativeSelect'%kind;ROOT={'Buy':0xD0FD6000,'Style':0xD0FD8000}[kind];g=shipped(NAME);card=find(g,ROOT+0x800);kids=own(card,'Children')
 assert area(find(card,ROOT+0x23))==[130,8,172,50]
 acc=native('CASClothingCategory',lambda o:comment(o)=='ACCESSORIES'and o.get('cls')=='Sims3IconButton')
 put_front(kids,adopt(ROOT,acc,0x24,(170,8,212,50)))
 put_front(kids,adopt(ROOT,design_button(),0x25,(316,58,376,90)if kind=='Buy'else(316,13,376,45)))
 if kind=='Buy':
  for id in(0x32,0x33):o=find(card,ROOT+id);a=area(o);assert a==[200,12,377,46],a;set_area(o,(218,12,377,46))
 return NAME,g

def frame(NAME,ROOT,W,H):
 keys={}
 def full(prefix,layout):
  if prefix in keys:return keys[prefix]
  s=E.tostring(sched.native_layout(layout),encoding='unicode');m=sorted(set(re.findall(r'2f7d0004:[0-9a-f]{8}:(%s[0-9a-f]{%d})'%(prefix,16-len(prefix)),s)))
  assert len(m)==1,(prefix,layout,m);keys[prefix]=m[0];return m[0]
 ui.ROOT=ROOT;g,c=ui.layout(NAME,0,W,H,dialog=True);sched.native_root(g.find('object'))
 def panel(id,r,image,border=.333333343):
  n=ui.node(c,'Window',id,r);ui.prop(n,'WindowFlags','0xeec1b000','uint32','0x00002013');ui.prop(n,'FillColor','0xeec1b006','uint32','0x00000000')
  p=E.SubElement(n,'prop',name='FillDrawable',propid='0xeec1b007',type='object');d=E.SubElement(p,'object',cls='StdDrawable',clsid='0xb03c196f')
  p=E.SubElement(d,'prop',name='Image',propid='0x0f3ac75e',type='image',count='8')
  for k in range(8):E.SubElement(p,'value',type='image',key=ui.imagekey(image)if k==0 else'')
  ui.prop(d,'ScaleType','0xef3c000a','uint32',2);ui.prop(d,'ScaleFactor','0xef3c000b','pointf','1,1')
  p=E.SubElement(d,'prop',name='ScaleArea',propid='0xef3c000c',type='struct');s=E.SubElement(p,'struct',cls='Borders',clsid='Borders')
  b=border if isinstance(border,tuple)else(border,)*4
  for k,side in enumerate(('Left','Top','Right','Bottom'),1):ui.prop(s,side,str(k),'float',b[k-1])
  return n
 BLUE=full('c23fc72b','HUDPetAdoptionDialog');WHITE=full('35fd137c','HUDPetAdoptionDialog');GLOW=full('54c62bb0','HUDPetAdoptionDialog')
 # Back to front (reversed at the end: TS3 draws the first child on top).
 panel(0,(70,2,W-70,46),GLOW)
 n=ui.node(c,'Text',8,(80,6,W-80,40));ui.prop(n,'HorizontalAlign','0x6f43fccf','uint32',1);ui.prop(n,'VerticalAlign','0x6f43fcd0','uint32',1)
 ui.prop(n,'TextFont','0xeec1b00e','uint32',BOLD11);ui.prop(n,'TextColor','0x6f43fccd','uint32',TITLE);ui.prop(n,'WindowFlags','0xeec1b000','uint32','0x2013')
 panel(0x700,(22,52,W-35,H-74),BLUE,(.333333343,.05,.333333343,.05))
 panel(0x800,(32,62,W-45,H-84),WHITE)
 return g,c,panel,full

def design_colour():
 """Create a Style recolour window (user 19/12/2026): CASCompositor's material skewer buttons (0x1300a, fabric
 thumbnail 0x1301a) as a row 0x50-0x53 / 0x58-0x5b, its four colour buttons (0x1202a-d, swatches 0x1203a-d) as
 0x60-0x63 / 0x68-0x6b, its ColorPicker 0x29 and CASHairAdvanced's swatches / wheel tabs 0x22 / 0x23, on the
 native modal frame of our windows; accept 1 / cancel 2."""
 NAME='Elanvr.OpenForBusiness.DesignColor';ROOT=0xD0FD5000;W,H=700,612
 g,c,panel,full=frame(NAME,ROOT,W,H)
 comp=sched.native_layout('CASCompositor')
 def grab(test):return copy.deepcopy(next(x for x in comp.iter('object')if test(x)))
 def strip(o):
  for n in('WinProcs','Comment'):
   p=own(o,n)
   if p is not None:o.remove(p)
 for n in range(4):
  b=grab(lambda o:cid(o)==0x1300a)
  kids=own(b,'Children')
  for x in list(kids.findall('object')):
   if cid(x)==0x13006:kids.remove(x)
  kids.set('count',str(len(kids.findall('object'))))
  for x in b.iter('object'):
   if cid(x)==0x1301a:ui.prop(x,'ControlID','0xeec1b001','uint32',hex(ROOT+0x58+n))
  strip(b);ui.prop(b,'ControlID','0xeec1b001','uint32',hex(ROOT+0x50+n));x0=50+n*64;set_area(b,(x0,78,x0+61,140));toggles(b);c.append(b)
 grp=grab(lambda o:cid(o)==0x12040)
 for x in grp.iter('object'):
  i=cid(x)
  if i in range(0x1202a,0x1202e):ui.prop(x,'ControlID','0xeec1b001','uint32',hex(ROOT+0x60+i-0x1202a))
  if i in range(0x1203a,0x1203e):ui.prop(x,'ControlID','0xeec1b001','uint32',hex(ROOT+0x68+i-0x1203a))
 strip(grp);ui.prop(grp,'ControlID','0xeec1b001','uint32',hex(ROOT+0x6f));set_area(grp,(104,178,254,210));toggles(grp);c.append(grp)
 nat=sched.native_layout('CASHairAdvanced')
 for id in(0x22,0x23):
  o=copy.deepcopy(next(x for x in nat.iter('object')if cid(x)==id and x.get('cls')=='Sims3IconButton'));a=area(o);set_area(o,(a[0]+8,a[1]+36,a[2]+8,a[3]+36))
  strip(o);ui.prop(o,'ControlID','0xeec1b001','uint32',hex(ROOT+id));toggles(o);c.append(o)
 pick=grab(lambda o:cid(o)==0x1200b and o.get('cls')=='ColorPicker');strip(pick)
 ui.prop(pick,'ControlID','0xeec1b001','uint32',hex(ROOT+0x29));set_area(pick,(76,306,275,511));c.append(pick)
 # 0.39.7 fabrics (user 19/12/2026): CASCompositor's material category ComboBox 0x12004 and Material Grid 0x12001
 # (MaterialsGridItem cells) as a right-hand column 0x2a / 0x2b, like the native Materials Bin beside the colours.
 combo=grab(lambda o:cid(o)==0x12004 and o.get('cls')=='ComboBox');strip(combo)
 ui.prop(combo,'ControlID','0xeec1b001','uint32',hex(ROOT+0x2a));set_area(combo,(407,80,607,110));c.append(combo)
 grid=grab(lambda o:cid(o)==0x12001 and o.get('cls')=='ItemGrid');strip(grid)
 ui.prop(grid,'ControlID','0xeec1b001','uint32',hex(ROOT+0x2b));ui.prop(grid,'VisibleCols','0x05820900','uint32','6');ui.prop(grid,'VisibleRows','0x05820901','uint32','8')
 set_area(grid,(362,122,652,488));c.append(grid)
 # 0.39.8 saved / favourite / shared fabrics (user 19/12/2026): the bin's custom-content filter 0x12009, its
 # Favorites 0x120010, Delete 0x12002, Share 0x12003 and Save Material 0x12014 buttons and the "no materials" text
 # 0x12008, as 0x2c-0x31 (filter beside the categories, the rest under the grid as in the native bin).
 for nid,id,r in((0x12009,0x2c,(613,81,641,109)),(0x120010,0x2d,(546,494,567,514)),(0x12002,0x2e,(572,495,586,514)),(0x12003,0x2f,(591,495,606,514)),(0x12014,0x30,(611,494,632,514)),(0x12008,0x31,(380,140,632,300))):
  o=grab(lambda o,n=nid:cid(o)==n);strip(o);ui.prop(o,'ControlID','0xeec1b001','uint32',hex(ROOT+id));set_area(o,r);toggles(o);c.append(o)
 sched.ROOT=ROOT
 sched.adopt(c,sched.cancel(),2,(W-94,H-56,W-65,H-27));sched.adopt(c,sched.accept(),1,(W-69,H-70,W-13,H-14))
 for o in c.iter('object'):toggles(o)
 c.set('count',str(len(c)));c[:]=list(reversed(list(c)))
 ids={cid(o)-ROOT for o in g.iter('object')if cid(o)is not None and ROOT<=cid(o)<ROOT+0x1000}
 for need in[1,2,8,0x22,0x23,0x29,0x2a,0x2b,0x2c,0x2d,0x2e,0x2f,0x30,0x31]+list(range(0x50,0x54))+list(range(0x58,0x5c))+list(range(0x60,0x64))+list(range(0x68,0x6c)):assert need in ids,hex(need)
 assert not any(cid(o)==0x72c62dff or(cid(o)or 0)in range(0x12000,0x14000)or cid(o)==0x120010 for o in g.iter('object')),'native ids left'
 return NAME,g

def uniform():
 NAME='Elanvr.OpenForBusiness.Uniform.NativeSelect';ROOT=0xD0FD9000;g=shipped(NAME);card=find(g,ROOT+0x800);kids=own(card,'Children')
 assert area(find(card,ROOT+0x32))==[303,13,335,45]
 put_front(kids,adopt(ROOT,design_button(),0x25,(236,13,296,45)))
 return NAME,g

def design_button():
 o=native('CASHair',lambda o:cid(o)==0x05dbb90d)
 return o

def hair_colour():
 NAME='Elanvr.OpenForBusiness.SalonHairColor';ROOT=0xD0FD4C00;W,H=360,612
 g,c,panel,full=frame(NAME,ROOT,W,H)
 nat=sched.native_layout('CASHairAdvanced');dx,dy=8,36
 def take(test,id=None):
  o=copy.deepcopy(next(x for x in nat.iter('object')if test(x)))
  for x in o.iter('object'):
   i=cid(x)
   if i in range(0x24,0x28)or i in range(0x40,0x48):ui.prop(x,'ControlID','0xeec1b001','uint32',hex(ROOT+i))
   if 'Button'in(x.get('cls')or''):toggles(x)
  a=area(o);set_area(o,(a[0]+dx,a[1]+dy,a[2]+dx,a[3]+dy))
  for n in('WinProcs',):
   p=own(o,n)
   if p is not None:o.remove(p)
  if id is not None:ui.prop(o,'ControlID','0xeec1b001','uint32',hex(ROOT+id))
  c.append(o);return o
 take(lambda o:comment(o)=='Thumbnail Holder')
 take(lambda o:comment(o)=='Hair Parts Panel')
 for id in(0x22,0x23):
  o=take(lambda o,i=id:cid(o)==i and o.get('cls')=='Sims3IconButton',id)
 take(lambda o:cid(o)==0x29 and o.get('cls')=='ColorPicker',0x29)
 sched.ROOT=ROOT
 sched.adopt(c,sched.cancel(),2,(W-94,H-56,W-65,H-27));sched.adopt(c,sched.accept(),1,(W-69,H-70,W-13,H-14))
 for o in c.iter('object'):toggles(o)
 c.set('count',str(len(c)));c[:]=list(reversed(list(c)))
 ids={cid(o)-ROOT for o in g.iter('object')if cid(o)is not None and ROOT<=cid(o)<ROOT+0x1000}
 for need in(1,2,8,0x22,0x23,0x29,0x24,0x25,0x26,0x27,0x40,0x41,0x42,0x43,0x44,0x45,0x46,0x47):assert need in ids,hex(need)
 assert not any(cid(o)==0x72c62dff for o in g.iter('object')),'mouse trap'
 return NAME,g

def main():
 O.mkdir(parents=True,exist_ok=True);out=[]
 import native_image_index as nii
 idx=nii.index();RING='%016x'%fnv('Elanvr.OFB.PetNative0385.camera_ring')
 for name,g in[salon(),clothing('Buy'),clothing('Style'),uniform(),hair_colour(),design_colour()]:
  E.indent(g);dest=O/(name+'.xml');E.ElementTree(g).write(dest,encoding='utf-8',xml_declaration=True)
  used=sorted(set(re.findall(r'2f7d0004:[0-9a-f]{8}:([0-9a-f]{16})',dest.read_text(encoding='utf8'))))
  unknown=[u for u in used if u not in idx and u!=RING];assert not unknown,(name,unknown)
  base=[e for e in read_index(str(PREV),raw_keys=True)if e[0]==LAYOUT and e[2]==fnv(name)]
  old=hashlib.sha256(read_resource(str(PREV),base[0],raw_keys=True)).hexdigest()if base else None
  out.append(dict(type=LAYOUT,group=0,instance=fnv(name),file=dest.name,sha256=sha(dest),name=name,images=len(used),replaces_sha256=old))
  print(name,len(used),'images',out[-1]['sha256'][:12])
 (O/'manifest.json').write_text(json.dumps(dict(version='0.39.8',base=str(PREV),resources=out),indent=1),encoding='utf8')
if __name__=='__main__':main()
