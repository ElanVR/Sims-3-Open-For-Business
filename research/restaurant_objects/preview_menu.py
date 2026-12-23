from pathlib import Path
import json,xml.etree.ElementTree as E
from PIL import Image,ImageDraw,ImageFont
B=Path(__file__).resolve().parents[2];P=B/'local_ts3_restaurant/ui';ROOT=0xd0fb3000
manifest=json.loads((P/'manifest.json').read_text());fontmanifest=json.loads((B/'local_ts2_ui/font/resources.json').read_text());sizes={v:fontmanifest['sizes_px'][k]for k,v in fontmanifest['styles'].items()};fontpath=B/'local_ts2_ui/font'/fontmanifest['font']['file']
labels={0x51:'Langosta a la termidor',0x52:'Cocina: 10'}
for i,name in enumerate(('Crepes','Espaguetis','Tostadas francesas','Sándwich de queso','Salmón','Langosta a la termidor','Tarta de manzana','Tortilla')):labels[0x120+i]=name
for i,name in enumerate(('Ensalada','Sopa de verduras','Espaguetis','Salmón','Tarta de manzana')):labels[0x160+i]=name
canvas=Image.new('RGBA',(555,433),(0,0,0,0));hidden={0x140+i for i in range(5,8)}|{0x160+i for i in range(5,8)}
def props(o):return{p.get('name'):p.get('value','')for p in o.findall('prop')}
def paste_image(raw,w,h,scale=1):
 if scale!=2:return raw.resize((w,h),Image.Resampling.NEAREST)
 # Native StdDrawable nine-slice, preserving the static extracted border edges.
 l,r,t,b=raw.width//4,raw.width//4,raw.height//4,raw.height//4;l=min(l,w//2);r=min(r,w//2);t=min(t,h//2);b=min(b,h//2)
 result=Image.new('RGBA',(w,h));sx=(0,l,raw.width-r,raw.width);sy=(0,t,raw.height-b,raw.height);tx=(0,l,w-r,w);ty=(0,t,h-b,h)
 for y in range(3):
  for x in range(3):
   target=(tx[x+1]-tx[x],ty[y+1]-ty[y]);im=raw.crop((sx[x],sy[y],sx[x+1],sy[y+1])).resize(target,Image.Resampling.NEAREST);result.alpha_composite(im,(tx[x],ty[y]))
 return result
def draw(o):
 p=props(o);id=int(p['ControlID'],0)-ROOT
 if id in hidden:return
 a=list(map(float,p['Area'].split(',')));x,y,w,h=int(a[0]),int(a[1]),int(a[2]-a[0]),int(a[3]-a[1]);kind=o.get('cls');drawable=o.find("prop[@name='ButtonDrawable']/object"if kind=='Button'else"prop[@name='FillDrawable']/object");key='';scale=1
 if drawable is not None:
  ds=props(drawable);scale=int(ds.get('ScaleType','1'),0)
  if drawable.get('cls')=='StdDrawable':key=drawable.find("prop[@name='Image']/value").get('key','')
  else:key=drawable.find("prop[@name='Image']").get('key','')
 if key:
  im=Image.open(P/(key.split(':')[-1]+'.png')).convert('RGBA');canvas.alpha_composite(paste_image(im,w,h,scale),(x,y))
 elif int(p.get('FillColor','0'),0)>>24:
  color=int(p['FillColor'],0);ImageDraw.Draw(canvas).rectangle((x,y,x+w-1,y+h-1),fill=((color>>16)&255,(color>>8)&255,color&255,color>>24))
 if kind=='VerticalScrollbar':
  parts=o.findall("prop[@name='ScrollbarDrawable']/object/prop[@name='Drawables']/*");track=parts[4].find("prop[@name='Image']/value").get('key');thumb=parts[3].find("prop[@name='Image']/value").get('key');canvas.alpha_composite(Image.open(P/(track.split(':')[-1]+'.png')).convert('RGBA').resize((w,h)),(x,y));canvas.alpha_composite(Image.open(P/(thumb.split(':')[-1]+'.png')).convert('RGBA').resize((w,39)),(x,y+15))
 caption=labels.get(id,p.get('Caption',''))
 if caption and kind in('Text','Button'):
  font=ImageFont.truetype(str(fontpath),sizes.get(int(p.get('TextFont','0'),0),13));tile=Image.new('RGBA',(w,h));d=ImageDraw.Draw(tile);caption=caption if d.textlength(caption,font=font)<=w else caption[:-3]+'…';center=int(p.get('HorizontalAlign','0'),0)==1;xx=max(0,(w-d.textlength(caption,font=font))/2) if center else 0;color=(0,255,0,255)if id==0x125 else(5,6,113,255);d.text((xx,2),caption,font=font,fill=color,anchor='lt');canvas.alpha_composite(tile,(x,y))
 children=o.find("prop[@name='Children']")
 if children is not None:
  for c in reversed(list(children)):draw(c)
draw(E.parse(P/'Elanvr.OpenForBusiness.RestaurantMenu.xml').getroot().find('object'))
out=B/'research/restaurant_objects/menu_preview.png';canvas.save(out);print(out)
