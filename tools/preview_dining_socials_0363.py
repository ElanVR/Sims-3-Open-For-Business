"""0.36.3 diagnostic renders of the PACKED restaurant scenes (not game captures).

Reads each JAZZ graph exactly as shipped, its CLIPs per actor, the real TS3
adult/child rigs, and the real prop rigs/meshes. Hand props hang from the CAS
hand slot (normal BOND offset) like in game; visibility follows the original
1005 events the runtime handles. Output: GIF + contact sheet per scene.
"""
import io,json,sys,subprocess,math
from pathlib import Path
T=Path(__file__).resolve().parent;sys.path.insert(0,str(T))
from animation_retarget import *          # adds the vendored s3py path
import numpy as np
from PIL import Image,ImageDraw,ImageFont
from s3py.helpers import FNV32
from s3py.animation import ClipResource
from s3py.animation.rig import BoneDelta,SkeletonRig
from clip_verify import read_clip
from verify_trade_synchronization import inspect
B=BASE;OUT=B/'build/previews_0363';OUT.mkdir(parents=True,exist_ok=True)
DIRS=[B/'local_ts3_dining_socials_0363',B/'local_ts3_restaurant_parity_0363',B/'local_ts3_restaurant_completion']
PROPDIRS=DIRS+[B/'local_ts3_restaurant_reception']
CLIPS={};GRAPHS={}
for d in DIRS:
 m=json.loads((d/'manifest.json').read_text())
 for r in m['resources']:
  if r['type']==0x6b20c4f3:CLIPS.setdefault(r['instance'],d/r['file'])
  elif r['type']==0x02d5df13:GRAPHS.setdefault(Path(r['file']).stem,d/r['file'])
RIG={'a':target_skeleton('auRig.rig'),'c':target_skeleton('cuRig.rig')}
BOND=BoneDelta();BOND.read(io.BytesIO((RESEARCH/'afBottomPantsSkinnyLegLowRise_longnormal.bond').read_bytes()))
CBOND=BoneDelta();CBOND.read(io.BytesIO((RESEARCH/'cfShoesLowHeel_strapsBownormal.bond').read_bytes()))
MESHTOOL=str((B/'build/object_tools/RestockMeshTool.exe').resolve())
CHAINS=[['b__ROOT_bind__','b__Pelvis__','b__Spine0__','b__Spine1__','b__Spine2__','b__Neck__','b__Head__']]
for s in 'LR':CHAINS+=[['b__Spine2__','b__%s_Clavicle__'%s,'b__%s_UpperArm__'%s,'b__%s_Forearm__'%s,'b__%s_Hand__'%s],['b__Pelvis__','b__%s_Thigh__'%s,'b__%s_Calf__'%s,'b__%s_Foot__'%s,'b__%s_Toe__'%s]]
COLORS={'x':'#1f6fb2','y':'#c0392b','z':'#2e8b57','w':'#8e44ad'}
_cache={}
def clip(instance):
 if instance not in _cache:
  raw=CLIPS[instance].read_bytes();c=read_clip(raw);r=ClipResource();r.read(io.BytesIO(raw))
  c['events']=[(e.id,e.time_code)for e in r.event_table.events];c['path']=CLIPS[instance];_cache[instance]=c
 return _cache[instance]
def frames(c):return max(1,int(c.get('frames')or max((k[-1][0]for k in c['curves'].values()),default=1)))
def posed(sk,c,frame):
 pose=sk.bind()
 for n in sk.names:
  p,q=pose[n]
  for kind in (1,2):
   keys=c['curves'].get((FNV32.hash(n),kind))
   if keys:
    v=next((v for f,v in reversed(keys)if f<=frame),keys[0][1])
    if kind==1:p=np.array(v)
    else:q=unit(np.array(v))
  pose[n]=(p,q)
 return pose
_props={}
def prop(label):
 if label not in _props:
  d=next(x for x in PROPDIRS if (x/(label+'.rig')).exists())
  rig=SkeletonRig();rig.read(io.BytesIO((d/(label+'.rig')).read_bytes()))
  sk=Skeleton({b.name:dict(p=np.array(b.position),q=np.array(b.orientation),parent=b.parent.name if b.parent else None)for b in rig.bones})
  meshes=json.loads(subprocess.check_output([MESHTOOL,'geometry',str((d/(label+'.modl')).resolve())],text=True));_props[label]=(sk,meshes)
 return _props[label]
def prop_geometry(label,c,frame):
 sk,meshes=prop(label);pw=sk.world(posed(sk,c,frame));byhash={FNV32.hash(n):v for n,v in pw.items()};out=[]
 for mesh in meshes:
  skin={v['hash']:np.array(v['matrix']).reshape(4,3)for v in mesh['skin_bones']};verts=[]
  for v in mesh['vertices']:
   p=np.array(v['position']);acc=np.zeros(3)
   for i,w in zip(v['blend_indices'],v['blend_weights']):
    if not w:continue
    h=mesh['joints'][i];mat=skin[h];bp,bq=byhash[h];acc+=(rotate(bq,p@mat[:3]+mat[3])+bp)*w
   verts.append(acc)
  out.append((verts,np.array(mesh['indices']).reshape(-1,3)))
 return out
