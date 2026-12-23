"""Diagnostic renders of PACKED restaurant scenes with real TS3 Sim meshes.

Native TS3 body/shoe/hair GEOMs (FullBuild0) are skinned with the shipped
CLIPs on the real auRig/cuRig; props use the shipped rigs/meshes (hand props on
the CAS hand slot). Furniture is an approximate reference box (not the real
model). Not a game capture: the native blender, IK and routing are not run.
"""
import sys,json,math,io
from pathlib import Path
T=Path(__file__).resolve().parent;sys.path.insert(0,str(T))
import numpy as np
from PIL import Image,ImageDraw
import preview_dining_socials_0363 as pv
import ts3_geom_reader as geom
from s3py.helpers import FNV32
from animation_retarget import rotate,multiply,unit
B=pv.B;OUT=B/'build/previews_0367';OUT.mkdir(parents=True,exist_ok=True)
for d in [B/'local_ts3_restaurant_order',B/'local_ts3_restaurant_reception',B/'build/handshake_review/fixed']:
 m=json.loads((d/'manifest.json').read_text())
 for r in m['resources']:
  if r['type']==0x6b20c4f3:pv.CLIPS[r['instance']]=d/r['file']
  elif r['type']==0x02d5df13:pv.GRAPHS[Path(r['file']).stem]=d/r['file']
OUTFITS={'staff':['amBodyChefsJacket_lod2','amShoesAnkleALowHeelRound00_loaferSuede_lod2'],
 'adult':['afBodyDressSunbelt_lod2','afShoesAnkleALowFlatRound01_sneakerTennisCanvas_lod2'],
 'child':['cuBodyNewsBoy_lod2','cuShoesSneaker_lod2']}
COL={'x':(70,120,190),'y':(200,90,80),'z':(60,150,90),'w':(150,90,170)}
_mesh={}
def outfit(kind):
 if kind not in _mesh:
  parts=[]
  for n in OUTFITS[kind]:
   try:parts.append(geom.by_name(n))
   except KeyError:parts.append(geom.by_name(n.replace('_lod2','_lod1')))
  _mesh[kind]=parts
 return _mesh[kind]
_bind={}
def bind_inverse(age):
 if age not in _bind:
  sk=pv.RIG[age];w=sk.world(sk.bind());_bind[age]=({FNV32.hash(n):n for n in sk.names},w)
 return _bind[age]
def skin(kind,age,tw,place):
 names,bw=bind_inverse(age);out=[]
 for m in outfit(kind):
  P=np.zeros((len(m['positions']),3));N=np.zeros_like(P)
  for slot,h in enumerate(m['bone_hashes']):
   n=names.get(h)
   if n is None:continue
   bp,bq=bw[n];pp,pq=tw[n];sel=(m['bones']==slot)
   wv=(m['weights']*sel).sum(1)
   if not wv.any():continue
   rel=np.array([rotate(multiply(pq,np.array([-bq[0],-bq[1],-bq[2],bq[3]])),v)for v in (m['positions'][wv>0]-bp)])+pp
   nrm=np.array([rotate(multiply(pq,np.array([-bq[0],-bq[1],-bq[2],bq[3]])),v)for v in m['normals'][wv>0]])
   P[wv>0]+=rel*wv[wv>0,None];N[wv>0]+=nrm*wv[wv>0,None]
  P=np.array([pv.to_world(place,v)for v in P]);N=np.array([rotate(place[1],v)for v in N])
  out.append((P,N,m['faces']))
 return out
def head(tw,place,age):
 c=pv.to_world(place,tw['b__Head__'][0]+rotate(tw['b__Head__'][1],np.array([0,.09 if age=='a' else .08,0.02])));r=.11 if age=='a' else .10
 return c,r
LIGHT=unit(np.array([.4,.8,-.45]))
CAMS={'rear':math.radians(30),'side':math.radians(90)}
def cam(v,view):
 # Camera behind x (b=0) looks along +Z with x's right (-X) on screen right;
 # b=90 looks from x's right side along +X. Depth grows away from the camera.
 b=CAMS[view];x,y,z=v;c,s_=math.cos(b),math.sin(b)
 return -x*c+z*s_,y,x*s_+z*c
def proj(v,ox,oy,scale,view):
 xr,y,zr=cam(v,view);return (ox+xr*scale,oy-(y+zr*.18)*scale)
