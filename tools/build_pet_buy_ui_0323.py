"""Port the original FEEDBAA5 four-page pet purchase editor, with private IDs.

Artwork is extracted from the user's TS2 installation. Source corner pixels are
preserved when expanding original edge-image panels; no accepted snapshot is
overwritten. Live preview model/coat/trait behavior belongs to the C# controller.
"""
from pathlib import Path
import sys,json,copy,hashlib,xml.etree.ElementTree as E
from PIL import Image
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B),str(B/'tools')]
from package_mod import fnv
import build_business_layouts as ui
O=Path('D:/TS3_Modding_Build/OFB/pet_buy_ui_0_32_3');A=O/'ui';R=O/'research';ROOT=0xd0fcb000;NAME='Elanvr.OpenForBusiness.PetShop.Select'
def sha(p):return hashlib.sha256(Path(p).read_bytes()).hexdigest()
def main():
 A.mkdir(parents=True,exist_ok=True);original=json.loads((R/'original_purchase.json').read_text(encoding='utf8'));artby={r['instance']:r for r in original['original_art']};resources=[];cache={};controlrows=[];palette=[]
 # Runtime coat colors are native TS3 pigments. The small preview chips use a
 # diagonal hair-like gradient following the original palette's visual form.
 # These16chips are authored UI color previews, not attributed to TS2 bitmaps.
 for index,rgb in enumerate([0xDBC8A4,0x65432F,0x8C8B86,0x9D6944,0xE7E5DC,0x1A1715,0x666762,0xB48C55,0x452D20,0xE7D6BA,0xC6AC8E,0x975B3D,0xBDB9AE,0xD8C9B0,0x784F39,0x292D30]):
  color=0xff000000|rgb;key=fnv('Elanvr.OFB.PetBuy0323.Palette.%02d'%index);im=Image.new('RGBA',(36,36))
  base=[rgb>>16,(rgb>>8)&255,rgb&255]
  for y in range(36):
   for x in range(36):
    light=1.10-(x+y)/350+(0.045 if(x+y)%13<3 else-0.025 if(x+y)%13>10 else 0);im.putpixel((x,y),tuple(max(0,min(255,round(v*light)))for v in base)+(255,))
  p=A/('%016x.png'%key);im.save(p);resources.append(dict(type=0x2f7d0004,group=0,instance=key,file=p.name,sha256=sha(p),size=p.stat().st_size,authored_palette=True,color=color,dimensions=[36,36]));palette.append(dict(index=index,color=color,rgb=rgb,key=key,file=p.name))
 def art(i,frame=None,size=None,edge=0):
  spec=(i,frame,size,edge)
  if spec in cache:return cache[spec]
  source=R/'art'/artby[i]['file'];im=Image.open(source).convert('RGBA')
  if frame is not None:
   assert im.width%4==0,(hex(i),im.size);w=im.width//4;im=im.crop((frame*w,0,(frame+1)*w,im.height))
  if size is not None and im.size!=size:
   if edge:
    w,h=im.size;tw,th=size;result=Image.new('RGBA',size)
    # TS2 edgeimage artwork consists of corner/edge/centre regions. Expand
    # edges only; rounded corners keep the exact original pixel geometry.
    sx=[0,edge,w-edge,w];sy=[0,edge,h-edge,h];dx=[0,edge,tw-edge,tw];dy=[0,edge,th-edge,th]
    for y in range(3):
     for x in range(3):
      piece=im.crop((sx[x],sy[y],sx[x+1],sy[y+1]));piece=piece.resize((dx[x+1]-dx[x],dy[y+1]-dy[y]),Image.Resampling.NEAREST);result.paste(piece,(dx[x],dy[y]))
    im=result
   else:im=im.resize(size,Image.Resampling.LANCZOS)
  key=fnv('Elanvr.OFB.PetBuy0323.'+repr(spec));dest=A/('%016x.png'%key);im.save(dest)
  resources.append(dict(type=0x2f7d0004,group=0,instance=key,file=dest.name,sha256=sha(dest),size=dest.stat().st_size,original_image=i,frame=frame,dimensions=list(im.size),edge_expansion=edge or None));cache[spec]='%016x'%key;return cache[spec]
 ui.ROOT=ROOT;g=E.Element('graph',{'class':'Layout','type':'Layout'});root=ui.node(g,'Dialog',0,(0,0,774,548));root.set('id','0x00000001');c=E.SubElement(root,'prop',name='Children',propid='0xeec1b00b',type='object')
 def pic(id,rect,i=None,key=None,size=None,edge=0):
  n=ui.picture(c,id,rect,key or(art(i,size=size,edge=edge)if i else''));ui.prop(n,'WindowFlags','0xeec1b000','uint32','0x2013');return n
 def button(id,rect,i,toggle=False,size=None,edge=0):
  n=ui.node(c,'Button',id,rect);n.remove(n.find("prop[@name='ButtonDrawable']"));p=E.SubElement(n,'prop',name='ButtonDrawable',propid='0xeec1b007',type='object');d=E.SubElement(p,'object',cls='StdDrawable',clsid='0xb03c196f');images=E.SubElement(d,'prop',name='Image',propid='0x0f3ac75e',type='image',count='8')
  for frame in [0,1,2,3,2,2,2,3]:E.SubElement(images,'value',type='image',key='2f7d0004:00000000:'+art(i,frame,size=size,edge=edge))
  ui.prop(d,'ScaleType','0xef3c000a','uint32',2);ui.prop(n,'ButtonType','0xeec1d003','uint32',2 if toggle else 1);return n
 def text(id,rect,center=False,font='0x062eae06'):
  n=ui.node(c,'Text',id,rect);ui.prop(n,'TextFont','0xeec1b00e','uint32',font)
  if center:ui.prop(n,'HorizontalAlign','0x6f43fccf','uint32',1)
  ui.prop(n,'WindowFlags','0xeec1b000','uint32','0x2013');return n
 template=E.parse(B/'resources/generated/overlays/sim_preview_0_26_2/after/Elanvr.OpenForBusiness.Uniform.xml')
 def clone_native(id,sourceid,rect):
  n=copy.deepcopy(next(x for x in template.findall('.//object')if x.find("prop[@name='ControlID']")is not None and int(x.find("prop[@name='ControlID']").get('value'),0)==0xd0fba000+sourceid));ui.prop(n,'ControlID','0xeec1b001','uint32',hex(ROOT+id));ui.prop(n,'Area','0xeec1b005','rectf',','.join(map(str,rect)));c.append(n);return n
 # Complete original skin. Its apertures retain transparency over teal fill.
 pic(0x700,(35,40,743,494),0xa9b30210);pic(0x701,(0,0,774,548),0xfeee9101)
 for page in range(4):pic(0x800+page,(409 if page!=2 else 464,112,733,480),0xcca50605,size=(324 if page!=2 else 269,368),edge=20)
 scene=clone_native(0x50,0x50,(44,228,375,477));ui.prop(scene,'Comment','Comment','string','OFB pet purchase 3D preview, original FEEDBAA5 aperture')
 fallback=clone_native(0x58,0x58,(44,228,375,477));ui.prop(fallback,'Caption','0xeec1b00a','string','')
 text(8,(177,14,571,41),True,'0x062eae08');text(0x42,(411,121,732,153),True,'0x062eae08')
 button(1,(324,495,364,535),0xac76e005);button(2,(404,495,444,535),0xac76e000)
 button(0x20,(642,66,682,110),0xfeed1006,True);button(0x21,(602,77,632,106),0xfeed1005,True);button(0x22,(692,75,722,106),0xfeed1007,True)
 button(0x30,(285,75,315,97),0xca200640,True);button(0x31,(263,75,283,97),0xca200645,True)
 button(0x32,(47,67,77,97),0xfeed9a70,True);button(0x33,(76,75,116,99),0xfeed9a75,True)
 # Text entry has its original full-height inset frame; native TextEdit retains
 # caret, edit focus, clipboard and unicode behavior instead of a text label.
 pic(0x704,(59,111,305,138),0xca200315,size=(246,27),edge=8)
 edit=copy.deepcopy(E.parse(B/'ui/pricing/ticket/layouts/source/Elanvr.OpenForBusiness.TicketPrice.xml').find(".//object[@cls='TextEdit']"));ui.prop(edit,'ControlID','0xeec1b001','uint32',hex(ROOT+0x40));ui.prop(edit,'Area','0xeec1b005','rectf','62,113,304,138');ui.prop(edit,'Max Text Length','0x0ff11735','int32',32);ui.prop(edit,'TextFont','0xeec1b00e','uint32','0x062eae06');c.append(edit)
 # Camera is the four-button original control surrounding the skin's circle.
 for id,rect,i in [(0x70,(36,235,66,264),0xa9200135),(0x71,(69,234,99,263),0xa9200137),(0x72,(53,223,83,245),0xa9200117),(0x73,(53,257,83,273),0xa9200119)]:button(id,rect,i)
 for n,i in enumerate([0xfeee9105,0xfeee9110,0xfeee9115,0xfeee9120]):button(0x80+n,(361,66+n*37,411,109+n*37),i,True)
 # Page one: the original purchase editor is 2x2, not the separate 3x3
 # shopkeeper's Change Breed dialog. The first item is the create-pet entry.
 for n in range(4):
  x=418+(n%2)*158;y=161+(n//2)*153;button(0x100+n,(x,y,x+150,y+111),0xfeedcc93,True);pic(0x120+n,(x+3,y+2,x+147,y+109));pic(0x180+n,(x,y+115,x+150,y+143),0x14500157,size=(150,28));text(0x140+n,(x+4,y+119,x+148,y+141))
 button(3,(417,454,437,475),0xcb002305);button(4,(707,454,727,475),0xcb002300);clone_native(0x60,0x60,(437,460,706,472))
 # Page two: palette, coat-type strip, real selectable layer rows and commands.
 for n in range(5):
  x=430+n*45;button(0x200+n,(x,168,x+40,208),0xfeedcc93,True,size=(40,40));pic(0x280+n,(x+2,170,x+38,206))
 button(0x205,(657,173,677,205),0xca200505)
 for n,i in enumerate([0xfeef2002,0xfeef2000,0xfeef2003,0xfeef2001,0xfeef2004]):button(0x210+n,(690,216+n*36,730,254+n*36),i,True)
 for n,i in enumerate([0xfeedda00,0xfeedda02,0xfeedda03,0xfeedda01]):button(0x230+n,(415,226+n*33,445,256+n*33),i)
 text(0x285,(458,215,669,367),True)
 for n in range(4):
  y=380+n*23;button(0x220+n,(430,y,707,y+21),0xfeedcc93,True,size=(277,21));text(0x240+n,(435,y+1,703,y+20))
 # Paginate all native layers and expose actual compositor opacity.
 clone_native(0x290,0x60,(450,470,687,480));clone_native(0x291,0x60,(494,365,674,377));text(0x292,(447,364,494,379))
 # Original add-layer mode replaces help with a compact marking browser in
 # this same right pane; no second modal and no overlapping invisible controls.
 for n in range(9):
  x=449+n%3*75;y=219+n//3*68;button(0x250+n,(x,y,x+71,y+64),0xfeedcc93,True,size=(71,64));pic(0x270+n,(x+3,y+2,x+68,y+62))
 clone_native(0x260,0x60,(469,430,649,442));button(0x261,(449,425,469,446),0xcb002305);button(0x262,(649,425,669,446),0xcb002300);text(0x263,(449,449,669,474),True)
 # Page three: original seven section icons, preview tile and preset pairs.
 for n,i in enumerate([0xfeed9a55,0xfeed9a25,0xfeed9a45,0xfeed9a10,0xfeed9a35,0xfeed9a00,0xfeed9a40]):button(0x300+n,(410,117+n*50,470,173+n*50),i,True)
 pic(0x380,(529,178,674,290),0xcca50605,size=(145,112),edge=10);pic(0x330,(532,181,671,287))
 clone_native(0x340,0x60,(549,296,655,308));button(0x341,(529,291,549,312),0xcb002305);button(0x342,(655,291,675,312),0xcb002300)
 for n in range(3):
  y=311+n*53
  for side in range(2):button(0x310+n*2+side,(547+side*60,y,602+side*60,y+39),0xfeedcc93,True,size=(55,39))
  clone_native(0x320+n,0x60,(547,y+40,657,y+51))
 # Page four: complete original zodiac artwork, each selected contour separately
 # addressable. Root changes its visibility with the native zodiac selection.
 zodiac=[(0xca200450,(555,156,595,193),0xca201205),(0xca200415,(596,167,626,193),0xca201240),(0xca200465,(626,189,656,226),0xca201210),(0xca200435,(632,232,662,258),0xca201245),(0xca200445,(618,264,658,297),0xca201215),(0xca200440,(593,291,623,328),0xca201250),(0xca200455,(554,309,594,336),0xca201220),(0xca200430,(515,296,555,329),0xca201255),(0xca200460,(494,266,534,299),0xca201225),(0xca200425,(479,227,519,263),0xca201230),(0xca200410,(494,197,524,223),0xca201200),(0xca200420,(522,169,552,195),0xca201235)]
 for n,(i,rect,bg)in enumerate(zodiac):pic(0x481+n,(474,145,674,345),bg)
 for n,(i,rect,bg)in enumerate(zodiac):button(0x450+n,rect,i,True)
 text(0x470,(524,236,625,258),True)
 for row in range(5):
  y=352+row*22;pic(0x490+row,(529,y+2,609,y+18),0xfeed2005)
  for column,x in enumerate([528,559,591]):button(0x400+row*3+column,(x,y,x+20,y+20),0xfeee9200,True)
  text(0x430+row*2,(428,y,525,y+20));text(0x431+row*2,(615,y,723,y+20))
 # Runtime palette tint/thumbnail windows must never intercept the buttons.
 # LAYO serializes children front-to-back; author in drawing order then reverse.
 order=[]
 for n in c:
  id=int(n.find("prop[@name='ControlID']").get('value'),0)-ROOT;area=[float(v)for v in n.find("prop[@name='Area']").get('value').split(',')];controlrows.append(dict(id=ROOT+id,relative_id=id,cls=n.get('cls'),area=area));order.append(id)
 c[:]=reversed(list(c));c.set('count',str(len(c)));E.indent(g);dest=A/(NAME+'.xml');E.ElementTree(g).write(dest,encoding='utf-8',xml_declaration=True);resources.append(dict(type=0x025c95b6,group=0,instance=fnv(NAME),file=dest.name,sha256=sha(dest),size=dest.stat().st_size))
 contract=dict(version='0.32.3',layout=NAME,root=ROOT,dimensions=[774,548],drawing_order=order,controls=controlrows,page_backgrounds=[0x800+i for i in range(4)],page_ranges=[[0x100,0x1ff],[0x200,0x2ff],[0x300,0x3ff],[0x400,0x4ff]],shared_heading=0x42,scene=0x50,fallback=0x58,breed=[dict(button=0x100+i,picture=0x120+i,label=0x140+i)for i in range(4)],palette=[dict(button=0x200+i,picture=0x280+i)for i in range(5)],palette_next=0x205,marking=[dict(button=0x250+i,picture=0x270+i)for i in range(9)],marking_slider=0x260,marking_previous=0x261,marking_next=0x262,marking_footer=0x263,coat_help=0x285,body_page_slider=0x340,body_page_previous=0x341,body_page_next=0x342,personality=[[0x400+r*3+n for n in range(3)]for r in range(5)],zodiac=[dict(button=0x450+i,contour=0x481+i)for i in range(12)],notes=['Native root/drawables/classes retained; UI renderer not executed.','All captions/tooltips assigned through23-locale controller localization.','5palette image windows must be filled from native coat colors by controller.','Display-only Breed modal0.32.1 is untouched.'])
 (A/'contract.json').write_text(json.dumps(contract,indent=2),encoding='utf8');(A/'manifest.json').write_text(json.dumps(dict(version='0.32.3',resources=resources,layout=NAME,root=ROOT,dimensions=[774,548],source_layout=original['layout'],source_sha256=original['source_sha256'],source_art=original['original_art'],palette=palette,contract_sha256=sha(A/'contract.json'),native_render_verified=False),indent=2),encoding='utf8')
 print('FEEDBAA5 purchase port:',len(controlrows),'controls,',len(resources),'resources. 774x548,4pages,original art.')
if __name__=='__main__':main()