def yaw(deg):r=math.radians(deg)/2;return np.array([0.,math.sin(r),0.,math.cos(r)])
# ---- scene layouts in TS3 world (Y up, Sim forward +Z, Sim right = -X) ----
def layout(graph,roles):
 g=graph;place={'x':(np.zeros(3),yaw(0))}
 left='Mirror' in g
 if 'Across'in g:pos=[(np.array([0,0,1.5]),yaw(180))]
 elif 'Diag'in g:pos=[(np.array([.75 if left else -.75,0,.75]),yaw(90 if not left else -90))]
 elif 'Side'in g:pos=[(np.array([.9 if left else -.9,0,0]),yaw(0))]
 else:pos=[(np.array([-.9,0,0]),yaw(0))]
 extra=[(np.array([.9,0,1.5]),yaw(180)),(np.array([-.9 if left else .9,0,0]),yaw(0))]
 for r,p in zip(roles,pos+extra):place[r]=p
 return place
def to_world(place,p):return place[0]+rotate(place[1],p)
def qworld(place,q):return unit(multiply(place[1],q))
# ---- projection ----
CAM=math.radians(35);SC=150
def proj(v,ox,oy,scale,view):
 x,y,z=v
 if view=='front':sx=-x*math.cos(CAM)+z*math.sin(CAM);sy=y+(x*math.sin(CAM)+z*math.cos(CAM))*0.30
 else:sx=z-0.75;sy=y+(-x)*0.12
 return (ox+sx*scale,oy-sy*scale)
def font(n):return ImageFont.truetype('C:/Windows/Fonts/segoeui.ttf',n)
VIS={'tumbler':('x',101,102),'fork':('x',101,102),'spoon':(None,0,0),'fluteX':('x',101,102),'fluteY':('y',101,102),'fluteZ':('z',101,102),'fluteW':('w',101,102),
 'boxHand':('x',101,102),'boxHand2':('x',103,104),'boxTable':('x',102,('y',201)),'boxTarget':('y',201,202),'ringR':('y',301,302),'ringL':('y',401,None),
 'potHand':('x',101,102),'potStove':('x',111,None),'spoon@simmer':('x',132,131),'shaker':('x',142,141),'accessory':('x',None,None)}
HANDS={'tumbler':('x','R'),'fork':('x','R'),'spoon':('x','R'),'fluteX':('x','R'),'fluteY':('y','R'),'fluteZ':('z','R'),'fluteW':('w','R'),'boxHand':('x','R'),'boxHand2':('x','R'),
 'boxTarget':('y','L'),'ringR':('y','R'),'ringL':('y','L'),'potHand':('x','R'),'shaker':('x','L'),'accessory':('x','R')}
def visible(actor,timeline,graph,t):
 key=actor+('@simmer'if 'Simmer'in graph and actor=='spoon'else'')
 if key not in VIS:return True
 owner,show,hide=VIS[key]
 if owner is None:return False
 ev=timeline.get(owner,[])
 shown=show is None or any(i==show and tt<=t for i,tt in ev)
 if hide is None:return shown
 if isinstance(hide,tuple):o,h=hide;hidden=any(i==h and tt<=t for i,tt in timeline.get(o,[]))
 else:hidden=any(i==hide and tt<=t and tt>=min([tt2 for i2,tt2 in ev if i2==show]or[0]) for i,tt in ev)
 return shown and not hidden
