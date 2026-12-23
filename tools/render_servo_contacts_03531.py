"""Skin the actual native human torso and shipped Servo meshes for contact review."""
from pathlib import Path
import sys,json,math,functools
ROOT=Path(__file__).resolve().parents[1];sys.path[:0]=[str(ROOT/'tools'),str(ROOT)]
import numpy as np
from PIL import Image,ImageDraw,ImageFont
from animation_retarget import target_skeleton,rotate,inverse
from verify_workbench_servo_cas_0350 import skcon
from native_animation_slots import matrix_quaternion
from clip_verify import read_clip
from s3py.helpers import FNV32
S=Path('D:/TS3_Modding_Build/OFB/animation_cycles_0_35_31');P=S/'mesh_probe'
def pose(clip,f):
 sk=target_skeleton();p=sk.bind()
 for n in sk.names:
  h=FNV32.hash(n);a,b=p[n]
  for kind in [1,2]:
   keys=clip['curves'].get((h,kind))
   if not keys:continue
   v=min(keys,key=lambda x:abs(x[0]-min(f,clip['frames']-1)))[1]
   if kind==1:a=np.array(v)
   else:b=np.array(v)
  p[n]=(a,b)
 return sk.world(p)
@functools.lru_cache(None)
def nativebind():
 result={}
 for n,m in skcon(Path('D:/TS3_Modding_Build/OFB/servo_skinning_0_35_6/research/Human.skcon').read_bytes()).items():
  u,_,v=np.linalg.svd(m[:3]);q=matrix_quaternion(u@v);result[n]=(-rotate(q,m[3]),q)
 return result
def skin(mesh,world,position):
 bind=nativebind();names={FNV32.hash(n):n for n in bind};vertices=np.array([v['position']for v in mesh['vertices']]);out=np.zeros_like(vertices)
 for i,h in enumerate(mesh['bones']):
  n=names[h];bp,bq=bind[n];wp,wq=world.get(n,bind[n]);ids=np.array([v['joints']for v in mesh['vertices']]);weights=np.array([v['weights']for v in mesh['vertices']]);ws=np.sum(np.where(ids==i,weights,0),axis=1);active=np.flatnonzero(ws>0)
  for j in active:out[j]+=ws[j]*(wp+rotate(wq,rotate(inverse(bq),vertices[j]-bp)))
 return out+position

def scene(x,y,name,distance=1.,save=True):
 meshes=[]
 for label,world,pos,col in [('HumanTop',x,np.array([0.,0.,-distance]),np.array([175,125,95])),('MaleBody',y,np.zeros(3),np.array([155,165,195])),('MaleHead',y,np.zeros(3),np.array([120,130,160]))]:
  m=json.loads((P/(label+'.json')).read_text());meshes.append((skin(m,world,pos),np.array(m['faces']),col))
 im=Image.new('RGB',(1400,760),'#eef1f5');draw=ImageDraw.Draw(im);font=ImageFont.truetype('C:/Windows/Fonts/segoeui.ttf',17)
 for view,origin in [(0,(350,670)),(1,(1030,670))]:
  def project(v):return(origin[0]+(v[0] if view==0 else v[2]) *330,origin[1]-v[1]*330)
  faces=[]
  for verts,fs,col in meshes:
   for face in fs:
    a=verts[face];normal=np.cross(a[1]-a[0],a[2]-a[0]);normal/=max(np.linalg.norm(normal),1e-8);light=.4+.6*abs(float(normal@np.array([.3,.7,-.6])));faces.append((float(a[:,2 if view==0 else 0].mean()),a,tuple(np.clip(col*light,0,255).astype(int))))
  for _,a,col in sorted(faces,key=lambda x:x[0]):draw.polygon([project(v)for v in a],fill=col)
  draw.text((origin[0]-200,50),'Frente'if view==0 else'Perfil',font=font,fill='#222222')
 draw.text((25,15),name+' â€” mallas reales deformadas por los clips, fuera del motor de TS3',font=font,fill='#222222');draw.text((25,720),'Reparador: torso nativo de TS3 con manos. Servo: cuerpo y cabeza del paquete instalado. Sin huesos dibujados.',font=font,fill='#222222')
 out=S/(name+'.png');
 if save:im.save(out);print(out)
 return im
def main():
 old=Path('D:/TS3_Modding_Build/OFB/workbenches_0_35_0/secondary_motion_0352');m=json.loads((old/'manifest.json').read_text())['resources'];a=next(r for r in m if r.get('kind')=='ServoRepair'and r.get('phase')=='Loop'and r.get('role')=='x');b=next(r for r in m if r.get('kind')=='ServoRepair'and r.get('phase')=='Loop'and r.get('role')=='y')
 x=read_clip((Path('D:/TS3_Modding_Build/OFB/servo_repair_0_35_30/assets')/a['file']).read_bytes());y=read_clip((old/b['file']).read_bytes());scene(pose(x,100),pose(y,100),'Contacto_03530');x=read_clip((S/'assets'/a['file']).read_bytes());scene(pose(x,100),pose(y,100),'Contacto_03531',.7)
def animate():
 import importlib
 old=Path('D:/TS3_Modding_Build/OFB/workbenches_0_35_0/secondary_motion_0352');rows=json.loads((old/'manifest.json').read_text())['resources'];a=next(r for r in rows if r.get('kind')=='ServoRepair'and r.get('phase')=='Loop'and r.get('role')=='x');b=next(r for r in rows if r.get('kind')=='ServoRepair'and r.get('phase')=='Loop'and r.get('role')=='y')
 x=read_clip((S/'assets'/a['file']).read_bytes());y=read_clip((old/b['file']).read_bytes());frames=[]
 for f in range(0,max(x['frames'],y['frames']),2):
  im=scene(pose(x,f),pose(y,f),'Contacto animado 0.35.31',.7,False);frames.append(im.resize((980,532)))
 frames[0].save(S/'Contacto_animado_03531.gif',save_all=True,append_images=frames[1:],duration=67,loop=0,optimize=False)
 print('Actual meshes animated:',len(frames),'samples; complete Loop at 15 fps')
if __name__=='__main__':
 if '--animate'in sys.argv:animate()
 else:main()

