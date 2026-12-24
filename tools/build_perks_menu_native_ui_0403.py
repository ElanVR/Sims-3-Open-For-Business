"""Native perks window and restaurant menu (0.40.3): the two TS2 dialogs rebuilt with installed TS3 art.

User request (23/12/2026): «podrías re-diseñar la carta del restaurante y las ventajas del negocio sin modificar
los iconos de las ventajas? esos se ven bien ahí.»
Same family as the pet, salon, clothing, uniform, staff and hiring windows (blue panels, title glow, accept /
cancel in the frame bulge, native fonts). The TS2 skeleton and every ControlID the controllers use are kept.

Elanvr.OpenForBusiness.Panel (perks, base 0xD0FB1000, 580x582):
- title glow: title (0x102) and business name (0x107)
- blue panel: "Puntos disponibles" (0x105) + count (0x104) on the HUDPetAdoptionEntry plate
- five white columns, one per track, header 0x190+col; five tiles per column, tier 1 at the bottom:
  HUDPetAdoptionEntry tile as the button (0x200+col*5+tier) and the UNCHANGED TS2 perk icon on top
  (0x240+col*5+tier, same image keys as before); the native divider joins the tiers
- accept 0x1A1 / cancel 0x1A2 = SetHoursDialog round buttons
Elanvr.OpenForBusiness.RestaurantMenu (base 0xD0FB3000, 712x536):
- title glow: title (0x08) and business name (0x07)
- left blue panel "Platos disponibles" (0x09): eight rows (tile 0x100+n, label 0x120+n), native V-scroll 0x30
- right blue panel "Carta actual" (0x0A): eight rows (0x140+n, 0x160+n), V-scroll 0x31
- centre blue panel, white card: dish thumbnail on the plate (0x50), name and price (0x51), "Cocina requerida"
  (0x52) with the skills panel BubbleMeter (0x53); Shop dialog text buttons "Añadir" (0x03) / "Quitar" (0x04)
- accept 0x01 / cancel 0x02
No CAS frames; every image is installed TS3 artwork, except the perk icons the user asked to keep.

Writes D:/TS3_Modding_Build/OFB/perks_menu_native_ui_0_40_3/{2 layout xml, manifest.json} (replaces_sha256 = the
layouts of the installed 0.40.2) and the copies in ui/perks/layouts/native/ and ui/restaurant/menu/layouts/native/.
"""
from pathlib import Path
import sys,json,hashlib,copy,re,xml.etree.ElementTree as E
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B/'tools'),str(B)]
import build_business_layouts as ui
import build_business_schedule_ui_0381 as sched
from package_mod import fnv
from dbpf import read_index,read_resource
O=Path('D:/TS3_Modding_Build/OFB/perks_menu_native_ui_0_40_3');VERSION='0.40.3'
BASE=Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.40.2/Elanvr_OpenForBusiness_TS3.package')
NAVY='0xff0b246e';TITLE='0xff004479';MUTED='0xff4d6f91';REGULAR='0x062ead04';BOLD10='0x062eae06';BOLD11='0x062eae08'
LAYOUT=0x025c95b6
def sha(b):return hashlib.sha256(b).hexdigest()
own=sched.own_prop
def cid(o):p=own(o,'ControlID');return int(p.get('value'),0)if p is not None else None
def comment(o):p=own(o,'Comment');return(p.get('value')or'')if p is not None else''
keys={}
def full(prefix,layout):
 if prefix in keys:return keys[prefix]
 s=E.tostring(sched.native_layout(layout),encoding='unicode');m=sorted(set(re.findall(r'2f7d0004:[0-9a-f]{8}:(%s[0-9a-f]{%d})'%(prefix,16-len(prefix)),s)))
 assert len(m)==1,(prefix,layout,m);keys[prefix]=m[0];return m[0]
