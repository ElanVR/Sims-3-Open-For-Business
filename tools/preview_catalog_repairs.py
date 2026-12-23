"""External sample views from the final fixed mesh and actual preset DDS."""
from pathlib import Path
import sys,json,subprocess,shutil,math
from PIL import Image,ImageDraw,ImageFont
from preview_trade_assets import BASE as B
import numpy as np
from dbpf import read_index,read_resource
from build_catalog_repairs_0_21_1 import OLD
def render(label,yaw,pitch,folder):
 meshes=json.loads(subprocess.check_output([str(B/'build/object_tools/CommercialMeshTool.exe'),'geometry',str(folder/(label+'.modl'))],text=True));tex=np.array(Image.open(folder/(label+'.dds')).convert('RGBA'));cy,sy=math.cos(yaw),math.sin(yaw);cp,sp=math.cos(pitch),math.sin(pitch);matrix=np.array([[cy,0,-sy],[sp*sy,cp,sp*cy],[cp*sy,-sp,cp*cy]]);points=np.array([v['position']for m in meshes for v in m['vertices']]);center=(points.max(0)+points.min(0))/2;transformed=(points-center)@matrix.T;scale=300/max(np.ptp(transformed[:,:2],axis=0));w=h=360;pixels=np.full((h,w,3),238,dtype=np.uint8);depth=np.full((h,w),-np.inf)
 for mesh in sorted(meshes,key=lambda m:m['shader']in ['PhongAlpha','GlassForObjects','Additive']):
  if not mesh['vertices']:continue
  p=(np.array([v['position']for v in mesh['vertices']])-center)@matrix.T;p[:,0]=w/2+scale*p[:,0];p[:,1]=h/2-scale*p[:,1];uv=np.array([v['uv'][0]for v in mesh['vertices']]);params={x['field']:x['data']for x in mesh['parameters']};glass=mesh['shader']=='GlassForObjects'
  for face in np.array(mesh['indices']).reshape(-1,3):
   a,b,c=p[face];x0=max(0,int(np.floor(p[face,0].min())));x1=min(w,int(np.ceil(p[face,0].max()))+1);y0=max(0,int(np.floor(p[face,1].min())));y1=min(h,int(np.ceil(p[face,1].max()))+1)
   if x0>=x1 or y0>=y1:continue
   den=(b[1]-c[1])*(a[0]-c[0])+(c[0]-b[0])*(a[1]-c[1])
   if abs(den)<1e-8:continue
   x,y=np.meshgrid(np.arange(x0,x1)+.5,np.arange(y0,y1)+.5);wa=((b[1]-c[1])*(x-c[0])+(c[0]-b[0])*(y-c[1]))/den;wb=((c[1]-a[1])*(x-c[0])+(a[0]-c[0])*(y-c[1]))/den;wc=1-wa-wb;z=wa*a[2]+wb*b[2]+wc*c[2];region=depth[y0:y1,x0:x1];mask=(wa>=-1e-7)&(wb>=-1e-7)&(wc>=-1e-7)&(z>region+1e-6)
   if glass:
    rgba=np.broadcast_to(np.array(params['Diffuse'])*255,(*mask.shape,4));alpha=rgba[...,3:4]/255
   else:
    t=uv[face];at=wa[...,None]*t[0]+wb[...,None]*t[1]+wc[...,None]*t[2];tx=np.floor(np.mod(at[...,0],1)*tex.shape[1]).astype(int);ty=np.floor(np.mod(at[...,1],1)*tex.shape[0]).astype(int);rgba=tex[ty,tx];alpha=rgba[...,3:4]/255
   mask&=rgba[...,3]>0
   if params.get('UseDiffuseForAlphaTest')==[1]:mask&=rgba[...,3]/255>=params.get('AlphaMaskThreshold',[0])[0]
   color=rgba[...,:3]
   if glass or mesh['shader']=='PhongAlpha':color=color*alpha+pixels[y0:y1,x0:x1]*(1-alpha)
   pixels[y0:y1,x0:x1][mask]=color.astype(np.uint8)[mask];region[mask]=z[mask]
 return Image.fromarray(pixels)
def main():
 O=B/'local_ts3_catalog_repairs';m=json.loads((O/'manifest.json').read_text(encoding='utf8'));old={e[2]:read_resource(OLD,e)for e in read_index(OLD)if e[0]==0x00b2d882};textures={r['instance']:(O/r['file']).read_bytes()for r in m['resources']if r['type']==0x00b2d882};textures={**old,**textures};folder=B/'build/catalog_previews';folder.mkdir(exist_ok=True)
 samples=[('JustShelves',i)for i in range(5)]+[('DecraChill',i)for i in range(4)]+[('GazeEase',i)for i in range(3)];out=Image.new('RGB',(1440,1250),'white');d=ImageDraw.Draw(out);font=ImageFont.truetype('C:/Windows/Fonts/arial.ttf',17)
 for n,(label,i)in enumerate(samples):
  obj=next(o for o in m['objects']if o['label']==label);v=obj['variants'][i];shutil.copyfile(O/(label+'.modl'),folder/(label+'.modl'));(folder/(label+'.dds')).write_bytes(textures[v['texture']]);panel=render(label,math.pi+.4,math.radians(-18),folder);x=n%4*360;y=n//4*400;out.paste(panel,(x,y+30));d.text((x+12,y+6),label+' · '+str(i+1),font=font,fill='black')
 d.text((12,1223),'Vista externa de mallas/DDS; no es una captura ni prueba del motor de TS3.',font=font,fill='black');path=B/'build/catalog_repair_preview.png';out.save(path);print(path)
if __name__=='__main__':main()
