"""0.36.3 D1 ADDITIVE resources: original EP2 FoodSocial gestures (7F1FCAC0).

Never rewrites accepted resources: writes only to local_ts3_dining_socials_0363.
Anim names come from the chair's STR# 0x83 table (base + role*7 + position +
reject, +170 at a counter). TS2 plays left-side positions (relative direction
6/7, 7F1FCAC0:1023) MIRRORED; here that same original curve is reflected in
world space (bind-relative delta, L/R swapped), never re-authored.
"""
from pathlib import Path
import sys,json,hashlib,inspect,copy,struct,math
import numpy as np
T=Path(__file__).resolve().parent;sys.path.insert(0,str(T))
import build_restaurant_completion_assets as base
from build_restaurant_completion_assets import B,obj,motion,materials,scene,fnv
from animation_retarget import rotate,multiply,inverse,unit,source_skeleton,source_pose as retarget_pose
BUILDER_REVISION='d1-r7-child-seat-from-c2c'
P=B/'research/restaurant_parity_0363';D1=P/'d1/animations';O=B/'local_ts3_dining_socials_0363'
BASE_ANIMATION=base.animation;BASE_ORIGINAL=base.original
PROPS={'RestaurantTumbler':('barTumbler_cres','barTumbler_root_rot_gmdc'),
       'RestaurantFork':('utensilFork_cres','utensilFork_root_rot_gmdc'),
       'RestaurantSpoonEat':('utensilSpoon_cres','utensilSpoon_root_rot_gmdc'),
       'RestaurantFlute':('toastFlute_cres','toastFlute_root_rot_gmdc'),
       'RestaurantRingBox':('uuAccessoryrRngBox_cres','uuAccessoryrRngBox_tslocator_gmdc'),
       'RestaurantRing':('afAccessoryEngagementRing_cres','afAccessoryEngagementRing_afaccessoryengagementring_rot_gmdc')}
LABELS={k:v[0] for k,v in PROPS.items()}

# Original SHPE group->material bindings (Objects06 cShape). None = the
# original 'null' material: the group is hidden by default and not exported.
SHPE={'RestaurantTumbler':{'beverage':'bartumbler_liquidred'},'RestaurantFork':{'cakebite':None},'RestaurantSpoonEat':{'food':None}}
# Rigid TS2 meshes without bone lists hang from their GMND bone: root_rot for
# most props, afaccessoryengagementring_rot for the ring (its GMND name).
_src=inspect.getsource(obj.build_one).replace('v=="root_rot"','v in ("root_rot","afaccessoryengagementring_rot")')
exec(_src,obj.__dict__)
_BUILD_ONE=obj.build_one
def build_one(label,*a,**k):
 rec=_BUILD_ONE(label,*a,**k);m=SHPE.get(label)
 if m:
  path=O/(label+'.json');groups=json.loads(path.read_text());kept=[]
  for g in groups:
   if g['name'] in m:
    if m[g['name']] is None:continue
    g['name']=m[g['name']]
   kept.append(g)
  path.write_text(json.dumps(kept))
 return rec
obj.build_one=build_one
def original(name):
 rows=json.loads((P/'assets/assets.json').read_text());found=next((r for r in rows if r['name'].lower()==name.lower()),None)
 return P/'assets'/found['file'] if found else BASE_ORIGINAL(name)

def synthetic_bind(name,duration):
 # TS2 Animate Object with an absent ANIM leaves the new object in its bind pose.
 return dict(name=name,duration_ms=duration,targets=[dict(name='bind',channels=[],ik=[])],events=[])

class Shifted:
 def __init__(self,parts,channel):self.parts=parts;self.channel=channel
 def sample(self,t):
  for start,end,comp in self.parts:
   if t<end or comp is self.parts[-1][2]:return comp.sample(max(0.,t-start))
  return self.parts[-1][2].sample(t)
