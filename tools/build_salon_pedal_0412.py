"""0.40.12: the salon chair's foot pump moves to the stylist's pumping foot and the stylist holds the backrest.

The original scene pumps with the LEFT foot while the original pump sits at the right rear of the chair, 50 cm away
(chairSalon CRES footpump_rot -135 deg; maker start-2 left toe at (.225,.226), pump at (.722,.281)). The seat brushing
and the haircut fit the shipped stylist position, so the position is right and the pump side is not. Approved by the
user (27/12/2026): the pump turns -90 deg about its own hub (left rear), and the left hand rests on the left edge of
the backrest. The original second goal of that hand (slot_chair_ik, on the chair) was read as an actor-space point by
the 0.28.0 converter, which left the hand in the air; here it is resolved on the chair, mirrored to the pump's side.

Three places move together, as in fix_massage_stones_0372 (an idle object is drawn with its stored vertices): RIG rest
pose, MODL/MLOD vertices + inverse bind, and the pump track of the 20 chair clips. Of the 10 stylist clips only the
left arm and left leg curves change. Everything is patched inside the shipped 0.40.11 resources.
"""
from pathlib import Path
import sys,io,json,math,concurrent.futures,hashlib,struct,subprocess
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B/'tools'),str(B)]
import numpy as np
import build_salon_animations_0280 as s
import preview_dining_socials_0363 as pv
from animation_retarget import COORDINATES,rotate,multiply,inverse,unit,euler,source_pose,Skeleton,solve
from build_clothing_animations import clothing_pose,high_hash
from clip_verify import read_clip
from s3py.animation.rig import SkeletonRig
from s3py.helpers import FNV32
from dbpf import read_index,read_resource
P=Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.40.11/Elanvr_OpenForBusiness_TS3.package');PSHA='0270d8d6b47b8b2734c9d5154f7db6cd31e94256cb97ba744efe46b43590fde7'
OUT=Path('D:/TS3_Modding_Build/OFB/elanvr_0_40_12/salon');WORK=OUT/'work';MODEL=0x81138E6987AB90A3;DONOR=B/'research/retail_0_6/native';TOOL=B/'build/object_tools'
CLIP=0x6B20C4F3;PUMP='footpump_rot';TURN=np.array([0.,-math.sqrt(.5),0.,math.sqrt(.5)]) # about TS3 up
HUB2=s.BIND[PUMP][0];HUB=rotate(COORDINATES,HUB2-s.CENTER)
# TS2 ankle while pumping and the nudge that brings the toe joint over the bar, at (.270,.271)
PLANT={'bad':(np.array([.267,.062]),np.array([.005,.065,0.])),'':(np.array([.192,.083]),np.array([.045,.045,0.]))}
GRIP=np.array([.09,0.,.02]) # the fingers point outwards on this side: bring the palm over the edge
ARM=['b__L_UpperArm__','b__L_Forearm__','b__L_Hand__'];LEG=['b__L_Thigh__','b__L_Calf__','b__L_Foot__']
def sha(b):return hashlib.sha256(b).hexdigest()
def qmat(q):return np.array([rotate(q,e)for e in np.eye(3)]).T
if np.linalg.norm(rotate(TURN,np.array([0.,0.,1.]))-[-1,0,0])>1e-9:TURN=inverse(TURN)
assert np.allclose(rotate(TURN,np.array([0.,0.,1.])),[-1,0,0])and np.allclose(rotate(TURN,np.array([1.,0.,0.])),[0,0,1])
def curves(raw):
 c=12+struct.unpack_from('<I',raw,12)[0];n,=struct.unpack_from('<I',raw,c+24);t,=struct.unpack_from('<I',raw,c+32);out={}
 for i in range(n):
  at=c+t+i*20;ptr,key,off,sc,frames,flags,kind=struct.unpack_from('<IIffHBB',raw,at);out[key,kind]=(at,c+ptr,frames,flags)
 return out
