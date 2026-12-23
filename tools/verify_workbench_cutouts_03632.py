"""0.36.32: alpha-test cutouts missing on recolorable objects (flower workbench).

User report (screenshot, after 0.36.31): the flower workbench looks better, but
its cutouts are not applied; TS2 shows them cut.

Cause: the parts of a recolorable object share one composited DiffuseMap (TXTC,
uniqueTextureSpace=false). TS3 caches that composite as DXT5 only when every
material bound to it uses alpha. compositorCache.package (0x03D843C2 records):
  CraftJackBox     4 cutout parts                  -> DXT5
  FlowerWorkbench  opaque, cutout, opaque, opaque  -> DXT1 (alpha 255 everywhere)
  14 other port objects, all opaque                -> DXT1
All their source atlases are DXT5, so the source format does not decide it.
Object Phong/PhongAlpha passes read the cutout alpha only from DiffuseMap, so a
DXT1 composite loses every cutout of the set.

Repair (CompositeAlphaRepair03632, and WorkbenchRenderTool0350 bind for new
builds): in a composite set mixing alpha materials with opaque Phong
(AlphaMaskThreshold 0), the opaque ones get threshold 1. Texkill then drops
only alpha 0, which their atlas regions never contain (checked here on every
swatch). Mixed sets: FlowerWorkbench, CraftKiteEvil, CraftRoses, CraftTulips,
CraftWildflowers and the catalog freezer PoleAir (DEA96E002CC394B0).

python verify_workbench_cutouts_03632.py [package] [--cache compositorCache.package]
"""
from pathlib import Path
import json,re,sys,struct,subprocess,tempfile
import numpy as np
from PIL import Image,ImageDraw
B=Path(__file__).resolve().parents[1];sys.path.insert(0,str(B/'tools'))
A=Path('D:/TS3_Modding_Build/OFB/workbenches_0_35_0/assets')
CAT=B/'local_ts3_catalog_repairs'
TOOL=B/'build/object_tools/CompositeAlphaRepair03632.exe'
WORKBENCH=['FlowerWorkbench','CraftKiteEvil','CraftRoses','CraftTulips','CraftWildflowers']
MIXED={0x15A42189156E0D30:'CraftKiteEvil',0x3B379FB11572A117:'CraftRoses',0x7B6DF40FB8675F80:'CraftTulips',0xD9A23FBAB9FD7D31:'FlowerWorkbench',0xDEA96E002CC394B0:'PoleAir',0xFF55DCBFD5AE81CB:'CraftWildflowers'}
def mode(p):
 b=p.get('stdMatAlphaBlendMode','none');return b if b!='none'else'cut'if p.get('stdMatAlphaTestEnabled')=='1'else'none'
def coverage(group,image):
 im=np.array(Image.open(image).convert('RGBA'));H,W=im.shape[:2]
 mask=Image.new('L',(W,H),0);dr=ImageDraw.Draw(mask);uv=group['uv']
 for f in group['faces']:dr.polygon([(uv[k][0]*W,uv[k][1]*H)for k in f],fill=255)
 a=im[:,:,3][np.array(mask)>0];return int(a.size),int((a==0).sum())
def objects():
 for L in WORKBENCH:
  gs=json.loads((A/(L+'.json')).read_text(encoding='utf8'));xml=(A/(L+'.xml')).read_text(encoding='utf8')
  parts=[int(p.rsplit('.',1)[1])for p in re.findall(r'texturePart part="([^"]+)"',xml)]
  files=[A/v['file']for v in json.loads((A/(L+'.presets.json')).read_text(encoding='utf8'))]
  yield L,[gs[i]for i in parts],files
 gs=json.loads((CAT/'PoleAir.materials.json').read_text(encoding='utf8'))
 yield 'PoleAir',gs,sorted(CAT.glob('PoleAir.swatch*.png'))
def scan(package):
 import dbpf
 with tempfile.TemporaryDirectory()as d:
  n=0
  for e in dbpf.read_index(package):
   if e[0]in(0x01661233,0x01D10F34):(Path(d)/('%08X_%08X_%016X.bin'%e[:3])).write_bytes(dbpf.read_resource(package,e));n+=1
  return n,json.loads(subprocess.run([str(TOOL),'scan',d],capture_output=True,text=True,check=True).stdout)
def cache_formats(cache):
 import dbpf
 tex={}
 for f in A.glob('*.presets.json'):
  for v in json.loads(f.read_text(encoding='utf8')):tex[int(v['texture'],16)]=f.name[:-13]
 ce=dbpf.read_index(cache);cb={e[:3]:e for e in ce};seen={}
 for e in ce:
  if e[0]!=0x03D843C2:continue
  b=dbpf.read_resource(cache,e)
  if len(b)>200:continue
  i=b.find(bytes.fromhex('82d8b20000000000'),40)
  if i<0:continue
  src=struct.unpack_from('<Q',b,i+8)[0];key=struct.unpack_from('<IIQ',b,16)
  if src in tex and key in cb:seen.setdefault(tex[src],set()).add(dbpf.read_resource(cache,cb[key])[84:88].decode())
 return seen
def main(argv):
 ok=True
 def check(t,v):
  nonlocal ok;print(('PASS 'if v else'FAIL ')+t);ok&=bool(v)
 cache=None
 if'--cache'in argv:i=argv.index('--cache');cache=argv[i+1];argv=argv[:i]+argv[i+2:]
 check('repair tool built',TOOL.exists()and(B/'tools/CompositeAlphaRepair03632.cs').exists())
 src=(B/'tools/WorkbenchRenderTool0350.cs').read_text(encoding='utf8')
 check('builder bind applies the mixed-set rule','0.36.32'in src and'FieldType.AlphaMaskThreshold,1)'in src)
 for L,groups,files in objects():
  modes=[mode(g['properties'])for g in groups]
  check(f'{L}: composite set mixes opaque and alpha parts {modes}','none'in modes and any(m!='none'for m in modes))
  for g,m in zip(groups,modes):
   rows=[coverage(g,f)for f in files]
   if m=='none':check(f'{L} {g["name"]}: opaque part has no alpha-0 texel in {len(files)} swatches {[z for _,z in rows]}',all(z==0 for _,z in rows))
   elif m=='cut':check(f'{L} {g["name"]}: cutout part really has alpha-0 texels (TS2 cutout) {[z for _,z in rows]}',all(z>0 for _,z in rows))
 if cache:
  seen=cache_formats(cache);print('compositorCache formats',{k:sorted(v)for k,v in sorted(seen.items())})
  check('cache control: all-cutout CraftJackBox composite is DXT5',seen.get('CraftJackBox')=={'DXT5'})
  if'FlowerWorkbench'in seen:print('FlowerWorkbench composite cached as',sorted(seen['FlowerWorkbench']),'(DXT1 = cutouts lost; DXT5 expected after 0.36.32)')
 if argv:
  n,rows=scan(argv[0]);print('models scanned',n,'mixed composite sets',rows)
  check('package has no mixed composite set left',n>0 and not rows)
 print('PASS'if ok else'FAIL');return 0 if ok else 1
if __name__=='__main__':raise SystemExit(main(sys.argv[1:]))
