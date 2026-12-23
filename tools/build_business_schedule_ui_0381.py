"""0.38.1 "Horario del negocio": the schedule dialog rebuilt in the native TS3 design language.

User request (6/12/2026): the 0.38.0 panel looked ugly; study the game's own menus, learn
their design language and make the UI look native.

What the native dialogs do (SetHoursDialog, AcceptCancelDialog, ClassSchedule, CAPCCMAdvanced, UI.package),
and what this layout now copies:
- Title in Trebuchet EA bold 11pt (style 0x062eae08), colour 0xff004479, centred over the
  soft title glow plate 54c62bb0179d7f79.
- Body text in the regular 9pt style 0x062ead04 / bold 10pt 0x062eae06, navy 0xff0b246e.
- Tables like the class schedule: rounded light panel 1d22a854c78c91b3 with the header band,
  inner list 766f8cac65af1d8e and 1 px column rules ce94bff5e22d1622.
- Options are the native check boxes (b1bdf0.. unchecked, 59a0ba.. checked, 28x28) with
  their label beside them, not big buttons or home-made LEDs.
- Values are changed with the game's small round - / + buttons (CAS compositor
  29dbe00f0a077ab0 / 8ba4b80a9a3e4e1e) around a value in a native inset field (13f250..).
- "Copy this day to the other days" = the small CAS glass copy button on each row.
- The root Dialog uses the native modal frame (DialogDrawable dc8f5eacd111df99), the one with
  the bottom-right bulge for the round cancel X and accept check.
- Accept / Cancel = the round glass check (56x56) and small X (29x29) bottom right,
  exactly as SetHoursDialog places them.

The native objects are deep-copied from the game's own layouts at build time (structure
only: every image stays a reference to the installed artwork, nothing is copied).
The texts (23-locale private STBL) and BusinessScheduleText.cs are unchanged from 0.38.0;
the four home-made pictures of 0.38.0 are no longer used.

Writes D:/TS3_Modding_Build/OFB/business_schedule_0_38_1/{assets/...,manifest.json}
and ui/business_schedule/layouts/source/Elanvr.OpenForBusiness.BusinessSchedule.xml.
"""
from pathlib import Path
import sys,json,hashlib,copy,xml.etree.ElementTree as E
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B/'tools'),str(B)]
import build_business_layouts as ui
import dbpf
from package_mod import fnv
O=Path('D:/TS3_Modding_Build/OFB/business_schedule_0_38_1');PREVIOUS=Path('D:/TS3_Modding_Build/OFB/business_schedule_0_38_0')
UI_PACKAGE=Path('D:/The Sims 3 Ultimate Collection/The Sims 3/Game/Bin/UI/UI.package')
ROOT=0xD0FBD000;NAME='Elanvr.OpenForBusiness.BusinessSchedule'
W,H=580,520
# Native modal margins: the engine-drawn Dialog frame keeps ~32 px on the right and ~73 px at
# the bottom for the round accept/cancel buttons (SetHoursDialog / AcceptCancelDialog insets).
RIGHT,BOTTOM=32,73
# Table geometry (class-schedule style).
PANEL=(20,94,W-RIGHT,386);HEAD=(98,126);LIST=(30,128,W-RIGHT-10,376);ROW0,ROWH,ROWS=132,34,7
DAY=(30,186);OPEN=(186,322);CLOSE=(322,458);HRS=(458,504);COPY=(504,538)
NAVY='0xff0b246e';TITLE='0xff004479';VALUE='0xff002d74';MUTED='0xff7a89a2'
REGULAR='0x062ead04';BOLD10='0x062eae06';BOLD11='0x062eae08'
CHECKED=['59a0ba6a72249b84','87ec4b67d8d4850b','5d70be8a8421c8ac','248f533e04150ed4']
def sha(p):return hashlib.sha256(Path(p).read_bytes()).hexdigest()
_layouts={}
def native_layout(name):
 if name not in _layouts:
  es=dbpf.read_index(str(UI_PACKAGE));names={v:k for k,v in dbpf.read_namemap(str(UI_PACKAGE),es).items()}
  e,=[e for e in es if e[0]==0x025c95b6 and e[2]==names[name]];_layouts[name]=E.fromstring(dbpf.read_resource(str(UI_PACKAGE),e).decode('utf-8-sig'))
 return _layouts[name]
