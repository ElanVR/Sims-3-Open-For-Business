"""Side-by-side 3D renders of converted scenes: original TS2 Sim vs TS3 Sim.

Both sides use real game meshes with their own skin weights. The TS2 side is
the original ANIM (IK solved) on the original skeleton; the TS3 side is the
shipped CLIP decoded on the native rig, drawn with a depth buffer.
Not a game capture: the native blender, facial overlays and routing are not run.

usage: render_scene_3d.py <scene dir> <animation dir> <out dir> [name filter] [columns] [t0,t1 seconds]
"""
import sys,io,json,concurrent.futures
from pathlib import Path
T=Path(__file__).resolve().parent;sys.path[:0]=[str(T),str(T.parent)]
import numpy as np
VIEWS=(15,-50) # degrees around the pair: side, and over one shoulder
SIMS2='D:/SteamLibrary/steamapps/common/The Sims 2 Legacy Collection/Base/TSData/Res/Sims3D/Sims03.package'
CACHE=Path('D:/TS3_Modding_Build/OFB/elanvr_0_40_10/render3d')
WEAR2={'xa':['amBodyServer','amFace','amHairCloseCrop'],'ya':['afBodyServer','afFace','afHairRound'],'xc':['cuBodyPuffyPJ','cuFace','cuHairShocked']}
WEAR3={'xa':['amBodyChefsJacket','amShoesAnkleALowHeelRound00_loaferSuede','amFace','amHairShortNerd'],'ya':['afBodyDressSunbelt','afShoesAnkleALowFlatRound01_sneakerTennisCanvas','afFace','afHairBunLoose'],'xc':['cuBodyNewsBoy','cuShoesSneaker','cuFace','cuHairBurn']}
WEAR2['xp']=['puBodySleeper','puFace','puHairSimple'];WEAR3['xp']=['puBodySleeper','puShoesSleeper','puFace','puHairShortAfro']
TODDLER='D:/TS3_Modding_Build/OFB/workbenches_0_35_0/research/toddler/'
for wear in(WEAR2,WEAR3):wear['yc']=wear['xc']
def matrix(q):
 x,y,z,w=q;return np.array([[1-2*(y*y+z*z),2*(x*y-z*w),2*(x*z+y*w)],[2*(x*y+z*w),1-2*(x*x+z*z),2*(y*z-x*w)],[2*(x*z-y*w),2*(y*z+x*w),1-2*(x*x+y*y)]])
def skin(verts,index,weight,frames):
 """index: (n,k) rows into frames, a list of (R,p) already bind-relative."""
 R=np.array([f[0]for f in frames]);p=np.array([f[1]for f in frames]);out=np.zeros_like(verts)
 for k in range(index.shape[1]):i=index[:,k];out+=weight[:,k:k+1]*(np.einsum('nij,nj->ni',R[i],verts)+p[i])
 return out
_t2={}
def mesh2(name,cres):
 if name in _t2:return _t2[name]
 from animation_retarget import load_resource,RESEARCH
 f=CACHE/(name+'.gmdc')
 if not f.exists():
  from ts2_reader import Package
  p=Package(SIMS2);n=json.loads((CACHE/'ts2_gmdc_names.json').read_text());key=next(v for k,v in n.items()if k.lstrip('!"#$%&\'')==name+'_tslocator_gmdc')
  f.write_bytes(p.read(next(e for e in p.entries if list(e[:4])==key)))
 g=load_resource(str(f),0).nodes[0].geometry;r=load_resource(str(RESEARCH/cres),0);bone={n.T_bone_index:n.obj_string for n in r.nodes if hasattr(n,'T_loc')and n.obj_string};parts=[]
 for ix in g.index_groups:
  if 'shadow'in ix.name.lower():continue
  d=g.data_groups[ix.data_group_index];V=np.array(d.vertices);k=max(len(b)for b in d.bones);I=np.zeros((len(V),k),int);W=np.zeros((len(V),k))
  for i,(b,w)in enumerate(zip(d.bones,d.weights)):
   b=[j for j in b if j!=255];w=list(w)[:len(b)];w+=[max(0,1-sum(w))]*(len(b)-len(w));s=sum(w)or 1
   I[i,:len(b)]=b;W[i,:len(b)]=np.array(w)/s
  parts.append(dict(V=V,I=I,W=W,F=np.array(ix.indices),bones=[(bone[b],g.inverse_transforms[b])for b in ix.bones]))
 _t2[name]=parts;return parts
