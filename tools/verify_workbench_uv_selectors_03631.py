"""0.36.31: the flower workbench fridge door renders as an opaque lavender sheet.

User report (screenshot): the glass door of the flower workbench fridge is a flat
pale-blue/lavender panel; the shelves and flower buckets inside are not visible.

Cause: ClothingMeshTool packs short UVs with 1/32767 and writes UVScales=1/32767,
but keeps the retail donor's DiffuseUVSelector/SpecularUVSelector (1/32674). TS3
object shaders unpack through the selector, so every texel moves 0.285% to the
right. The door glass sits at u~3198 px of a 4096 atlas; its glass tile (alpha 56,
TS2 stdMatUntexturedDiffAlpha 0.22) ends at 3204 and the light's opaque pale tile
(207,220,229) follows. Shifted, the door samples the opaque tile.

Native TS3 object MATDs keep selector == UVScales (research/material_audit_0213,
defect 3, already applied to the catalog in 0.21.3/0.21.6). The 0.35 workbench
family was built later with the unfixed converter: 63 models, 126 RCOL resources.

Checks:
  * the converter source now writes selector == UVScales;
  * real door/side-pane UVs on the real atlas: old selector -> opaque texel
    (control), corrected -> the glass texel with TS2 alpha;
  * optional: python verify... <package>  -> no selector mismatch left in it.
"""
from pathlib import Path
import json,sys,subprocess,tempfile
import numpy as np
from PIL import Image
B=Path(__file__).resolve().parents[1];sys.path.insert(0,str(B/'tools'))
A=Path('D:/TS3_Modding_Build/OFB/workbenches_0_35_0/assets')
DONOR_SELECTOR=3.06051843e-05;PACKED=1/32767
TOOL=B/'build/object_tools/UvSelectorRepair03631.exe'
def scan(package):
 import dbpf
 with tempfile.TemporaryDirectory()as d:
  n=0
  for e in dbpf.read_index(package):
   if e[0]in(0x01661233,0x01D10F34):
    (Path(d)/('%08X_%08X_%016X.bin'%e[:3])).write_bytes(dbpf.read_resource(package,e));n+=1
  rows=json.loads(subprocess.run([str(TOOL),'scan',d],capture_output=True,text=True,check=True).stdout)
 return n,rows
def main(argv=()):
 ok=True
 def check(t,v):
  nonlocal ok;print(('PASS 'if v else'FAIL ')+t);ok&=bool(v)
 src=(B/'tools/ClothingMeshTool.cs').read_text(encoding='utf8')
 check('converter writes selector == UVScales','mat.Mtnf.SData[i]=new ElementFloat3(1,null,s.Field,s.Data0!=0?uvScale:0,0,0)'in src and src.index('FieldType.UVScales,uvScale')<src.index('EndsWith("UVSelector")'))
 check('repair tool built',TOOL.exists()and(B/'tools/UvSelectorRepair03631.cs').exists())
 groups=json.loads((A/'FlowerWorkbench.json').read_text(encoding='utf8'))
 glass=next(g for g in groups if g['name']=='craftflowerarranging_glass_2')
 check('TS2 glass is untextured blend with alpha 0.22',glass['properties']['stdMatAlphaBlendMode']=='blend'and glass['properties']['stdMatUntexturedDiffAlpha']=='0.22')
 atlas=np.array(Image.open(A/'FlowerWorkbench.dds').convert('RGBA'));H,W=atlas.shape[:2]
 def texel(u,v):return atlas[min(H-1,int(v*H)),min(W-1,int(u*W))]
 ratio=DONOR_SELECTOR/PACKED;doors=[];panes=[]
 for f in glass['faces']:
  uv=np.array([glass['uv'][i]for i in f]).mean(0);(doors if glass['joints'][f[0]]==[3]else panes).append(uv)
 old=[int(texel(u*ratio,v*ratio)[3])for u,v in doors];new=[int(texel(u,v)[3])for u,v in doors]
 print('door faces',len(doors),'old-selector alpha',sorted(set(old)),'corrected alpha',sorted(set(new)),'old texel',texel(doors[0][0]*ratio,doors[0][1]*ratio).tolist())
 check('control: donor selector puts the door on an opaque texel',all(a==255 for a in old))
 check('corrected selector samples the glass texel (alpha ~0.22)',all(abs(a/255-0.22)<0.02 for a in new))
 pold=[int(texel(u*ratio,v*ratio)[3])for u,v in panes]
 check('side panes stayed in the glass tile either way (they looked right)',all(abs(a/255-0.22)<0.02 for a in pold))
 if argv:
  n,rows=scan(argv[0]);print('models scanned',n,'with selector mismatch',len(rows))
  check('package has no selector mismatch',n>0 and not rows)
 print('PASS'if ok else'FAIL');return 0 if ok else 1
if __name__=='__main__':raise SystemExit(main(sys.argv[1:]))
