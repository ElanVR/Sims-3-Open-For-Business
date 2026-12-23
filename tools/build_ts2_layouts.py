"""Translate OFB's original artwork/geometry into TS3 controls; local assets only."""
from pathlib import Path
import json,xml.etree.ElementTree as E,base64
from PIL import Image
from build_business_layouts import node,prop,picture,save as save_flat,ROOT
from extract_ts2_ui_assets import key,walk
BASE=Path(__file__).resolve().parents[1];LOCAL=BASE/'local_ts2_ui';CONVERTED=LOCAL/'converted';CONVERTED.mkdir(exist_ok=True)
ASSETS={(a['group'],a['instance']):a for a in json.loads((LOCAL/'manifest.json').read_text())['assets']}
RESOURCES={};MASKS={};GEOMETRY=[];LAYERS=[]
FONT_STYLES=json.loads((LOCAL/'font/resources.json').read_text())['styles']
SOURCE_SCREENS=json.loads((LOCAL/'screens.json').read_text())
def save_png(im,target):
 # Preserve encoded originals when only the local PNG encoder changes.
 if target.exists():
  previous=Image.open(target).convert('RGBA');current=im.convert('RGBA')
  if previous.size==current.size and previous.tobytes()==current.tobytes():return
 im.save(target)

def asset(i,g=0x499db772,frame=None,frames=4):
 a=ASSETS[g,i];im=Image.open(LOCAL/a['file'])
 if frame is not None:
  if im.width%frames:raise ValueError('Nonintegral state strip')
  w=im.width//frames;im=im.crop((w*frame,0,w*(frame+1),im.height))
 k=key(g,i,frame);target=CONVERTED/(k+'.png');save_png(im,target);RESOURCES[k]={'file':target.name,'group':g,'instance':i,'frame':frame,'size':list(im.size),'source_sha256':a['source_sha256']}
 return k,im
def save(name,g,c):
 for children in g.findall(".//prop[@name='Children']"):children.set('count',str(len(children)))
 screen={'Tracker':('hud',(0,0)),'Panel':('perks',(130,109)),'Hire':('hire',(25,20)),'Price':('price',(90,110))}.get(name.rsplit('.',1)[-1])
 styles={}
 if screen:
  for n in walk(SOURCE_SCREENS[screen[0]]):
   a=n['attrs'];font=a.get('font')
   if font in FONT_STYLES:styles[tuple(v-screen[1][j%2]for j,v in enumerate(n['absolute']))]=(font,a.get('align','lefttop'))
 for obj in g.findall(".//object[@cls='Text']"):
  area=tuple(map(float,obj.find("prop[@name='Area']").get('value').split(',')));style,align=styles.get(area,('GenBodyMedium','lefttop'))
  prop(obj,'TextFont','0xeec1b00e','uint32',hex(FONT_STYLES[style]))
  if area in styles:
   prop(obj,'HorizontalAlign','0x6f43fccf','uint32',1 if align.startswith('center')else 2 if align.startswith('right')else 0)
   prop(obj,'VerticalAlign','0x6f43fcd0','uint32',1 if align.endswith('center')or align=='center'else 2 if align.endswith('bottom')else 0)
 # EA LAYO Children are front-to-back, unlike the TS2 conversion's
 # bottom-to-top composition. Retain that composition for explicit runtime
 # MoveToFront calls, then serialize in the native LAYO order.
 for obj in g.findall('.//object'):
  children=obj.find("prop[@name='Children']")
  if children is None:continue
  parent=int(obj.find("prop[@name='ControlID']").get('value'),0)
  ids=[int(ch.find("prop[@name='ControlID']").get('value'),0)for ch in children]
  LAYERS.append((name,parent,ids));children[:]=list(reversed(list(children)))
 save_flat(name,g,c)