def body2(kind,world,cres):
 out=[]
 for n in WEAR2[kind]:
  for m in mesh2(n,cres):
   fr=[]
   for bone,(q,t)in m['bones']:
    P,Q=world[bone];R=matrix(Q);fr.append((R@matrix(q),R@np.array(t)+P))
   out.append((skin(m['V'],m['I'],m['W'],fr),m['F'],tint(n)))
 return out
_t3={}
def mesh3(n):
 """A mesh and its numbered parts: a face is split into eyes, lashes and skin."""
 if n not in _t3:
  import ts3_geom_reader as geom
  geom._load();name=next(n+x for x in('_lod1','_lod2')if n+x in geom._names)
  _t3[n]=[geom.by_name(name+x)for x in('','_1','_2')if name+x in geom._names and geom._names[name+x]in geom._index]
 return _t3[n]
def tint(n):return'skin'if'Face'in n else'hair'if'Hair'in n else'cloth'
def body3(kind,rig,world):
 from s3py.helpers import FNV32
 bind=rig.world(rig.bind());names={FNV32.hash(n):n for n in rig.names};out=[]
 for n in WEAR3[kind]:
  for m in mesh3(n):
   fr=[]
   for h in m['bone_hashes']:
    b=names.get(h,'b__Head__');bp,bq=bind[b];P,Q=world[b];R=matrix(Q)@matrix(bq).T;fr.append((R,P-R@bp))
   out.append((skin(m['positions'],np.minimum(m['bones'],len(fr)-1),m['weights'],fr),m['faces'],tint(n)))
 return out
def tool2(anims,name,world,t,stem='accessorytoolsscrewdriver'):
 """The original accessory on the original hand grip."""
 import build_workbench_animations_0350 as motion,build_business_scenes_0340 as b
 from animation_retarget import source_pose,load_resource,rotate,multiply
 rig,index=motion.skeleton(motion.BY[stem+'_cres']);an=b.read_anim(Path(anims)/(name+'_anim.bin'));w=rig.world(source_pose(rig,an,min(t,an['duration_ms']),False)[0]);out=[];gp,gq=world['r_hand_grip']
 g=load_resource(str(next(v for k,v in motion.BY.items()if k.startswith(stem)and k.endswith('_gmdc'))),0).nodes[0].geometry
 for ix in g.index_groups:
  if'shadow'in ix.name.lower():continue
  d=g.data_groups[ix.data_group_index];V=np.array(d.vertices)
  if d.bones and ix.bones:
   fr=[]
   for j in ix.bones:P,Q=w[index[j]];q,tr=g.inverse_transforms[j];R=matrix(Q);fr.append((R@matrix(q),R@np.array(tr)+P))
   V=skin(V,np.array([[c if c!=255 else 0 for c in b_][:1]for b_ in d.bones]),np.ones((len(V),1)),fr)
  else:P,Q=w['root_rot'];V=V@matrix(Q).T+P # rigid mesh: named after its bone
  out.append((V@matrix(gq).T+gp,np.array(ix.indices),'p'))
 return out
def bond_for(age,pv):
 if age!='c':return pv.BOND
 from s3py.animation.rig import BoneDelta
 b=BoneDelta();b.read(io.BytesIO(Path('D:/TS3_Modding_Build/OFB/workbenches_0_35_0/research/child_remote/cuBottomShortsPEnormal.bond').read_bytes()));return b
def tool3(row,scene,world,frame,label='WorkbenchScrewdriver',d=Path('D:/TS3_Modding_Build/OFB/workbenches_0_35_0/accessories'),age='a'):
 """The shipped prop, mesh and clip, on the CAS hand slot (BOND offset)."""
 import preview_dining_socials_0363 as pv
 from animation_retarget import rotate,multiply
 from s3py.helpers import FNV32
 from clip_verify import read_clip
 if d not in pv.PROPDIRS:pv.PROPDIRS.append(d)
 hp,hq=world['b__R_Hand__'];dl=bond_for(age,pv).deltas[FNV32.hash('b__R_Hand_slot')];P=hp+rotate(hq,np.array(dl.position));Q=multiply(hq,np.array(dl.orientation))
 return[(np.array(v)@matrix(Q).T+P,f,'p')for v,f in pv.prop_geometry(label,read_clip((Path(scene)/row['file']).read_bytes()),frame)]
