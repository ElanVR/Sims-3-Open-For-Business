"""Authored TS3 layouts referencing installed native artwork (no artwork copied)."""
from pathlib import Path
import xml.etree.ElementTree as E
import math

BASE=Path(__file__).resolve().parents[1]
ROOT=0xD0FB1000
ICONS={'clients':'a070a34dbd27e67b','staff':'e394e789c393e638','cash':'b835aa2eeba8f695','info':'f007d2a0a7f6391b','stock':'c73070b35d3a9100','perks':'5845372536d892c2','connections':'1b5963166d432b30','perception':'0642af9e9e357e63','motivation':'c566708b0aed5fd5','wholesale':'c73070b35d3a9100'}
def prop(o,n,p,t,v):
    existing=o.find("prop[@name='%s']"%n)
    if existing is not None:existing.set('value',str(v));return existing
    return E.SubElement(o,'prop',name=n,propid=p,type=t,value=str(v))
def imagekey(i):return '2f7d0004:00000000:'+i
def skin(o,button=False):
    p=E.SubElement(o,'prop',name='ButtonDrawable'if button else'FillDrawable',propid='0xeec1b007',type='object');d=E.SubElement(p,'object',cls='StdDrawable',clsid='0xb03c196f')
    p=E.SubElement(d,'prop',name='Image',propid='0x0f3ac75e',type='image',count='8')
    states=['efcc8e0b112d4903','7e688206cd0d5395','efcc8e0b112d4903','3bae25dd0a39175a']if button else['5f93a2afd66708fd']
    for n in range(8):E.SubElement(p,'value',type='image',key=imagekey(states[n])if n<len(states)else'')
    prop(d,'ScaleType','0xef3c000a','uint32',2)
    prop(d,'ScaleFactor','0xef3c000b','pointf','1,1')
    p=E.SubElement(d,'prop',name='ScaleArea',propid='0xef3c000c',type='struct');s=E.SubElement(p,'struct',cls='Borders',clsid='Borders')
    for n,k in enumerate(('Left','Top','Right','Bottom'),1):prop(s,k,str(n),'float',.16 if not button else .33333334)
def node(parent,kind,id,area,caption='',background=False):
    o=E.SubElement(parent,'object',cls=kind,clsid={'Window':'0x4ec1b8d8','Dialog':'0x0f0b8b73','Text':'0x6f15f51b','Button':'0xeeefe2c3'}[kind])
    prop(o,'WindowFlags','0xeec1b000','uint32','0x0000200b'if kind=='Button'else'0x00002003')
    prop(o,'ControlID','0xeec1b001','uint32',hex(ROOT+id));prop(o,'Area','0xeec1b005','rectf',','.join(map(str,area)))
    prop(o,'FillColor','0xeec1b006','uint32','0x00000000');prop(o,'ShadeColor','0xeec1b004','uint32','0xffffffff');prop(o,'TextFont','0xeec1b00e','uint32','0x062eae08'if kind=='Button'or id in(1,4,0x101,0x150)else'0x062eae06');prop(o,'SoundGroup','0xeec1b010','uint32',4 if kind=='Button'else 1)
    if kind in('Text','Button'):prop(o,'Caption','0xeec1b00a','string',caption)
    if kind=='Button':
        skin(o,True);prop(o,'ButtonType','0xeec1d003','uint32',1);prop(o,'CaptionHAlign','0xeec1d00c','uint32',1);prop(o,'CaptionVAlign','0xeec1d00d','uint32',1);prop(o,'CaptionOverflow','0xeec1d00f','uint32',3)
        p=E.SubElement(o,'prop',name='CaptionColors',propid='0xeec1d00b',type='uint32',count='8')
        for _ in range(8):E.SubElement(p,'value').text='0xff0b246e'
    if kind=='Text':
        prop(o,'TextColor','0x6f43fccd','uint32','0xff0b246e');prop(o,'WordWrap','0x6f43fcd1','uint32',5);prop(o,'Overflow','0x6f43fcd2','uint32',3)
    if background:skin(o)
    return o
