"""Approximate design preview, NOT a screenshot or a test of TS3's renderer."""
from pathlib import Path
from PIL import Image,ImageDraw,ImageFont
import xml.etree.ElementTree as E
BASE=Path(__file__).resolve().parents[1];REF=BASE/'research/reference'
FONT=ImageFont.truetype(r'C:\Windows\Fonts\segoeui.ttf',13);BOLD=ImageFont.truetype(r'C:\Windows\Fonts\segoeuib.ttf',13)
def nine(image,size,border):
    w,h=image.size;W,H=size;bx=int(w*border);by=int(h*border);dx=min(bx,W//3);dy=min(by,H//3);out=Image.new('RGBA',size)
    xx=(0,bx,w-bx,w);yy=(0,by,h-by,h);XX=(0,dx,W-dx,W);YY=(0,dy,H-dy,H)
    for x in range(3):
        for y in range(3):
            piece=image.crop((xx[x],yy[y],xx[x+1],yy[y+1])).resize((XX[x+1]-XX[x],YY[y+1]-YY[y]),Image.Resampling.LANCZOS);out.alpha_composite(piece,(XX[x],YY[y]))
    return out
def render(name,visible,captions):
    root=E.parse(BASE/'assets'/(name+'.xml')).find('./object');area=root.find("prop[@name='Area']").get('value');W,H=map(int,area.split(',')[2:]);out=Image.new('RGBA',(W,H));draw=ImageDraw.Draw(out)
    for obj in root.iter('object'):
        p=obj.find("prop[@name='ControlID']")
        if p is None:continue
        id=int(p.get('value'),0)-0xD0FB1000
        if visible is not None and id not in visible:continue
        coords=list(map(float,obj.find("prop[@name='Area']").get('value').split(',')));x,y,r,b=map(round,coords);size=(r-x,b-y)
        key=next((p.get('key')for p in obj.findall("prop[@name='FillDrawable']//value")if p.get('key')),'')or next((p.get('key')for p in obj.findall("prop[@name='ButtonDrawable']//value")if p.get('key')),'')or next((p.get('key')for p in obj.findall("prop[@name='FillDrawable']//prop[@name='Image']")if p.get('key')),'')
        if key:
            pic=Image.open(REF/(key.rsplit(':',1)[1]+'.png')).convert('RGBA');drawable=obj.find("prop[@name='ButtonDrawable']/object")if obj.get('cls')=='Button'else obj.find("prop[@name='FillDrawable']/object");scale=drawable.find("prop[@name='ScaleType']")if drawable is not None else None;isframe=scale is not None and scale.get('value')=='2'
            pic=nine(pic,size,.333 if obj.get('cls')=='Button'else .16)if isframe else pic.resize(size,Image.Resampling.LANCZOS);out.alpha_composite(pic,(x,y))
        else:
            color=obj.find("prop[@name='FillColor']")
            if color is not None and int(color.get('value'),0)>>24:draw.rectangle((x,y,r,b),fill='#'+color.get('value')[4:])
        caption=captions.get(id)
        if caption is None:
            text=obj.find("prop[@name='Caption']");caption=text.get('value','')if text is not None else''
        if caption:
            bold=obj.get('cls')=='Button';font=BOLD if bold else FONT;lines=caption.splitlines()
            for n,line in enumerate(lines):
                tx=x+(size[0]-draw.textlength(line,font=font))/2 if bold else x;ty=y+(size[1]-len(lines)*17)/2+n*17 if bold else y+n*17;draw.text((tx,ty),line,fill='#0b246e',font=font)
    return out
def main():
    tracker=render('Elanvr.OpenForBusiness.Tracker',None,{1:'La tienda de Elena',4:'3',5:'Abierto',6:'12'})
    ids={0x100,0x101,0x102,0x103,0x1A0,0x1A1,0x1F0}|set(range(0x190,0x195))|set(range(0x200,0x219))|set(range(0x240,0x259))|set(range(0x280,0x299))
    perks=render('Elanvr.OpenForBusiness.Panel',ids,{0x101:'Elegir una ventaja del negocio',0x103:'La tienda de Elena · 3 puntos disponibles',0x1A0:'Proveedor I\nReposición al 12% de descuento.',0x1A1:'Adquirir · 1 punto'})
    out=Image.new('RGB',(1032,588),'#eceff2');out.paste(tracker,(770,30),tracker);out.paste(perks,(18,30),perks);d=ImageDraw.Draw(out);d.text((18,560),'Vista de diseño aproximada · no es una captura del juego',fill='#273d53',font=FONT)
    destination=BASE/'build/preview_ventajas.png';out.save(destination);print(destination)
    hire=render('Elanvr.OpenForBusiness.Hire',None,{0x509:'Personal: 2 / 8 · Seleccionados: 1',0x50A:'1 / 14',0x550:'Agnes Crumplebottom',0x551:'Salario solicitado: §24/h\nOcupación: Pintora',0x50B:'Confirma para contratar.\nCancelar no modifica el personal.',0x501:'Contratar (1)',**{0x530+n:name for n,name in enumerate(('Agnes Crumplebottom','Christopher Steel','Emma Hatch','Gunther Goth','Holly Alto'))},**{0x540+n:'Solicita §24/h'for n in range(5)},**{0x560+n:label for n,label in enumerate(('Cocina 3/10','Carisma 0/10','Destreza manual 4/10','Atletismo 2/10','Lógica 1/10','Pintura 6/10','Guitarra 0/10'))},**{0x580+n:label for n,label in enumerate(('Ventas: Bronce','Caja: —','Reposición: Plata','Cosmetología: —','Flores: —','Juguetes: —','Robótica: —'))}})
    hire.save(BASE/'build/preview_contratacion.png')
    price=render('Elanvr.OpenForBusiness.Price',set(range(0x500,0x552))|{0x560},{0x550:'Normal',0x551:'Ejemplo de un producto de catálogo de §100\nProveedor: §90  ·  Venta: §104\nMargen bruto: §14\nNo incluye salarios ni otros gastos.'});price.save(BASE/'build/preview_precios.png')
    ids={0x100,0x101,0x102,0x103,0x150,0x151}|set(range(0x110,0x116))|set(range(0x130,0x136))|set(range(0x140,0x146))|{0x180,0x181,0x182}
    compact=render('Elanvr.OpenForBusiness.Compact',ids,{0x101:'Fidelidad del cliente',0x103:'La tienda de Elena · Abierto',0x150:'Agnes Crumplebottom',0x151:'★★★☆☆\nFidelidad: 450 puntos\nVisitas: 4\nCompras: 3',**{0x130+n:name for n,name in enumerate(('Agnes Crumplebottom','Christopher Steel','Emma Hatch','Gunther Goth','Holly Alto','Mortimer Goth'))},**{0x140+n:'★★★☆☆ · Historial'for n in range(6)}})
    out=Image.new('RGB',(870,400),'#eceff2');out.paste(compact,(5,25),compact);out.paste(tracker,(652,25),tracker);ImageDraw.Draw(out).text((12,379),'Vista de diseño aproximada · retratos y posiciones se validan dentro de TS3',fill='#273d53',font=FONT);out.save(BASE/'build/preview_panel_lateral.png')
if __name__=='__main__':main()