def depth(v,view):return cam(v,view)[2]
def draw_tris(tris,ox,oy,scale,view,img):
 d=ImageDraw.Draw(img);polys=[]
 for P,N,F,color in tris:
  S=np.array([proj(v,ox,oy,scale,view)for v in P])
  dz=np.array([depth(v,view)for v in P])
  for f in F:
   z=dz[f].mean();n=unit(N[f].sum(0)) if np.linalg.norm(N[f].sum(0))>1e-9 else np.array([0,1.,0])
   shade=.35+.65*max(0.,float(np.dot(n,LIGHT)));polys.append((z,[tuple(S[i])for i in f],tuple(int(c*shade)for c in color)))
 polys.sort(key=lambda t:-t[0])
 for z,pts,c in polys:d.polygon(pts,fill=c)
# Approximate furniture per scene family (reference only, in x's frame).
def furniture(graph):
 g=graph;boxes=[]
 if any(k in g for k in('Seated','MenuRead','Glass','Order','Drop')) :
  boxes.append(((-.25,0,-.25),(.25,.45,.25),(150,120,90)))  # chair seat under the seated actor
  if 'Bar' not in g:boxes.append(((-.45,0,.25),(.45,.74,1.05),(185,160,120)))   # table
  else:boxes.append(((-.6,0,.3),(.6,1.0,.9),(185,160,120)))
 if 'Pickup' in g:boxes.append(((-.5,0,.35),(.5,.92,.95),(170,170,175)))
 if 'Serve' in g:boxes.append(((-.45,0,.45),(.45,.74,1.25),(185,160,120)))
 return boxes
def box_tris(b):
 (x0,y0,z0),(x1,y1,z1),c=b;V=np.array([[x0,y0,z0],[x1,y0,z0],[x1,y1,z0],[x0,y1,z0],[x0,y0,z1],[x1,y0,z1],[x1,y1,z1],[x0,y1,z1]],float)
 F=np.array([[0,1,2],[0,2,3],[4,6,5],[4,7,6],[0,4,5],[0,5,1],[3,2,6],[3,6,7],[0,3,7],[0,7,4],[1,5,6],[1,6,2]])
 N=np.zeros_like(V);return (V,N+np.array([0,1,0]),F,c)
# Runtime placements (x's frame): stove _route_1_stove_N (0,0,0.75)/180 means
# x stands 0.75 m in front of the stove origin; Tip/Caught use RestaurantPeers
# gaps (.66/.7336, .85); the handshake uses GreetSeparation.
LAYOUT={'ElanvrOFBRestaurantTip':{'y':((-.0252,0,.66),180)},'ElanvrOFBRestaurantTipChild':{'y':((.00233,0,.7336),180)},
 'ElanvrOFB0340HandshakeAdult':{'y':((0,0,1.),180)},'ElanvrOFB0340HandshakeChild':{'y':((0,0,.85),180)}}
# Prop visibility as RestaurantScene.Event does it: actor -> (owner, hand side
# or None, show ids, hide ids, initially visible).
def rules(graph):
 g=graph;R={}
 if 'Cook' in g:
  R={'spoon':('x','R',{121,123},{120,122,124},False),'shaker':('x','L' if g.endswith('1') else 'R',{111},{110,112},False),
     'trayHand':('x','R',{141},{140,142},False),'domeHand':('x','R',{151},{150,152},False),'trayCounter':('stove',None,{161},{160},False),'domeCounter':('stove',None,{171},{170},False)}
 elif 'Pickup' in g:R={'tray':('x','R',{102},set(),False)}
 elif 'Serve' in g:R={'tray':('x','R',set(),{102},True),'dome':('x','L',{112},{113},False)}
 elif 'Drop' in g:R={'tray':('x','R',{101},{102},True),'dome':('x','R',{111},{112},True),'fallingTray':('x',None,{121},{120,122},False),'fallingDome':('x',None,{131},{130,132},False)}
 elif 'Tip' in g:R={'giverCash':('x','R',{101},{100,104},False),'receiverCash':('y','R',{102},{103},False)}
 elif 'Browse' in g:R={'menu':('x','R',set(),set(),True)}
 elif 'SeatedMenu' in g or 'MenuRead' in g:R={'accessory':('x','R',{102},{101},False)}
 elif 'SeatedWater' in g or 'Glass' in g:R={'accessory':('x','R',{101},{102},False)}
 return R
LABEL={'spoon':'RestaurantSpoon','shaker':'RestaurantShaker','trayHand':'RestaurantTray','domeHand':'RestaurantDome','trayCounter':'RestaurantTray','domeCounter':'RestaurantDome',
 'tray':'RestaurantTray','dome':'RestaurantDome','fallingTray':'RestaurantTray','fallingDome':'RestaurantDome','menu':'RestaurantMenu'}
