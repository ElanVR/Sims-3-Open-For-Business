"""Original EP3 clothing dialogs, private images, original geometry and states.

The three PNG frames are the complete TS2 panels, not re-created TS3 boxes.
"""
from pathlib import Path
import sys,json,hashlib,xml.etree.ElementTree as E
from PIL import Image,ImageDraw,ImageFont
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B/'tools'),str(B)]
import build_business_layouts as ui
from package_mod import fnv
O=B/'local_ts3_clothing_ui_0_19_1';ui.ROOT=0xd0fb9000
sources={int(r['file'][9:17],16):r for r in json.loads((O/'sources.json').read_text(encoding='utf8'))};resources=[];image_meta={}
def add_image(iid,frame=None,vertical=False):
 stem=f'{iid:08x}'+(''if frame is None else f'_state{frame}'+('v'if vertical else''));name=stem+'.png';source=sources[iid];im=Image.open(O/source['file']).convert('RGBA')
 if frame is not None:
  if vertical:
   h=im.height//4;im=im.crop((0,h*frame,im.width,h*(frame+1)))
  else:
   w=im.width//4;im=im.crop((w*frame,0,w*(frame+1),im.height))
 im.save(O/name);key=fnv('Elanvr.OFB.Clothes0191.'+stem)
 if name not in image_meta:
  resources.append(dict(type=0x2f7d0004,group=0,instance=key,file=name,sha256=hashlib.sha256((O/name).read_bytes()).hexdigest(),source_tgi=source['source_tgi'],source_sha256=source['source_sha256'],state=frame));image_meta[name]=dict(key=key,size=list(im.size),iid=iid,state=frame)
 return f'{key:016x}'
