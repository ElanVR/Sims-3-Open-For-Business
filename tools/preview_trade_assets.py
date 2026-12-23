"""Software preview of actual packed meshes/materials, not the TS3 renderer."""
import json,subprocess,math
from pathlib import Path
import numpy as np
from PIL import Image,ImageDraw,ImageFont
BASE=Path(__file__).resolve().parents[1]

def render(label,yaw,pitch,folder=None):
    folder=folder or BASE/'local_ts3_trade_objects'
    meshes=json.loads(subprocess.check_output([str(BASE/'build/object_tools/RestockMeshTool.exe'),'geometry',str(folder/(label+'.modl'))],text=True))
    tex=np.array(Image.open(folder/(label+'.dds')).convert('RGBA'))
    cy,sy=math.cos(yaw),math.sin(yaw);cp,sp=math.cos(pitch),math.sin(pitch)
    matrix=np.array([[cy,0,-sy],[sp*sy,cp,sp*cy],[cp*sy,-sp,cp*cy]])
    original=np.array([v['position']for m in meshes for v in m['vertices']]);center=(original.max(0)+original.min(0))/2
    transformed=(original-center)@matrix.T;scale=300/max(np.ptp(transformed[:,:2],axis=0));w=h=360
    pixels=np.full((h,w,3),238,dtype=np.uint8);depth=np.full((h,w),-np.inf)
    for mesh in sorted(meshes,key=lambda m:m['shader']=='PhongAlpha'):
        p=(np.array([v['position']for v in mesh['vertices']])-center)@matrix.T
        p[:,0]=w/2+scale*p[:,0];p[:,1]=h/2-scale*p[:,1]
        uv=np.array([v['uv'][0]for v in mesh['vertices']])
        for face in np.array(mesh['indices']).reshape(-1,3):
            a,b,c=p[face];x0=max(0,int(np.floor(p[face,0].min())));x1=min(w,int(np.ceil(p[face,0].max()))+1)
            y0=max(0,int(np.floor(p[face,1].min())));y1=min(h,int(np.ceil(p[face,1].max()))+1)
            if x0>=x1 or y0>=y1:continue
            den=(b[1]-c[1])*(a[0]-c[0])+(c[0]-b[0])*(a[1]-c[1])
            if abs(den)<1e-8:continue
            x,y=np.meshgrid(np.arange(x0,x1)+.5,np.arange(y0,y1)+.5)
            wa=((b[1]-c[1])*(x-c[0])+(c[0]-b[0])*(y-c[1]))/den
            wb=((c[1]-a[1])*(x-c[0])+(a[0]-c[0])*(y-c[1]))/den;wc=1-wa-wb
            z=wa*a[2]+wb*b[2]+wc*c[2];region=depth[y0:y1,x0:x1]
            mask=(wa>=-1e-7)&(wb>=-1e-7)&(wc>=-1e-7)&(z>region+1e-6)
            if mesh['shader']=='SolidPhong':color=np.full((*mask.shape,3),102,dtype=np.uint8)
            else:
                t=uv[face];at=wa[...,None]*t[0]+wb[...,None]*t[1]+wc[...,None]*t[2]
                tx=np.floor(np.mod(at[...,0],1)*tex.shape[1]).astype(int);ty=np.floor(np.mod(at[...,1],1)*tex.shape[0]).astype(int)
                rgba=tex[ty,tx];color=rgba[...,:3];mask&=rgba[...,3]>0
                if mesh['shader']=='PhongAlpha':
                    alpha=rgba[...,3:4]/255.;color=(color*alpha+pixels[y0:y1,x0:x1]*(1-alpha)).astype(np.uint8)
            pixels[y0:y1,x0:x1][mask]=color[mask];region[mask]=z[mask]
    return Image.fromarray(pixels)

def main():
    panels=[('Register',0,math.radians(-25),'Caja: lado A'),('Register',math.pi,math.radians(-25),'Caja: lado B'),('Clipboard',0,-math.pi/2,'Portapapeles: papel y metal')]
    out=Image.new('RGB',(1080,425),'white');d=ImageDraw.Draw(out);font=ImageFont.truetype('C:/Windows/Fonts/arial.ttf',17)
    for i,(label,yaw,pitch,title)in enumerate(panels):out.paste(render(label,yaw,pitch),(360*i,30));d.text((360*i+12,7),title,font=font,fill='black')
    d.text((12,397),'Mallas y materiales convertidos; vista externa, no es una captura de TS3.',font=font,fill='black')
    path=BASE/'build/trade_assets_preview.png';out.save(path);print(path)

if __name__=='__main__':main()