def visible_at(rule,events,t):
 owner,side,shows,hides,initial=rule;state=initial
 for i,tt in sorted(events,key=lambda e:e[1]):
  if tt>t:break
  if i in shows:state=True
  elif i in hides:state=False
 return state
STOVE=(B/'modules/restaurant/objects/stove/models/rig/Stove.rig',B/'modules/restaurant/objects/stove/models/render/Stove_C42CDB4490726DF9.modl')
def stove_geometry(c,frame):
 import subprocess
 from s3py.animation.rig import SkeletonRig
 from animation_retarget import Skeleton
 if 'stove' not in pv._props:
  rig=SkeletonRig();rig.read(io.BytesIO(STOVE[0].read_bytes()))
  sk=Skeleton({b.name:dict(p=np.array(b.position),q=np.array(b.orientation),parent=b.parent.name if b.parent else None)for b in rig.bones})
  meshes=json.loads(subprocess.check_output([pv.MESHTOOL,'geometry',str(STOVE[1].resolve())],text=True));pv._props['stove']=(sk,meshes)
 sk,meshes=pv._props['stove'];pw=sk.world(pv.posed(sk,c,frame) if c else sk.bind());byhash={FNV32.hash(n):v for n,v in pw.items()};out=[]
 for mesh in meshes:
  skinm={v['hash']:np.array(v['matrix']).reshape(4,3)for v in mesh['skin_bones']};verts=[]
  for v in mesh['vertices']:
   q=np.array(v['position']);acc=np.zeros(3);tw=0
   for i,w in zip(v['blend_indices'],v['blend_weights']):
    if not w:continue
    h=mesh['joints'][i]
    if h not in skinm or h not in byhash:continue
    mat=skinm[h];bp,bq=byhash[h];acc+=(rotate(bq,q@mat[:3]+mat[3])+bp)*w;tw+=w
   verts.append(acc/tw if tw else q)
  out.append((verts,np.array(mesh['indices']).reshape(-1,3)))
 return out
def layout(graph,roles):
 place={'x':(np.zeros(3),pv.yaw(0))}
 lay=LAYOUT.get(graph)
 for r in roles:
  if lay and r in lay:p,yw=lay[r];place[r]=(np.array(p,float),pv.yaw(yw))
  elif r=='stove':place[r]=(np.array([0,0,.75]),pv.yaw(180))
  else:place[r]=(np.array([0,0,.85]),pv.yaw(180))
 return place