def pic(c,id,rect,iid):
 if iid not in [0xa9b30215,0xcca50605,0xcca50610]:return ui.picture(c,id,rect,add_image(iid))
 node=ui.node(c,'Window',id,rect,background=True);draw=node.find("prop[@name='FillDrawable']/object")
 for value in draw.find("prop[@name='Image']"):value.set('key',ui.imagekey(add_image(iid)))
 image=Image.open(O/sources[iid]['file']);borders=draw.find("prop[@name='ScaleArea']/struct");margin=10 if iid!=0xa9b30215 else 12
 for prop in borders:
  extent=image.width if prop.attrib['name']in ['Left','Right']else image.height;prop.set('value',str(min(margin,extent//3)/extent))
 return node
def button(c,id,rect,iid,tip=''):
 node=ui.node(c,'Button',id,rect);draw=node.find("prop[@name='ButtonDrawable']/object");imgs=draw.find("prop[@name='Image']")
 # TS2 atlases: disabled, normal, selected, hover. TS3 has eight states.
 for value,state in zip(imgs,[1,0,3,2,2,0,2,2]):value.set('key',ui.imagekey(add_image(iid,state)))
 ui.prop(draw,'ScaleType','0xef3c000a','uint32',1)
 selectable=id in [0x20,0x21,0x22,0x30,0x31]or 0x40<=id<=0x46 or 0x100<=id<=0x107 or 0x200<=id<=0x207
 ui.prop(node,'ButtonType','0xeec1d003','uint32',2 if selectable else 1)
 ui.prop(node,'ButtonStateFlags','0xeec1d001','uint32',1)
 return node
def text(c,id,rect,caption='',center=False):
 node=ui.node(c,'Button'if center else'Text',id,rect,caption)
 if center:
  for value in node.find("prop[@name='ButtonDrawable']/object/prop[@name='Image']"):value.set('key','')
 return node
def slider(c,rect):
 node=ui.node(c,'Window',0x60,rect);node.set('cls','Slider');node.set('clsid',hex(788577715));ui.prop(node,'WindowFlags','0xeec1b000','uint32','0x0000200b')
 for name,id,value in [('Value',4005683201,0),('MinValue',4005683202,0),('MaxValue',4005683203,1),('Orientation',4005683204,1)]:ui.prop(node,name,hex(id),'uint32',value)
 p=E.SubElement(node,'prop',name='SliderDrawable',propid=hex(4005670919),type='object');draw=E.SubElement(p,'object',cls='SliderDrawable',clsid=hex(4009969156));p=E.SubElement(draw,'prop',name='Images',propid=hex(1866651085),type='image',count='3')
 for iid in [0xcf091020,0xcf091010,None]:E.SubElement(p,'value',type='image',key=''if iid is None else ui.imagekey(add_image(iid,1,True)if iid==0xcf091010 else add_image(iid)))
 return node
specs={
 'ClothingTry':dict(id='8C159255',size=(408,414),frame=0xa9b30300,title='Probarse ropa',title_rect=(31,13,375,40),background=(20,40,386,362),grid=(52,105,356,329),tabs=[(247,68,277,90),(287,63,317,90),(324,60,354,91)],left=(33,190,53,247),right=(354,190,374,247),scroll=(54,331,354,343),ok=(143,361,183,401),cancel=(223,361,263,401)),
 'ClothingBuy':dict(id='8C159251',size=(603,495),frame=0xa9b30200,title='Comprar ropa',title_rect=(28,14,572,41),background=(19,43,574,443),grid=(240,187,544,411),tabs=[(429,159,459,181),(469,155,499,182),(506,151,536,182)],left=(220,267,240,324),right=(544,267,564,324),scroll=(241,410,541,422),ok=(238,444,278,484),cancel=(318,444,358,484),preview=(26,49,202,359)),
 'ClothingStyle':dict(id='8C159250',size=(554,570),frame=0xcca50600,title='Cambiar estilo de vestir',title_rect=(35,26,510,58),background=(18,58,522,503),grid=(256,136,486,480),tabs=[(388,87,418,109),(428,83,458,110),(466,79,496,110)],left=(237,271,257,328),right=(486,271,506,328),scroll=(259,472,484,484),ok=(215,517,255,557),cancel=(295,517,335,557),preview=(42,134,238,474))}
layouts=[]
for name,spec in specs.items():
 w,h=spec['size'];g,c=ui.layout(name,0,w,h,True);root=g.find('object');root.remove(root.find("prop[@name='FillDrawable']"));pic(c,0x700,spec['background'],0xa9b30210)
 if name=='ClothingStyle':pic(c,0x702,(34,71,514,494),0xcca50605);pic(c,0x703,(31,110,517,128),0xcca50610)
 if name=='ClothingBuy':pic(c,0x702,(219,97,564,432),0xa9b30215)
 pic(c,0x701,(0,1 if name=='ClothingBuy'else 0,w,h),spec['frame']);text(c,8,spec['title_rect'],spec['title'],True)
 if 'preview'in spec:ui.picture(c,0x50,spec['preview'])
 for i,(rect,iid)in enumerate(zip(spec['tabs'],[0xca200775,0xca200765,0xca200770]if name=='ClothingStyle'else[0xa9b30115,0xa9b30105,0xa9b30110])):button(c,0x20+i,rect,iid)
 button(c,3,spec['left'],0xac76e130);button(c,4,spec['right'],0xac76e125);slider(c,spec['scroll']);button(c,1,spec['ok'],0xac76e005);button(c,2,spec['cancel'],0xac76e000)
 for n in range(8):
  # Runtime chooses original 3x2 tops / 4x2 outfits, or 2x3 style grid.
  pic(c,0x140+n,(0,0,1,1),0xa9b30285);button(c,0x100+n,(0,0,1,1),0xa9b30280);button(c,0x200+n,(0,0,1,1),0xa9b30290);ui.picture(c,0x120+n,(0,0,1,1))
 if name=='ClothingBuy':
  text(c,6,(350,62,550,82),'0 prendas en la cesta');text(c,7,(350,76,550,96),'§0 en total')
  for id,rect,iid in [(0x30,(229,58,271,99),0xa9b30235),(0x31,(272,58,314,99),0xa9b30230),(0x32,(281,151,331,183),0xa9b30225),(0x33,(367,391,407,427),0xa9b30220),(0x40,(257,110,277,134),0xa9b30270),(0x41,(287,110,317,133),0xa9b30265)]:button(c,id,rect,iid)
  for n,(rect,iid)in enumerate(zip([(408,124,428,141),(434,109,454,142),(460,104,480,141),(486,100,506,141),(512,103,532,140)],[0xa9b30240,0xa9b30245,0xa9b30250,0xa9b30255,0xa9b30260])):button(c,0x42+n,rect,iid)
  # Native TS2 stock indicator, only made visible in owned shops.
  pic(c,0x80,(56,364,169,457),0xabba6015);text(c,0x81,(58,368,135,411),'Existencias');text(c,0x82,(60,428,126,454));pic(c,0x83,(138,371,158,450),0x8e900040);pic(c,0x84,(138,371,158,452),0x8e900035)
 ui.save('Elanvr.OpenForBusiness.'+name,g,c);layouts.append(dict(name='Elanvr.OpenForBusiness.'+name,file='assets/Elanvr.OpenForBusiness.'+name+'.xml',source='EP3 '+spec['id'],size=list(spec['size']),grid=list(spec['grid']),controls=[int(n.find("prop[@name='ControlID']").attrib['value'],16)for n in c],spec=spec))
(O/'manifest.json').write_text(json.dumps(dict(resources=resources,layouts=layouts,images=image_meta,native_game_executed=False),indent=2),encoding='utf8')
# Static art/layout previews, labelled separately from in-game validation.
font=ImageFont.truetype('C:/Windows/Fonts/arial.ttf',14)
def draw_image(canvas,im,rect,borders=None):
 width,height=rect[2]-rect[0],rect[3]-rect[1]
 if borders is None:
  canvas.alpha_composite(im.resize((width,height)),rect[:2]);return
 left,top,right,bottom=[round(float(borders.find("prop[@name='%s']"%key).attrib['value'])*(im.width if key in ['Left','Right']else im.height))for key in ['Left','Top','Right','Bottom']]
 sx=[0,left,im.width-right,im.width];sy=[0,top,im.height-bottom,im.height];dx=[rect[0],rect[0]+left,rect[2]-right,rect[2]];dy=[rect[1],rect[1]+top,rect[3]-bottom,rect[3]]
 for row in range(3):
  for col in range(3):
   crop=im.crop((sx[col],sy[row],sx[col+1],sy[row+1])).resize((dx[col+1]-dx[col],dy[row+1]-dy[row]));canvas.alpha_composite(crop,(dx[col],dy[row]))
for layout in layouts:
 root=E.parse(B/layout['file']).getroot().find('object');size=layout['size'];canvas=Image.new('RGBA',size,(0,0,0,0));draw=ImageDraw.Draw(canvas)
 for n in root.find("prop[@name='Children']"):
  off=int(n.find("prop[@name='ControlID']").attrib['value'],16)-ui.ROOT
  if off>=0x100 and off<0x300:continue
  if layout['name'].endswith('ClothingBuy')and off in [0x33,0x80,0x81,0x82,0x83,0x84]:continue
  rect=tuple(round(float(v))for v in n.find("prop[@name='Area']").attrib['value'].split(','));drawable=n.find("prop[@name='FillDrawable']/object")
  if drawable is None:drawable=n.find("prop[@name='ButtonDrawable']/object")
  prop=None if drawable is None else drawable.find("prop[@name='Image']")
  if prop is not None and not prop.attrib.get('key'):prop=prop.find('value')
  if prop is not None and prop.attrib.get('key'):
   key=int(prop.attrib['key'].split(':')[-1],16);r=next((r for r in resources if r['instance']==key),None)
   if r:
    im=Image.open(O/r['file']).convert('RGBA');scale=drawable.find("prop[@name='ScaleType']");draw_image(canvas,im,rect,drawable.find("prop[@name='ScaleArea']/struct")if scale is not None and scale.attrib['value']=='2'else None)
  cap=n.find("prop[@name='Caption']")
  if cap is not None:caption=cap.attrib.get('value','');tw=draw.textlength(caption,font=font);draw.text((((rect[0]+rect[2]-tw)/2 if off==8 else rect[0]+2),rect[1]+2),caption,font=font,fill=(5,6,113))
 canvas.save(O/(layout['name'].split('.')[-1]+'_static.png'))
print('Original clothing dialogs:',len(layouts),'private image resources:',len(resources))
