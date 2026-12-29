"""Renders of the salon scene from the package resources (before) and the 0.40.12 ones (after): chair mesh, rig and
clip, stylist and customer clips. usage: render_salon_0412.py out.png graph(a|c) phase t1,t2,.. angles [zoom]"""
import sys,io,json,concurrent.futures as cf
from pathlib import Path
T=Path(__file__).resolve().parent;sys.path[:0]=[str(T),str(T.parent)]
import numpy as np
import build_salon_pedal_0412 as m,render_scene_3d as r,preview_dining_socials_0363 as pv
from animation_retarget import rotate,multiply,unit,Skeleton
from s3py.animation.rig import SkeletonRig
from s3py.helpers import FNV32
def world(rigraw,clip,frame):
 rig=SkeletonRig();rig.read(io.BytesIO(rigraw));out={}
 def at(b):
  if b.name in out:return out[b.name]
  k=FNV32.hash(b.name);p,q=(dict(clip['curves'].get((k,i),[])).get(frame)for i in(1,2));p=np.array(b.position if p is None else p);q=unit(np.array(b.orientation if q is None else q))
  if b.parent is not None:P,Q=at(b.parent);p,q=P+rotate(Q,p),unit(multiply(Q,q))
  out[b.name]=(p,q);return out[b.name]
 for b in rig.bones:at(b)
 return out
def chair(raw,rigraw,clip,frame):
 W=world(rigraw,clip,frame);groups=json.loads((m.s.O/'objects/SalonChair.json').read_text());out=[];vb=[i for i in m.chunks(raw)if raw[i[0]:i[0]+4]==b'VBUF'];names={FNV32.hash(n):n for n in W};skins=[c for c in m.chunks(raw)if raw[c[0]:c[0]+4]==b'SKIN']
 for g in groups:
  n=len(g['vertices']);o,_=next(c for c in vb if (c[1]-16)//28==n);after=next(c for c in skins if c[0]>o);k,=struct.unpack_from('<I',raw,after[0]+8);hs=struct.unpack_from('<%dI'%k,raw,after[0]+12);v=np.zeros((n,3));b=np.zeros(n,int)
  for i in range(n):x,y,z,w=struct.unpack_from('<4h',raw,o+16+i*28);v[i]=np.array([x,y,z])/w;b[i]=raw[o+16+i*28+16]
  for j,h in enumerate(hs):
   M=np.array(struct.unpack_from('<12f',raw,after[0]+12+4*k+48*j)).reshape(3,4);P,Q=W[names[h]];sel=b==j;v[sel]=(v[sel]@M[:,:3].T+M[:,3])@m.qmat(Q).T+P
  F=np.array(g['faces']);pump=np.array([hs[j]==FNV32.hash(m.PUMP)for j in b]);on=pump[F].all(1);out+=[(v,F[on],(240,190,30)),(v,F[~on],(66,44,30)if'metal'in g['name']else(62,104,176))]
 return out
import struct
def paint(job):
 which,graph,phase,t,ang,zoom=job;man=json.loads((m.s.O/'animations/manifest.json').read_text(encoding='utf8'));clips={c['name']:c for c in man['clips']};g=next(g for g in man['graphs']if g['age']==graph);index={tuple(e[:3]):e for e in m.read_index(m.P)};new={(q['type'],q['group'],q['instance']):q['file']for q in json.loads((m.OUT/'manifest.json').read_text())['resources']}
 def get(*k):return(m.OUT/new[k]).read_bytes()if which=='after'and k in new else m.read_resource(m.P,index[k])
 clip=lambda role:m.read_clip(get(m.CLIP,0,clips[g['states'][phase][role]]['instance']));f=int(round(t*30));parts=chair(get(0x1D10F34,0x18000000,m.MODEL),get(0x8EAF13DE,0,m.MODEL),clip('chair'),f)
 for role,age,pos,turn in(('y','a',(0,0,-.75),1),('x',graph,(0,0,.875),-1)):
  rig=pv.RIG[age];W=rig.world(pv.posed(rig,clip(role),f));kind=role+age
  parts+=[(v*np.array([turn,1,turn])+np.array(pos),F,r.COLORS['y'if role=='y'else'x']if c=='cloth'else r.COLORS[c])for v,F,c in r.body3(kind,rig,W)]
 return r.raster(parts,ang,W=300,H=340,zoom=zoom,middle=-.2)
def main():
 from PIL import Image,ImageDraw,ImageFont
 out,graph,phase=sys.argv[1:4];ts=[float(x)for x in sys.argv[4].split(',')];angles=[float(x)for x in sys.argv[5].split(',')];zoom=float(sys.argv[6])if len(sys.argv)>6 else 1.2
 if graph=='c':r.WEAR3['xc']=r.WEAR3.get('xc')
 else:r.WEAR3['xa']=['amBodyChefsJacket','amShoesAnkleALowHeelRound00_loaferSuede','amFace','amHairShortNerd']
 jobs=[(w,graph,phase,t,a,zoom)for a in angles for w in('before','after')for t in ts]
 with cf.ProcessPoolExecutor(5)as ex:pics=list(ex.map(paint,jobs))
 im=Image.new('RGB',(300*len(ts),340*2*len(angles)));d=ImageDraw.Draw(im);font=ImageFont.truetype('C:/Windows/Fonts/segoeui.ttf',17)
 for i,(j,p)in enumerate(zip(jobs,pics)):x,y=i%len(ts)*300,i//len(ts)*340;im.paste(Image.fromarray(p),(x,y));d.text((x+6,y+4),{'before':'Antes','after':'Ahora'}[j[0]]+'  %.1f s'%j[3],font=font,fill='#101820')
 im.save(out)
if __name__=='__main__':main()