def podium(distance,held):
 """The restaurant podium in front of the host; its handset is a mesh of its own, hidden while it is in the hand."""
 out=[]
 for g in json.loads((T.parent/'local_ts3_restaurant_models/HostStand.json').read_text(encoding='utf8')):
  if held and g['name']=='handset':continue
  v=np.array(g['vertices']);out.append((np.stack([v[:,0],v[:,2],-v[:,1]+distance],1),np.array(g['faces']),'p'if g['name']=='handset'else'hair'))
 return out
def toy2(anims,toy,t):
 """The original toy in front of the Sim and facing it, as in TS2."""
 import build_workbench_animations_0350 as motion,build_business_scenes_0340 as b
 from animation_retarget import source_pose,load_resource
 stem=toy['original'].lower();rig,index=motion.skeleton(motion.BY[stem+'_cres']);an=b.read_anim(Path(anims)/(toy['source']+'_anim.bin'));w=rig.world(source_pose(rig,an,min(t,an['duration_ms']),False)[0]);out=[]
 for part in('_tslocator_gmdc','_root_trans_gmdc'):
  g=load_resource(str(motion.BY[stem+part]),0).nodes[0].geometry
  for ix in g.index_groups:
   if'shadow'in ix.name.lower():continue
   d=g.data_groups[ix.data_group_index];V=np.array(d.vertices)
   if d.bones and ix.bones:
    fr=[]
    for j in ix.bones:P,Q=w[index[j]];q,tr=g.inverse_transforms[j];R=matrix(Q);fr.append((R@matrix(q),R@np.array(tr)+P))
    I=np.zeros((len(V),4),int);W=np.zeros((len(V),4))
    for i,(bb,ww)in enumerate(zip(d.bones,d.weights if d.weights else[[1.]]*len(V))):
     bb=[c for c in bb if c!=255];ww=list(ww)[:len(bb)];ww+=[max(0,1-sum(ww))]*(len(bb)-len(ww));s=sum(ww)or 1;I[i,:len(bb)]=bb;W[i,:len(bb)]=np.array(ww)/s
    V=skin(V,I,W,fr)
   else:P,Q=w['root_trans'];V=V@matrix(Q).T+P
   out.append((V*np.array([-1,-1,1])+np.array([0,toy['reach'],0]),np.array(ix.indices),'p'))
 return out
def held(src,an,toy,anims):
 """TS2 contacts with the toy: its bones, turned towards the Sim, become goals of the actor."""
 import copy,build_workbench_animations_0350 as motion,build_business_scenes_0340 as b
 from animation_retarget import Skeleton,source_pose,rotate,multiply
 from build_clothing_animations import high_hash
 rig,_=motion.skeleton(motion.BY[toy['original'].lower()+'_cres']);ob=b.read_anim(Path(anims)/(toy['source']+'_anim.bin'));an=copy.deepcopy(an);names={high_hash(n):n for n in rig.names};turn=np.array([0.,0.,1.,0.]);used=[]
 for c in an['targets'][0]['ik']:
  for g in c['targets']:
   if g['type']==2:n=names[g['bone']];used.append(n);g['type'],g['bone']=1,high_hash('toy:'+n)
 def at(t):
  w=rig.world(source_pose(rig,ob,min(t,ob['duration_ms']),False)[0]);bones=dict(src.bones)
  for n in used:p,q=w[n];bones['toy:'+n]=dict(p=rotate(turn,p)+np.array([0,toy['reach'],0]),q=multiply(turn,q),parent=None)
  return Skeleton(bones)
 return an,at