def concat(name,sources):
 # Original sequential Animate Sim nodes (102A nodes 19/21/23/25): one clip.
 anims=[animation(n)for n in sources];out=copy.copy(anims[0]);out['name']=name;out['events']=[];t0=0.;spans=[]
 for a in anims:
  spans.append((t0,t0+a['duration_ms'],a));out['events']+=[dict(e,time_ms=e['time_ms']+t0)for e in a['events']];t0+=a['duration_ms']
 out['duration_ms']=t0;target=dict(anims[0]['targets'][0]);channels=[]
 for c in anims[0]['targets'][0]['channels']:
  key=(c['name'],c['attribute']);comps=[]
  for i in range(len(c['components'])):
   parts=[]
   for start,end,a in spans:
    m=next((x for x in a['targets'][0]['channels']if(x['name'],x['attribute'])==key and len(x['components'])>i),None)
    parts.append((start,end,(m or c)['components'][i]))
   comps.append(Shifted(parts,key))
  channels.append(dict(c,components=comps))
 target['channels']=channels;out['targets']=[target]+anims[0]['targets'][1:];return out
# ---- Seated base layer ---------------------------------------------------
# Every 7F1FCAC0/7FECE1E3 social ANIM is an upper-body overlay: no leg FK,
# and the toast/hold-hands ones not even pelvis/root. TS2 plays them over the
# seated idle, whose pelvis/root and foot IK keep the Sim on the chair. Compose
# that original base for every channel/foot chain the social does not author.
SOCIAL_KEYS=('soc-dining-','react-dining-','toastingGlass-toast-seated','chairBooth-cuddle','chairBooth-loveTalk','chairBooth-hotSmooch')
class Const:
 def __init__(self,c,t):self.v=c.sample(t)
 def sample(self,t):return self.v
def role_age(name):
 pre=name.split('-',1)[0]
 if len(pre)==3 and pre[1]=='2':
  x=any('-'+r[0] in name for r in ROLES) or 'toastingGlass' in name
  return pre[0] if x else pre[2]
 return pre[0]
def seat_base(name,anim):
 age=role_age(name);bar='-bar' in name
 src=('c2o-barstool-idle-breathe'if bar else'c2o-chairLiving-idle-sitFwd-breath')if age=='c'else('a2o-barstool-idle-breathe'if bar else'a2o-chairDining-idle-breathe')
 b=scene.decode((P/'animations'/(src+'_anim.bin')).read_bytes());t=dict(anim['targets'][0]);bt=b['targets'][0]
 # Child roles stored in adult-rooted files (a2c throwee, c2a thrower) carry
 # adult-sized foot goals that drag the child's pelvis 14 cm below the
 # accepted seated height (0.60 m); use the child seated base feet instead.
 replaced=False
 if age=='c' and t['name']=='auskel':
  replaced=True
  cn={c['crc']:c['name']for c in t['channels']}
  t['ik']=[ch for ch in t['ik']if 'foot' not in str(cn.get(ch['targets'][0]['translation'],''))]
  t['channels']=[c for c in t['channels']if 'foot' not in c['name']or c['name'].endswith(('_foot','_toe'))]
  # Same scene, same position/result, authored for two children (c2c): its
  # child foot goals are the original reference for a seated child.
  donor='c2c-'+name.split('-',1)[1]
  for f in D1.glob('*_anim.bin'):
   if f.name.lower()==(donor+'_anim.bin').lower():
    dt=scene.decode(f.read_bytes())['targets'][0];dn={c['crc']:c['name']for c in dt['channels']}
    # Root/pelvis placement of these files is adult-sized as well: take the
    # child seat placement from the same c2c scene, keep this role's torso/arms.
    t['channels']=[c for c in t['channels']if c['name']not in('root_trans','root_rot','pelvis','cuskel','auskel')]
    t['channels']+= [c for c in dt['channels']if c['name']in('root_trans','root_rot','pelvis')]
    t['channels']+= [c for c in dt['channels']if 'foot' in c['name']and not c['name'].endswith(('_foot','_toe'))]
    t['ik']+= [ch for ch in dt['ik']if 'foot' in str(dn.get(ch['targets'][0]['translation'],''))]
    break
 have={(c['name'],c['attribute'])for c in t['channels']};added=[]
 for c in bt['channels']:
  if (c['name'],c['attribute'])in have or c['attribute'] not in(0,1):continue
  added.append(dict(c,components=[Const(v,0.)for v in c['components']]))
 names={c['crc']:c['name']for c in bt['channels']};own={c['crc']:c['name']for c in t['channels']}
 owned={own.get(ch['targets'][0]['translation'])for ch in t['ik']}
 feet=[ch for ch in bt['ik']if 'foot' in str(names.get(ch['targets'][0]['translation'],''))and names.get(ch['targets'][0]['translation'])not in owned]
 if not added and not feet and not replaced:return anim
 t['channels']=list(t['channels'])+added;t['ik']=list(t['ik'])+feet
 a=dict(anim);a['targets']=[t]+anim['targets'][1:];a['seat_base']=src;return a
