"""Port original EP3 ABBA6500 business outfit dialog to a private TS3 layout."""
from pathlib import Path
import sys,json,hashlib,os,shutil,xml.etree.ElementTree as E
from PIL import Image,ImageDraw,ImageFont
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B/'tools'),str(B)]
import build_business_layouts as ui
from package_mod import fnv
O=Path('D:/TS3_Modding_Build/OFB/employees_0_25_0');C=B/'ui/employees/uniforms';ui.ROOT=0xd0fba000
resources=[];images={}
def sha(p):return hashlib.sha256(p.read_bytes()).hexdigest()
def art(iid,state=None,vertical=False):
 name=f'{iid:08x}'+(''if state is None else f'_state{state}'+('_v'if vertical else''))+'.png';p=O/'ui/textures'/name
 if name not in images:
  source=B/'local_ts2_ui'/f'499db772_{iid:08x}.png'
  if not source.exists():source=B/'local_ts3_clothing_ui_0_19_1'/source.name
  im=Image.open(source).convert('RGBA')
  if state is not None:
   if vertical:
    h=im.height//4;im=im.crop((0,state*h,im.width,(state+1)*h))
   else:
    w=im.width//4;im=im.crop((state*w,0,(state+1)*w,im.height))
  im.save(p);key=fnv('Elanvr.OFB.Uniform0250.'+name);images[name]=key
  resources.append(dict(type=0x2f7d0004,group=0,instance=key,file=p.relative_to(O).as_posix(),sha256=sha(p),source_tgi=f'856DDBAC:499DB772:{iid:016X}',source_sha256=sha(source),state=state))
 return f'{images[name]:016x}'
def picture(children,id,rect,iid=None,nineslice=False):
 if not nineslice:return ui.picture(children,id,rect,art(iid)if iid else'')
 n=ui.node(children,'Window',id,rect,background=True);d=n.find("prop[@name='FillDrawable']/object")
 for v in d.find("prop[@name='Image']"):v.set('key',ui.imagekey(art(iid)))
 im=Image.open(B/'local_ts2_ui'/f'499db772_{iid:08x}.png')
 for p in d.find("prop[@name='ScaleArea']/struct"):p.set('value',str(10/(im.width if p.get('name')in['Left','Right']else im.height)))
 return n
def button(children,id,rect,iid,select=False):
 n=ui.node(children,'Button',id,rect);d=n.find("prop[@name='ButtonDrawable']/object")
 for v,state in zip(d.find("prop[@name='Image']"),[1,0,3,2,2,0,2,2]):v.set('key',ui.imagekey(art(iid,state)))
 ui.prop(d,'ScaleType','0xef3c000a','uint32',1);ui.prop(n,'ButtonType','0xeec1d003','uint32',2 if select else 1);return n