def native(layout,match):
 """Deep copy of the first native window in `layout` accepted by match(object)."""
 for o in native_layout(layout).iter('object'):
  if match(o):return copy.deepcopy(o)
 raise LookupError((layout,'native control not found'))
def own_prop(o,name):return o.find("prop[@name='%s']"%name)
def own_image(o):
 d=own_prop(o,'ButtonDrawable')
 return ' '.join(v.get('key','')for v in d.iter('value'))if d is not None else ''
def adopt(parent,o,id,area,keep_winprocs=('GlowModulate',)):
 """Insert a native control with our ControlID/Area; tooltips/captions are set in code,
 anchors are dropped (the dialog is placed with absolute design coordinates)."""
 o.attrib.pop('id',None)
 for n in('TooltipText','Comment','Caption'):
  p=own_prop(o,n)
  if p is not None:o.remove(p)
 kids=own_prop(o,'Children')
 if kids is not None:o.remove(kids)
 wp=own_prop(o,'WinProcs')
 if wp is not None:
  for w in list(wp):
   if w.get('cls')not in keep_winprocs:wp.remove(w)
  wp.set('count',str(len(wp)))
  if not len(wp):o.remove(wp)
 ui.prop(o,'ControlID','0xeec1b001','uint32',hex(ROOT+id));ui.prop(o,'Area','0xeec1b005','rectf',','.join(map(str,area)))
 parent.append(o);return o
def is_button(o):return'Button'in(o.get('cls')or'')
def control(o):p=own_prop(o,'ControlID');return int(p.get('value'),0)if p is not None else None
def accept():return native('SetHoursDialog',lambda o:is_button(o)and control(o)==2)
def cancel():return native('SetHoursDialog',lambda o:is_button(o)and control(o)==3)
def checkbox(checked):
 o=native('SetHoursDialog',lambda o:is_button(o)and control(o)==4)
 values=list(own_prop(o,'ButtonDrawable').iter('value'))
 states=CHECKED if checked else[v.get('key').split(':')[-1]for v in values[:4]]
 # Plain push button showing one look; the dialog swaps the checked/unchecked pair.
 for n,v in enumerate(values[:8]):v.set('key',ui.imagekey(states[n])if n<4 else'')
 ui.prop(o,'ButtonType','0xeec1d003','uint32',1)
 for p in o.iter('prop'):
  if p.get('name')=='HitMask':p.set('key',ui.imagekey(states[0]))
 return o
def round_button(image):return native('CASCompositor',lambda o:o.get('cls')=='Button'and image in own_image(o))
def copy_button():
 # CAS "Copiar capa": small glass button with the native copy icon.
 return native('CAPCCMAdvanced',lambda o:is_button(o)and'b8ee51f2e6dd00bb'in E.tostring(o,encoding='unicode'))
def native_root(root):
 """Make our root Dialog like the native modal roots (AcceptCancelDialog / SetHoursDialog):
 their DialogDrawable dc8f5eacd111df99 (borders .4/.4/.6/.6) is the modal frame whose
 bottom-right bulge houses the round cancel X and accept check; plus the native
 fade/glide opening effects. (A Dialog with no DialogDrawable draws no frame at all:
 checked in game, bench run 20261206_114039.)"""
 model=native_layout('AcceptCancelDialog').find('object')
 fill=own_prop(root,'FillDrawable')
 if fill is not None:root.remove(fill)
 root.insert(len(root)-1,copy.deepcopy(own_prop(model,'DialogDrawable')))
 # The rest of the native Dialog properties; without DialogFlags=0 the engine adds its
 # default (unskinned) close box at the top-right corner (seen in bench run 20261206_115802).
 for name in('DialogFlags','CloseButtonDrawable','BackgroundColor','MinWidth','MinHeight','MaxWidth','MaxHeight','ClientAreaBorder','CloseButtonBorder','TitleTextStyle','TitleTextColor','TitleTextBorder'):
  assert own_prop(root,name)is None,name;root.append(copy.deepcopy(own_prop(model,name)))
 ui.prop(root,'WindowFlags','0xeec1b000','uint32',own_prop(model,'WindowFlags').get('value'))
 root.insert(len(root)-1,copy.deepcopy(own_prop(model,'WinProcs')))
