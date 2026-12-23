"""Read back all three layouts and original artwork; no TS3 rendering."""
from pathlib import Path
import sys,json,hashlib,io,xml.etree.ElementTree as E
from PIL import Image,ImageChops
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B),str(B/'tools')]
from ts2_reader import Package
from dbpf import read_index
from package_mod import fnv
O=B/'local_ts3_clothing_ui_0_19_1';manifest=json.loads((O/'manifest.json').read_text(encoding='utf8'));sources=json.loads((O/'sources.json').read_text(encoding='utf8'));packages={};originals={};checks=0
def check(ok,why):
 global checks
 if not ok:raise AssertionError(why)
 checks+=1
def digest(raw):return hashlib.sha256(raw).hexdigest()
for source in sources:
 path=source['source']
 if path not in packages:packages[path]=Package(Path(path))
 p=packages[path];entry=next(e for e in p.entries if list(e[:3])==source['source_tgi']);raw=p.read(entry);check(digest(raw)==source['source_sha256'],'Owned TS2 source checksum')
 im=Image.open(io.BytesIO(raw)).convert('RGBA');im.putdata([(r,g,b,0 if (r,g,b)==(255,0,255)else a)for r,g,b,a in im.getdata()]);originals[source['source_tgi'][2]]=im
 check(im.size==Image.open(O/source['file']).size and ImageChops.difference(im,Image.open(O/source['file']).convert('RGBA')).getbbox()is None,'Extracted original preserves pixels and color-key transparency')
old=Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.19.0/Elanvr_OpenForBusiness_TS3.package');prior={e[:3]for e in read_index(old)};keys=set()
for resource in manifest['resources']:
 key=(resource['type'],resource['group'],resource['instance']);check(key not in prior and key not in keys,'Private image key cannot replace approved assets');keys.add(key);raw=(O/resource['file']).read_bytes();check(digest(raw)==resource['sha256'],'Private image checksum')
 meta=manifest['images'][resource['file']];im=originals[meta['iid']];state=meta['state']
 if state is not None:
  if resource['file'].endswith('v.png'):height=im.height//4;im=im.crop((0,height*state,im.width,height*(state+1)))
  else:width=im.width//4;im=im.crop((width*state,0,width*(state+1),im.height))
 packed=Image.open(io.BytesIO(raw)).convert('RGBA');check(im.size==packed.size and im.tobytes()==packed.tobytes(),'Ported frame/state is an exact original crop')
 check(not any(r==255 and g==0 and b==255 and a for r,g,b,a in packed.getdata()),'No opaque color-key magenta')
expected={'ClothingTry':((408,414),'8C159255',(54,331,354,343),(143,361,183,401),(223,361,263,401)), 'ClothingBuy':((603,495),'8C159251',(241,410,541,422),(238,444,278,484),(318,444,358,484)), 'ClothingStyle':((554,570),'8C159250',(259,472,484,484),(215,517,255,557),(295,517,335,557))}
for layout in manifest['layouts']:
 name=layout['name'].split('.')[-1];size,original,scroll,ok,cancel=expected[name];check(tuple(layout['size'])==size and layout['source']=='EP3 '+original,'Distinct dialog matches original layout identity and extent')
 key=(0x025c95b6,0,fnv(layout['name']));check(key not in keys and key not in prior,'New layout is private');keys.add(key);root=E.parse(B/layout['file']).getroot().find('object');children=root.find("prop[@name='Children']");controls={int(n.find("prop[@name='ControlID']").attrib['value'],16)-0xd0fb9000:n for n in children}
 check(len(controls)==len(children)==int(children.attrib['count']),'Unique control IDs and child count')
 for off,node in controls.items():
  rect=tuple(float(v)for v in node.find("prop[@name='Area']").attrib['value'].split(','));check(0<=rect[0]<rect[2]<=size[0]and 0<=rect[1]<rect[3]<=size[1],'All controls stay in original frame')
  for prop in node.findall(".//prop[@type='image']"):
   for value in [prop]+list(prop):
    if value.attrib.get('key'):check(tuple(int(v,16)for v in value.attrib['key'].split(':'))in keys,'Every drawable resolves a private ported image')
  for borders in node.findall(".//prop[@name='ScaleArea']/struct"):
   check(all(0<=float(p.attrib['value'])<.5 for p in borders),'Nine-slice margins cannot cross')
 for off,rect in [(0x60,scroll),(1,ok),(2,cancel)]:check(tuple(float(v)for v in controls[off].find("prop[@name='Area']").attrib['value'].split(','))==rect,'Scrollbar and confirm/cancel retain exact TS2 geometry')
 required=[1,2,3,4,8,0x20,0x21,0x22,0x60,0x700,0x701]+list(range(0x100,0x108))+list(range(0x120,0x128))+list(range(0x140,0x148))+list(range(0x200,0x208))
 if name!='ClothingTry':required+=[0x50]
 if name=='ClothingBuy':required+=[6,7,0x30,0x31,0x32,0x33]+list(range(0x40,0x47))+list(range(0x80,0x85))
 check(all(off in controls for off in required),'All controls consumed by production runtime exist')
 slider=controls[0x60];check(slider.attrib['cls']=='Slider'and int(slider.attrib['clsid'],16)==788577715,'Real native Slider class')
 check(slider.find("prop[@name='SliderDrawable']/object/prop[@name='Images']").attrib['count']=='3','Native Slider image component contract')
report=dict(status='PASS',checks=checks,dialogs=len(expected),private_images=len(manifest['resources']),native_game_executed=False)
(B/'build/clothing_ui_0_19_1_assets_tests.json').write_text(json.dumps(report,indent=2),encoding='utf8');print(json.dumps(report))