def main():
 (O/'ui/textures').mkdir(parents=True,exist_ok=True);g,c=ui.layout('Uniform',0,765,615,True);root=g.find('object');root.remove(root.find("prop[@name='FillDrawable']"))
 picture(c,0x700,(25,40,733,563),0xa9b30210,True);picture(c,0x702,(347,95,718,548),0xcca50605,True);picture(c,0x701,(0,0,765,615),0xabba5350)
 picture(c,0x50,(34,49,270,421));ui.node(c,'Text',8,(37,16,711,44),'Planificar uniforme de trabajo')
 for id,rect,iid in [(1,(320,562,360,602),0xac76e005),(2,(400,562,440,602),0xac76e000),(3,(359,282,379,339),0xac76e130),(4,(688,282,708,339),0xac76e125),(0x32,(294,51,354,93),0xabba3105),(0x33,(683,521,713,544),0xac76e155)]:button(c,id,rect,iid)
 for n,(rect,iid)in enumerate([((583,54,643,96),0xabba3145),((637,54,697,96),0xabba3150)]):button(c,0x30+n,rect,iid,True)
 for n,iid in enumerate([0xabba3140,0xabba3110,0xabba3115,0xabba3120,0xabba3125,0xabba3130,0xabba3135]):button(c,0x40+n,(288,190+n*50,348,240+n*50),iid,True)
 for n,(rect,iid)in enumerate([((352,98,382,120),0xca200775),((352,126,382,153),0xca200765),((353,160,383,191),0xca200770)]):button(c,0x20+n,rect,iid,True)
 for n in range(9):
  x=383+(n%3)*100;y=102+(n//3)*138
  button(c,0x100+n,(x,y,x+95,y+132),0xa9b30290,True);picture(c,0x120+n,(x+3,y+3,x+92,y+129))
 for id,rect,iid in [(0x70,(138,446,168,468),0xa9200117),(0x71,(138,480,168,496),0xa9200119),(0x72,(121,458,151,487),0xa9200135),(0x73,(154,457,184,486),0xa9200137)]:button(c,id,rect,iid)
 slider=ui.node(c,'Window',0x60,(381,528,681,540));slider.set('cls','Slider');slider.set('clsid',hex(788577715));ui.prop(slider,'WindowFlags','0xeec1b000','uint32','0x0000200b')
 for name,id,value in [('Value',4005683201,0),('MinValue',4005683202,0),('MaxValue',4005683203,1),('Orientation',4005683204,1)]:ui.prop(slider,name,hex(id),'uint32',value)
 prop=E.SubElement(slider,'prop',name='SliderDrawable',propid=hex(4005670919),type='object');draw=E.SubElement(prop,'object',cls='SliderDrawable',clsid=hex(4009969156));prop=E.SubElement(draw,'prop',name='Images',propid=hex(1866651085),type='image',count='3')
 for iid in [0xcf091020,0xcf091010,None]:E.SubElement(prop,'value',type='image',key=''if iid is None else ui.imagekey(art(iid,1,True)if iid==0xcf091010 else art(iid)))
 ui.node(c,'Text',6,(35,496,267,515),'');ui.node(c,'Text',7,(35,516,267,550),'')
 c.set('count',str(len(c)));E.indent(g);p=O/'ui/Elanvr.OpenForBusiness.Uniform.xml';E.ElementTree(g).write(p,encoding='utf-8',xml_declaration=True)
 resources.append(dict(type=0x025c95b6,group=0,instance=fnv('Elanvr.OpenForBusiness.Uniform'),file=p.relative_to(O).as_posix(),sha256=sha(p),source='EP3 ABBA6500'))
 (O/'manifest.json').write_text(json.dumps(dict(version='0.25.0',resources=resources,layout_size=[765,615],original_layout='EP3 ABBA6500',native_game_executed=False),indent=2),encoding='utf8')
 # Component source and private art remain grouped by this particular UI.
 for p in (O/'ui').rglob('*'):
  if not p.is_file():continue
  relative=p.relative_to(O/'ui');dest=C/('layouts/source'if p.suffix=='.xml'else'textures')/p.name;dest.parent.mkdir(parents=True,exist_ok=True)
  if not dest.exists()or sha(dest)!=sha(p):
   with dest.open('wb')as target:target.write(p.read_bytes())
 # Static rendering of the actual layout/art (no game invocation).
 canvas=Image.new('RGBA',(765,615));font=ImageFont.truetype('C:/Windows/Fonts/arial.ttf',16)
 bykey={r['instance']:O/r['file']for r in resources if r['type']==0x2f7d0004}
 for n in c:
  off=int(n.find("prop[@name='ControlID']").get('value'),0)-ui.ROOT
  if off==0x33:continue
  rect=tuple(int(float(v))for v in n.find("prop[@name='Area']").get('value').split(','));d=n.find("prop[@name='FillDrawable']/object")
  if d is None:d=n.find("prop[@name='ButtonDrawable']/object")
  if d is not None:
   p=d.find("prop[@name='Image']");p=p.find('value')if p is not None and len(p)else p
   if p is not None and p.get('key'):
    im=Image.open(bykey[int(p.get('key').split(':')[-1],16)]).convert('RGBA');borders=d.find("prop[@name='ScaleArea']/struct");scale=d.find("prop[@name='ScaleType']")
    if borders is not None and scale is not None and scale.get('value')=='2':
     left,top,right,bottom=[round(float(borders.find("prop[@name='%s']"%k).get('value'))*(im.width if k in ['Left','Right']else im.height))for k in ['Left','Top','Right','Bottom']]
     sx=[0,left,im.width-right,im.width];sy=[0,top,im.height-bottom,im.height];dx=[rect[0],rect[0]+left,rect[2]-right,rect[2]];dy=[rect[1],rect[1]+top,rect[3]-bottom,rect[3]]
     for row in range(3):
      for col in range(3):canvas.alpha_composite(im.crop((sx[col],sy[row],sx[col+1],sy[row+1])).resize((dx[col+1]-dx[col],dy[row+1]-dy[row])),(dx[col],dy[row]))
    else:canvas.alpha_composite(im.resize((rect[2]-rect[0],rect[3]-rect[1])),rect[:2])
  cap=n.find("prop[@name='Caption']")
  if cap is not None:ImageDraw.Draw(canvas).text((rect[0]+3,rect[1]+2),cap.get('value',''),font=font,fill=(12,30,105))
 canvas.save(O/'uniform_static.png');print('Original uniform UI:',len(resources),'private resources')
if __name__=='__main__':main()