class Builder:
 def __init__(s,name,root,w,h):
  s.name,s.root,s.W,s.H=name,root,w,h
  ui.ROOT=root;s.g,s.c=ui.layout(name,0x100 if root==0xD0FB1000 else 0,w,h,dialog=True);sched.native_root(s.g.find('object'))
 def place(s,o,id,area):
  sched.ROOT=s.root;o=sched.adopt(s.c,o,id,area);g2=own(o,'ButtonGroupID')
  if g2 is not None:g2.set('value','0')
  return o
 def text(s,id,r,align=0,font=REGULAR,color=NAVY,caption='',wrap=0):
  ui.ROOT=s.root;n=ui.node(s.c,'Text',id,r,caption);ui.prop(n,'HorizontalAlign','0x6f43fccf','uint32',align);ui.prop(n,'VerticalAlign','0x6f43fcd0','uint32',1)
  ui.prop(n,'TextFont','0xeec1b00e','uint32',font);ui.prop(n,'TextColor','0x6f43fccd','uint32',color);ui.prop(n,'WindowFlags','0xeec1b000','uint32','0x2013')
  ui.prop(n,'WordWrap','0x6f43fcd1','uint32',wrap);ui.prop(n,'Overflow','0x6f43fcd2','uint32',2);return n
 def _std(s,parent,propname,states,border,scale):
  p=E.SubElement(parent,'prop',name=propname,propid='0xeec1b007',type='object');d=E.SubElement(p,'object',cls='StdDrawable',clsid='0xb03c196f')
  q=E.SubElement(d,'prop',name='Image',propid='0x0f3ac75e',type='image',count='8')
  for k in range(8):E.SubElement(q,'value',type='image',key=ui.imagekey(states[k])if states[k]else'')
  ui.prop(d,'ScaleType','0xef3c000a','uint32',scale);ui.prop(d,'ScaleFactor','0xef3c000b','pointf','1,1')
  q=E.SubElement(d,'prop',name='ScaleArea',propid='0xef3c000c',type='struct');st=E.SubElement(q,'struct',cls='Borders',clsid='Borders')
  b=border if isinstance(border,tuple)else(border,)*4
  for k,side in enumerate(('Left','Top','Right','Bottom'),1):ui.prop(st,side,str(k),'float',b[k-1])
 def panel(s,id,r,image,border=.333333343,scale=2):
  ui.ROOT=s.root;n=ui.node(s.c,'Window',id,r);ui.prop(n,'WindowFlags','0xeec1b000','uint32','0x00002013');ui.prop(n,'FillColor','0xeec1b006','uint32','0x00000000')
  s._std(n,'FillDrawable',[image]+['']*7,border,scale);return n
 def picture(s,id,r,key=''):ui.ROOT=s.root;n=ui.picture(s.c,id,r,key);ui.prop(n,'WindowFlags','0xeec1b000','uint32','0x2013');return n
 def button(s,id,r,states,border=.333333343,scale=2):
  ui.ROOT=s.root;n=ui.node(s.c,'Button',id,r);n.remove(own(n,'ButtonDrawable'));ui.prop(n,'Caption','0xeec1b00a','string','')
  s._std(n,'ButtonDrawable',states,border,scale)
  ui.prop(n,'ButtonType','0xeec1d003','uint32',2);ui.prop(n,'SoundGroup','0xeec1b010','uint32',2);return n
 def finish(s,need,mod_images):
  for o in s.c.iter('object'):
   t=own(o,'ButtonType')
   if t is not None and t.get('value')=='3':t.set('value','2')
  order=[cid(o)-s.root for o in s.c.iter('object')if cid(o)is not None and s.root<cid(o)<s.root+0x2000]
  assert len(order)==len(set(order)),'duplicate ControlID'
  assert need<=set(order),sorted(hex(x)for x in need-set(order))
  s.c.set('count',str(len(s.c)));s.c[:]=list(reversed(list(s.c)));E.indent(s.g)
  raw=b"<?xml version='1.0' encoding='utf-8'?>\n"+E.tostring(s.g,encoding='utf-8')
  import native_image_index as nii
  idx=nii.index();used=sorted(set(re.findall(r'2f7d0004:[0-9a-f]{8}:([0-9a-f]{16})',raw.decode('utf8'))))
  unknown=[u for u in used if u not in idx and u not in mod_images];assert not unknown,unknown
  return raw,len(order),len(used)
SMOOTH=(.333333343,.05,.333333343,.05)
def tiles():
 # Button states: normal, disabled, highlighted, pressed, selected, selected-disabled, selected-highlighted, selected-pressed.
 N,HI,SEL,PLATE=full('5308a4fe','HUDPetAdoptionEntry'),full('d5e78466','HUDPetAdoptionEntry'),full('91c7e498','HUDPetAdoptionEntry'),full('bd966270','HUDPetAdoptionEntry')
 return N,HI,SEL,PLATE
