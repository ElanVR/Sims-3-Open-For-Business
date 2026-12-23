"""Independent readback of the ported four-page layout and original pixels."""
from pathlib import Path
import json,hashlib,xml.etree.ElementTree as E
from PIL import Image,ImageDraw,ImageFont
B=Path(__file__).resolve().parents[1];O=Path('D:/TS3_Modding_Build/OFB/pet_buy_ui_0_32_3');A=O/'ui';R=O/'research'
def sha(p):return hashlib.sha256(Path(p).read_bytes()).hexdigest()
def main():
 m=json.loads((A/'manifest.json').read_text(encoding='utf8'));contract=json.loads((A/'contract.json').read_text(encoding='utf8'));assert sha(A/'contract.json')==m['contract_sha256'];root=contract['root'];resources={(r['type'],r['group'],r['instance']):r for r in m['resources']};assert len(resources)==len(m['resources']);baseline=json.loads((B/'.project/current_resource_lock.json').read_text(encoding='utf8'));resolvable=set(resources)|{tuple(r[k]for k in['type','group','instance'])for r in baseline['resources']}
 for r in resources.values():assert sha(A/r['file'])==r['sha256']and(A/r['file']).stat().st_size==r['size']
 layout=E.parse(A/'Elanvr.OpenForBusiness.PetShop.Select.xml');children=layout.find("./object/prop[@name='Children']");by={int(x.find("prop[@name='ControlID']").get('value'),0)-root:x for x in children};assert len(by)==len(children)==175;checks=0
 def check(ok,label):
  nonlocal checks
  assert ok,label;checks+=1
 ids=list(by);check(ids==list(reversed(contract['drawing_order'])),'native front-to-back order matches drawing contract')
 for id,n in by.items():
  check(0<=root+id<=0xffffffff,'uint32 control ID');rect=[float(v)for v in n.find("prop[@name='Area']").get('value').split(',')];check(0<=rect[0]<rect[2]<=774 and 0<=rect[1]<rect[3]<=548,'control inside original root')
  for image in n.findall('.//prop[@type="image"]')+n.findall('.//value[@type="image"]'):
   key=image.get('key','');
   if key:check(tuple(int(v,16)for v in key.split(':'))in resolvable,'private or preserved native image reference resolves')
 check(by[0x50].get('cls')=='SceneMgrWindow','real scene control, no thumbnail replacement');check(by[0x40].get('cls')=='TextEdit','native editable name field');check(by[0x60].get('cls')=='Slider','native breed scrollbar')
 for b in contract['breed']:
  check(by[b['button']].get('cls')=='Button'and by[b['picture']].get('cls')=='Window'and by[b['label']].get('cls')=='Text','breed tile has separate native selection/image/name')
 for n in range(12):check(0x450+n in by and 0x481+n in by,'every zodiac has real button and matching original contour')
 for n in range(15):check(0x400+n in by,'fifteen original personality choices')
 # No source magenta survives as opaque paint in any packaged PNG.
 for r in m['resources']:
  if r['type']!=0x2f7d0004:continue
  im=Image.open(A/r['file']).convert('RGBA');check(not any(rr==255 and gg==0 and bb==255 and aa>0 for rr,gg,bb,aa in im.getdata()),'source chroma key converted to alpha')
 # Verify the untouched frame itself against the exact original bitmap, not a
 # screenshot rescale. Preview contact sheets below illustrate static geometry;
 # no TS3 renderer, 3D model, text shaping or hit testing is executed here.
 frame=next(r for r in m['resources']if r.get('original_image')==0xfeee9101);check(Image.open(A/frame['file']).tobytes()==Image.open(R/'art/499DB772_FEEE9101.png').tobytes(),'outerframe pixels identical to original')
 pages=[];font=ImageFont.truetype('C:/Windows/Fonts/arial.ttf',14);heading=ImageFont.truetype('C:/Windows/Fonts/arialbd.ttf',16)
 for page in range(4):
  out=Image.new('RGBA',(774,548),(60,70,80,255))
  for id in contract['drawing_order']:
   if id in range(0x800,0x804)and id!=0x800+page:continue
   if 0x100<=id<=0x4ff and not(0x100*(page+1)<=id<=0x100*(page+2)-1):continue
   if page!=0 and id in[3,4,0x60]:continue
   if 0x250<=id<=0x278:continue
   if 0x481<=id<=0x48c and id!=0x48b:continue
   n=by[id];rect=[int(float(v))for v in n.find("prop[@name='Area']").get('value').split(',')];key=''
   drawable=n.find("prop[@name='FillDrawable']/object/prop[@name='Image']")
   if drawable is not None:key=drawable.get('key','')
   values=n.findall("prop[@name='ButtonDrawable']/object/prop[@name='Image']/value")
   if values:key=values[2 if id==0x80+page else 1].get('key','')
   if key:
    r=next((r for r in resources.values()if r['type']==0x2f7d0004 and r['instance']==int(key.split(':')[2],16)),None)
    if r:
     im=Image.open(A/r['file']).convert('RGBA');im=im.resize((rect[2]-rect[0],rect[3]-rect[1]),Image.Resampling.LANCZOS);out.alpha_composite(im,(rect[0],rect[1]))
  d=ImageDraw.Draw(out);d.text((280,22),'Comprar una mascota',font=heading,fill=(5,6,113));d.text((65,116),'Introducir nombre',font=font,fill=(5,6,113));titles=['Elegir una raza','Colores y marcas del pelaje','Cambiar cuerpo y cara','Personalidad'];d.text((475 if page==2 else 465,132),titles[page],font=heading,fill=(5,6,113));d.text((78,350),'3D preview: engine renders here',font=font,fill=(5,6,113))
  p=A/('static_page_%d.png'%(page+1));out.save(p);pages.append(p)
 sheet=Image.new('RGB',(774*2,548*2),(70,80,90))
 for n,p in enumerate(pages):sheet.paste(Image.open(p),(n%2*774,n//2*548))
 sheet.save(A/'static_pages_contact.png');report=dict(status='PASS',checks=checks,controls=len(by),resources=len(resources),source_layout=m['source_layout'],native_render_tested=False,limits='Literal XML, PNG pixels, bounds and resource references; static composition only, no native scene/font/hit-testing.',inputs={str(p):sha(p)for p in [A/'manifest.json',A/'contract.json',A/'Elanvr.OpenForBusiness.PetShop.Select.xml',B/'tools/build_pet_buy_ui_0323.py',Path(__file__)]})
 (A/'layout_verification.json').write_text(json.dumps(report,indent=2),encoding='utf8');print('PASS:',checks,'layout/resource/pixel checks;',len(by),'controls;',len(resources),'resources; native rendering not executed.')
if __name__=='__main__':main()
