"""Native "Asignar ..." staff window (0.38.28): the assignment picker rebuilt as list + card with TS3 art.

User request (10/12/2026): "Creo que podrías mejorar mucho el diseño del selector" -> design A (list + card),
"en la ficha en vez de poner las insignias en texto, pon los iconos y coloca un resumen de las habilidades
del empleado también".
Same family as the pet, salon, clothing and uniform windows (712x536, two blue panels sharing top and bottom,
title glow, accept / cancel in the frame bulge):
- title glow: the interaction title (0x08) and the business name (0x07)
- left panel: six staff rows (HUDPetAdoptionEntry tile as the row button 0x10+i, photo 0x20+i, name 0x30+i,
  assignment 0x38+i) and the ItemGrid pager (3 / 4, page text 6)
- right panel, white card: photo on the HUDPetAdoptionEntry thumbnail plate (0x52), name (0x50), assignment
  (0x51), presence on the lot (0x53); "Insignias" (0x56) with up to seven badge icons (0x180+k, the art of the
  skills panel's badge tab) or "Sin insignias" (0x57); "Habilidades" (0x58) with the seven business skills as
  the skills panel's own entries (HUDSmallSkillEntry: skill icon 0x60+k + BubbleMeter 0x68+k)
- "Quitar asignación": CAS clothing panel's round Delete glass (0x09), top right of the card (user asked for an icon)
No authored art, no CAS frames; every image is installed TS3 artwork referenced by key.

Writes D:/TS3_Modding_Build/OFB/staff_picker_ui_0_38_28/{layout xml, manifest.json} and
ui/business_hud/layouts/source/ (copy of the layout).
"""
from pathlib import Path
import sys,json,hashlib,copy,re,xml.etree.ElementTree as E
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B/'tools'),str(B)]
import build_business_layouts as ui
import build_business_schedule_ui_0381 as sched
from package_mod import fnv
O=Path('D:/TS3_Modding_Build/OFB/staff_picker_ui_0_38_28')
ROOT=0xD0FDB000;NAME='Elanvr.OpenForBusiness.StaffPicker';VERSION='0.38.28'
W,H=712,536;ROWS=6
NAVY='0xff0b246e';TITLE='0xff004479';MUTED='0xff4d6f91';REGULAR='0x062ead04';BOLD10='0x062eae06';BOLD11='0x062eae08'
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
 keys={}
 def full(prefix,layout):
  if prefix in keys:return keys[prefix]
  s=E.tostring(sched.native_layout(layout),encoding='unicode');m=sorted(set(re.findall(r'2f7d0004:[0-9a-f]{8}:(%s[0-9a-f]{%d})'%(prefix,16-len(prefix)),s)))
  assert len(m)==1,(prefix,layout,m);keys[prefix]=m[0];return m[0]
 TILE=[full(k,'HUDPetAdoptionEntry')for k in('5308a4fe','5308a4fe','d5e78466','91c7e498','91c7e498','5308a4fe','91c7e498','91c7e498')]
 PLATE=full('bd966270','HUDPetAdoptionEntry')
 BLUE=full('c23fc72b','HUDPetAdoptionDialog');WHITE=full('35fd137c','HUDPetAdoptionDialog')
 SMOOTH=(.333333343,.05,.333333343,.05)
 PT,PB=64,H-74;LX0,LX1,RX0,RX1=22,262,270,W-35
 # Back to front (reversed at the end: TS3 draws the first child on top).
 panel(0,(150,2,W-150,54),full('54c62bb0','HUDPetAdoptionDialog'))
 text(8,(170,6,W-170,32),1,BOLD11,TITLE);text(7,(170,29,W-170,49),1,REGULAR,TITLE)
 # Left: the staff list.
 panel(0x700,(LX0,PT,LX1,PB),BLUE,SMOOTH)
 RH=58
 for i in range(ROWS):
  x0,y0=LX0+8,PT+8+i*RH;x1,y1=LX1-8,y0+RH-5
  button(0x10+i,(x0,y0,x1,y1),TILE,.3)
  picture(0x20+i,(x0+5,y0+4,x0+49,y0+48))
  text(0x30+i,(x0+56,y0+5,x1-6,y0+27),0,BOLD10)
  text(0x38+i,(x0+56,y0+27,x1-6,y0+48),0,REGULAR,MUTED)
 assert PT+8+ROWS*RH<=PB-30,'rows reach the pager'
 arrows=sched.native_layout('ItemGrid')
 def arrow(name):return copy.deepcopy(next(x for x in arrows.iter('object')if comment(x)==name and x.get('cls')=='Button'))
 px0,px1,py=LX0+14,LX1-14,PB-28
 pager=[place(arrow('Scroll left'),3,(px0,py,px0+22,py+23)),text(6,(px0+26,py-1,px1-26,py+24),1,REGULAR),place(arrow('Scroll right'),4,(px1-22,py,px1,py+23))]
 for o in pager[::2]:f=own(o,'WindowFlags');f.set('value','0x%08x'%(int(f.get('value'),0)|1))
 # Right: the card of the selected employee.
 panel(0x701,(RX0,PT,RX1,PB),BLUE,SMOOTH)
 CX0,CY0,CX1,CY1=RX0+10,PT+10,RX1-10,PB-10
 panel(0x800,(CX0,CY0,CX1,CY1),WHITE)
 panel(0x805,(CX0+12,CY0+12,CX0+108,CY0+108),PLATE,.3);picture(0x52,(CX0+16,CY0+16,CX0+104,CY0+104))
 tx=CX0+122
 text(0x50,(tx,CY0+16,CX1-52,CY0+42),0,BOLD11,TITLE)
 text(0x51,(tx,CY0+46,CX1-12,CY0+68),0,REGULAR)
 text(0x53,(tx,CY0+70,CX1-12,CY0+92),0,REGULAR,MUTED)
 # Badges: icons of the skills panel's badge tab, in BadgeRules.DisplayOrder; the dialog places the earned ones.
 by=CY0+122
 text(0x56,(CX0+14,by,CX1-12,by+22),0,BOLD10)
 for k in range(7):x=CX0+14+k*48;picture(0x180+k,(x,by+24,x+44,by+68))
 text(0x57,(CX0+14,by+24,CX1-12,by+66),0,REGULAR,MUTED)
 # Skills: HUDSmallSkillEntry's icon and BubbleMeter, two columns.
 sy=by+80
 text(0x58,(CX0+14,sy,CX1-12,sy+22),0,BOLD10)
 entry=sched.native_layout('HUDSmallSkillEntry')
 icon=next(x for x in entry.iter('object')if comment(x)=='Skill Icon');meter=next(x for x in entry.iter('object')if x.get('cls')=='BubbleMeter')
 colw=(CX1-CX0-28)//2
 for k in range(7):
  x=CX0+14+(k%2)*colw;y=sy+26+(k//2)*34
  place(copy.deepcopy(icon),0x60+k,(x,y+4,x+20,y+24))
  place(copy.deepcopy(meter),0x68+k,(x+26,y+2,x+136,y+26))
 assert sy+26+4*34<=CY1,'skills reach the card bottom'
 # Clear the post (user 10/12: "cambia el botón de Quitar asignación por un ícono ... que se integre mejor"): CAS clothing
 # panel's round Delete glass (as the uniform window), top right of the card beside the assignment; tooltip set by code.
 dele=copy.deepcopy(next(x for x in sched.native_layout('CASClothingCategory').iter('object')if comment(x)=='Delete'and x.get('cls')=='Sims3IconButton'))
 place(dele,9,(CX1-46,CY0+12,CX1-12,CY0+46))
 place(sched.cancel(),2,(W-94,H-56,W-65,H-27));place(sched.accept(),1,(W-69,H-70,W-13,H-14))
 for o in c.iter('object'):
  t=own(o,'ButtonType')
  if t is not None and t.get('value')=='3':t.set('value','2')
 order=[cid(o)-ROOT for o in c.iter('object')if cid(o)is not None and ROOT<cid(o)<ROOT+0x2000]
 assert len(order)==len(set(order)),'duplicate ControlID'
 need={1,2,3,4,6,7,8,9,0x50,0x51,0x52,0x53,0x56,0x57,0x58}|{0x10+i for i in range(ROWS)}|{0x20+i for i in range(ROWS)}|{0x30+i for i in range(ROWS)}|{0x38+i for i in range(ROWS)}|{0x60+k for k in range(7)}|{0x68+k for k in range(7)}|{0x180+k for k in range(7)}
 assert need<=set(order),sorted(hex(x)for x in need-set(order))
 c.set('count',str(len(c)));c[:]=list(reversed(list(c)));E.indent(g);dest=O/(NAME+'.xml');E.ElementTree(g).write(dest,encoding='utf-8',xml_declaration=True)
 src=B/'ui/business_hud/layouts/source';src.mkdir(parents=True,exist_ok=True);(src/dest.name).write_bytes(dest.read_bytes())
 import native_image_index as nii
 idx=nii.index();used=sorted(set(re.findall(r'2f7d0004:[0-9a-f]{8}:([0-9a-f]{16})',E.tostring(g,encoding='unicode'))))
 unknown=[u for u in used if u not in idx];assert not unknown,unknown
 r=dict(type=0x025c95b6,group=0,instance=fnv(NAME),file=dest.name,sha256=sha(dest),name=NAME,replaces_sha256=None)
 (O/'manifest.json').write_text(json.dumps(dict(version=VERSION,layout=NAME,size=[W,H],base=ROOT,rows=ROWS,controls=len(order),images=len(used),resources=[r]),indent=1),encoding='utf8')
 print('Native staff picker layout:',len(order),'controls,',len(used),'images;',r['sha256'][:12])
if __name__=='__main__':main()
