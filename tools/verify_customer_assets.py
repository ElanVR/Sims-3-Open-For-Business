"""Validate and render the converted TS3 bag buffers, without running either game."""
from pathlib import Path
import hashlib,json,math,struct,subprocess
import numpy as np
from PIL import Image,ImageDraw,ImageFont
B=Path(__file__).resolve().parents[1]
A=B/'local_ts3_customer_bags'

def render(g,tex):
 p=np.array([v['position']for v in g['vertices']]);uv=np.array([v['uv'][0]for v in g['vertices']]);p-=((p.max(0)+p.min(0))/2)
 angle=math.radians(32);c,s=math.cos(angle),math.sin(angle)
 rotated=np.column_stack((p[:,0]*c-p[:,2]*s,p[:,1],p[:,0]*s+p[:,2]*c))
 scale=190/max(np.ptp(rotated[:,:2],axis=0));points=np.column_stack((140+rotated[:,0]*scale,140-rotated[:,1]*scale,rotated[:,2]))
 pixels=np.full((280,280,3),238,dtype=np.uint8);depth=np.full((280,280),-np.inf)
 for ids in np.array(g['indices']).reshape(-1,3):
  face=points[ids];a,b,d=face;den=(b[1]-d[1])*(a[0]-d[0])+(d[0]-b[0])*(a[1]-d[1])
  if abs(den)<1e-7:continue
  x0=max(0,int(face[:,0].min()));x1=min(280,int(np.ceil(face[:,0].max()))+1);y0=max(0,int(face[:,1].min()));y1=min(280,int(np.ceil(face[:,1].max()))+1)
  if x0>=x1 or y0>=y1:continue
  x,y=np.meshgrid(np.arange(x0,x1)+.5,np.arange(y0,y1)+.5)
  wa=((b[1]-d[1])*(x-d[0])+(d[0]-b[0])*(y-d[1]))/den;wb=((d[1]-a[1])*(x-d[0])+(a[0]-d[0])*(y-d[1]))/den;wc=1-wa-wb
  z=wa*a[2]+wb*b[2]+wc*d[2];mask=(wa>=0)&(wb>=0)&(wc>=0)&(z>depth[y0:y1,x0:x1])
  t=wa[...,None]*uv[ids[0]]+wb[...,None]*uv[ids[1]]+wc[...,None]*uv[ids[2]]
  tx=np.floor(np.clip(t[...,0],0,1)*127).astype(int);ty=np.floor(np.clip(t[...,1],0,1)*127).astype(int)
  pixels[y0:y1,x0:x1][mask]=tex[ty,tx][mask];depth[y0:y1,x0:x1][mask]=z[mask]
 return Image.fromarray(pixels)

def main():
 manifest=json.loads((A/'manifest.json').read_text());checks=0;stats=[];seen=set()
 for r in manifest['resources']:
  data=(A/r['file']).read_bytes();assert hashlib.sha256(data).hexdigest()==r['sha256'];checks+=1
  key=r['type'],r['group'],r['instance'];assert key not in seen;seen.add(key);checks+=1
  if r['type']==0x00b2d882:
   assert data[:4]==b'DDS 'and len(data)==8320 and struct.unpack_from('<II',data,12)==(128,128)and data[84:88]==b'DXT1';checks+=1
 for variant in ['Carry','Pile']:
  for grade in ['Cheap','Medium','Expensive']:
   asset=variant+grade
   for ext in ['modl','mlod']:
    groups=json.loads(subprocess.check_output([str(B/'build/object_tools/RestockMeshTool.exe'),'geometry',str(A/(asset+'.'+ext))],text=True))
    for g in groups:
     v=np.array([x['position']for x in g['vertices']]);uv=np.array([x['uv'][0]for x in g['vertices']]);ix=np.array(g['indices'])
     assert np.isfinite(v).all()and np.isfinite(uv).all()and len(ix)>0 and len(ix)%3==0 and ix.min()>=0 and ix.max()<len(v);checks+=1
     assert np.abs(v).max()<2 and np.abs(uv).max()<2;checks+=1
    stats.append(dict(asset=asset,buffer=ext,vertices=sum(len(g['vertices'])for g in groups),triangles=sum(len(g['indices'])//3 for g in groups)))
 # Inspect every private catalog object; do not depend on the first object's flags.
 catalog=[json.loads(line)for line in subprocess.check_output([str(B/'build/object_tools/ObjectCatalogTool.exe'),'inspect',str(A)],text=True).splitlines()]
 for entry in catalog:
  if Path(entry['file']).stem not in [o['variant']+o['grade']for o in manifest['objects']]:continue
  d=entry['data'];assert d['common_name']=='Elanvr.OpenForBusiness.CustomerBag.Name'and d['price']==0 and d['wall']==0 and d['object_type']==0 and not d['status']&1;checks+=1
 image=Image.new('RGB',(840,650),'white');draw=ImageDraw.Draw(image);font=ImageFont.truetype('C:/Windows/Fonts/arial.ttf',16)
 for row,variant in enumerate(['Carry','Pile']):
  for col,grade in enumerate(['Cheap','Medium','Expensive']):
   g=json.loads(subprocess.check_output([str(B/'build/object_tools/RestockMeshTool.exe'),'geometry',str(A/(variant+grade+'.modl'))],text=True))[0];tex=np.array(Image.open(A/(grade+'.dds')).convert('RGB'))
   image.paste(render(g,tex),(col*280,row*310+25));draw.text((col*280+15,row*310+5),variant+' / '+grade,font=font,fill='black')
 draw.text((15,627),'Malla y texturas convertidas. Vista externa; no es una captura de TS3.',font=font,fill='black');image.save(B/'build/customer_bags_preview.png')
 report=dict(assertions=checks,resources=len(manifest['resources']),objects=len(manifest['objects']),meshes=stats,native_carry_pose_tested=False)
 (B/'build/customer_assets_report.json').write_text(json.dumps(report,indent=2));print(json.dumps(report,indent=2))
if __name__=='__main__':main()
