"""Static inspection of generated TS3 layouts with their exact packaged artwork/font."""
from pathlib import Path
import json,xml.etree.ElementTree as E
from PIL import Image,ImageDraw,ImageFont
BASE=Path(__file__).resolve().parents[1];LOCAL=BASE/'local_ts2_ui';ROOT=0xd0fb1000
images=LOCAL/'converted';fonts=json.loads((LOCAL/'font/resources.json').read_text());sizes={v:fonts['sizes_px'][k]for k,v in fonts['styles'].items()};fontpath=LOCAL/'font'/fonts['font']['file']
def props(o):return {p.get('name'):p.get('value','')for p in o.findall('prop')}
def render(name,hidden=None,labels=None,selected=None,disabled=None,portraits=None,dynamic=None):
 dynamic=dynamic or {};hidden=hidden or set();labels=labels or {};selected=selected or set();disabled=disabled or set();portraits=portraits or set();g=E.parse(BASE/'assets'/('Elanvr.OpenForBusiness.'+name+'.xml'));root=g.getroot().find('object');a=list(map(float,props(root)['Area'].split(',')));canvas=Image.new('RGBA',(int(a[2]),int(a[3])),(0,0,0,0))
 def draw(o,origin=(0,0)):
  p=props(o)
  if 'Area'not in p:return
  id=int(p['ControlID'],0)-ROOT
  if id in hidden:return
  area=list(map(float,p['Area'].split(',')));x,y=int(area[0]+origin[0]),int(area[1]+origin[1]);w,h=int(area[2]-area[0]),int(area[3]-area[1]);kind=o.get('cls')
  drawable=o.find("prop[@name='FillDrawable']/object")if kind!='Button'else o.find("prop[@name='ButtonDrawable']/object");key=''
  if drawable is not None:
   if drawable.get('cls')=='StdDrawable':values=drawable.findall("prop[@name='Image']/value");key=values[5 if id in disabled and id in selected else 1 if id in disabled else 4 if id in selected else 0].get('key','')
   else:ip=drawable.find("prop[@name='Image']");key=''if ip is None else ip.get('key','')
  if id in dynamic:key=dynamic[id]
  if key:
   path=images/(key.split(':')[-1]+'.png')
   if path.exists():
    im=Image.open(path).convert('RGBA').resize((w,h),Image.Resampling.NEAREST)
    if name=='Panel'and 0x240<=id<0x259 and id-0x40 in disabled:im.putalpha(im.getchannel('A').point(lambda a:a*0x60//255))
    canvas.alpha_composite(im,(x,y))
  elif id in portraits:
   # Placeholder taken from original TS2 UI. In TS3 this is a live Sim thumbnail.
   im=Image.open(LOCAL/'499db772_ab201700.png').convert('RGBA').resize((w,h));canvas.alpha_composite(im,(x,y))
  elif int(p.get('FillColor','0'),0)>>24:
   c=int(p['FillColor'],0);ImageDraw.Draw(canvas).rectangle((x,y,x+w-1,y+h-1),fill=((c>>16)&255,(c>>8)&255,c&255,c>>24))
  caption=labels.get(id,p.get('Caption',''))
  if caption and kind in('Text','Button'):
   f=ImageFont.truetype(str(fontpath),sizes.get(int(p.get('TextFont','0'),0),13));tile=Image.new('RGBA',(w,h));d=ImageDraw.Draw(tile);lines=[]
   for line in caption.split('\n'):
    words=line.split();part=''
    for word in words:
     trial=(part+' '+word).strip()
     if part and d.textlength(trial,font=f)>w:lines.append(part);part=word
     else:part=trial
    lines.append(part)
   lineheight=f.size+2;valign=int(p.get('VerticalAlign','0'),0);yy=max(0,(h-len(lines)*lineheight)//2)if valign==1 else max(0,h-len(lines)*lineheight)if valign==2 else 0;color=int(p.get('TextColor','0xff050671'),0);color=((color>>16)&255,(color>>8)&255,color&255,255);align=int(p.get('HorizontalAlign','1'if kind=='Button'else'0'),0)
   for line in lines:
    length=d.textlength(line,font=f);xx=(w-length)/2 if align==1 else w-length if align==2 else 0;d.text((xx,yy),line,font=f,fill=color,anchor='lt');yy+=lineheight
   canvas.alpha_composite(tile,(x,y))
  children=o.find("prop[@name='Children']")
  if children is not None:
   # Native LAYO lists foreground controls first.
   for child in reversed(list(children)):draw(child,(x,y))
 draw(root);return canvas
def hud(view,tab=0):
 hide={0x900+n for n in range(5)if n!=view};label={4:'Nivel: 3'};selected={10+[3,2,1,0,4][view]};portraits={0x120+n for n in range(4)}|{0x220+n for n in range(4)}
 if view==0:label.update({0x320:'Nivel del negocio: 3',0x321:'Empresa en ciernes',0x322:'Valor del negocio: §42.500',0x323:'Estrellas de fidelidad: 25',0x324:'Tu negocio necesita 5 estrellas para alcanzar el próximo nivel.'})
 if view==1:label.update({0x327:'§1.250',0x328:'§600',0x329:'−§600'})
 if view==2:
  hide|={0x152,0x157};hide|={n for n in(0x150,0x151,0x153,0x154)if tab!=0};hide|={0x155}if tab!=1 else set();hide|={0x156,0x175,0x176}if tab!=2 else set();label.update({0x150:'Molly French',0x151:'Salario: §25/h (Pago justo)',0x153:'Empleado',0x154:'Tarea actual: Ventas'});selected|={0x110,0x170+tab}
  for n in range(7):
   label[0x350+n]=('Cocina','Carisma','Destreza manual','Atletismo','Lógica','Pintura','Guitarra')[n]
   if tab!=1:hide|={0x350+n,0x360+n}
   for cell in range(10):
    if tab!=1 or cell>=7-n:hide.add(0x400+n*10+cell)
   for grade in range(3):
    if tab!=2 or not(n==0 and grade==1):hide.add(0xB00+n*3+grade)
 if view==3:
  hide.add(0x290);selected|={0x210,0x211};hide|={0x282,0x283}
  for n in range(4):
   for star in range(5):
    if star>=n+1:hide.add(0x240+n*10+star)
    hide.add(0x245+n*10+star)
 if view==4:
  hide|={0x390+n for n in range(7)if n!=3};selected|={0x380+n for n in range(4)}
 dynamic={}
 if view==1:
  from build_ts2_layouts import cash_fills,RESOURCES
  cash_fills()
  for n,step in enumerate((35,-65,90,-15,40,75)):
   entry=next(k for k,r in RESOURCES.items()if r.get('sample')==step and r['size'][0]==(16 if n<5 else 20));dynamic[0x310+n]='2f7d0004:00000000:'+entry
 return render('Tracker',hide,label,selected,{0x161},portraits,dynamic)
def main():
 out=BASE/'build/ui_previews_0.14.1';out.mkdir(exist_ok=True);images_to_show=[]
 for name,view,tab in [('Información',0,0),('Caja',1,0),('Empleados',2,0),('Habilidades',2,1),('Insignias',2,2),('Clientes',3,0),('Herramientas',4,0)]:
  im=hud(view,tab);im.save(out/(name+'.png'));images_to_show.append((name,im))
 font=ImageFont.truetype(r'C:\Windows\Fonts\arial.ttf',14);sheet=Image.new('RGB',(1060,35+220*4),(79,91,106));d=ImageDraw.Draw(sheet);d.text((12,8),'Vista estática de los recursos del paquete. No es una captura del juego.',font=font,fill='white')
 for n,(label,im)in enumerate(images_to_show):x=10+(n%2)*530;y=40+(n//2)*220;d.text((x,y),label,font=font,fill='white');sheet.paste(im,(x,y+23),im)
 sheet.save(out/'Paneles.png')
 perks=render('Panel',labels={0x104:'8',0x105:'Puntos de extras disponibles para Molly French'},disabled={0x200+n for n in range(25)if n%5!=0})
 hidden={0x506,0x50B,0x5B0,0x5B1,0x5B2,0x5B3,0x5B4}|{0x680+n for n in range(21)if n!=1}
 labels={0x550:'Molly French',0x551:'Salario solicitado: §25/h',0x554:'Trabajo actual: Sin empleo'}
 for n,name in enumerate(('Molly French','Pablo Martínez','Victoria Andrews','Hank Goddard','Gwen Glover')):labels[0x530+n]=name
 for n in range(7):
  labels[0x560+n]=('Cocina','Carisma','Destreza manual','Atletismo','Lógica','Pintura','Guitarra')[n]
  hidden|={0x600+n*10+cell for cell in range(10)if cell>=7-n}
 hire=render('Hire',hidden,labels,portraits={0x552});price=render('Price',{0x560+n for n in range(7)if n!=3},selected={0x510+n for n in range(4)})
 for name,im in [('Ventajas',perks),('Contratación',hire),('Precios',price)]:im.save(out/(name+'.png'))
 sheet=Image.new('RGB',(1180,835),(79,91,106));d=ImageDraw.Draw(sheet);d.text((12,8),'Vista estática del paquete: gráficos y tipografía originales de TS2. Retratos de ejemplo.',font=font,fill='white');sheet.paste(perks,(10,42),perks);sheet.paste(hire,(570,42),hire);sheet.paste(price,(680,540),price);sheet.save(out/'Dialogos.png');print(str(out))
if __name__=='__main__':main()