def render(graph,phases,title,kinds=None,step=3,tag=''):
 raw=pv.GRAPHS[graph].read_bytes();states=pv.inspect(raw);segments=[];hashes={FNV32.hash(a):a for a in ['x','y','z','w','accessory','tumbler','fork','spoon','fluteX','fluteY','fluteZ','fluteW','boxHand','boxHand2','boxTable','boxTarget','ringR','ringL','potHand','potStove','shaker','tray','dome','trayHand','domeHand','trayCounter','domeCounter','giverCash','receiverCash','fallingTray','fallingDome','stove','station']}
 t0=0.;timeline={}
 for ph in phases:
  st=states.get(FNV32.hash(ph))
  if not st:continue
  plays={hashes.get(p['actor'],hex(p['actor'])):pv.clip(p['instance'])for p in st['plays']}
  n=max(pv.frames(c)for c in plays.values());segments.append((ph,plays,n,t0))
  for a,c in plays.items():
   timeline.setdefault(a,[]).extend((i,t0+tt)for i,tt in c['events'])
  t0+=n/30.
 events=[e for v in timeline.values() for e in v]
 roles=[a for a in ('y','z','w','stove') if any(a in s[1] for s in segments)];place=layout(graph,roles);images=[];W,H=960,560;furn=[box_tris(b)for b in furniture(graph)]
 for ph,plays,n,start in segments:
  for f in range(0,n,step):
   img=Image.new('RGB',(W,H),(246,247,250));d=ImageDraw.Draw(img)
   d.text((14,8),title,fill=(22,50,79));d.text((14,24),'%s · %s  t=%.2fs'%(graph,ph,start+f/30.),fill=(60,80,99))
   tris=list(furn);heads=[];hands={}
   for a in ('x','y','z','w'):
    if a not in plays:continue
    c=plays[a];age='c' if Path(c['path']).name.startswith('c_') else 'a';sk=pv.RIG[age];tw=sk.world(pv.posed(sk,c,min(f,pv.frames(c)-1)))
    kind=(kinds or {}).get(a)or('child' if age=='c' else 'staff' if a=='x' else 'adult')
    for P,N,F in skin(kind,age,tw,place[a]):tris.append((P,N,F,COL[a]))
    heads.append((head(tw,place[a],age),COL[a]))
    bond=pv.CBOND if age=='c' else pv.BOND
    for side in 'LR':
     hp,hq=tw['b__%s_Hand__'%side];dl=bond.deltas[FNV32.hash('b__%s_Hand_slot'%side)]
     hands[(a,side)]=(pv.to_world(place[a],hp+rotate(hq,np.array(dl.position))),pv.qworld(place[a],multiply(hq,np.array(dl.orientation))))
   R=rules(graph);t=start+f/30.
   for a,c in plays.items():
    if a in('x','y','z','w'):continue
    frame=min(f,pv.frames(c)-1)
    if a=='stove':
     sp=place.get('stove',(np.array([0,0,.75]),pv.yaw(180)))
     for verts,faces in stove_geometry(c,frame):tris.append((np.array([pv.to_world(sp,v)for v in verts]),np.zeros((len(verts),3))+np.array([0,1.,0]),faces,(165,168,172)))
     continue
    rule=R.get(a);lbl=LABEL.get(a)
    if rule is None or lbl is None or not visible_at(rule,events,t):continue
    try:geo=pv.prop_geometry(lbl,c,frame)
    except Exception:continue
    owner,side=rule[0],rule[1]
    if side:
     if (owner,side) not in hands:continue
     anchor,aq=hands[(owner,side)];tf=lambda v,anchor=anchor,aq=aq:anchor+rotate(aq,v)
    elif owner=='stove':
     sp=place.get('stove',(np.array([0,0,.75]),pv.yaw(180)));tf=lambda v,sp=sp:pv.to_world(sp,v)
    else:tf=lambda v:pv.to_world(place['x'],v)
    for verts,faces in geo:tris.append((np.array([tf(v)for v in verts]),np.zeros((len(verts),3))+np.array([0,1.,0]),faces,(214,180,106)))
   for view,ox in (('rear',300),('side',700)):
    for gx in np.arange(-1.5,1.6,.5):d.line([proj((gx,0,-.6),ox,470,170,view),proj((gx,0,2.1),ox,470,170,view)],fill=(225,229,236))
    for gz in np.arange(-.5,2.1,.5):d.line([proj((-1.5,0,gz),ox,470,170,view),proj((1.5,0,gz),ox,470,170,view)],fill=(225,229,236))
    draw_tris(tris,ox,470,170,view,img)
    for (c,r),col in heads:
     cx,cy=proj(c,ox,470,170,view);d.ellipse((cx-r*170,cy-r*170*1.15,cx+r*170,cy+r*170*0.95),fill=tuple(int(v*.9)for v in col),outline=(40,40,40))
   d.text((14,H-20),'Render de diagnóstico: mallas TS3 nativas + CLIP/JAZZ empaquetados; muebles aproximados; no es captura del juego.',fill=(90,107,123))
   images.append(img)
 name=graph+('_'+'-'.join(phases) if len(phases)>1 else '')+('_'+tag if tag else '')
 images[0].save(OUT/(name+'.gif'),save_all=True,append_images=images[1:],duration=100*step//3,loop=0)
 k=min(8,len(images));pick=[images[int(i*(len(images)-1)/max(1,k-1))]for i in range(k)]
 sheet=Image.new('RGB',(W*2,H*((k+1)//2)),'white')
 for i,im in enumerate(pick):sheet.paste(im,((i%2)*W,(i//2)*H))
 sheet.resize((W,int(sheet.height/2))).save(OUT/(name+'_sheet.png'));return OUT/(name+'.gif')
SUFFIX=''
def override(folder):
 # Replace shipped CLIPs by re-converted ones with the same instance (trial).
 for r in json.loads((Path(folder)/'reconverted.json').read_text()):
  pv.CLIPS[r['instance']]=Path(folder)/r['file'];pv._cache.pop(r['instance'],None)
if __name__=='__main__':
 for arg in sys.argv[1:]:
  if arg.startswith('--override='):override(arg.split('=',1)[1]);continue
  if arg.startswith('--suffix='):SUFFIX=arg.split('=',1)[1];continue
  g,_,ph=arg.partition(':');phases=ph.split(',')if ph else['Start'];print(render(g,phases,g+(' ['+SUFFIX+']' if SUFFIX else ''),tag=SUFFIX))