def toy3(scene,toy,row,frame):
 """The shipped toy with its shipped clip, where the interaction leaves the Sim."""
 import preview_dining_socials_0363 as pv
 from clip_verify import read_clip
 d=CACHE/'props' # CraftJackBox.rig and CraftJackBox.materials.modl (as .modl): the mesh tool cannot read swatch sets
 if d not in pv.PROPDIRS:pv.PROPDIRS.append(d)
 turn=1 if toy.get('behind')else-1
 return[(np.array(v)*np.array([turn,1,turn])+np.array([0,0,toy['reach']]),f,'p')for v,f in pv.prop_geometry(toy['label'],read_clip((Path(scene)/row['file']).read_bytes()),frame)]
def place(role,parts):
 if role=='x':return parts
 return [(v*np.array([-1,1,-1])+np.array([0,0,1.]),f,c)for v,f,c in parts]
def events(path):
 from s3py.animation import ClipResource
 r=ClipResource();r.read(io.BytesIO(Path(path).read_bytes()));return sorted(((e.id,e.time_code)for e in r.event_table.events),key=lambda e:e[1])
def compute(task):
 scene,anims,recipe,columns,span,work=task
 import build_business_scenes_0340 as b,preview_dining_socials_0363 as pv,build_workbench_animations_0350 as motion
 from animation_retarget import COORDINATES,target_skeleton
 from build_workbench_twirl_motion_0350 import dynamic as toddler
 if'p'not in pv.RIG:pv.RIG['p']=target_skeleton(TODDLER+'puRig.rig')
 from clip_verify import read_clip
 C=matrix(COORDINATES);book=json.loads((Path(scene)/'manifest.json').read_text());rows=book.get('converted',[])+book['resources'];info={};data={}
 for a in recipe['actors']:
  an=b.read_anim(Path(anims)/(a['source']+'_anim.bin'))
  if a.get('legs'):from build_transfer_scenes_0410 import layered;an=layered(an,b.read_anim(Path(anims)/(a['legs']+'_anim.bin')))
  info[a['role']]=((toddler if a['source_age']=='p'else b.dynamic)(an,a['source_age']),an,a)
 dur=max(i[1]['duration_ms']for i in info.values());t0,t1=span or(0,dur/1000);times=np.linspace(t0*1000,min(dur,t1*1000),columns);gap=0.
 for role,(src,an,a)in info.items():
  peer=next((v for k,v in info.items()if k!=role),None);peer=peer and peer[:2];row=next(r for r in rows if r['name']==a['clip'])if a.get('clip')else next(r for r in rows if r.get('source')==a['source']and r['name'].split('_'+a['source'].replace('-','_')+'_')[-1].startswith(role))
  clip=read_clip((Path(scene)/row['file']).read_bytes());rig=pv.RIG[a['target_age']];kind=role+a['target_age']
  memory={};last=0;at=lambda t:src
  if recipe.get('toy')and any(g['type']==2 for c in an['targets'][0]['ik']for g in c['targets']):an,at=held(src,an,recipe['toy'],anims)
  for i,t in enumerate(times):
   t=min(t,an['duration_ms'])
   # The IK keeps continuity memory: step through the skipped time coarsely.
   for s in np.arange(last,t,250.):b.pose_at(at(s),an,float(s),peer,memory)
   last=t;sk=at(t);sw=sk.world(b.pose_at(sk,an,float(t),peer,memory)[0]);tw=rig.world(pv.posed(rig,clip,int(round(t*.03))))
   for s in'lr':gap=max(gap,float(np.linalg.norm(C@sw[s+'_hand'][0]-tw['b__'+s.upper()+'_Hand__'][0])))
   two=[(v@C.T,f,c)for v,f,c in body2(kind,sw,TODDLER+'puSkel_controls.cres'if a['source_age']=='p'else('cu'if a['source_age']=='c'else'au')+'Skel_controls.cres')]
   three=body3(kind,rig,tw)
   if recipe.get('toy')and role=='x':two+=[(v@C.T,f,c)for v,f,c in toy2(anims,recipe['toy'],t)];three+=toy3(scene,recipe['toy'],next(r for r in rows if r['name']==recipe['toy']['clip']),int(round(t*.03)))
   if'handset'in recipe:
    base=Path(scene)/'assets'
    if'accessoryphonewallhandset_cres'not in motion.BY:motion.BY.update({r['name'].lower():Path(r['file'])for r in json.loads((base/'assets.json').read_text(encoding='utf8'))})
    shown=recipe['handset']and not recipe['name'].endswith('Answer')
    for ident,when in events(Path(scene)/row['file']):
     if ident in(101,102)and when*1000<=t and recipe['name'].endswith(('Answer','HangUp')):shown=ident==102
    two+=podium(.53,shown);three+=podium(.637,shown)
    if shown:two+=[(v@C.T,f,c)for v,f,c in tool2(anims,'o2a-phoneWall-handset-neutral',sw,t,'accessoryphonewallhandset')];three+=tool3(next(r for r in rows if r['name'].endswith('_handset')),scene,tw,0,'HostHandset',Path(scene)/'prop')
   if recipe.get('basket'):
    base=Path(scene)/'assets'
    if'accessorymarketbasket_cres'not in motion.BY:motion.BY.update({r['name'].lower():Path(r['file'])for r in json.loads((base/'assets.json').read_text(encoding='utf8'))})
    since=t-recipe['shown']*1000;br=next(r for r in rows if r['name']==recipe['basket'])
    if since>=0:two+=[(v@C.T,f,c)for v,f,c in tool2(anims,br['source'],sw,since if recipe['late']else t,'accessorymarketbasket')];three+=tool3(br,scene,tw,int(round(t*.03)),'FoodBasket',Path(scene)/'prop',a['target_age'])
   if recipe.get('tool')and role=='x':
    shown=False
    for ident,at in events(Path(scene)/row['file']):
     if ident in(101,102)and at*1000<=t:shown=ident==101
    if shown:two+=[(v@C.T,f,c)for v,f,c in tool2(anims,recipe['tool'],sw,t)];three+=tool3(next(r for r in rows if r['name'].endswith(recipe['name']+'_tool')),scene,tw,int(round(t*.03)))
   for g,parts in((2,two),(3,three)):
    for j,(v,f,c)in enumerate(place(role,parts)):data[f'{g}_{i}_{role}_{c}{j}_v']=v.astype('f4');data[f'{g}_{i}_{role}_{c}{j}_f']=f.astype('i4')
 out=Path(work)/(recipe['name']+'.npz');np.savez(out,times=times/1000,zoom=recipe.get('zoom',1),middle=.5 if len(recipe['actors'])>1 else .35 if recipe.get('toy')else 0.,**data);return recipe['name'],gap
