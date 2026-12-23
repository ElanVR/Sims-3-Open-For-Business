from pathlib import Path
import json,xml.etree.ElementTree as E
from PIL import Image,ImageDraw,ImageFont
O=Path('D:/TS3_Modding_Build/OFB/ticket_price_0_30_14');B=Path(__file__).resolve().parents[1]
def main():
 m=json.loads((O/'ui_manifest.json').read_text(encoding='utf8'));images={r['instance']:O/r['file']for r in m['resources']if r['type']==0x2f7d0004};layout=next(O/r['file']for r in m['resources']if r['type']==0x025c95b6);nodes=list(E.parse(layout).find("object/prop[@name='Children']"));q=lambda n,k:n.find("prop[@name='%s']"%k)
 previews=[]
 for custom in (False,True):
  im=Image.new('RGBA',(373,332));captions={8:'Ajustar precio',5:'Precio actual:',6:'Precio personalizado'if custom else'Barato',7:'8 §',9:'Precio',0xa:'8'}
  hidden={5,7}if custom else{9,0xa,0xb,0xc,0xf4};hidden|={0x20+n for n in range(8)if n!=(7 if custom else 2)}
  for n in reversed(nodes):
   id=int(q(n,'ControlID').get('value'),0)-0xd0fbf000
   if id in hidden:continue
   r=tuple(int(float(v))for v in q(n,'Area').get('value').split(','));p=n.find("prop[@name='FillDrawable']/object")
   if p is None:p=n.find("prop[@name='ButtonDrawable']/object")
   if p is not None:
    prop=p.find("prop[@name='Image']");key=prop.get('key','')
    if not key and len(prop):
     state=1 if custom and 0x10<=id<=0x16 else 4 if(0x10<=id<=0x12 and not custom or id==3 and custom)else 0;key=prop[state].get('key','')
    if key:im.alpha_composite(Image.open(images[int(key.split(':')[-1],16)]).convert('RGBA').resize((r[2]-r[0],r[3]-r[1])),r[:2])
   color=q(n,'FillColor')
   if color is not None:
    c=int(color.get('value'),0)
    if c>>24:ImageDraw.Draw(im).rectangle(r,fill=((c>>16)&255,(c>>8)&255,c&255,c>>24))
   if id in captions:
    d=ImageDraw.Draw(im);font=ImageFont.truetype('C:/Windows/Fonts/arialbd.ttf',17 if id==8 else 13);s=captions[id];lines=[s]
    if d.textlength(s,font=font)>r[2]-r[0]:
     words=s.split();lines=['']
     for word in words:
      if lines[-1]and d.textlength(lines[-1]+' '+word,font=font)>r[2]-r[0]:lines.append(word)
      else:lines[-1]+=(' 'if lines[-1]else'')+word
    y=r[1]+max(0,(r[3]-r[1]-16*len(lines))/2)
    for line in lines:
     width=d.textlength(line,font=font);x=r[0]+((r[2]-r[0]-width)/2 if id in(8,6)else r[2]-r[0]-width if id==9 else 0);d.text((x,y),line,font=font,fill=(5,6,113));y+=16
  # The image is supplied by TS3 at runtime; mark the unrendered native area.
  d=ImageDraw.Draw(im);d.text((48,144),'Objeto',font=ImageFont.truetype('C:/Windows/Fonts/arial.ttf',12),fill=(12,40,78));previews.append(im)
 canvas=Image.new('RGB',(786,372),(35,42,52));d=ImageDraw.Draw(canvas)
 for n,im in enumerate(previews):canvas.paste(im,(10+n*393,10),im)
 d.text((15,347),'Lectura estática del layout. La miniatura y el render nativo se comprueban en TS3.',font=ImageFont.truetype('C:/Windows/Fonts/arial.ttf',13),fill='white')
 canvas.save(O/'research/price_panel_static.png');print(O/'research/price_panel_static.png')
if __name__=='__main__':main()
