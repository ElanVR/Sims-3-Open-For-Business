"""Old (0.38.11) vs new (0.38.12) clip: TS3 mesh render at sampled frames, side + rear, plus hand/head trail plot."""
import sys,math,json
from pathlib import Path
B=Path(r'C:/Users/adaf2/OneDrive/Documentos/ChatGPT/The Sims 3 Modding/work/ofb_port');sys.path[:0]=[str(B/'tools'),str(B)]
import numpy as np
from PIL import Image,ImageDraw,ImageFont
import preview_restaurant_models_0367 as M
pv=M.pv
from clip_verify import read_clip
def font(n):return ImageFont.truetype('C:/Windows/Fonts/segoeui.ttf',n)
PLACE=(np.zeros(3),np.array([0.,0.,0.,1.]))
def frame_img(c,age,f,view,W=300,H=380,scale=150):
 sk=pv.RIG[age];tw=sk.world(pv.posed(sk,c,f));img=Image.new('RGB',(W,H),(235,235,232))
 # follow camera: keep the pelvis centred horizontally (the floor grid moves with the world)
 pel=tw['b__Pelvis__'][0];place=(np.array([-pel[0],0.,-pel[2]]),PLACE[1])
 kind='adult' if age=='a' else 'child';tris=[(P,N,F,(170,150,130) if i==0 else (60,60,70)) for i,(P,N,F) in enumerate(M.skin(kind,age,tw,place))]
 # floor grid
 d=ImageDraw.Draw(img)
 for g0 in np.arange(-3,3.01,.5):
  g=g0
  a=M.proj((g-pel[0]%.5,0,-3),W/2,H-30,scale,view);b=M.proj((g-pel[0]%.5,0,3),W/2,H-30,scale,view);d.line([a,b],fill=(205,205,200))
  a=M.proj((-3,0,g-pel[2]%.5),W/2,H-30,scale,view);b=M.proj((3,0,g-pel[2]%.5),W/2,H-30,scale,view);d.line([a,b],fill=(205,205,200))
 M.draw_tris(tris,W/2,H-30,scale,view,img)
 hc,hr=M.head(tw,place,age);p=M.proj(hc,W/2,H-30,scale,view);r=hr*scale;d.ellipse([p[0]-r,p[1]-r,p[0]+r,p[1]+r],fill=(200,170,140))
 return img,tw
def trails(cs,age,labels,title):
 W,H=900,420;img=Image.new('RGB',(W,H),'white');d=ImageDraw.Draw(img);d.text((10,5),title,fill='black',font=font(16))
 joints=[('b__R_Hand__','mano der.'),('b__L_Hand__','mano izq.'),('b__Head__','cabeza'),('b__Pelvis__','pelvis')]
 cols=[(31,111,178),(192,57,43)]
 sk=pv.RIG[age]
 for row,(j,jn) in enumerate(joints):
  y0=40+row*95;d.text((10,y0+30),jn,fill='black',font=font(13))
  series=[]
  for c in cs:
   n=pv.frames(c);v=np.array([sk.world(pv.posed(sk,c,f))[j][0] for f in range(n)]);sp=np.linalg.norm(np.diff(v,axis=0),axis=1)*30;series.append(sp)
  mx=max(max(s.max() for s in series),.05)
  d.rectangle([90,y0,W-10,y0+85],outline=(200,200,200))
  for s,col in zip(series,cols):
   n=len(s);pts=[(90+(W-100)*i/max(1,n-1),y0+85-80*v/mx) for i,v in enumerate(s)];d.line(pts,fill=col,width=2)
  d.text((W-140,y0+2),'%.2f m/s máx'%mx,fill=(120,120,120),font=font(11))
 for i,(l,col) in enumerate(zip(labels,cols)):d.rectangle([300+i*250,10,315+i*250,22],fill=col);d.text((320+i*250,6),l,fill='black',font=font(13))
 d.text((90,H-18),'velocidad de cada articulación por fotograma (picos = sacudidas)',fill=(100,100,100),font=font(12))
 return img
def sheet(old,new,out,n=6):
 co=read_clip(Path(old).read_bytes());cn=read_clip(Path(new).read_bytes());age='c' if Path(old).name.startswith('c_') else 'a'
 nf=min(pv.frames(co),pv.frames(cn));fr=[round(i*(nf-1)/(n-1)) for i in range(n)]
 W,H=300 if age=='a' else 300,380
 rows=[]
 for c,label in ((co,'0.38.11 (antes)'),(cn,'0.38.12 (ahora)')):
  for view in ('side','rear'):
   strip=Image.new('RGB',(150+W*n,H),'white');d=ImageDraw.Draw(strip);d.text((8,H/2-20),label,fill='black',font=font(15));d.text((8,H/2+2),'lateral' if view=='side' else 'trasera',fill=(90,90,90),font=font(13))
   for i,f in enumerate(fr):
    im,_=frame_img(c,age,f,view,W,H);strip.paste(im,(150+i*W,0));d.text((150+i*W+6,4),'fotograma %d'%f,fill='black',font=font(13))
   rows.append(strip)
 name=Path(old).name.replace('.shipped','').replace('.clip','')
 tr=trails([co,cn],age,['0.38.11 (antes)','0.38.12 (ahora)'],name)
 total=Image.new('RGB',(rows[0].width,sum(r.height for r in rows)+tr.height+30),'white');y=0;dd=ImageDraw.Draw(total);dd.text((8,4),name,fill='black',font=font(18));y=30
 for r in rows:total.paste(r,(0,y));y+=r.height
 total.paste(tr,(0,y));total.save(out,quality=85);print(out)
if __name__=='__main__':
 for a in sys.argv[2:]:
  S=Path(sys.argv[1]);sheet(S/'pass1'/(a+'.shipped.clip'),S/(a+'.clip'),Path(sys.argv[1]).parent/'previews_0_38_12'/(a+'.jpg') if False else Path(r'C:/Users/adaf2/AppData/Local/Temp/claude/s/272994739292/scratchpad/prev')/(a+'.jpg'))