COLORS={'x':(62,104,176),'y':(178,66,54),'skin':(222,172,138),'hair':(66,44,30),'p':(240,190,30)}
def raster(parts,angle,W=300,H=360,ss=2,scale=2.3,zoom=1.,middle=.5):
 """Depth-buffered solid view. parts: (vertices, faces, colour); Y up."""
 w,h=W*ss,H*ss;scale/=zoom;c=np.array([0,.95/zoom,middle]);r=np.radians(angle);d=np.array([np.cos(r),.16,np.sin(r)]);d/=np.linalg.norm(d)
 right=np.cross([0,1,0],d);right/=np.linalg.norm(right);up=np.cross(d,right);k=h/scale
 yy,xx=np.mgrid[0:h,0:w];ox=(xx+.5-w/2)/k;oy=(h/2-yy-.5)/k;img=np.full((h,w,3),(214,220,230),float);zb=np.full((h,w),-1e9)
 # floor plane with half-metre squares gives contact and distance cues
 P0=c+ox[...,None]*right+oy[...,None]*up;t=-P0[...,1]/d[1];G=P0+t[...,None]*d;on=(abs(G[...,0])<1.6)&(abs(G[...,2]-.5)<1.6);chk=(np.floor(G[...,0]*2)+np.floor(G[...,2]*2))%2;img[on]=np.where(chk[on][:,None]>0,(168,174,182),(184,190,198));zb[on]=t[on]-1e-3
 L=np.array([.35,.8,.2])+d*.6;L/=np.linalg.norm(L)
 for v,f,col in parts:
  n=np.zeros_like(v);fn=np.cross(v[f[:,1]]-v[f[:,0]],v[f[:,2]]-v[f[:,0]])
  for q in range(3):np.add.at(n,f[:,q],fn)
  n/=np.maximum(np.linalg.norm(n,axis=1,keepdims=True),1e-9);q=v-c;S=np.stack([q@right*k+w/2,h/2-q@up*k,q@d],1);shade=.38+.62*np.abs(n@L);col=np.array(col,float)
  for tri in f:
   A,B,C=S[tri];x0,x1=max(0,int(min(A[0],B[0],C[0]))),min(w-1,int(max(A[0],B[0],C[0]))+1);y0,y1=max(0,int(min(A[1],B[1],C[1]))),min(h-1,int(max(A[1],B[1],C[1]))+1)
   den=(B[1]-C[1])*(A[0]-C[0])+(C[0]-B[0])*(A[1]-C[1])
   if x1<x0 or y1<y0 or abs(den)<1e-9:continue
   X=xx[y0:y1+1,x0:x1+1]+.5-C[0];Y=yy[y0:y1+1,x0:x1+1]+.5-C[1];a=((B[1]-C[1])*X+(C[0]-B[0])*Y)/den;b=((C[1]-A[1])*X+(A[0]-C[0])*Y)/den;g=1-a-b;z=a*A[2]+b*B[2]+g*C[2];zz=zb[y0:y1+1,x0:x1+1];m=(a>=-1e-6)&(b>=-1e-6)&(g>=-1e-6)&(z>zz)
   if m.any():zz[m]=z[m];img[y0:y1+1,x0:x1+1][m]=np.clip(a*shade[tri[0]]+b*shade[tri[1]]+g*shade[tri[2]],0,1.1)[m][:,None]*col
 # dark outline at depth steps separates overlapping limbs
 e=np.zeros((h,w),bool);e[:-1]|=abs(np.diff(zb,axis=0))>.045;e[:,:-1]|=abs(np.diff(zb,axis=1))>.045;img[e]*=.45
 return img.reshape(H,ss,W,ss,3).mean((1,3)).clip(0,255).astype('u1')