def animation(name):
 if name.startswith('a2o-toastingGlass-toast-seated-listen-sequence'):
  bar=name.endswith('-bar')
  return concat(name,['a2o-toastingGlass-toast-seated-listen-start'+('-bar'if bar else''),'a2o-toastingGlass-toast-seated-listen-loop1','a2o-toastingGlass-toast-seated-listen-loop2','a2o-toastingGlass-toast-seated-listen-stop'])
 if name.endswith('-mirrored'):
  a=dict(animation(name[:-len('-mirrored')]));a['mirror']=True;a['name']=name;return a
 for pair in('-froma2c','-fromc2a','-fromc2c'):
  if pair in name:
   a=dict(animation(name.replace(pair,'')));a['name']=name;return a
 if name.endswith('-childskel')or name.endswith('-adultskel'):
  child=name.endswith('-childskel');a=animation(name[:-len('-childskel')])
  # Paired a2c/c2a/c2c originals name the root of the OTHER age in some
  # actor files; rename to the target role's real CRES root (cuskel/auskel).
  frm,to=('auskel','cuskel')if child else('cuskel','auskel')
  if a['targets'][0]['name']==frm:a=rename_root(a,frm,to)
  a=dict(a);a['name']=name;return a
 if name.startswith('o2a-bindpose-'):
  label,dur=name[len('o2a-bindpose-'):].split('-D');return synthetic_bind(name,int(dur))
 for folder in (D1,P/'animations'):
  path=folder/(name+'_anim.bin')
  if path.exists():
   a=scene.decode(path.read_bytes());a['name']=name
   if folder==D1 and any(k in name for k in SOCIAL_KEYS):a=seat_base(name,a)
   return a
 # Case variants present in originals (e.g. 'Side' in some child rejects).
 for f in D1.glob('*_anim.bin'):
  if f.name.lower()==(name+'_anim.bin').lower():
   a=scene.decode(f.read_bytes());a['name']=name
   if any(k in name for k in SOCIAL_KEYS):a=seat_base(name,a)
   return a
 return BASE_ANIMATION(name)

def rename_root(anim,frm,to):
 a=copy.deepcopy(anim)
 for target in a['targets']:
  if target['name']==frm:target['name']=to
  for channel in target['channels']:
   if channel['name']==frm:channel['name']=to;channel['crc']=scene.crc(to)
 return a
def other(n,names):
 for a,b in(('l_','r_'),('r_','l_')):
  if n.startswith(a)and(b+n[2:])in names:return b+n[2:]
 return n
def mirror_pose(sk,pose):
 # TS2 skeleton space: X is lateral (l_ negative, r_ positive). Reflect the
 # world transforms across X=0 with bind compensation and swap sides.
 names=set(pose);bind=sk.world(sk.bind());world=sk.world(pose);out={}
 for n in pose:
  m=other(n,names);pm,qm=world[m];qbm=bind[m][1];qbn=bind[n][1]
  d=multiply(qm,inverse(qbm));md=np.array([d[0],-d[1],-d[2],d[3]])
  out[n]=(np.array([-pm[0],pm[1],pm[2]]),unit(multiply(md,qbn)))
 local={}
 for n in pose:
  parent=sk.bones[n]['parent'];p,q=out[n]
  if parent and parent in out:
   pp,pq=out[parent];local[n]=(rotate(inverse(pq),p-pp),unit(multiply(inverse(pq),q)))
  else:local[n]=(p,q)
 return local

def sided_ik(anim):
 # Chains whose controller has no l_/r_ side (e.g. a held-hand controller)
 # reference the partner; keep the original FK for them.
 t=anim['targets'][0];names={c['crc']:c['name']for c in t['channels']}
 keep=[c for c in t['ik']if str(names.get(c['targets'][0]['translation'],'')).startswith(('l_','r_'))]
 if len(keep)==len(t['ik']):return anim
 a=dict(anim);a['targets']=[dict(t,ik=keep)]+anim['targets'][1:];return a