def pic(parent,id,area,i=None,g=0x499db772,frame=None,frames=4):
 k=''if i is None else asset(i,g,frame,frames)[0]
 if i in (0xabba8000,0xabba8005,0xabba8100,0xabba8007):
  im=asset(i,g,frame,frames)[1];bits=bytearray((im.width*im.height+7)//8)
  for n,a in enumerate(im.getchannel('A').getdata()):
   if a>=32:bits[n//8]|=1<<(n%8)
  MASKS[i]=(im.width,im.height,base64.b64encode(bits).decode())
 o=picture(parent,id,area,k);prop(o,'WindowFlags','0xeec1b000','uint32','0x00002013');return o
def button(parent,id,area,i,toggle=False):
 b=node(parent,'Button',id,area);b.remove(b.find("prop[@name='ButtonDrawable']"))
 p=E.SubElement(b,'prop',name='ButtonDrawable',propid='0xeec1b007',type='object');d=E.SubElement(p,'object',cls='StdDrawable',clsid='0xb03c196f');p=E.SubElement(d,'prop',name='Image',propid='0x0f3ac75e',type='image',count='8')
 # TS2 atlas: disabled, normal, selected/hover, depressed. TS3 has 8 states.
 for n in (1,0,2,3,2,2,2,3):E.SubElement(p,'value',type='image',key='2f7d0004:00000000:'+asset(i,frame=n)[0])
 prop(d,'ScaleType','0xef3c000a','uint32',1);prop(d,'ScaleFactor','0xef3c000b','pointf','1,1');prop(b,'ButtonType','0xeec1d003','uint32',2 if toggle else 1)
 _,im=asset(i,frame=1);alpha=im.getchannel('A');bits=bytearray((im.width*im.height+7)//8)
 for n,a in enumerate(alpha.getdata()):
  if a>=32:bits[n//8]|=1<<(n%8)
 MASKS[i]=(im.width,im.height,base64.b64encode(bits).decode())
 return b
def text(parent,id,area,caption='',header=False,center=False):
 o=node(parent,'Text',id,area,caption);prop(o,'TextColor','0x6f43fccd','uint32','0xff050671');prop(o,'TextFont','0xeec1b00e','uint32','0x062eae08'if header else'0x062eae06')
 prop(o,'WindowFlags','0xeec1b000','uint32','0x00002013')
 prop(o,'WordWrap','0x6f43fcd1','uint32',4);prop(o,'Overflow','0x6f43fcd2','uint32',1)
 if center:prop(o,'HorizontalAlign','0x6f43fccf','uint32',1)
 return o
def start(id,w,h,dialog=False):
 graph=E.Element('graph',{'class':'Layout','type':'Layout'});root=node(graph,'Dialog'if dialog else'Window',id,(0,0,w,h));root.set('id','0x00000001');children=E.SubElement(root,'prop',name='Children',propid='0xeec1b00b',type='object',count='0');return graph,children
def group(parent,id,w=512,h=177):
 root=node(parent,'Window',id,(0,0,w,h));children=E.SubElement(root,'prop',name='Children',propid='0xeec1b00b',type='object',count='0');return children
def record(screen,control,rect,source):GEOMETRY.append(dict(screen=screen,control=f'{ROOT+control:08x}',area=list(rect),source=source))
def cash_fills():
 # The original diagonal green/red atlas is sampled at the native profit ratio,
 # clipped by the original tube alpha. The glass and zero-line stay separate.
 import hashlib
 fill=Image.open(LOCAL/'499db772_abba8105.png').convert('RGBA')
 for width,mask_id in ((16,0xabba8117),(20,0xabba8110)):
  source=ASSETS[0x499db772,mask_id];mask=Image.open(LOCAL/source['file']).convert('RGBA').getchannel('A')
  for step in range(-100,101):
   amount=step/100;im=Image.new('RGBA',(width,98));col=max(0,min(98,round(49+amount*49)))
   for y in range(98):
    rgb=fill.getpixel((col,y))
    # Blue is the unfilled atlas background, not part of the cash fill.
    if amount>0 and y<49 and y>=49-abs(amount)*49 or amount<0 and y>=49 and y<49+abs(amount)*49:
     for x in range(width):im.putpixel((x,y),(*rgb[:3],mask.getpixel((x,y))))
   name=f'Elanvr.OpenForBusiness.Tracker.CashFill.{width}.{step}'
   h=0xcbf29ce484222325
   for b in name.lower().encode():h=((h*0x100000001b3)^b)&0xffffffffffffffff
   k=f'{h:016x}';save_png(im,CONVERTED/(k+'.png'));RESOURCES[k]={'file':k+'.png','group':0x499db772,'instance':0xabba8105,'frame':None,'size':[width,98],'source_sha256':ASSETS[0x499db772,0xabba8105]['source_sha256'],'derived_from':'Original cash atlas with original tube mask','sample':step,'mask_sha256':source['source_sha256']}

def main():
 cash_fills()
 g,c=start(0,512,177)
 # Author bottom-to-top; save() serializes native front-to-back child lists.
 for view in range(5):
  a=group(c,0x900+view);pic(a,0xA00+view,(0,10,470,156 if view in(1,4)else 157),0xabba8100 if view==1 else 0xabba8007 if view==4 else 0xabba8005)
  titleareas=((15,17,349,41),(14,20,198,38),(15,16,143,43),(34,14,322,41),(15,14,266,42))
  text(a,0xA10+view,titleareas[view],('Información del negocio','Historial de caja','Empleados','Fidelidad del cliente','Poner objetos a la venta a:')[view],True,True)
  if view==0:
   for n,rect in enumerate(((11,41,325,64),(11,59,305,80),(11,76,305,97),(11,91,315,112),(11,109,337,136))):text(a,0x320+n,rect)
   text(a,0x32A,(11,133,335,154))
  elif view==1:
   for n in range(6):
    x=99+21*n if n<5 else 256
    bar=pic(a,0x310+n,(x,36,x+(20 if n==5 else 16),134))
    # Original glass tube / centre line is ABOVE the changing fill.
    pic(a,0x300+n,(x,36,x+(20 if n==5 else 16),134),0xabba8119 if n<5 else 0xabba8115)
   text(a,0x325,(36,134,247,152),'Caja acumulada:');text(a,0x326,(218,20,359,38),'Sesión actual',center=True);text(a,0x327,(249,134,344,152));text(a,0x328,(10,37,96,54),center=True);text(a,0x329,(8,117,96,134),center=True)
  elif view==2:
   pic(a,0x155,(258,13,333,153),0x000b0787);pic(a,0x156,(258,13,333,153),0x000b0788)
   for n in range(4):
    x=25+(n%2)*50;y=43+(n//2)*50;pic(a,0x120+n,(x+3,y+3,x+44,y+44));button(a,0x110+n,(x,y,x+47,y+47),0xab201705,True)
   button(a,0x180,(12,64,32,121),0xac76e130);button(a,0x182,(125,64,145,121),0xac76e125)
   for n,i in enumerate((0x000bb415,0x000bb410,0x000bb405)):button(a,0x170+n,((250,15,280,45),(284,14,324,44),(324,13,364,47))[n],i,True)
   text(a,0x150,(157,42,346,75));text(a,0x151,(157,72,341,105));text(a,0x153,(157,100,341,119));text(a,0x154,(157,116,341,150));text(a,0x152,(12,57,340,124),'Tu negocio no tiene empleados.\nContrata desde Negocio… en el teléfono o la computadora.',center=True)
   for n in range(7):
    y=46+n*14;o=text(a,0x350+n,(150,y,235,y+16));prop(o,'HorizontalAlign','0x6f43fccf','uint32',2);pic(a,0x360+n,(246,y,326,y+14),0xab201935)
    for cell in range(10):pic(a,0x400+n*10+cell,(247+cell*8,y,255+cell*8,y+13),0xab201945,frame=0,frames=10)
    for level in range(1,4):pic(a,0xB00+n*3+level-1,(175,53,235,113),level,(0x7f00facb,0x7fad17e1,0x7fbf272f,0x7faa8142,0x7f1ca6f1,0x7f2eba31,0x7f75ee7f)[n])
   button(a,0x175,(161,64,181,121),0xac76e130);button(a,0x176,(309,64,329,121),0xac76e125);text(a,0x157,(186,41,314,148),'Sin insignias de talento.',center=True)
  elif view==3:
   button(a,0x190,(8,64,28,121),0xac76e130);button(a,0x192,(315,64,335,121),0xac76e125)
   for n in range(4):
    x=29+n*71;y=42;pic(a,0x220+n,(x+7,y+7,x+63,y+63));button(a,0x210+n,(x+6,y+3,x+64,y+66),0xab201705,True);pic(a,0x230+n,(x+3,y+67,x+66,y+98),0xabba8130);pic(a,0x280+n,(x+12,y+46,x+26,y+60),0xabba7605)
    for s in range(5):
     pic(a,0x240+n*10+s,(x+37+s*6,y+69,x+42+s*6,y+82),0xabba8135);pic(a,0x245+n*10+s,(x+27-s*6,y+69,x+32-s*6,y+82),0xabba8140)
   text(a,0x290,(34,36,322,143),'Tu negocio no tiene clientes.',center=True)
  else:
   pic(a,0xA20,(24,49,251,90),0x500b5150);text(a,0x370,(25,50,249,75),'Normal',True,True);text(a,0x371,(26,70,250,90),'15% sobre el coste mayorista',center=True)
   rects=((77,120,137,153),(84,106,134,152),(99,99,139,148),(121,98,151,148),(132,99,172,148),(136,105,186,152),(139,124,189,152))
   for n,(i,rect)in enumerate(zip((0x500b5100,0x500b5105,0x500b5110,0x500b5115,0x500b5120,0x500b5125,0x500b5130),rects)):button(a,0x380+n,rect,i,True)
   for n,i in enumerate((0xabba2600,0xabba2603,0xabba2604,0xabba2605,0xabba2608,0xabba2609,0xabba2610)):pic(a,0x390+n,(116,124,156,165),i)
   button(a,0x160,(294,47,334,82),0x500b5143,True);button(a,0x161,(309,111,349,148),0xabba0034,True)
 # Original 147x148 tracker, including original 30px / 40px buttons.
 pic(c,7,(350,13,497,161),0xabba8000)
 for n,(i,rect)in enumerate(zip((0xabba0029,0xabba0026,0xabba0028,0xabba0023,0xabba0021,0xabba8010),((381,11,411,41),(355,39,385,69),(353,79,383,109),(382,113,412,143),(427,112,467,152),(414,54,454,94)))):
  button(c,10+n,rect,i,n<5);record('hud',10+n,rect,'ABBA8000')
 pic(c,6,(470,45,494,69),0xabba8002);button(c,2,(467,42,497,72),0xabba8025,True);pic(c,8,(422,17,504,44),0xabba5110);text(c,4,(427,19,502,42),'Nivel: 0',False,True);pic(c,9,(420,15,506,45),0xabba8015)
 save('Elanvr.OpenForBusiness.Tracker',g,c)
 # Original perks modal: five 80px columns, each tier 90px apart.
 g,c=start(0x100,532,592,True);pic(c,0x101,(0,0,532,592),0xabba5150)
 text(c,0x102,(56,12,456,50),'Elegir un extra de negocio',True,True);pic(c,0x103,(30,53,79,74),0xabba5110);text(c,0x104,(29,51,79,74),'0',True,True);text(c,0x105,(77,51,487,74),'Puntos disponibles')
 for col,label in enumerate(('Conexiones','Percepción','Dinero','Al por mayor','Motivación')):
  x=31+96*col;text(c,0x190+col,((19,72,125,108),(116,73,216,109),(217,72,307,108),(314,73,404,109),(410,73,500,109))[col],label,True,True)
  for level in range(5):
   y=95+(4-level)*90;off=col*5+level
   for dot in range(8):
    if level<4:
     dotnode=node(c,'Window',0xC00+col*32+level*8+dot,(x+39,y-18+3*dot,x+40,y-17+3*dot));prop(dotnode,'FillColor','0xeec1b006','uint32','0xff050671');prop(dotnode,'WindowFlags','0xeec1b000','uint32','0x00002013')
   button(c,0x200+off,(x,y,x+80,y+80),0xabba5100,True);pic(c,0x240+off,(x,y,x+80,y+80),(2,17,7,22,12)[col]+level,0x7ffd6d58)
   record('perks',0x200+off,(x,y,x+80,y+80),'ABBA4020 dynamic reward tree')
 button(c,0x1A1,(219,538,259,578),0xac76e005);button(c,0x1A2,(299,538,339,578),0xac76e000);save('Elanvr.OpenForBusiness.Panel',g,c)
 # Original hire dialog (ABBA4000, not the outfit dialog ABBA6500).
 g,c=start(0x500,595,479,True);under=node(c,'Window',0x5EF,(24,44,567,425));prop(under,'FillColor','0xeec1b006','uint32','0xff6da5b6');prop(under,'WindowFlags','0xeec1b000','uint32','0x00002013');pic(c,0x5F0,(0,0,595,479),0xabba7405);pic(c,0x5F1,(29,20,47,53),0xabba7402)
 text(c,0x508,(53,20,536,49),'Sims disponibles para contratar',True);pic(c,0x552,(42,65,102,125));pic(c,0x553,(41,64,103,126),0xccb00245);text(c,0x550,(105,61,447,89));text(c,0x551,(105,81,447,107));text(c,0x554,(105,105,447,131));text(c,0x509,(36,151,234,188),'Sims restantes que puedes contratar: 8');pic(c,0x555,(35,184,236,199),0xccb00246);pic(c,0x556,(35,312,236,327),0xccb00246)
 for n in range(5):
  y=207+n*20;b=node(c,'Button',0x510+n,(41,y,215,y+20));b.remove(b.find("prop[@name='ButtonDrawable']"));prop(b,'FillColor','0xeec1b006','uint32',0)
  text(c,0x530+n,(55,y,215,y+20));pic(c,0x5B0+n,(41,y+3,55,y+17),0xabba8190)
 button(c,0x505,(93,332,163,404),0xabba7400,True);button(c,0x506,(93,332,163,404),0xabba7401,True);text(c,0x50A,(37,417,226,439),'1 / 1');button(c,0x503,(17,411,37,443),0xac76d990);button(c,0x504,(225,411,245,443),0xac76d995)
 text(c,0x55A,(256,146,556,173),'Insignias de talento',True);text(c,0x50B,(256,176,556,233),'Sin insignias',center=True);text(c,0x55B,(256,256,556,283),'Habilidades',True);pic(c,0x557,(255,242,557,257),0xccb00246)
 button(c,0x507,(256,193,276,225),0xac76d990);button(c,0x50C,(536,193,556,225),0xac76d995)
 for n in range(7):
  y=282+n*18;text(c,0x560+n,(324,y,421,y+16));pic(c,0x570+n,(425,y,505,y+14),0xab201935)
  for cell in range(10):pic(c,0x600+n*10+cell,(426+cell*8,y,434+cell*8,y+13),0xab201945,frame=0,frames=10)
  for level in range(1,4):pic(c,0x680+n*3+level-1,(276,179,336,239),level,(0x7f00facb,0x7fad17e1,0x7fbf272f,0x7faa8142,0x7f1ca6f1,0x7f2eba31,0x7f75ee7f)[n])
 button(c,0x501,(236,425,276,465),0xac76e005);button(c,0x502,(316,425,356,465),0xac76e000);save('Elanvr.OpenForBusiness.Hire',g,c)
 # Original percentage-price dialog, the register's 'set price for all' view.
 g,c=start(0x500,373,282,True);pic(c,0x5F0,(0,0,373,282),0xabba2552);text(c,0x508,(36,24,323,60),'Ajustar precio',True,True)
 rects=((91,111,191,163),(98,84,188,162),(123,74,193,158),(159,72,209,157),(179,72,239,158),(182,88,262,159),(180,116,270,162))
 for n,(i,r)in enumerate(zip((0xabba2505,0xabba2510,0xabba2515,0xabba2520,0xabba2525,0xabba2530,0xabba2535),rects)):button(c,0x510+n,r,i,True);record('price',0x510+n,r,'ABBA3900 percentage panel')
 for n,i in enumerate((0xabba2600,0xabba2603,0xabba2604,0xabba2605,0xabba2608,0xabba2609,0xabba2610)):pic(c,0x560+n,(164,128,204,169),i)
 pic(c,0x5F1,(86,172,277,199),0xabba2555);text(c,0x550,(84,168,279,205),'Normal',True,True);button(c,0x501,(121,229,161,269),0xac76e005);button(c,0x502,(201,229,241,269),0xac76e000);save('Elanvr.OpenForBusiness.Price',g,c)
 # No old Compact window: all quick views now share the original HUD hierarchy.
 old=BASE/'assets/Elanvr.OpenForBusiness.Compact.xml'
 if old.exists():old.rename(BASE/'build/Compact_pre_TS2.xml')
 (CONVERTED/'resources.json').write_text(json.dumps(RESOURCES,indent=2),encoding='utf8')
 (LOCAL/'geometry.json').write_text(json.dumps(GEOMETRY,indent=2),encoding='utf8')
 lines=['// Generated alpha masks from the local TS2 UI button atlases.','using System;using System.Collections.Generic;using Sims3.UI;using Sims3.SimIFace;','namespace Elanvr.OpenForBusiness { public static class Ts2Skin {','private sealed class MaskData {public int W,H;public byte[] Bits;public MaskData(int w,int h,string b){W=w;H=h;Bits=Convert.FromBase64String(b);}}','private static readonly Dictionary<uint,MaskData> Masks=new Dictionary<uint,MaskData>{']
 lines += ['{0x%Xu,new MaskData(%s,%s,"%s")},'%(i,*v)for i,v in sorted(MASKS.items())]
 lines += ['};','public static bool Hit(uint image,float x,float y,float width,float height){MaskData m;if(!Masks.TryGetValue(image,out m)||width<=0||height<=0||x<0||y<0||x>=width||y>=height)return false;int px=(int)(x*m.W/width),py=(int)(y*m.H/height),bit=py*m.W+px;return (m.Bits[bit/8]&(1<<(bit%8)))!=0;}','public static void BindMask(WindowBase window,uint image){if(window==null)return;window.ComplexHitTesting=true;window.HitTest+=delegate(WindowBase w,UIHitTestEventArgs e){Vector2 p=w.ScreenToWindow(UIManager.GetCursorPosition());e.HitTestResult=Hit(image,p.x,p.y,w.Area.Width,w.Area.Height);e.Handled=true;};}',
 '// Bottom-to-top, independently enforced with the native drawing API.',
 'private static readonly uint[][] Layers=new uint[][]{']
 lines += ['new uint[]{'+','.join('0x%Xu'%n for n in [parent]+ids)+'},'for name,parent,ids in LAYERS]
 lines += ['};','private static readonly string[] LayerNames=new string[]{'+','.join('"'+name+'"'for name,parent,ids in LAYERS)+'};','public static void PrepareLayout(WindowBase root,string name){if(root==null||root.Disposed)return;for(int l=0;l<Layers.Length;l++){if(LayerNames[l]!=name)continue;uint[] layer=Layers[l];WindowBase parent=root.ID==layer[0]?root:root.GetChildByID(layer[0],true);if(parent==null)continue;for(int n=1;n<layer.Length;n++){WindowBase child=parent.GetChildByID(layer[n],false);if(child!=null&&!child.Disposed)child.MoveToFront();}}UiFontGuard.Prepare(root);}','}}']
 (BASE/'src/Ts2Skin.cs').write_text('\n'.join(lines),encoding='utf8');print(json.dumps({'image_resources':len(RESOURCES),'masked_buttons':len(MASKS),'geometry_records':len(GEOMETRY)}))
if __name__=='__main__':main()