def paint(task):
 path,g,i,view=task;z=np.load(path);pre=f'{g}_{i}_';keys=[k[:-2]for k in z.files if k.startswith(pre)and k.endswith('_v')];parts=[]
 for k in keys:
  role,c=k.split('_')[2:4];c=c.rstrip('0123456789');parts.append((z[k+'_v'].astype(float),z[k+'_f'],COLORS[role if c=='cloth'else c]))
 return raster(parts,view,zoom=float(z['zoom']),middle=float(z['middle']))
def main():
 from PIL import Image,ImageDraw,ImageFont
 import tempfile
 scene,anims,out=sys.argv[1:4];pick=sys.argv[4]if len(sys.argv)>4 else'';columns=int(sys.argv[5])if len(sys.argv)>5 else 7;span=tuple(map(float,sys.argv[6].split(',')))if len(sys.argv)>6 else None
 out=Path(out);out.mkdir(parents=True,exist_ok=True);recipes=[r for r in json.loads((Path(scene)/'manifest.json').read_text())['recipes']if pick in r['name']and r['actors']]
 with tempfile.TemporaryDirectory()as w:
  with concurrent.futures.ProcessPoolExecutor(max_workers=5)as pool:
   gaps=dict(pool.map(compute,[(scene,anims,r,columns,span,w)for r in recipes]))
   jobs=[(str(Path(w)/(r['name']+'.npz')),g,i,v)for r in recipes for v in VIEWS for g in(2,3)for i in range(columns)];pictures=dict(zip(jobs,pool.map(paint,jobs,chunksize=2)))
  font=ImageFont.truetype('C:/Windows/Fonts/segoeui.ttf',17)
  for q in recipes:
   times=np.load(Path(w)/(q['name']+'.npz'))['times'];sheet=Image.new('RGB',(300*columns,4*360),'white');d=ImageDraw.Draw(sheet)
   for row,(g,v)in enumerate([(g,v)for v in VIEWS for g in(2,3)]):
    for i,t in enumerate(times):
     sheet.paste(Image.fromarray(pictures[str(Path(w)/(q['name']+'.npz')),g,i,v]),(i*300,row*360));d.text((i*300+6,row*360+4),f'TS{g}  {t:.1f}s',font=font,fill='#101820')
   f=out/(q['name']+'_3d.png');sheet.save(f);print(f.name,'max hand difference',round(gaps[q['name']],3))
if __name__=='__main__':main()