def write_q(data,row,values):
 """Packed 12-bit orientation curve, in place; header range fitted to the new values."""
 at,start,frames,flags=row;assert flags&7==4 and frames==len(values),(flags,frames,len(values));last=None;rows=[]
 for q in values:
  q=unit(np.array(q))
  if last is not None and np.dot(last,q)<0:q=-q
  rows.append(q);last=q
 rows=np.array(rows);lo,hi=min(0.,rows.min()),max(0.,rows.max());off,sc=(lo+hi)/2,(lo-hi)/2 or 1.;struct.pack_into('<ff',data,at+8,off,sc);off,sc=struct.unpack_from('<ff',data,at+8);pos=start
 for i,q in enumerate(rows):
  frame,sign,*words=struct.unpack_from('<HH4H',data,pos);assert frame==i;sign&=~15
  for k,v in enumerate(q):
   n=(v-off)/sc
   if n<0:sign|=1<<k
   words[k]=words[k]&0xf000|min(4095,int(abs(n)*4095+.5))
  struct.pack_into('<HH4H',data,pos,frame,sign,*words);pos+=12
def samples(clip,name):return[np.array(v)for _,v in clip['curves'][FNV32.hash(name),2]]
def smooth(x):x=min(1.,max(0.,x));return x*x*(3-2*x)
def angle(a,b):return 2*math.degrees(math.acos(min(1.,abs(float(np.dot(unit(a),unit(b)))))))
# ---- stylist ----
def stylist(name,chair,frames,fixed):
 """Body poses of build_salon_animations_0280.body; fixed resolves the backrest goal and plants the foot on the pump."""
 anim=s.source(name);ch=s.source(chair);src=s.source_skeleton('auSkel_controls.cres');tgt=s.target_skeleton('auRig.rig');bones=dict(src.bones)
 for c in anim['targets'][0]['channels']:
  n=c['name']
  if n not in bones and'handcontrol'in n and c['attribute']in(0,1):bones[n]=dict(p=np.zeros(3),q=np.array([0.,0.,0.,1.]),parent=n[:-3]if n.endswith('rot')else anim['targets'][0]['name'])
 goal=None;untouched=anim;plant,nudge=PLANT['bad'if'stop-bad'in name else'']
 if fixed:
  import copy
  anim=copy.deepcopy(anim)
  for chain in anim['targets'][0]['ik']:
   for g in chain['targets']:
    if g['type']==2:assert g['bone']==high_hash('slot_chair_ik');g['type'],g['bone'],goal=1,high_hash('backrest'),g
 names={c['crc']:c['name']for c in anim['targets'][0]['channels']};by={(c['name'],c['attribute']):c for c in anim['targets'][0]['channels']};poses=[];report=dict(hand_gap_m=0.,foot_gap_m=0.,hold=[],pump=[]);origin=s.ORIGINS['y'][0]
 for f in range(frames):
  t=min(f*1000/30,anim['duration_ms']);w=0.;b=dict(bones);scene=untouched
  if goal:
   cw=s.CHAIR.world(source_pose(s.CHAIR,ch,min(t,ch['duration_ms']),False)[0]);sp,sq=cw['slot_chair_ik'];rp,rq=cw['chair_rot'];control=names[goal['translation']]
   local=np.array([c.sample(t)for c in by[control,1]['components']]);w=float(np.clip(by[names[goal['contact']],3]['components'][0].sample(t),0,1))
   # Mirrored across the chair's own middle plane, then seen from the actor.
   side=rotate(inverse(rq),sp+rotate(sq,local)-rp);side[0]*=-1;side+=GRIP;wanted=rp+rotate(rq,side)-origin
   b['backrest']=dict(p=wanted-rotate(sq,local),q=sq,parent=None)
   if w>0:scene=anim # the same control also serves the hand-on-chin goal of the bad result
  sk=Skeleton(b);sp,_=clothing_pose(sk,scene,t);root='auskel'if'auskel'in sp else next(n for n,x in src.bones.items()if x['parent']is None)
  p,q=sp[root];sp[root]=(origin+p,q)
  if'backrest'in sp:p,q=sp['backrest'];sp['backrest']=(origin+p,q)
  sw=sk.world(sp);tp,_=s.retarget_physical_feet(sk,tgt,sp);end='b__L_Hand__';hq=tgt.world(tp,(end,))[end][1];sh,el,ha=(sw['l_'+n][0]for n in('upperarm','forearm','hand'));axis=unit(ha-sh);hint=el-sh-axis*np.dot(el-sh,axis)
  if np.linalg.norm(hint)<1e-9:hint=np.array([1.,0.,0.])
  got=solve(tgt,tp,ARM[0],ARM[1],end,rotate(COORDINATES,ha),rotate(COORDINATES,el+unit(hint)*.5),hq)
  if w>.99:report['hand_gap_m']=max(report['hand_gap_m'],float(got['error']),float(np.linalg.norm(ha-origin-wanted)));report['hold'].append(f)
  if fixed:
   near=smooth((.13-np.linalg.norm(sw['l_foot'][0][:2]-plant))/.1)*smooth((sw['l_foot'][0][2]-.095)/.04)
   if near:
    tw=tgt.world(tp);a,k,c=(tw[n]for n in LEG);axis=unit(c[0]-a[0]);hint=k[0]-a[0]-axis*np.dot(k[0]-a[0],axis);g=solve(tgt,tp,*LEG,c[0]+rotate(COORDINATES,nudge)*near,k[0]+unit(hint)*.5,c[1])
    if near>.99:report['pump'].append(f);report['foot_gap_m']=max(report['foot_gap_m'],float(g['error']))
  poses.append({n:tp[n][1]for n in ARM+LEG})
 return poses,report
