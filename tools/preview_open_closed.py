"""Small offline textured render from the converted GPU mesh; not TS3 gameplay."""
from pathlib import Path
import json,subprocess,math
import numpy as np
from PIL import Image,ImageDraw,ImageFont
BASE=Path(__file__).resolve().parents[1]

def render(state,angle):
    p=BASE/'local_ts3_open_closed'/f'{state}.modl'
    g=json.loads(subprocess.check_output([str(BASE/'build/object_tools/RestockMeshTool.exe'),'geometry',str(p)],text=True))[0]
    positions=np.array([v['position']for v in g['vertices']]);uv=np.array([v['uv'][0]for v in g['vertices']])
    texture=np.array(Image.open(BASE/'local_ts3_open_closed'/f'{state}.dds').convert('RGB'))
    w,h=400,530;pixels=np.full((h,w,3),235,dtype=np.uint8);depth=np.full((h,w),-np.inf)
    c,s=math.cos(angle),math.sin(angle)
    def project(v):
        return np.column_stack((w/2+470*(v[:,0]*c-(v[:,2]+.45)*s),h/2-470*(v[:,1]-1.55),v[:,0]*s+v[:,2]*c))
    points=project(positions)
    def triangle(p,t=None):
        x0=max(0,int(np.floor(p[:,0].min())));x1=min(w,int(np.ceil(p[:,0].max()))+1)
        y0=max(0,int(np.floor(p[:,1].min())));y1=min(h,int(np.ceil(p[:,1].max()))+1)
        if x0>=x1 or y0>=y1:return
        x,y=np.meshgrid(np.arange(x0,x1)+.5,np.arange(y0,y1)+.5)
        a,b,d=p;den=(b[1]-d[1])*(a[0]-d[0])+(d[0]-b[0])*(a[1]-d[1])
        if abs(den)<1e-8:return
        wa=((b[1]-d[1])*(x-d[0])+(d[0]-b[0])*(y-d[1]))/den
        wb=((d[1]-a[1])*(x-d[0])+(a[0]-d[0])*(y-d[1]))/den;wc=1-wa-wb
        z=wa*a[2]+wb*b[2]+wc*d[2];region=depth[y0:y1,x0:x1];mask=(wa>=-1e-7)&(wb>=-1e-7)&(wc>=-1e-7)&(z>region+1e-6)
        if t is None:color=np.full((*mask.shape,3),213,dtype=np.uint8)
        else:
            tex=wa[...,None]*t[0]+wb[...,None]*t[1]+wc[...,None]*t[2]
            tx=np.floor(np.mod(tex[...,0],1)*texture.shape[1]).astype(int)
            ty=np.floor(np.mod(tex[...,1],1)*texture.shape[0]).astype(int)
            color=texture[ty,tx]
        pixels[y0:y1,x0:x1][mask]=color[mask];region[mask]=z[mask]
    wall=project(np.array([[-.43,1.05,-.5],[.43,1.05,-.5],[.43,2.05,-.5],[-.43,2.05,-.5]]))
    triangle(wall[[0,1,2]]);triangle(wall[[0,2,3]])
    for face in np.array(g['indices']).reshape(-1,3):triangle(points[face],uv[face])
    return Image.fromarray(pixels)

def main():
    image=Image.new('RGB',(1200,620),'white');draw=ImageDraw.Draw(image)
    font=ImageFont.truetype('C:/Windows/Fonts/arial.ttf',18)
    for i,(state,angle,label)in enumerate([('Open',0,'Abierto'),('Closed',0,'Cerrado'),('Closed',math.radians(55),'Anclaje a pared (vista oblicua)')]):
        image.paste(render(state,angle),(400*i,50));draw.text((400*i+20,20),label,font=font,fill='black')
    draw.text((20,588),'Vista previa externa con la malla convertida. No es una captura del juego.',font=font,fill='black')
    out=BASE/'build/open_closed_preview.png';image.save(out);print(out)
if __name__=='__main__':main()
