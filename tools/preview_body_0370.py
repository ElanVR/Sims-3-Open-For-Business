"""Full-body TS3-mesh render of CLIP frames (side and front), one row per clip.
usage: preview_body_0370.py out.png frames clip1 [clip2 ...]   frames = "0,20,40" """
import sys
from pathlib import Path
T=Path(__file__).resolve().parent;sys.path.insert(0,str(T))
import numpy as np
from PIL import Image,ImageDraw
import preview_restaurant_models_0367 as pm
import preview_dining_socials_0363 as pv
import math
pm.CAMS.setdefault('front',math.radians(180))
from clip_verify import read_clip
def frame_img(path,f,view,W=200,H=300,scale=150):
 c=read_clip(Path(path).read_bytes());c['path']=str(path);age='c' if Path(path).name.startswith('c_') else 'a';sk=pv.RIG[age]
 f=min(f,pv.frames(c)-1);tw=sk.world(pv.posed(sk,c,f));place=(np.zeros(3),pv.yaw(0))
 tris=[(P,N,F,(205,170,140)) for P,N,F in pm.skin('staff' if age=='a' else 'child',age,tw,place)]
 img=Image.new('RGB',(W,H),(246,247,250));cx,cy=pm.proj(np.array([0,.9,0]),0,0,scale,view)
 pm.draw_tris(tris,W/2-cx,H/2-cy,scale,view,img);d=ImageDraw.Draw(img);d.text((6,4),'%s f=%d'%(view,f),fill=(30,30,30))
 gy=pm.proj(np.array([0,0,0]),0,0,scale,view)[1]+H/2-cy;d.line([(0,gy),(W,gy)],fill=(120,120,120));return img
if __name__=='__main__':
 out=sys.argv[1];fr=[int(x) for x in sys.argv[2].split(',')];clips=sys.argv[3:];W,H=200,300
 sheet=Image.new('RGB',(W*len(fr)*2,(H+16)*len(clips)),'white');d=ImageDraw.Draw(sheet)
 for r,cp in enumerate(clips):
  d.text((4,r*(H+16)+2),Path(cp).name,fill=(20,40,70))
  for i,f in enumerate(fr):
   for j,v in enumerate(('side','front')):sheet.paste(frame_img(cp,f,v),((i*2+j)*W,r*(H+16)+16))
 sheet.save(out);print(out)