def main():
 ui.ROOT=ROOT;O.mkdir(parents=True,exist_ok=True);folder=O/'assets';folder.mkdir(exist_ok=True)
 def text(c,id,r,align=0,font=REGULAR,color=NAVY):
  n=ui.node(c,'Text',id,r);ui.prop(n,'HorizontalAlign','0x6f43fccf','uint32',align);ui.prop(n,'VerticalAlign','0x6f43fcd0','uint32',1)
  ui.prop(n,'TextFont','0xeec1b00e','uint32',font);ui.prop(n,'TextColor','0x6f43fccd','uint32',color);return n
 def panel(c,r,image,scale=2,flags='0x00002013',color='0x00000000'):
  n=ui.node(c,'Window',0,r);ui.prop(n,'WindowFlags','0xeec1b000','uint32',flags);ui.prop(n,'FillColor','0xeec1b006','uint32',color)
  p=E.SubElement(n,'prop',name='FillDrawable',propid='0xeec1b007',type='object');d=E.SubElement(p,'object',cls='StdDrawable',clsid='0xb03c196f')
  p=E.SubElement(d,'prop',name='Image',propid='0x0f3ac75e',type='image',count='8')
  for k in range(8):E.SubElement(p,'value',type='image',key=ui.imagekey(image)if k==0 else'')
  ui.prop(d,'ScaleType','0xef3c000a','uint32',scale);ui.prop(d,'ScaleFactor','0xef3c000b','pointf','1,1')
  p=E.SubElement(d,'prop',name='ScaleArea',propid='0xef3c000c',type='struct');s=E.SubElement(p,'struct',cls='Borders',clsid='Borders')
  for k,side in enumerate(('Left','Top','Right','Bottom'),1):ui.prop(s,side,str(k),'float',.333333343)
  return n
 def hit(c,id,r):
  # Invisible click area under a label (the label ignores the mouse), like clicking a native option's text.
  n=ui.node(c,'Button',id,r);images=n.find("prop[@name='ButtonDrawable']/object/prop[@name='Image']")
  for v in images:v.set('key','')
  return n
 g,c=ui.layout(NAME,0,W,H,dialog=True);native_root(g.find('object'))
 # Drawn back to front here; reversed at the end because TS3 draws the first child on top.
 panel(c,(20,9,W-RIGHT-2,52),'54c62bb0179d7f79')
 text(c,0x01,(30,12,W-RIGHT-12,34),1,BOLD11,TITLE);text(c,0x02,(30,33,W-RIGHT-12,51),1)
 hit(c,0x03,(62,58,W-RIGHT-8,86));adopt(c,checkbox(False),0x04,(28,58,56,86));adopt(c,checkbox(True),0x05,(28,58,56,86));text(c,0x07,(62,58,W-RIGHT-8,86))
 panel(c,PANEL,'1d22a854c78c91b3');panel(c,LIST,'766f8cac65af1d8e')
 for x in(DAY[1],CLOSE[1]):panel(c,(x,HEAD[0]+4,x+1,LIST[3]),'ce94bff5e22d1622',1,color='0xff002040')
 # The Opens|Closes rule is cut per row so it can be hidden behind "Day off" (0x90+row).
 panel(c,(OPEN[1],HEAD[0]+4,OPEN[1]+1,ROW0),'ce94bff5e22d1622',1,color='0xff002040')
 for d in range(ROWS):
  rule=panel(c,(OPEN[1],ROW0+d*ROWH,OPEN[1]+1,LIST[3]if d==ROWS-1 else ROW0+(d+1)*ROWH),'ce94bff5e22d1622',1,color='0xff002040')
  ui.prop(rule,'ControlID','0xeec1b001','uint32',hex(ROOT+0x90+d))
 for d in range(1,ROWS):
  y=ROW0+d*ROWH-1;n=ui.node(c,'Window',0,(LIST[0]+6,y,LIST[2]-6,y+1));ui.prop(n,'FillColor','0xeec1b006','uint32','0x30002040');ui.prop(n,'WindowFlags','0xeec1b000','uint32','0x00002013')
 text(c,0x08,(DAY[0]+10,HEAD[0],DAY[1]-4,HEAD[1]),0,BOLD10);text(c,0x09,(OPEN[0],HEAD[0],OPEN[1],HEAD[1]),1,BOLD10);text(c,0x0A,(CLOSE[0],HEAD[0],CLOSE[1],HEAD[1]),1,BOLD10);text(c,0x0B,(HRS[0],HEAD[0],HRS[1],HEAD[1]),1,BOLD10)
 for d in range(ROWS):
  y=ROW0+d*ROWH;mid=y+ROWH//2
  hit(c,0x30+d,(DAY[0]+40,y+2,DAY[1]-4,y+ROWH-2))
  adopt(c,checkbox(False),0x20+d,(DAY[0]+6,mid-14,DAY[0]+34,mid+14));adopt(c,checkbox(True),0x38+d,(DAY[0]+6,mid-14,DAY[0]+34,mid+14))
  text(c,0x28+d,(DAY[0]+40,y,DAY[1]-4,y+ROWH),0,BOLD10)
  for base,(x0,x1)in((0x40,OPEN),(0x58,CLOSE)):
   adopt(c,round_button('29dbe00f0a077ab0'),base+d,(x0+6,mid-12,x0+30,mid+12))
   field=panel(c,(x0+33,mid-12,x1-33,mid+12),'13f250a2156f9a87',flags='0x00002013');ui.prop(field,'ControlID','0xeec1b001','uint32',hex(ROOT+(0x80 if base==0x40 else 0x88)+d))
   text(c,base+8+d,(x0+33,mid-12,x1-33,mid+12),1,BOLD10,VALUE)
   adopt(c,round_button('8ba4b80a9a3e4e1e'),base+16+d,(x1-30,mid-12,x1-6,mid+12))
  text(c,0x70+d,(HRS[0],y,HRS[1],y+ROWH),1,BOLD10,VALUE);text(c,0x78+d,(OPEN[0],y,CLOSE[1],y+ROWH),1,REGULAR,MUTED)
  # Copy this day's hours to every other working day (0x98+row).
  adopt(c,copy_button(),0x98+d,(COPY[0]+3,mid-14,COPY[0]+31,mid+14))
 # The inset fields sit behind the time; when a day is off the dialog hides them with the buttons.
 text(c,0x0C,(24,392,W-RIGHT,414),1,BOLD10);text(c,0x0E,(28,414,W-RIGHT-8,H-BOTTOM),1)
 adopt(c,cancel(),0x11,(W-94,H-56,W-65,H-27));adopt(c,accept(),0x10,(W-69,H-70,W-13,H-14))
 c.set('count',str(len(c)));c[:]=list(reversed(list(c)));E.indent(g);p=folder/(NAME+'.xml');E.ElementTree(g).write(p,encoding='utf-8',xml_declaration=True)
 previous=json.loads((PREVIOUS/'manifest.json').read_text(encoding='utf8'))
 old,=[r for r in previous['resources']if r['type']==0x025c95b6]
 res=[dict(type=0x025c95b6,group=0,instance=fnv(NAME),file=p.relative_to(O).as_posix(),sha256=sha(p),name=NAME,replaces_sha256=old['sha256'])]
 dest=B/'ui/business_schedule/layouts/source';(dest/p.name).write_bytes(p.read_bytes())
 retired=[dict(type=r['type'],group=r['group'],instance=r['instance'],art=r.get('art'),sha256=r['sha256'])for r in previous['resources']if r['type']==0x2f7d0004]
 (O/'manifest.json').write_text(json.dumps(dict(version='0.38.1',layout=NAME,size=[W,H],base=ROOT,resources=res,retired_pictures=retired),indent=1,ensure_ascii=False),encoding='utf8')
 print('Business schedule UI 0.38.1: native layout',res[0]['sha256'][:12],'; retired pictures',len(retired))
if __name__=='__main__':main()