def perks(old):
 b=Builder('Elanvr.OpenForBusiness.Panel',0xD0FB1000,580,582);W,H=b.W,b.H
 N,HI,SEL,PLATE=tiles();BLUE=full('c23fc72b','HUDPetAdoptionDialog');WHITE=full('35fd137c','HUDPetAdoptionDialog');GLOW=full('54c62bb0','HUDPetAdoptionDialog')
 DIV=full('ce94bff5','Shop')
 # Perk icons: the TS2 art stays (user 23/12/2026), read from the installed layout by control.
 icons={}
 for o in old.iter('object'):
  i=cid(o)
  if i is not None and 0x240<=i-0xD0FB1000<0x259:
   k=re.findall(r'2f7d0004:[0-9a-f]{8}:([0-9a-f]{16})',E.tostring(o,encoding='unicode'));assert len(k)==1;icons[i-0xD0FB1000]=k[0]
 assert len(icons)==25,len(icons)
 b.panel(0,(80,2,W-80,54),GLOW)
 b.text(0x102,(96,6,W-96,32),1,BOLD11,TITLE,'Elegir un extra de negocio');b.text(0x107,(96,29,W-96,49),1,REGULAR,TITLE)
 PT,PB=64,H-74;LX0,LX1=22,W-35
 b.panel(0x700,(LX0,PT,LX1,PB),BLUE,SMOOTH)
 mid=(LX0+LX1)//2
 b.text(0x105,(LX0+16,PT+10,mid+30,PT+36),2,BOLD10,NAVY,'Puntos disponibles')
 b.panel(0x701,(mid+38,PT+8,mid+82,PT+38),PLATE,.3);b.text(0x104,(mid+38,PT+8,mid+82,PT+38),1,BOLD11,TITLE,'0')
 CW,GAP=96,5;x0=LX0+((LX1-LX0)-(5*CW+4*GAP))//2;TS,STEP=64,72;TY=PT+80
 for col in range(5):
  cx=x0+col*(CW+GAP)
  b.panel(0x710+col,(cx,PT+46,cx+CW,PB-8),WHITE)
  b.text(0x190+col,(cx+2,PT+50,cx+CW-2,PT+74),1,BOLD10,NAVY,['Conexiones','Percepción','Dinero','Al por mayor','Motivación'][col])
  tx=cx+(CW-TS)//2
  for tier in range(5):
   y=TY+(4-tier)*STEP;off=col*5+tier
   if tier<4:b.panel(0x720+off,(tx+TS//2-1,y-(STEP-TS),tx+TS//2+1,y),DIV,0,1)
   b.button(0x200+off,(tx,y,tx+TS,y+TS),[N,PLATE,HI,SEL,SEL,SEL,SEL,SEL],.3)
   b.picture(0x240+off,(tx+4,y+4,tx+TS-4,y+TS-4),icons[0x240+off])
 assert TY+4*STEP+TS<=PB-12,'tiles reach the panel bottom'
 b.place(sched.cancel(),0x1A2,(W-94,H-56,W-65,H-27));b.place(sched.accept(),0x1A1,(W-69,H-70,W-13,H-14))
 need={0x102,0x104,0x105,0x107,0x1A1,0x1A2}|{0x190+c for c in range(5)}|{0x200+i for i in range(25)}|{0x240+i for i in range(25)}
 return b.finish(need,set(icons.values()))
def menu():
 b=Builder('Elanvr.OpenForBusiness.RestaurantMenu',0xD0FB3000,712,536);W,H=b.W,b.H
 N,HI,SEL,PLATE=tiles();BLUE=full('c23fc72b','HUDPetAdoptionDialog');WHITE=full('35fd137c','HUDPetAdoptionDialog');GLOW=full('54c62bb0','HUDPetAdoptionDialog')
 b.panel(0,(150,2,W-150,54),GLOW)
 b.text(8,(170,6,W-170,32),1,BOLD11,TITLE,'Planificar carta');b.text(7,(170,29,W-170,49),1,REGULAR,TITLE)
 PT,PB=64,H-74
 scroll=next(o for o in sched.native_layout('ItemGrid').iter('object')if o.get('cls')=='VerticalScrollbar'and comment(o)=='V-scroll')
 ROWS,RH=8,43
 def column(pid,x0,x1,head,caption,sb,btn,lab):
  b.panel(pid,(x0,PT,x1,PB),BLUE,SMOOTH)
  b.text(head,(x0+12,PT+8,x1-12,PT+32),1,BOLD10,NAVY,caption)
  b.panel(pid+0x10,(x0+8,PT+36,x1-8,PB-8),WHITE)
  rx0,rx1=x0+14,x1-8-24
  for n in range(ROWS):
   y=PT+42+n*RH
   b.button(btn+n,(rx0,y,rx1,y+RH-4),[N,N,HI,SEL,SEL,N,SEL,SEL],.3)
   b.text(lab+n,(rx0+10,y+2,rx1-8,y+RH-6),0,REGULAR,NAVY)
  assert PT+42+ROWS*RH<=PB-10,'rows reach the panel bottom'
  o=b.place(copy.deepcopy(scroll),sb,(x1-8-20,PT+42,x1-8-4,PB-14))
  # ItemGrid ships its V-scroll hidden (WindowFlags 0x0a) and shows it from code: ours is always visible.
  f=own(o,'WindowFlags');f.set('value','0x%08x'%(int(f.get('value'),0)|1))
 column(0x700,22,226,9,'Platos disponibles',0x30,0x100,0x120)
 column(0x720,W-35-204,W-35,10,'Carta actual',0x31,0x140,0x160)
 MX0,MX1=234,W-35-212
 b.panel(0x740,(MX0,PT,MX1,PB),BLUE,SMOOTH)
 CX0,CY0,CX1,CY1=MX0+8,PT+8,MX1-8,PB-8
 b.panel(0x741,(CX0,CY0,CX1,CY1),WHITE)
 cx=(CX0+CX1)//2
 b.panel(0x742,(cx-70,CY0+14,cx+70,CY0+154),PLATE,.3);b.picture(0x50,(cx-64,CY0+20,cx+64,CY0+148))
 b.text(0x51,(CX0+10,CY0+160,CX1-10,CY0+204),1,BOLD10,TITLE,'',1)
 b.text(0x52,(CX0+10,CY0+208,CX1-10,CY0+230),1,REGULAR,MUTED,'Cocina requerida')
 meter=next(x for x in sched.native_layout('HUDSmallSkillEntry').iter('object')if x.get('cls')=='BubbleMeter')
 b.place(copy.deepcopy(meter),0x53,(cx-55,CY0+232,cx+55,CY0+256))
 shop=sched.native_layout('Shop')
 pill=next(o for o in shop.iter('object')if cid(o)==0x05e4e814)
 for id,y in((3,CY1-92),(4,CY1-48)):
  o=b.place(copy.deepcopy(pill),id,(CX0+18,y,CX1-18,y+39))
 b.place(sched.cancel(),2,(W-94,H-56,W-65,H-27));b.place(sched.accept(),1,(W-69,H-70,W-13,H-14))
 need={1,2,3,4,7,8,9,10,0x30,0x31,0x50,0x51,0x52,0x53}|{0x100+n for n in range(ROWS)}|{0x120+n for n in range(ROWS)}|{0x140+n for n in range(ROWS)}|{0x160+n for n in range(ROWS)}
 return b.finish(need,set())
def main():
 O.mkdir(parents=True,exist_ok=True)
 base={(e[0],e[1],e[2]):e for e in read_index(BASE,raw_keys=True)}
 rows=[]
 old_panel=None
 for name,make in(('Elanvr.OpenForBusiness.Panel',perks),('Elanvr.OpenForBusiness.RestaurantMenu',lambda _:menu())):
  key=(LAYOUT,0,fnv(name));e=base[key];oldraw=read_resource(BASE,e,raw_keys=True)
  raw,controls,images=make(E.fromstring(oldraw.decode('utf-8-sig')))
  dest=O/(name+'.xml');dest.write_bytes(raw)
  rows.append(dict(type=LAYOUT,group=0,instance=key[2],file=dest.name,sha256=sha(raw),name=name,replaces_sha256=sha(oldraw)))
  print(name,controls,'controls,',images,'images;',sha(raw)[:12])
 copies={'Elanvr.OpenForBusiness.Panel':B/'ui/perks/layouts/native','Elanvr.OpenForBusiness.RestaurantMenu':B/'ui/restaurant/menu/layouts/native'}
 for r in rows:
  d=copies[r['name']];d.mkdir(parents=True,exist_ok=True);(d/r['file']).write_bytes((O/r['file']).read_bytes())
 (O/'manifest.json').write_text(json.dumps(dict(version=VERSION,resources=rows),indent=1),encoding='utf8')
if __name__=='__main__':main()