# ---- Original paired IK (7F1FCAC0 scenes) -------------------------------
# The arm FK of these ANIMs is not authored: hands are driven by handcontrol
# goals in model space (type 0), on the Sim's own body (type 1: thighs,
# spine0, mouth/head grip) or on the PARTNER's body (type 2: shoulder, hip,
# thigh, mouth, hand). Type 2 is resolved from the partner's original ANIM
# placed as TS2 does (7F1FCAC0:1023): across = 2 tiles ahead facing back,
# 45cw = front-right diagonal facing the table, side = 1 tile to the right.
ROLES=[('kisser','kissee'),('thrower','throwee'),('feeder','feedee'),('stealer','stealee'),('proposer','proposee'),('holder','holdee'),('cuddler','cuddlee'),('talker','talkee'),('smoocher','smoochee')]
SUFFIXES=('-mirrored','-childskel','-adultskel','-froma2c','-fromc2a','-fromc2c')
FALLBACK=[]
def base_name(name):
 for sfx in SUFFIXES:name=name.replace(sfx,'')
 return name
def partner_of(name):
 for a,b in ROLES:
  for x,y in((a,b),(b,a)):
   if '-'+x in name:return name.replace('-'+x,'-'+y)
 return None
def zq(deg):r=math.radians(deg)/2;return np.array([0.,0.,math.sin(r),math.cos(r)])
def ts2_layout(name):
 # TS2 model space: +X right, +Y forward, +Z up.
 if '-across' in name or ('throwFood-accept' in name or 'throwFood-reject' in name):return np.array([0.,2.,0.]),zq(180)
 if '-45cw' in name:return np.array([1.,1.,0.]),zq(90)
 return np.array([1.,0.,0.]),zq(0)   # side / booth: right neighbour, same facing
_SRC={}
def src_skeleton(age):
 if age not in _SRC:_SRC[age]=source_skeleton('cuSkel_controls.cres'if age=='c'else'auSkel_controls.cres')
 return _SRC[age]
_ORIG_EXTERNAL=scene.external
def d1_external(name,time,bodyworld=None):
 b=base_name(name);other=partner_of(b)
 if other is None or not exists(other):return _ORIG_EXTERNAL(name,time,bodyworld)
 pre=b.split('-',1)[0];page='c' if pre[2:3]=='c' and b.endswith(tuple(['-'+r[0] for r in ROLES]+['-'+r[1] for r in ROLES]))==False else None
 # age of the partner: second letter of the pair prefix when the actor is x.
 roles_x=[r[0] for r in ROLES];is_x=any('-'+r in b for r in roles_x)
 page=(pre[2] if is_x else pre[0]) if pre[1]=='2' else 'a'
 sk=src_skeleton(page);a=animation(other)
 if a['targets'][0]['name']!=('cuskel'if page=='c'else'auskel'):a=rename_root(a,a['targets'][0]['name'],'cuskel'if page=='c'else'auskel')
 pose,_=retarget_pose(sk,a,min(time,a['duration_ms']),False);world=sk.world(pose)
 pos,q=ts2_layout(b)
 return {scene.crc(n):(pos+rotate(q,v[0]),unit(multiply(q,v[1])))for n,v in world.items()}
scene.external=d1_external
def pose(skeleton,anim,time,ik=True):
 anim=sided_ik(anim)
 if not ik:result=base.pose(skeleton,anim,time,False)
 else:
  try:result=scene.source_pose(skeleton,anim,time,True)
  except (ValueError,KeyError) as ex:
   if anim['name'] not in FALLBACK:FALLBACK.append(anim['name']);print('IK FALLBACK',anim['name'],ex,flush=True)
   result=retarget_pose(skeleton,anim,time,True)
 if not anim.get('mirror'):return result
 if isinstance(result,tuple):sp,rest=result[0],result[1:];return (mirror_pose(skeleton,sp),)+tuple(rest)
 return mirror_pose(skeleton,result)

RES=[]
def graph(name,actors,states):
 raw=base.finite_graph(motion.graph(name,actors,states));file=name+'.jazz';(O/file).write_bytes(raw)
 RES.append(dict(type=0x02d5df13,group=0,instance=fnv(name),file=file,sha256=hashlib.sha256(raw).hexdigest(),name=name))

def body(src,role,age,mirror):
 # Only rename when the file's root belongs to the other age (keeps the
 # names, and therefore the cache, of every already-correct clip).
 root=animation(src)['targets'][0]['name'];fix='-childskel'if age=='c'and root=='auskel'else'-adultskel'if age=='a'and root=='cuskel'else''
 # body_clip drops the age-pair prefix from the clip name: keep a2c/c2a/c2c
 # originals distinct from a2a ones (different source curves).
 pair=src.split('-',1)[0];tagp='-from'+pair if pair in('a2c','c2a','c2c')else''
 return motion.body_clip(src+tagp+fix+('-mirrored'if mirror else''),role,age=age)

