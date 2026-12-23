"""Close-up TS3-mesh render of one hand, frame by frame, before/after the
0.36.10 spin fix (native body mesh skinned with the CLIP on auRig/cuRig).
usage: preview_hand_spin_0370.py before.clip after.clip side first last out.png"""
import sys
from pathlib import Path
T=Path(__file__).resolve().parent;sys.path.insert(0,str(T))
import numpy as np
from PIL import Image,ImageDraw
import preview_restaurant_models_0367 as pm
import preview_dining_socials_0363 as pv
from clip_verify import read_clip
def frame_img(path,f,side,W=220,H=220,scale=900):
 c=read_clip(Path(path).read_bytes());c['path']=str(path);age='c' if Path(path).name.startswith('c_') else 'a';sk=pv.RIG[age]
 tw=sk.world(pv.posed(sk,c,min(f,pv.frames(c)-1)));place=(np.zeros(3),pv.yaw(0))
 tris=[(P,N,F,(205,170,140)) for P,N,F in pm.skin('adult' if age=='a' else 'child',age,tw,place)]
 hp=pv.to_world(place,tw['b__%s_Hand__'%side][0]);keep=[]
 for P,N,F,col in tris:
  m=np.linalg.norm(P-hp,axis=1)<.28
  F2=[f_ for f_ in F if m[f_].all()]
  if F2:keep.append((P,N,np.array(F2),col))
 img=Image.new('RGB',(W,H),(246,247,250));cx,cy=pm.proj(hp,0,0,scale,'side')
 pm.draw_tris(keep,W/2-cx,H/2-cy,scale,'side',img);ImageDraw.Draw(img).text((6,4),'f=%d'%f,fill=(30,30,30));return img
if __name__=='__main__':
 a,b,side,f0,f1,out=sys.argv[1],sys.argv[2],sys.argv[3],int(sys.argv[4]),int(sys.argv[5]),sys.argv[6]
 fr=list(range(f0,f1+1));W=220
 sheet=Image.new('RGB',(W*len(fr),W*2+30),'white');d=ImageDraw.Draw(sheet)
 d.text((4,2),'Arriba: 0.36.9 instalada   Abajo: 0.36.10 corregida   (mano %s, mallas TS3)'%side,fill=(20,40,70))
 for i,f in enumerate(fr):
  sheet.paste(frame_img(a,f,side),(i*W,20));sheet.paste(frame_img(b,f,side),(i*W,W+28))
 sheet.save(out);print(out)
