"""Native "Sims disponibles para contratar" window (0.38.32): the TS2 hiring dialog rebuilt with TS3 art.

User request (11/12/2026): «así como hemos hecho con las otras UIs, necesito que rediseñes la interfaz de contratar
empleados para que parezca nativa de los sims 3».
TS2 skeleton kept (ui/employees/hiring/layouts/revisions/0.23.1): header with the candidate's photo, name, wage and
current job across the top; left, the "Sims restantes" line, the candidate list with its check marks, the big hire
button and the pager; right, the talent badges with their arrows (4 per page) and the seven skills with label and
meter; accept / cancel at the bottom.
Same family as the pet, salon, clothing, uniform and staff windows (712x536, blue panels, title glow, accept /
cancel in the frame bulge):
- title glow: title (0x08) and business name (0x0D)
- header panel: photo on the HUDPetAdoptionEntry plate (0x52), name (0x50), requested wage (0x51), job (0x54)
- left panel: remaining hires (0x09); five rows = HUDPetAdoptionEntry tile (0x10+i) + native TableCheckbox (0xB0+i,
  the multi-select picker's check box: checked = in the new hires) + name (0x30+i); hire button = CAS round glass
  with the CAS "Create Custom Sim" person+ icon (0x05) / CAS Delete glass (0x06); ItemGrid pager (0x03 / 0x04,
  page text 0x0A)
- right panel, white card: "Insignias de talento" (0x5A), ItemGrid arrows (0x07 / 0x0C), four badge slots
  (0x180+s, skills panel badge art set by code) or the no-badge line (0x0B); "Habilidades" (0x5B) with seven rows:
  skills panel icon (0x68+k), label (0x60+k) and BubbleMeter (0x70+k)
No authored art, no CAS frames (CAS buttons only); every image is installed TS3 artwork referenced by key.

Writes D:/TS3_Modding_Build/OFB/hire_native_ui_0_38_32/{layout xml, manifest.json} and
ui/employees/hiring/layouts/native/ (copy of the layout).
"""
from pathlib import Path
import sys,json,hashlib,copy,re,xml.etree.ElementTree as E
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B/'tools'),str(B)]
import build_business_layouts as ui
import build_business_schedule_ui_0381 as sched
from package_mod import fnv
O=Path('D:/TS3_Modding_Build/OFB/hire_native_ui_0_38_32')
ROOT=0xD0FDC000;NAME='Elanvr.OpenForBusiness.Hire.Native';VERSION='0.38.32'
W,H=712,536;ROWS=5;BADGES=4
NAVY='0xff0b246e';TITLE='0xff004479';MUTED='0xff4d6f91';REGULAR='0x062ead04';BOLD10='0x062eae06';BOLD11='0x062eae08'
HIRE_ICON='373caf963ce300a8'   # CASPuck "Create Custom Sim": white person with a plus
def sha(p):return hashlib.sha256(Path(p).read_bytes()).hexdigest()
own=sched.own_prop
def cid(o):p=own(o,'ControlID');return int(p.get('value'),0)if p is not None else None
def comment(o):p=own(o,'Comment');return(p.get('value')or'')if p is not None else''
def main():
 O.mkdir(parents=True,exist_ok=True)
 ui.ROOT=ROOT;g,c=ui.layout(NAME,0,W,H,dialog=True);sched.native_root(g.find('object'))
 def place(o,id,area):
  sched.ROOT=ROOT;o=sched.adopt(c,o,id,area);g2=own(o,'ButtonGroupID')
  if g2 is not None:g2.set('value','0')
  return o
 def text(id,r,align=0,font=REGULAR,color=NAVY,wrap=0):
  n=ui.node(c,'Text',id,r);ui.prop(n,'HorizontalAlign','0x6f43fccf','uint32',align);ui.prop(n,'VerticalAlign','0x6f43fcd0','uint32',1)
  ui.prop(n,'TextFont','0xeec1b00e','uint32',font);ui.prop(n,'TextColor','0x6f43fccd','uint32',color);ui.prop(n,'WindowFlags','0xeec1b000','uint32','0x2013')
  ui.prop(n,'WordWrap','0x6f43fcd1','uint32',wrap);ui.prop(n,'Overflow','0x6f43fcd2','uint32',2);return n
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
 keys={}
 def full(prefix,layout):
  if prefix in keys:return keys[prefix]
  s=E.tostring(sched.native_layout(layout),encoding='unicode');m=sorted(set(re.findall(r'2f7d0004:[0-9a-f]{8}:(%s[0-9a-f]{%d})'%(prefix,16-len(prefix)),s)))
  assert len(m)==1,(prefix,layout,m);keys[prefix]=m[0];return m[0]
 TILE=[full(k,'HUDPetAdoptionEntry')for k in('5308a4fe','5308a4fe','d5e78466','91c7e498','91c7e498','5308a4fe','91c7e498','91c7e498')]
 PLATE=full('bd966270','HUDPetAdoptionEntry')
 BLUE=full('c23fc72b','HUDPetAdoptionDialog');WHITE=full('35fd137c','HUDPetAdoptionDialog')
 SMOOTH=(.333333343,.05,.333333343,.05)
 LX0,LX1,RX0,RX1=22,262,270,W-35
 HT,HB=62,158            # header panel
 PT,PB=166,H-74          # lower panels
 # Back to front (reversed at the end: TS3 draws the first child on top).
 panel(0,(150,2,W-150,54),full('54c62bb0','HUDPetAdoptionDialog'))
 text(8,(170,6,W-170,32),1,BOLD11,TITLE);text(0x0D,(170,29,W-170,49),1,REGULAR,TITLE)
 # Header: the candidate being viewed (TS2 0x52/0x50/0x51/0x54 across the top).
 panel(0x700,(LX0,HT,RX1,HB),BLUE,SMOOTH)
 panel(0x800,(LX0+8,HT+8,RX1-8,HB-8),WHITE)
 panel(0x805,(LX0+16,HT+12,LX0+88,HT+84),PLATE,.3);picture(0x52,(LX0+19,HT+15,LX0+85,HT+81))
 tx=LX0+102
 text(0x50,(tx,HT+14,RX1-20,HT+38),0,BOLD11,TITLE)
 text(0x51,(tx,HT+38,RX1-20,HT+60),0,REGULAR)
 text(0x54,(tx,HT+60,RX1-20,HT+82),0,REGULAR,MUTED)
 assert HT+84<=HB-8
 # Left: remaining hires, the candidate list, the hire button and the pager.
 panel(0x701,(LX0,PT,LX1,PB),BLUE,SMOOTH)
 text(9,(LX0+12,PT+8,LX1-12,PT+42),1,REGULAR,NAVY,1)
 RH=32;ry0=PT+46
 box=next(x for x in sched.native_layout('TableCheckbox').iter('object')if x.get('cls')=='Button')
 for i in range(ROWS):
  x0,y0=LX0+8,ry0+i*RH;x1,y1=LX1-8,y0+RH-3
  button(0x10+i,(x0,y0,x1,y1),TILE,.3)
  cb=copy.deepcopy(box);wp=own(cb,'WinProcs')
  if wp is not None:cb.remove(wp)   # the table cell's fill-parent anchor
  # the 28x28 art draws its box in the lower 21 px (alpha bbox 1,6-22,27): lift it to sit centred on the tile
  place(cb,0xB0+i,(x0+7,y0-2,x0+34,y0+25))
  text(0x30+i,(x0+38,y0+3,x1-8,y0+26),0,BOLD10)
 by=ry0+ROWS*RH+4
 glass=next(x for x in sched.native_layout('CASClothingCategory').iter('object')if comment(x)=='Delete'and x.get('cls')=='Sims3IconButton')
 hire=copy.deepcopy(glass)
 icon=next(x for x in hire.iter('object')if x.get('cls')=='IconDrawable');img=own(icon,'Image');img.set('key',ui.imagekey(HIRE_ICON))
 tip=own(hire,'TooltipText');hire.remove(tip)
 un=copy.deepcopy(glass);tip=own(un,'TooltipText');un.remove(tip)
 cx=(LX0+LX1)//2
 place(hire,5,(cx-22,by,cx+22,by+44));place(un,6,(cx-22,by,cx+22,by+44))
 arrows=sched.native_layout('ItemGrid')
 def arrow(name):return copy.deepcopy(next(x for x in arrows.iter('object')if comment(x)==name and x.get('cls')=='Button'))
 px0,px1,py=LX0+14,LX1-14,PB-30
 assert by+44<=py-2,'hire button reaches the pager'
 pager=[place(arrow('Scroll left'),3,(px0,py,px0+22,py+23)),text(0x0A,(px0+26,py-1,px1-26,py+24),1,REGULAR),place(arrow('Scroll right'),4,(px1-22,py,px1,py+23))]
 for o in pager[::2]:f=own(o,'WindowFlags');f.set('value','0x%08x'%(int(f.get('value'),0)|1))
 # Right: badges and skills of the candidate.
 panel(0x702,(RX0,PT,RX1,PB),BLUE,SMOOTH)
 CX0,CY0,CX1,CY1=RX0+10,PT+8,RX1-10,PB-8
 panel(0x801,(CX0,CY0,CX1,CY1),WHITE)
 text(0x5A,(CX0+14,CY0+8,CX1-12,CY0+28),0,BOLD10)
 ay=CY0+32;slot=46;gap=24;span=BADGES*slot+(BADGES-1)*gap;sx=(CX0+CX1-span)//2
 badge_arrows=[place(arrow('Scroll left'),7,(CX0+16,ay+11,CX0+38,ay+34)),place(arrow('Scroll right'),0x0C,(CX1-38,ay+11,CX1-16,ay+34))]
 for o in badge_arrows:f=own(o,'WindowFlags');f.set('value','0x%08x'%(int(f.get('value'),0)|1))
 for s in range(BADGES):x=sx+s*(slot+gap);picture(0x180+s,(x,ay,x+slot,ay+slot))
 text(0x0B,(CX0+44,ay,CX1-44,ay+slot),1,REGULAR,MUTED,1)
 sy=ay+slot+8
 text(0x5B,(CX0+14,sy,CX1-12,sy+20),0,BOLD10)
 entry=sched.native_layout('HUDSmallSkillEntry')
 sicon=next(x for x in entry.iter('object')if comment(x)=='Skill Icon');meter=next(x for x in entry.iter('object')if x.get('cls')=='BubbleMeter')
 RS=23;y0=sy+22
 for k in range(7):
  y=y0+k*RS
  place(copy.deepcopy(sicon),0x68+k,(CX0+16,y+1,CX0+36,y+21))
  text(0x60+k,(CX0+44,y,CX1-140,y+22),0,REGULAR)
  place(copy.deepcopy(meter),0x70+k,(CX1-126,y-1,CX1-16,y+23))
 assert y0+7*RS<=CY1+2,('skills reach the card bottom',y0+7*RS,CY1)
 place(sched.cancel(),2,(W-94,H-56,W-65,H-27));place(sched.accept(),1,(W-69,H-70,W-13,H-14))
 for o in c.iter('object'):
  t=own(o,'ButtonType')
  if t is not None and t.get('value')=='3':t.set('value','2')
 order=[cid(o)-ROOT for o in c.iter('object')if cid(o)is not None and ROOT<cid(o)<ROOT+0x2000]
 assert len(order)==len(set(order)),'duplicate ControlID'
 need={1,2,3,4,5,6,7,8,9,0x0A,0x0B,0x0C,0x0D,0x50,0x51,0x52,0x54,0x5A,0x5B}|{0x10+i for i in range(ROWS)}|{0x30+i for i in range(ROWS)}|{0xB0+i for i in range(ROWS)}|{0x60+k for k in range(7)}|{0x68+k for k in range(7)}|{0x70+k for k in range(7)}|{0x180+s for s in range(BADGES)}
 assert need<=set(order),sorted(hex(x)for x in need-set(order))
 c.set('count',str(len(c)));c[:]=list(reversed(list(c)));E.indent(g);dest=O/(NAME+'.xml');E.ElementTree(g).write(dest,encoding='utf-8',xml_declaration=True)
 src=B/'ui/employees/hiring/layouts/native';src.mkdir(parents=True,exist_ok=True);(src/dest.name).write_bytes(dest.read_bytes())
 import native_image_index as nii
 idx=nii.index();used=sorted(set(re.findall(r'2f7d0004:[0-9a-f]{8}:([0-9a-f]{16})',E.tostring(g,encoding='unicode'))))
 unknown=[u for u in used if u not in idx];assert not unknown,unknown
 r=dict(type=0x025c95b6,group=0,instance=fnv(NAME),file=dest.name,sha256=sha(dest),name=NAME,replaces_sha256=None)
 (O/'manifest.json').write_text(json.dumps(dict(version=VERSION,layout=NAME,size=[W,H],base=ROOT,rows=ROWS,badges=BADGES,controls=len(order),images=len(used),resources=[r]),indent=1),encoding='utf8')
 print('Native hire layout:',len(order),'controls,',len(used),'images;',r['sha256'][:12])
if __name__=='__main__':main()