def exists(name):
 return (D1/(name+'_anim.bin')).exists() or any(f.name.lower()==(name+'_anim.bin').lower() for f in D1.glob('*_anim.bin'))

POS=['across','45cw','side']
def variants():
 # (position, mirrored, bar). Counters have no 'across' originals.
 for pos in POS:
  for mir in ([False]if pos=='across'else[False,True]):
   for bar in ([False]if pos=='across'else[False,True]):yield pos,mir,bar

def tag(pos,mir,bar):return {'across':'Across','45cw':'Diag','side':'Side'}[pos]+('Mirror'if mir else'')+('Bar'if bar else'')

def checkpoint():
 (O/'manifest.partial.json').write_text(json.dumps(dict(clips=motion.CLIPS),default=str))
def pair(social,x,y,props=None,ages=(('a','a'),),results=('accept','reject')):
 """x/y: callables (pos,res,bar,ages)->original anim name or None."""
 made=0
 for pos,mir,bar in variants():
  for ax,ay in ages:
   for res in results:
    nx=x(pos,res,bar,(ax,ay));ny=y(pos,res,bar,(ax,ay))
    if not nx or not ny or not exists(nx)or not exists(ny):continue
    dur=max(animation(nx)['duration_ms'],animation(ny)['duration_ms'])
    clips={'x':body(nx,'x',ax,mir),'y':body(ny,'y',ay,mir)}
    if props:
     for actor,(srcname,label,grip) in props(pos,res,bar,dur).items():
      if grip and mir:grip='l_hand_grip'if grip=='r_hand_grip'else'r_hand_grip'
      clips[actor]=motion.object_clip(srcname,label,actor,grip,duration=dur,variant=social+tag(pos,mir,bar)+res.capitalize()+(ax+ay if (ax,ay)!=('a','a')else''))
    name='ElanvrOFBDine'+social+tag(pos,mir,bar)+('Reject'if res=='reject'else'Accept'if res=='accept'else'')+('' if (ax,ay)==('a','a') else ax.upper()+ay.upper())
    graph(name,list(clips),{'Enter':{},'Start':clips,'Exit':{}});made+=1
 checkpoint()
 return made

