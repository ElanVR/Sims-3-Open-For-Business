"""0.36.16: restaurant customer clips — elbows as a pure hinge, seated legs, bar put-away arms.

User (0.36.15, in game): broken elbows while reading the menu at the podium,
legs kneeling through the chair while reading the menu seated.

1) Elbows. Native TS3 clips (a/c_chairDining_idle_sigh_x, a2o_glassBar_drink_
   chairDining_x, ...) bend b__X_Forearm__ ONLY about its local X axis
   (forearm local = bind * Rx(phi); off-hinge 0 deg): the elbow skin is a
   hinge. The converted TS2 clips rotate the forearm about a skewed axis
   (podium (0.57,-0.73,-0.38), up to 37-112 deg off the hinge), which folds
   the elbow mesh. Per frame and side this re-solves the arm keeping the
   elbow position, the wrist position and the hand world orientation EXACT:
   the upper arm turns about its own shoulder->elbow axis (alpha), the
   forearm becomes bind*Rx(phi), the hand takes the remaining roll. The
   twist helpers (Wrist/ShoulderTwist) are then rebuilt with the native share
   (tools/twist_helpers_03615.py).
2) Seated legs. The table menu clips (restaurantMenu pullout/loop/
   putawayReversed, adult and child) keep TS2 thighs 39-46 deg down, knees at
   0.29-0.30 m, ankles under the seat (native chairDining idle: thigh -7,
   knee 90 deg at 0.53 m). Their leg chain is replaced, in local space, by
   the leg pose of the same age's table glass clip (same converted pelvis,
   thigh -11/-13, knee 74-88 deg).
3) a_elanvrOFB_restaurantMenu_putawayReversed_bar_x had both elbows straight
   (6 deg, bind) for its whole length. It is rebuilt as the time-reversed
   a_elanvrOFB_restaurantMenu_pullout_bar_x (as the table version already is).
4) The child bar glass clips (c_..._glasswareBlueGlass_drinkDN_*_bar_x) came
   from a different, broken conversion: root and pelvis at rest (no hip
   flexion), legs at bind (straight, thigh -88 deg), upper arms twisted up to
   +-107 deg, hand 155 deg. In the adult set the bar and table glass arms are
   identical relative to the pelvis (only the seat height changes), so each
   child bar glass clip is rebuilt from the child table glass clip (resampled
   to the bar clip's frame count when they differ), at the child bar menu's
   seat height (ROOT_bind y) and with the child bar menu's legs.
Events, actor, frame count and every other track stay identical.
usage: fix_customer_limbs_03616.py INDIR OUTDIR
"""
import sys,io,json,math,copy,hashlib
from pathlib import Path
T=Path(__file__).resolve().parent;sys.path.insert(0,str(T))
import numpy as np
from animation_retarget import target_skeleton,multiply,inverse,unit,rotate
from s3py.helpers import FNV32
from s3py.animation import ClipResource
from clip_verify import read_clip
from restore_hand_orientation_0369 import local
import twist_helpers_03615 as twist
RIG={'a':target_skeleton('auRig.rig'),'c':target_skeleton('cuRig.rig')}
X=np.array([1.,0,0])
def age_of(name):return 'c' if Path(name).name.startswith('c_') else 'a'
def aa(axis,deg):
 h=math.radians(deg)/2;return np.array([axis[0]*math.sin(h),axis[1]*math.sin(h),axis[2]*math.sin(h),math.cos(h)])
def angle(a,b):return math.degrees(math.acos(float(np.clip(np.dot(a,b)/np.linalg.norm(a)/np.linalg.norm(b),-1,1))))
def twist_about(q,axis):
 p=float(np.dot(np.array(q[:3],float),axis));return math.degrees(2*math.atan2(p,float(q[3])))
def write(raw,rots,poss=None):
 """Replace per-frame local orientations (and positions) of the given bones; missing/short tracks get full length."""
 res=ClipResource();res.read(io.BytesIO(raw))
 template=max((t for t in res.clip.tracks if t.orientations is not None),key=lambda t:len(t.orientations.frames));n=len(template.orientations.frames)
 by={t.track_key:t for t in res.clip.tracks}
 for bone,qs in rots.items():
  assert len(qs)==n,(bone,len(qs),n);key=FNV32.hash(bone);t=by.get(key)
  if t is None:
   t=copy.deepcopy(template);t.track_key=key;t.curves={};res.clip.tracks.append(t);by[key]=t
  if t.orientations is None or len(t.orientations.frames)!=n:t.orientations=copy.deepcopy(template.orientations)
  last=None
  for fr,q in zip(t.orientations.frames,qs):
   q=unit(np.array(q,float))
   if last is not None and np.dot(last,q)<0:q=-q
   fr.data=[float(x) for x in q];last=q
 for bone,ps in (poss or {}).items():
  t=by[FNV32.hash(bone)];assert t.positions is not None and len(t.positions.frames)==n,bone
  for fr,p in zip(t.positions.frames,ps):fr.data=[float(x) for x in p]
 b=io.BytesIO();res.write(b);return b.getvalue()