def render_scene(graph,phases,title):
 raw=GRAPHS[graph].read_bytes();states=inspect(raw);segments=[];hashes={FNV32.hash(a):a for a in ['x','y','z','w','accessory','tumbler','fork','spoon','fluteX','fluteY','fluteZ','fluteW','boxHand','boxHand2','boxTable','boxTarget','ringR','ringL','potHand','potStove','shaker']}
 t0=0.;timeline={}
 for ph in phases:
  st=states.get(FNV32.hash(ph))
  if not st:continue
  plays={hashes.get(p['actor'],hex(p['actor'])):clip(p['instance'])for p in st['plays']}
  n=max(frames(c)for c in plays.values());segments.append((ph,plays,n,t0))
  for a,c in plays.items():
   if a in ('x','y','z','w'):timeline.setdefault(a,[]).extend((i,t0+tt)for i,tt in c['events'])
  t0+=n/30.
 roles=[a for a in ('y','z','w') if any(a in s[1] for s in segments)]
 place=layout(graph,roles);images=[];W,H=900,520
 for ph,plays,n,start in segments:
  for f in range(0,n,2):
   img=Image.new('RGB',(W,H),'#f7f8fb');d=ImageDraw.Draw(img)
   d.text((16,8),title,font=font(19),fill='#16324f');d.text((16,34),'%s · %s  t=%.2fs'%(graph,ph,start+f/30.),font=font(14),fill='#3b5063')
   for view,ox in (('front',290),('side',690)):
    # floor grid and table hint
    for gx in np.arange(-1.5,1.6,.5):d.line([proj((gx,0,-.6),ox,450,SC,view),proj((gx,0,2.1),ox,450,SC,view)],fill='#e6e9ef')
    for gz in np.arange(-.5,2.1,.5):d.line([proj((-1.5,0,gz),ox,450,SC,view),proj((1.5,0,gz),ox,450,SC,view)],fill='#e6e9ef')
    if 'Bar' not in graph and 'Handshake' not in graph and 'Simmer' not in graph and 'Glass' not in graph[:20]:
     tc=[(.5,.75,.45),(-.5,.75,.45),(-.5,.75,1.05),(.5,.75,1.05)];d.polygon([proj(v,ox,450,SC,view)for v in tc],outline='#b9a27e')
    hands={}
    for a in ('x','y','z','w'):
     if a not in plays:continue
     c=plays[a];age='c' if Path(c['path']).name.startswith('c_') else 'a';sk=RIG[age];tw=sk.world(posed(sk,c,min(f,frames(c)-1)))
     pts={k:to_world(place[a],v[0])for k,v in tw.items()}
     for ch in CHAINS:
      v=[k for k in ch if k in pts]
      for p1,p2 in zip(v,v[1:]):d.line([proj(pts[p1],ox,450,SC,view),proj(pts[p2],ox,450,SC,view)],fill=COLORS[a],width=4)
     hx,hy=proj(pts['b__Head__'],ox,450,SC,view);d.ellipse((hx-9,hy-12,hx+9,hy+6),outline=COLORS[a],width=3)
     bond=CBOND if age=='c' else BOND
     for side in 'LR':
      hp,hq=tw['b__%s_Hand__'%side];dl=bond.deltas[FNV32.hash('b__%s_Hand_slot'%side)]
      hands[(a,side)]=(to_world(place[a],hp+rotate(hq,np.array(dl.position))),qworld(place[a],multiply(hq,np.array(dl.orientation))))
    for a,c in plays.items():
     if a in ('x','y','z','w') or not visible(a,timeline,graph,start+f/30.):continue
     label=Path(c['path']).name
     lbl=('RestaurantPot' if 'utensilLargePot' in label else 'RestaurantSpoon' if 'WoodenSpoon' in label else 'RestaurantShaker' if 'Spiceshaker' in label
          else 'RestaurantMenu' if 'accessoryMenu' in label else 'RestaurantWaterGlass' if 'glasswareBlueGlass' in label else 'RestaurantTumbler' if 'tumbler' in label
          else 'RestaurantFlute' if 'toastingGlass' in label else 'RestaurantRing' if 'ring' in label.lower() and 'ringBox' not in label else 'RestaurantRingBox' if 'ringBox' in label
          else 'RestaurantSpoonEat' if a=='spoon' else 'RestaurantFork')
     try:geo=prop_geometry(lbl,c,min(f,frames(c)-1))
     except StopIteration:continue
     if a in HANDS:
      owner,side=HANDS[a]
      if 'Mirror' in graph and owner=='x' or 'Mirror' in graph and a in ('boxTarget','ringR','ringL'):side={'L':'R','R':'L'}[side]
      if (owner,side) not in hands:continue
      anchor,aq=hands[(owner,side)];tf=lambda v:anchor+rotate(aq,v)
     elif a=='potStove':tf=lambda v:to_world(place['x'],np.array([0,1.05,.70])+v)
     else:tf=lambda v:to_world(place['x'],v)
     for verts,faces in geo:
      for fc in faces:d.polygon([proj(tf(verts[i]),ox,450,SC,view)for i in fc],fill='#d9b46a',outline='#8a6d3b')
   d.text((16,H-26),'Render de diagnóstico desde los CLIP/JAZZ empaquetados (rig y mallas reales); no es una captura del juego.',font=font(12),fill='#5b6b7b')
   images.append(img)
 name=graph+('_'+'-'.join(phases) if len(phases)>1 else '')
 images[0].save(OUT/(graph+'.gif'),save_all=True,append_images=images[1:],duration=66,loop=0)
 k=min(8,len(images));pick=[images[int(i*(len(images)-1)/max(1,k-1))]for i in range(k)]
 sheet=Image.new('RGB',(W*2,H*((k+1)//2)),'white')
 for i,im in enumerate(pick):sheet.paste(im,((i%2)*W,(i//2)*H))
 sheet=sheet.resize((W,int(sheet.height/2)));sheet.save(OUT/(graph+'_sheet.png'))
 return OUT/(graph+'.gif')
if __name__=='__main__':
 for arg in sys.argv[1:]:
  g,_,ph=arg.partition(':');phases=ph.split(',')if ph else['Start']
  print(render_scene(g,phases,g))