def suffix(bar):return '-bar'if bar else''
def main():
 O.mkdir(exist_ok=True)
 base.O=O;base.original=original;base.animation=animation;obj.OUT=O;obj.original=original
 materials.O=O;materials.texture=obj.texture
 objects=[]
 # Models need textures; clips/graphs need only the CRES skeleton. Ring props
 # are converted at the end (their texture extraction may still be running).
 for label,(cres,gmdc) in PROPS.items():
  if label.startswith('RestaurantRing'):continue
  rec=base.prop(label,cres,gmdc);objects.append(rec);RES.extend(rec['resources'])
 prior=O/'manifest.json'
 if not prior.exists():prior=O/'manifest.partial.json'
 motion.OUT=O;motion.A=D1;motion.CACHE={c['name']:c for c in json.loads(prior.read_text())['clips']}if prior.exists()else{};motion.CLIPS=[];motion.RESOURCES=[];motion.original=original;motion.source=animation;motion.source_pose=pose
 labels="'Cash':'cashRegisterBills_cres'"+''.join(",'%s':'%s'"%(k,v)for k,v in LABELS.items())
 code=inspect.getsource(motion.object_clip).replace("'Cash':'cashRegisterBills_cres'",labels)
 code=code.replace("details=dict(source=source_name", "raw=add_clip_events(raw,anim);details=dict(source=source_name")
 # The ring box left on the table is authored in the proposer's TS2 scene
 # frame (X right, Y forward, Z up; 0.80 m high), not in a hand: use the scene
 # conversion like the stove clips, never the hand-prop axes.
 code=code.replace("axis=axes(label)","axis=COORDINATES if role=='boxTable' else axes(label)")
 exec(code,motion.__dict__)
 base.configure_bodies()
 motion.CONVERSION_FINGERPRINT=hashlib.sha256((motion.CONVERSION_FINGERPRINT+BUILDER_REVISION).encode()).hexdigest()
 counts={}
 # Blow Kiss (base 3): kisser/kissee x pos x accept/reject.
 counts['BlowKiss']=pair('BlowKiss',lambda p,r,b,a:'a2a-soc-dining-blowKiss-kisser-%s-%s%s'%(p,r,suffix(b)),lambda p,r,b,a:'a2a-soc-dining-blowKiss-kissee-%s-%s%s'%(p,r,suffix(b)))
 # Throw Drink (base 17): no accept/reject variants; tumbler in thrower R hand.
 counts['ThrowDrink']=pair('ThrowDrink',lambda p,r,b,a:'a2a-react-dining-throwDrink-thrower-%s%s'%(p,suffix(b)),lambda p,r,b,a:'a2a-react-dining-throwDrink-throwee-%s%s'%(p,suffix(b)),
  props=lambda p,r,b,d:{'tumbler':('o2a-react-dining-throwDrink-thrower-tumblerPose','RestaurantTumbler','r_hand_grip')},results=('',))
 # Feed A Bite (base 45): utensil in feeder R hand; absent original fork pose -> bind.
 fork=lambda p,r,b,d:{'fork':('o2a-bindpose-fork-D%d'%d,'RestaurantFork','r_hand_grip'),'spoon':('o2a-bindpose-spoon-D%d'%d,'RestaurantSpoonEat','r_hand_grip')}
 counts['FeedBite']=pair('FeedBite',lambda p,r,b,a:'a2a-soc-dining-feedBite-%s-feeder-%s%s'%(p,r,suffix(b)),lambda p,r,b,a:'a2a-soc-dining-feedBite-%s-feedee-%s%s'%(p,r,suffix(b)),props=fork)
 # Steal A Bite (base 60): original stealBite fork pose.
 counts['StealBite']=pair('StealBite',lambda p,r,b,a:'a2a-soc-dining-stealBite-%s-stealer-%s%s'%(p,r,suffix(b)),lambda p,r,b,a:'a2a-soc-dining-stealBite-%s-stealee-%s%s'%(p,r,suffix(b)),
  props=lambda p,r,b,d:{'fork':('o2a-soc-dining-stealBite-forkPose','RestaurantFork','r_hand_grip'),'spoon':('o2a-soc-dining-stealBite-forkPose','RestaurantSpoonEat','r_hand_grip')})
 # Throw Food (base 154): the only food social with child originals.
 def tf(role):
  def f(p,r,b,a):
   pre={('a','a'):'a2a',('a','c'):'a2c',('c','a'):'c2a',('c','c'):'c2c'}[a]
   pos=''if p=='across'else p+'-'
   return '%s-soc-dining-throwFood-%s%s-%s%s'%(pre,pos,'accept-noFoodFight'if r=='accept'else'reject',role,suffix(b))
  return f
 counts['ThrowFood']=pair('ThrowFood',tf('thrower'),tf('throwee'),ages=(('a','a'),('a','c'),('c','a'),('c','c')))
 # Caress Hands (base 90): start, four loops (1038), stop; separate reject.
 n=0
 for pos,mir,bar in variants():
  t=tag(pos,mir,bar)
  def hh(role,part,pos=pos,bar=bar):return 'a2a-soc-dining-holdHand-%s-%s-accept-%s%s'%(role,pos,part,suffix(bar))
  parts=['start','loop1','loop2','loopBreathe','stop']
  if all(exists(hh(r,q))for r in('holder','holdee')for q in parts):
   c={q:{'x':body(hh('holder',q),'x','a',mir),'y':body(hh('holdee',q),'y','a',mir)}for q in parts}
   states={'Enter':{},'Start':c['start']}
   for i,q in enumerate(['loop1','loop2','loopBreathe'],1):states['Loop%dA'%i]=c[q]
   states['End']=c['stop'];states['Exit']={};graph('ElanvrOFBDineHoldHands'+t+'Accept',['x','y'],states);n+=1
  rx='a2a-soc-dining-holdHand-holder-%s-reject%s'%(pos,suffix(bar));ry='a2a-soc-dining-holdHand-holdee-%s-reject%s'%(pos,suffix(bar))
  if exists(rx)and exists(ry):graph('ElanvrOFBDineHoldHands'+t+'Reject',['x','y'],{'Enter':{},'Start':{'x':body(rx,'x','a',mir),'y':body(ry,'y','a',mir)},'Exit':{}});n+=1
 counts['HoldHands']=n
 # Toast (102A): toaster start + 1..3 listeners on the original fixed sequence.
 n=0
 for pos,mir,bar in variants():
  t=tag(pos,mir,bar);src='a2o-toastingGlass-toast-seated-%s-start%s'%(pos,suffix(bar))
  if not exists(src):continue
  dur=animation(src)['duration_ms'];listen='a2o-toastingGlass-toast-seated-listen-sequence'+suffix(bar)
  x=body(src,'x','a',mir);grip='l_hand_grip'if mir else'r_hand_grip'
  fx=motion.object_clip('o2a-toastingGlass-mirror-pose'if mir else'o2a-toastingGlass-pose','RestaurantFlute','fluteX',grip,duration=dur,variant='Toast'+t)
  for result in ['Accept','Reject']:
   for count in (1,2,3):
    roles=['y','z','w'][:count];clips={'x':x,'fluteX':fx}
    for r in roles:
     clips[r]=motion.body_clip(listen,r,age='a')
     clips['flute'+r.upper()]=motion.object_clip('o2a-toastingGlass-pose','RestaurantFlute','flute'+r.upper(),'r_hand_grip',duration=dur,variant='ToastListener'+t)
    graph('ElanvrOFBDineToast'+t+result+'L%d'%count,list(clips),{'Enter':{},'Start':clips,'Exit':{}});n+=1
 counts['Toast']=n
 # Surprise Engagement (1035): ring box / table box / ring props.
 n=0
 for pos,mir,bar in variants():
  t=tag(pos,mir,bar)
  for result in ['accept','reject']:
   nx='a2a-soc-dining-propose-proposer-%s-%s%s'%(pos,result,suffix(bar));ny='a2a-soc-dining-propose-proposee-%s-%s%s'%(pos,result,suffix(bar))
   if not(exists(nx)and exists(ny)):continue
   dur=max(animation(nx)['duration_ms'],animation(ny)['duration_ms']);R,L=('l_hand_grip','r_hand_grip')if mir else('r_hand_grip','l_hand_grip')
   clips={'x':body(nx,'x','a',mir),'y':body(ny,'y','a',mir)};v='Propose'+t+result
   if result=='accept':
    props={'boxHand':('o2a-soc-dining-propose-proposer-%s-accept-ringBox'%pos,R),'boxTable':('o2a-soc-dining-propose-%s-accept-ringBoxTable'%pos,None),
           'boxTarget':('o2a-soc-dining-propose-proposee-%s-accept-ringBox'%pos,L),'ringR':('o2a-soc-dining-propose-proposee-%s-accept-ringRight'%pos,R),'ringL':('o2a-soc-dining-propose-proposee-%s-accept-ringLeft'%pos,L)}
   else:
    props={'boxHand':('o2a-soc-dining-propose-proposer-%s-reject-ringBox-pose1'%pos,R),'boxHand2':('o2a-soc-dining-propose-proposer-%s-reject-ringBox-pose2'%pos,R),'boxTable':('o2a-soc-dining-propose-%s-reject-ringBoxTable'%pos,None)}
   if not all(exists(a)for a,_ in props.values()):continue
   for actor,(srcname,grip) in props.items():
    label='RestaurantRing'if actor.startswith('ring')else'RestaurantRingBox'
    clips[actor]=motion.object_clip(srcname+('-mirrored'if mir and grip is None else''),label,actor,grip,duration=dur,variant=v)
   graph('ElanvrOFBDinePropose'+t+result.capitalize(),list(clips),{'Enter':{},'Start':clips,'Exit':{}});n+=1
 counts['Propose']=n
 # Booth socials (EP2 booth 7FECE1E3) adapted to TS3 double seats: the two
 # diners share one seat object side by side; left partners play mirrored.
 n=0
 for mir in (False,True):
  t='Side'+('Mirror'if mir else'')
  cu=lambda role,part:'a2a-chairBooth-cuddle-%s-%s'%(role,part)
  parts=['accept-start','accept-loop01','accept-loop02','accept-loop03','accept-stop']
  if all(exists(cu(r,q))for r in('cuddler','cuddlee')for q in parts):
   c={q:{'x':body(cu('cuddler',q),'x','a',mir),'y':body(cu('cuddlee',q),'y','a',mir)}for q in parts}
   states={'Enter':{},'Start':c['accept-start'],'Loop1A':c['accept-loop01'],'Loop2A':c['accept-loop02'],'Loop3A':c['accept-loop03'],'End':c['accept-stop'],'Exit':{}}
   graph('ElanvrOFBDineCuddle'+t+'Accept',['x','y'],states);n+=1
  if exists(cu('cuddler','reject-start'))and exists(cu('cuddlee','reject-start')):
   graph('ElanvrOFBDineCuddle'+t+'Reject',['x','y'],{'Enter':{},'Start':{'x':body(cu('cuddler','reject-start'),'x','a',mir),'y':body(cu('cuddlee','reject-start'),'y','a',mir)},'Exit':{}});n+=1
  lt=lambda role,part:'a2a-chairBooth-loveTalk-%s-%s'%(role,part)
  if all(exists(lt(r,q))for r in('talker','talkee')for q in('accept-loop01','accept-loop02')):
   graph('ElanvrOFBDineLoveTalk'+t+'Accept',['x','y'],{'Enter':{},'Start':{'x':body(lt('talker','accept-loop01'),'x','a',mir),'y':body(lt('talkee','accept-loop01'),'y','a',mir)},'Loop1A':{'x':body(lt('talker','accept-loop02'),'x','a',mir),'y':body(lt('talkee','accept-loop02'),'y','a',mir)},'Exit':{}});n+=1
  if exists(lt('talker','reject'))and exists(lt('talkee','reject')):
   graph('ElanvrOFBDineLoveTalk'+t+'Reject',['x','y'],{'Enter':{},'Start':{'x':body(lt('talker','reject'),'x','a',mir),'y':body(lt('talkee','reject'),'y','a',mir)},'Exit':{}});n+=1
  for res in ('accept','reject'):
   hx='a2a-chairBooth-hotSmooch-smoocher-'+res;hy='a2a-chairBooth-hotSmooch-smoochee-'+res
   if exists(hx)and exists(hy):graph('ElanvrOFBDineHotSmooch'+t+res.capitalize(),['x','y'],{'Enter':{},'Start':{'x':body(hx,'x','a',mir),'y':body(hy,'y','a',mir)},'Exit':{}});n+=1
 counts['Booth']=n
 RES.extend(r for r in motion.RESOURCES if not any(x['instance']==r['instance']and x['type']==r['type']for x in RES))
 for label,(cres,gmdc) in PROPS.items():
  if not label.startswith('RestaurantRing'):continue
  base.O=O;obj.OUT=O;materials.O=O
  rec=base.prop(label,cres,gmdc);objects.append(rec);RES.extend(rec['resources'])
 data=struct.pack('<II',1,len(objects))+b''.join(struct.pack('<QQ',fnv(o['name']),o['keys']['OBJD'])for o in objects)
 (O/'DiningSocialProps.ngmp').write_bytes(data);RES.append(dict(type=0xf3a38370,group=0,instance=fnv('Elanvr.OFB.Restaurant.DiningSocials0363.Products'),file='DiningSocialProps.ngmp',sha256=hashlib.sha256(data).hexdigest()))
 keys=[(r['type'],r['group'],r['instance'])for r in RES]
 if len(set(keys))!=len(keys):raise ValueError('Duplicate D1 resource')
 stale=[r['file']for r in RES if hashlib.sha256((O/r['file']).read_bytes()).hexdigest()!=r['sha256']]
 if stale:raise ValueError('Clip file overwritten by another source (name collision): %r'%stale[:5])
 accepted=set()
 for m in [B/'local_ts3_restaurant_completion/manifest.json',B/'local_ts3_restaurant_parity_0363/manifest.json']:
  accepted|={(r['type'],r['group'],r['instance'])for r in json.loads(m.read_text())['resources']}
 clash=[k for k in keys if k in accepted]
 if clash:raise ValueError('D1 must not overwrite existing resources: %r'%clash[:5])
 manifest=dict(version='0.36.3',scope='D1 food socials',ik_fallbacks=FALLBACK,graphs=counts,resources=RES,clips=motion.CLIPS,objects=objects,in_game_tested=False,
  source_policy='Additive. Original EP2 7F1FCAC0 ANIM/CRES/GMDC/TXMT. Mirrored variants reflect the original world pose (TS2 Animate Sim mirror flag).')
 (O/'manifest.json').write_text(json.dumps(manifest,indent=1,default=str));print('D1 resources',len(RES),'clips',len(motion.CLIPS),counts,flush=True)
if __name__=='__main__':main()