def picture(parent,id,area,key=''):
    o=node(parent,'Window',id,area);p=E.SubElement(o,'prop',name='FillDrawable',propid='0xeec1b007',type='object');d=E.SubElement(p,'object',cls='ImageDrawable',clsid='0xcf3c4eae');prop(d,'Image','0x4f3c4a26','image','')
    d.find('prop').set('key',imagekey(key)if key else'');prop(d,'AlignmentHorizontal','0x4f3c4a29','uint32',3);prop(d,'AlignmentVertical','0x4f3c4a28','uint32',3);prop(d,'ImageDrawableFlags','0x4f3c4a27','uint32',0);return o
def layout(name,id,w,h,dialog=False):
    graph=E.Element('graph',{'class':'Layout','type':'Layout'});r=node(graph,'Dialog'if dialog else'Window',id,(0,0,w,h),background=True);r.set('id','0x00000001');children=E.SubElement(r,'prop',name='Children',propid='0xeec1b00b',type='object',count='0');return graph,children
def save(name,g,c):
    c.set('count',str(len(c)));E.indent(g);out=BASE/'assets';out.mkdir(exist_ok=True);E.ElementTree(g).write(out/(name+'.xml'),encoding='utf-8',xml_declaration=True)
def main():
    g,c=layout('Elanvr.OpenForBusiness.Tracker',0,210,205)
    root=g.find('./object');root.remove(root.find("prop[@name='FillDrawable']"))
    picture(c,7,(13,4,184,175),'b3375e352a7caee8');node(c,'Window',8,(3,173,207,204),background=True)
    node(c,'Text',1,(16,180,193,202),'Mi negocio');node(c,'Button',2,(181,5,206,30),'−')
    picture(c,3,(150,24,170,44),ICONS['perks']);node(c,'Text',4,(169,24,189,46),'0');status=node(c,'Text',5,(64,38,145,56),'Cerrado');prop(status,'TextColor','0x6f43fccd','uint32','0xffedf8ff')
    positions=((30,56),(27,102),(75,133),(125,102),(128,57),(78,80))
    for n,(label,key)in enumerate((('Clientes','clients'),('Empleados','staff'),('Cuentas','cash'),('Información','info'),('Mercancía','stock'),('Ventajas','perks'))):
        x,y=positions[n];b=node(c,'Button',10+n,(x,y,x+35,y+35));circle(b);picture(c,20+n,(x+6,y+6,x+29,y+29),ICONS[key])
    picture(c,9,(69,17,85,33),ICONS['perks']);node(c,'Text',6,(89,16,149,35),'0');save('Elanvr.OpenForBusiness.Tracker',g,c)
    g,c=layout('Elanvr.OpenForBusiness.Panel',0x100,720,524)
    node(c,'Text',0x101,(28,18,650,45),'Información del negocio');node(c,'Button',0x102,(664,16,694,46),'×')
    node(c,'Text',0x103,(28,49,690,80),'Mi negocio')
    # Six compact portrait cards, used for customers or staff.
    for n in range(6):
        y=86+n*57;node(c,'Button',0x110+n,(28,y,390,y+51));picture(c,0x120+n,(37,y+4,81,y+48));node(c,'Text',0x130+n,(91,y+4,376,y+24));node(c,'Text',0x140+n,(91,y+25,376,y+46))
    node(c,'Text',0x150,(409,89,595,126));node(c,'Text',0x151,(409,136,690,352));picture(c,0x152,(605,84,675,154))
    for n in range(8):node(c,'Button',0x160+n,(408+(n%2)*144,365+(n//2)*30,546+(n%2)*144,392+(n//2)*30))
    node(c,'Button',0x180,(28,451,61,482),'‹');node(c,'Text',0x181,(72,455,311,482),'1 / 1');node(c,'Button',0x182,(323,451,356,482),'›')
    # Five original branches, lowest tier at the bottom like the TS2 screen.
    columns=('Conexiones','Percepción','Dinero','Proveedores','Motivación')
    icons=('connections','perception','cash','wholesale','motivation')
    for col,label in enumerate(columns):
        x=31+col*134;node(c,'Text',0x190+col,(x,84,x+126,108),label)
        for level in range(5):
            y=115+(4-level)*53;offset=col*5+level
            if level<4:
                connector=node(c,'Window',0x390+col*4+level,(x+61,y-6,x+64,y));prop(connector,'FillColor','0xeec1b006','uint32','0xff819cb3')
            node(c,'Button',0x200+offset,(x+39,y,x+86,y+47));picture(c,0x240+offset,(x+47,y+8,x+77,y+38),ICONS[icons[col]]);node(c,'Text',0x280+offset,(x+82,y+14,x+104,y+38),str(level+1))
            picture(c,0x2C0+offset,(x+72,y+31,x+86,y+45),'8d17d32c4cb32b38')
    node(c,'Text',0x1A0,(31,390,678,445));node(c,'Button',0x1A1,(431,450,682,485),'Adquirir ventaja')
    # Seven-day cash graph, positive and negative bars have distinct colours.
    for n in range(7):
        x=47+n*46;bar=node(c,'Window',0x300+n,(x,282,x+29,346));prop(bar,'FillColor','0xeec1b006','uint32','0xff5eac59')
        node(c,'Text',0x310+n,(x-8,386,x+39,418))
    node(c,'Text',0x320,(35,90,390,130));node(c,'Text',0x321,(35,146,390,195));node(c,'Text',0x322,(35,212,390,246));node(c,'Text',0x323,(35,408,390,443));node(c,'Text',0x1F0,(28,492,688,513),'Abren Negocios · Control del negocio')
    save('Elanvr.OpenForBusiness.Panel',g,c)
    compact()
    dialogs()
    g,c=layout('Elanvr.OpenForBusiness.EmployeeMarker',0x800,14,14);root=g.find('./object');root.remove(root.find("prop[@name='FillDrawable']"));picture(c,0x801,(0,0,14,14),'d04d5c83bfa3cd2a');save('Elanvr.OpenForBusiness.EmployeeMarker',g,c)

def circle(button):
    p=button.find("prop[@name='ButtonDrawable']/object/prop[@name='Image']")
    keys=['0eb844e2062dbc32','1ee2ff51198626b5','1ee30b5119863b54','1ee30651198632dd']
    for n,value in enumerate(p):value.set('key',imagekey(keys[n%4]))
    prop(button.find("prop[@name='ButtonDrawable']/object"),'ScaleType','0xef3c000a','uint32',1)

def compact():
    g,c=layout('Elanvr.OpenForBusiness.Compact',0x100,640,350)
    node(c,'Text',0x101,(22,13,583,36),'Información del negocio');node(c,'Button',0x102,(594,12,619,37),'×');node(c,'Text',0x103,(22,37,615,57))
    for n in range(6):
        y=64+n*36;node(c,'Button',0x110+n,(22,y,255,y+33));picture(c,0x120+n,(27,y+3,53,y+29));node(c,'Text',0x130+n,(60,y+1,248,y+16));node(c,'Text',0x140+n,(60,y+16,248,y+32))
        for star in range(5):picture(c,0x3E0+n*5+star,(61+star*17,y+17,76+star*17,y+32),ICONS['perks'])
    node(c,'Text',0x150,(270,66,572,88));node(c,'Text',0x151,(270,94,613,241));picture(c,0x152,(579,61,622,104))
    for n,label in enumerate(('Información','Habilidades','Insignias')):node(c,'Button',0x170+n,(270+n*116,112,381+n*116,137),label)
    for n in range(8):node(c,'Button',0x160+n,(270+(n%2)*175,246+(n//2)*23,440+(n%2)*175,267+(n//2)*23))
    node(c,'Button',0x180,(22,287,53,312),'‹');node(c,'Text',0x181,(65,290,209,313),'1 / 1');node(c,'Button',0x182,(218,287,249,312),'›')
    for n in range(7):
        x=270+(n%2)*176;y=151+(n//2)*22
        node(c,'Text',0x350+n,(x,y,x+170,y+15));bg=node(c,'Window',0x360+n,(x,y+16,x+138,y+21));prop(bg,'FillColor','0xeec1b006','uint32','0xffb7cbdc');bar=node(c,'Window',0x340+n,(x,y+16,x+138,y+21));prop(bar,'FillColor','0xeec1b006','uint32','0xff65b3d1')
        picture(c,0x3B0+n,(x,y-1,x+18,y+17),ICONS['perks'])
        x=35+n*31;bar=node(c,'Window',0x300+n,(x,176,x+20,232));prop(bar,'FillColor','0xeec1b006','uint32','0xff5eac59');node(c,'Text',0x310+n,(x-5,235,x+29,269))
    for n,area in enumerate(((28,68,255,97),(28,106,255,164),(28,282,255,310),(28,317,610,339))):node(c,'Text',0x320+n,area)
    for n in range(7):
        y=101+n*29;node(c,'Button',0x370+n,(26,y,211,y+26));node(c,'Text',0x380+n,(217,y+5,255,y+24))
    save('Elanvr.OpenForBusiness.Compact',g,c)

def dialogs():
    g,c=layout('Elanvr.OpenForBusiness.Hire',0x500,700,500,True)
    node(c,'Text',0x508,(26,18,660,44),'Contratar empleados');node(c,'Text',0x509,(26,46,658,66))
    for n in range(5):
        y=80+n*61;node(c,'Button',0x510+n,(26,y,308,y+55));picture(c,0x520+n,(32,y+4,78,y+50));node(c,'Text',0x530+n,(87,y+6,279,y+25));node(c,'Text',0x540+n,(87,y+29,299,y+49));picture(c,0x5B0+n,(284,y+7,301,y+24),'8d17d32c4cb32b38')
    node(c,'Button',0x503,(26,390,57,416),'‹');node(c,'Button',0x504,(277,390,308,416),'›');node(c,'Text',0x50A,(83,396,263,418))
    node(c,'Text',0x550,(329,80,582,103));node(c,'Text',0x551,(329,108,590,152));picture(c,0x552,(609,75,674,140))
    for n in range(7):
        x=329+(n%2)*173;y=162+(n//2)*36;node(c,'Text',0x560+n,(x,y,x+163,y+18));bg=node(c,'Window',0x590+n,(x,y+20,x+110,y+28));prop(bg,'FillColor','0xeec1b006','uint32','0xffb7cbdc');bar=node(c,'Window',0x570+n,(x,y+20,x+110,y+28));prop(bar,'FillColor','0xeec1b006','uint32','0xff65b3d1');node(c,'Text',0x580+n,(x+21,319+(n//2)*21,x+170,339+(n//2)*21));picture(c,0x5A0+n,(x,319+(n//2)*21,x+18,337+(n//2)*21),ICONS['perks'])
    node(c,'Button',0x505,(329,413,674,439),'Seleccionar empleado');node(c,'Text',0x50B,(26,425,309,473));node(c,'Button',0x502,(329,445,496,473),'Cancelar');node(c,'Button',0x501,(505,445,674,473),'Contratar')
    save('Elanvr.OpenForBusiness.Hire',g,c)
    g,c=layout('Elanvr.OpenForBusiness.Price',0x500,460,360,True)
    node(c,'Text',0x508,(26,14,434,39),'Ajustar el precio a todo')
    for n in range(7):
        angle=math.pi-n*math.pi/6;x=230+144*math.cos(angle);y=179-112*math.sin(angle);button=node(c,'Button',0x510+n,(round(x-21),round(y-21),round(x+21),round(y+21)),str(n+1));circle(button)
    for n,key in enumerate(('6f39007daa52e006','ddc04b8467f78ce3','dff4ea40d106badd')):picture(c,0x560+n,(199,137,261,199),key)
    node(c,'Text',0x550,(26,202,434,224));node(c,'Text',0x551,(26,226,434,300));node(c,'Button',0x502,(26,306,221,332),'Cancelar');node(c,'Button',0x501,(239,306,434,332),'Aceptar')
    save('Elanvr.OpenForBusiness.Price',g,c)
if __name__=='__main__':main()