# ---- chair ----
def chunks(d):
 _,_,_,ext,n=struct.unpack_from('<5I',d);at=20+16*(ext+n);return[struct.unpack_from('<II',d,at+i*8)for i in range(n)]
def model(raw):
 """The pump's 191 vertices (rigid, bone 1 of the metal mesh) and its inverse bind."""
 out=bytearray(raw);cs=chunks(raw);h=FNV32.hash(PUMP);skins=[]
 for i,(o,n)in enumerate(cs):
  if raw[o:o+4]!=b'SKIN':continue
  c,=struct.unpack_from('<I',raw,o+8);hs=struct.unpack_from('<%dI'%c,raw,o+12)
  if h in hs:skins.append((i,o+12+4*c+48*hs.index(h),hs.index(h)))
 (si,at,bone),=skins;assert bone==1;m=np.array(struct.unpack_from('<12f',raw,at)).reshape(3,4);R=qmat(TURN);new=np.zeros((3,4));new[:,:3]=m[:,:3]@R.T;new[:,3]=m[:,3]+m[:,:3]@HUB-new[:,:3]@HUB # undo the turn about the hub, then the old inverse
 struct.pack_into('<12f',out,at,*new.reshape(-1))
 vi=max(i for i in range(si)if raw[cs[i][0]:cs[i][0]+4]==b'VBUF');o,n=cs[vi];o+=16;moved=0
 for k in range((n-16)//28):
  v=o+k*28
  if raw[v+16]!=1:continue
  assert raw[v+20:v+24]==b'\0\0\xff\0';x,y,z,w=struct.unpack_from('<4h',raw,v);u=w;x,z=(x/u-HUB[0],z/u-HUB[2]);x,z=-z+HUB[0],x+HUB[2];struct.pack_into('<4h',out,v,round(x*u),y,round(z*u),w);moved+=1
  for a in(v+8,v+24):
   ix,iz=NORMAL;nx,nz=raw[a+ix],raw[a+iz];out[a+ix],out[a+iz]=(255-nz if nz!=127 else 127),nx
 assert moved==191,moved;return bytes(out),[i for i in range(len(cs))if raw[cs[i][0]:sum(cs[i])]!=out[cs[i][0]:sum(cs[i])]]
NORMAL=(2,0) # byte of the x and z components, proved against the faces in check_mesh
def metal(raw):
 """Vertices of the 1801-vertex metal mesh, straight from the shipped bytes."""
 (o,n),=[c for c in chunks(raw)if raw[c[0]:c[0]+4]==b'VBUF'and c[1]==50444];o+=16;rows=[]
 for k in range((n-16)//28):
  v=o+k*28;x,y,z,w=struct.unpack_from('<4h',raw,v);q=lambda at:np.array([raw[at+i]/127.5-1 for i in(NORMAL[0],1,NORMAL[1])]);rows.append((raw[v+16],np.array([x,y,z])/w,q(v+8),q(v+24)))
 return rows
def bind(raw):
 for o,n in chunks(raw):
  if raw[o:o+4]!=b'SKIN':continue
  c,=struct.unpack_from('<I',raw,o+8);hs=struct.unpack_from('<%dI'%c,raw,o+12)
  if FNV32.hash(PUMP)in hs:return np.array(struct.unpack_from('<12f',raw,o+12+4*c+48*hs.index(FNV32.hash(PUMP)))).reshape(3,4)
def check_mesh(old,new):
 a,b,A,Z=metal(old),metal(new),bind(old),bind(new);R=qmat(TURN);C=qmat(COORDINATES);source=json.loads((s.O/'objects/SalonChair.json').read_text())[0];worst=dict(position=0.,normal=0.,tangent=0.,bone_local=0.,authored_position=0.,authored_normal=0.)
 assert len(a)==len(b)==len(source['vertices'])==1801
 def note(k,v):worst[k]=max(worst[k],float(np.linalg.norm(v)))
 for u,v,p,n in zip(a,b,source['vertices'],source['normals']):
  note('authored_position',C@np.array(p)-u[1]);note('authored_normal',C@np.array(n)-u[2]) # proves the byte order of the components
  if u[0]!=1:assert all(np.array_equal(x,y)for x,y in zip(u,v));continue
  note('position',R@(u[1]-HUB)+HUB-v[1]);note('normal',R@u[2]-v[2]);note('tangent',R@u[3]-v[3]);note('bone_local',A[:,:3]@u[1]+A[:,3]-Z[:,:3]@v[1]-Z[:,3])
 assert worst['position']<1e-4 and worst['normal']<.02 and worst['tangent']<.02 and worst['bone_local']<1e-4 and worst['authored_position']<1e-3 and worst['authored_normal']<.03,worst;return worst
def remake(task):
 c,chair,raw,_=task;old=read_clip(raw);n=old['frames'];before,_=stylist(c['source'],chair,n,False);err=max(angle(before[f][b],samples(old,b)[f])for b in ARM+LEG for f in range(n));assert err<1.,('shipped clip not reproduced',c['name'],err)
 after,info=stylist(c['source'],chair,n,True);data=bytearray(raw);cs=curves(raw);touched=[]
 for b in ARM+LEG:
  if max(angle(x[b],y[b])for x,y in zip(before,after))<.05:continue
  write_q(data,cs[FNV32.hash(b),2],[samples(old,b)[f]if angle(before[f][b],after[f][b])<.02 else after[f][b]for f in range(n)]);touched.append(b) # unmoved frames keep the shipped value
 new=read_clip(bytes(data));worst=max(angle(samples(new,b)[f],after[f][b])for b in touched for f in range(n));steps=[round(max(angle(samples(x,b)[f],samples(x,b)[f+1])for b in touched for f in range(n-1)),1)for x in(old,new)];ends=lambda v:[v[0],v[-1]]if v else None
 return bytes(data),dict(reproduced_deg=round(err,3),written_deg=round(worst,3),largest_step_deg=steps,curves=touched,hand_gap_m=round(info['hand_gap_m'],4),foot_gap_m=round(info['foot_gap_m'],4),hold_frames=ends(info['hold']),pump_frames=ends(info['pump']))
def main():
 assert sha(P.read_bytes())==PSHA;WORK.mkdir(parents=True,exist_ok=True);index={tuple(e[:3]):e for e in read_index(P)};get=lambda *k:read_resource(P,index[k]);resources=[];report={}
 def put(key,file,new,**extra):
  old=get(*key);assert new!=old,file;(OUT/file).write_bytes(new);resources.append(dict(type=key[0],group=key[1],instance=key[2],file=file,sha256=sha(new),replaces=sha(old),**extra))
 # rig
 key=(0x8EAF13DE,0,MODEL);raw=get(*key);rig=SkeletonRig();rig.read(io.BytesIO(raw));t=io.BytesIO();rig.write(t);assert t.getvalue()==raw,'rig writer';bone=next(b for b in rig.bones if b.name==PUMP);bone.orientation=[float(v)for v in unit(multiply(TURN,np.array(bone.orientation)))];t=io.BytesIO();rig.write(t);put(key,'SalonChair.rig',t.getvalue())
 # visible models
 for tid,group,ext in((0x1661233,0x18000001,'modl'),(0x1D10F34,0x18000000,'mlod')):
  raw=get(tid,group,MODEL);(WORK/('old.'+ext)).write_bytes(raw);new,changed=model(raw);put((tid,group,MODEL),'SalonChair.'+ext,new);report[ext]=dict(chunks=changed,**check_mesh(raw,new))
 # sun shadows, with the shipped tool: it must first rebuild the shipped ones
 for ext,group in(('mlod',0x18010000),('modl',0x18010001)):
  for source,target in((WORK/('old.'+ext),WORK/('old_sun.'+ext)),(OUT/('SalonChair.'+ext),WORK/('new_sun.'+ext))):
   batch=WORK/'shadow.txt';batch.write_text('|'.join([str(source),str(DONOR/'01D10F34_18010000_0000000018D0EFEE.bin'),str(target),'%016X'%MODEL,'%08X'%group]),encoding='utf8');subprocess.check_output([str(TOOL/'ShadowResourceTool0311.exe'),'shadow-batch',str(batch)])
  same=(WORK/('old_sun.'+ext)).read_bytes()==get(0x1D10F34,group,MODEL);print('shadow rebuild identical',ext,same);assert same;put((0x1D10F34,group,MODEL),'SalonChair.sun.'+ext,(WORK/('new_sun.'+ext)).read_bytes())
 # chair clips
 man=json.loads((s.O/'animations/manifest.json').read_text(encoding='utf8'));clips={c['name']:c for c in man['clips']};n=0
 for c in man['clips']:
  if c['role']!='chair':continue
  key=(CLIP,0,c['instance'])
  if any(r['instance']==key[2]for r in resources):continue
  raw=get(*key);old=read_clip(raw);data=bytearray(raw);write_q(data,curves(raw)[FNV32.hash(PUMP),2],[multiply(TURN,q)for q in samples(old,PUMP)]);new=read_clip(bytes(data));err=max(angle(multiply(TURN,a),b)for a,b in zip(samples(old,PUMP),samples(new,PUMP)));assert err<.2,err
  for k in old['curves']:assert k==(FNV32.hash(PUMP),2)or old['curves'][k]==new['curves'][k]
  put(key,c['file'],bytes(data),name=c['name'],role='chair',phase=c['phase']);n+=1
 assert n==20,n
 # stylist clips
 tasks={}
 for g in man['graphs']:
  for phase in('Start1','Start2','Good','Bad'):
   c=clips[g['states'][phase]['y']];tasks[c['name']]=(c,clips[g['states'][phase]['chair']]['source'],get(CLIP,0,c['instance']),phase)
 report['stylist']={}
 with concurrent.futures.ProcessPoolExecutor(5)as pool:
  for (c,_,_,phase),(data,row)in zip(tasks.values(),pool.map(remake,tasks.values())):
   print(c['name'],row,flush=True);report['stylist'][c['name']]=row;put((CLIP,0,c['instance']),c['file'],data,name=c['name'],role='y',phase=phase)
 assert len(resources)==5+20+8,len(resources)
 (OUT/'manifest.json').write_text(json.dumps(dict(version='0.40.12',base=str(P),base_sha256=PSHA,resources=resources,report=report,native_game_executed=False),indent=1),encoding='utf8');print({k:report[k]for k in('modl','mlod')});print('DONE',len(resources))
if __name__=='__main__':main()