def frames(raw):
 r=ClipResource();r.read(io.BytesIO(raw));return max(len(t.orientations.frames) for t in r.clip.tracks if t.orientations is not None)
def hinge_side(sk,l,s,phi_prev):
 U,F,H='b__%s_UpperArm__'%s,'b__%s_Forearm__'%s,'b__%s_Hand__'%s;parent=sk.bones[U]['parent']
 w=sk.world(l);S,E,W=(np.array(w[b][0],float) for b in (U,F,H));Qp,Qu,Qh=(np.array(w[b][1],float) for b in (parent,U,H))
 B=sk.bind()[F][1];h=unit(np.array(l[H][0],float));u=unit(E-S);dst=unit(W-E);beta=angle(u,dst)
 def d(phi,qu=Qu):return rotate(multiply(multiply(qu,B),aa(X,phi)),h)
 g=lambda phi:angle(u,d(phi))-beta
 phi0=twist_about(multiply(inverse(B),np.array(l[F][1],float)),X)
 grid=np.arange(-180,181,1.0);vals=[g(p) for p in grid];roots=[]
 for i in range(len(grid)-1):
  a,b=grid[i],grid[i+1];fa,fb=vals[i],vals[i+1]
  if fa==0:roots.append(a)
  elif fa*fb<0:
   for _ in range(40):
    m=(a+b)/2;fm=g(m)
    if fa*fm<=0:b=m
    else:a,fa=m,fm
   roots.append((a+b)/2)
 if not roots:roots=[grid[int(np.argmin(np.abs(vals)))]]
 ref=phi_prev if phi_prev is not None else phi0
 phi=min(roots,key=lambda r:abs(r-ref))
 v1=d(phi);a1=v1-np.dot(v1,u)*u;b1=dst-np.dot(dst,u)*u
 alpha=0. if np.linalg.norm(a1)<1e-6 or np.linalg.norm(b1)<1e-6 else math.degrees(math.atan2(float(np.dot(u,np.cross(a1,b1))),float(np.dot(a1,b1))))
 Qu2=unit(multiply(aa(u,alpha),Qu));lU=unit(multiply(inverse(Qp),Qu2));lF=unit(multiply(B,aa(X,phi)));lH=unit(multiply(inverse(multiply(Qu2,lF)),Qh))
 # verification: wrist position and hand orientation exact
 l2=dict(l);l2[U]=(l[U][0],lU);l2[F]=(l[F][0],lF);l2[H]=(l[H][0],lH);w2=sk.world(l2)
 err=float(np.linalg.norm(np.array(w2[H][0])-W));rot=2*math.degrees(math.acos(min(1,abs(float(np.dot(unit(np.array(w2[H][1])),unit(Qh)))))))
 eerr=float(np.linalg.norm(np.array(w2[F][0])-E))
 return (lU,lF,lH),phi,dict(wrist_mm=err*1000,elbow_mm=eerr*1000,hand_deg=rot,alpha=alpha,off=angle(np.array([0,0,1.]),np.array([0,0,1.])))
def hinge(raw,age):
 sk=RIG[age];c=read_clip(raw);n=frames(raw);rots={};stats={}
 for s in 'LR':
  U,F,H='b__%s_UpperArm__'%s,'b__%s_Forearm__'%s,'b__%s_Hand__'%s;rots[U],rots[F],rots[H]=[],[],[];prev=None;worst=dict(wrist_mm=0,elbow_mm=0,hand_deg=0,alpha=0)
  for f in range(n):
   (lU,lF,lH),prev,st=hinge_side(sk,local(sk,c,f),s,prev)
   rots[U].append(lU);rots[F].append(lF);rots[H].append(lH)
   for k in ('wrist_mm','elbow_mm','hand_deg'):worst[k]=max(worst[k],st[k])
   worst['alpha']=max(worst['alpha'],abs(st['alpha']))
  stats[s]={k:round(v,3) for k,v in worst.items()}
 return write(raw,rots),stats
LEG=('_Thigh','_Calf','_Foot','_Toe')
def leg_bones(sk):return [n for n in sk.names if any(k in n for k in LEG) and 'slot' not in n and 'Target' not in n]
def copy_legs(raw,src_raw,age):
 sk=RIG[age];src=local(sk,read_clip(src_raw),0);n=frames(raw)
 return write(raw,{b:[src[b][1]]*n for b in leg_bones(sk)})
def reverse_from(raw,src_raw,age):
 """raw's events/actor/frames, body = src played backwards (same frame count)."""
 sk=RIG[age];c=read_clip(src_raw);n=frames(raw);assert frames(src_raw)==n
 r=ClipResource();r.read(io.BytesIO(src_raw));keys={t.track_key for t in r.clip.tracks if t.orientations is not None}
 bones=[b for b in sk.names if FNV32.hash(b) in keys];poses=[local(sk,c,n-1-f) for f in range(n)]
 rr=ClipResource();rr.read(io.BytesIO(raw));pos_keys={t.track_key for t in rr.clip.tracks if t.positions is not None and len(t.positions.frames)==n}
 return write(raw,{b:[p[b][1] for p in poses] for b in bones},{b:[p[b][0] for p in poses] for b in sk.names if FNV32.hash(b) in pos_keys})
def slerp(a,b,t):
 a=unit(np.array(a,float));b=unit(np.array(b,float))
 if np.dot(a,b)<0:b=-b
 d=float(np.clip(np.dot(a,b),-1,1))
 if d>0.9995:return unit(a+(b-a)*t)
 th=math.acos(d);return unit((math.sin((1-t)*th)*a+math.sin(t*th)*b)/math.sin(th))
def rebuild_child_bar_glass(bar_raw,table_raw,barmenu_raw):
 sk=RIG['c'];ct=read_clip(table_raw);n=frames(bar_raw);nt=frames(table_raw)
 keys=set()
 for raw in (bar_raw,table_raw):
  r=ClipResource();r.read(io.BytesIO(raw));keys|={t.track_key for t in r.clip.tracks if t.orientations is not None}
 bones=[b for b in sk.names if FNV32.hash(b) in keys];tl=[local(sk,ct,f) for f in range(nt)]
 menu=local(sk,read_clip(barmenu_raw),0);dy=float(menu['b__ROOT_bind__'][0][1]-tl[0]['b__ROOT_bind__'][0][1])
 rots={b:[] for b in bones};root=[]
 for f in range(n):
  x=f*(nt-1)/(n-1) if n>1 else 0;i=min(int(x),nt-2) if nt>1 else 0;u=x-i;A,Bp=tl[i],tl[min(i+1,nt-1)]
  for b in bones:rots[b].append(slerp(A[b][1],Bp[b][1],u))
  p=np.array(A['b__ROOT_bind__'][0],float)*(1-u)+np.array(Bp['b__ROOT_bind__'][0],float)*u;p[1]+=dy;root.append(p)
 for b in leg_bones(sk):rots[b]=[menu[b][1]]*n
 return write(bar_raw,rots,{'b__ROOT_bind__':root})
def contract(raw):
 r=ClipResource();r.read(io.BytesIO(raw))
 return (sorted((e.id,round(e.time_code,3)) for e in r.event_table.events),r.actor_name,r.clip.max_frame_count)
MENU=['restaurantMenu_pullout_x','restaurantMenu_loop_x','restaurantMenu_putawayReversed_x']
if __name__=='__main__':
 src,out=Path(sys.argv[1]),Path(sys.argv[2]);out.mkdir(parents=True,exist_ok=True);rows=[]
 for p in sorted(src.glob('*.clip')):
  name=p.stem;age=age_of(p.name);raw=p.read_bytes();new=raw;steps=[]
  if name=='a_elanvrOFB_restaurantMenu_putawayReversed_bar_x':
   new=reverse_from(new,(src/'a_elanvrOFB_restaurantMenu_pullout_bar_x.clip').read_bytes(),age);steps.append('reversed_pullout_bar')
  if name.startswith('c_elanvrOFB_glasswareBlueGlass_drinkDN_') and name.endswith('_bar_x'):
   tab=src/(name[:-len('_bar_x')]+'_x.clip');new=rebuild_child_bar_glass(new,tab.read_bytes(),(src/'c_elanvrOFB_restaurantMenu_loop_bar_x.clip').read_bytes());steps.append('child_bar_from_table_glass')
  if any(name.endswith(m) for m in MENU):
   new=copy_legs(new,(src/('%s_elanvrOFB_glasswareBlueGlass_drinkDN_start_x.clip'%age)).read_bytes(),age);steps.append('legs_from_glass_start')
  new,hs=hinge(new,age);steps.append('hinge_elbows')
  new,tw=twist.apply(new,age);steps.append('twist_helpers')
  assert contract(new)==contract(raw),('event/actor/frames contract',name)
  (out/p.name).write_bytes(new)
  rows.append(dict(name=name,source=str(p),source_sha256=hashlib.sha256(raw).hexdigest(),sha256=hashlib.sha256(new).hexdigest(),frames=tw['frames'],steps=steps,hinge=hs,twist=tw['twist'],added_tracks=tw['added_tracks']))
  print('%-58s %-40s wrist/elbow err mm L %.2f/%.2f R %.2f/%.2f hand deg %.2f/%.2f'%(name[:58],','.join(s[:6] for s in steps),hs['L']['wrist_mm'],hs['L']['elbow_mm'],hs['R']['wrist_mm'],hs['R']['elbow_mm'],hs['L']['hand_deg'],hs['R']['hand_deg']))
 (out/'twist_helpers.json').write_text(json.dumps(rows,indent=1)+'\n',encoding='utf8')
