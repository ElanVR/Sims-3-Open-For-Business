"""0.38.12 trial/build: re-convert the clothing rack / changing booth BODY clips with the restaurant 0.36.7
re-converter (reconvert_restaurant_scenes_0367: the 0.34 scene converter, continuous wrist twist, foot
ContactIk, one controller copy per IK target).

User (8/12/2026): "podrías revisar las animaciones de los percheros y de los vestidores? Siento que se ven algo
saltarinas como se veían las del restaurante". Measured: the shipped clips come from the legacy per-frame IK
exporter (build_clothing_animations.py, same family as the restaurant's) and have 2-5x the frame-to-frame jerk
of the TS2 originals (booth getIn 25 -> 114 mm p95, getOut 22 -> 122, step stool 24 -> 146).

Per clip:
- converts the TS2 source (child c2o sources for c_ clips) under the SHIPPED clip name and actor;
- aligns the root frame with the shipped clip: the legacy exporter anchors the walk-in/out clips at their start,
  the 0.34 converter at the object slot, so the whole body is offset (getIn: 1.488 m). A rigid yaw + translation
  fitted on pelvis, feet and head over all frames is applied to b__ROOT_bind__ (the only translated bone);
- keeps the shipped event table and actor name byte for byte (graphs, props, curtains, event 101 unchanged);
- reports jerk before / after, the TS2 source jerk, the per-joint distance to the shipped clip (hands, feet,
  pelvis, head: median / p95 / max cm) and the planted-foot slide against the TS2 original (fidelity 0367) for
  both clips. A clip is adopted when its jerk drops by at least 20 % and its planted-foot slide is not worse than
  the shipped clip's + 1 cm (distances to the shipped clip are partly the legacy jitter and foot slide being
  removed, so they are reported, not gated). clotheschange (inside the closed booth; its TS2 original is a fast
  spin) keeps the shipped clip.
Writes OUTDIR/{clips, report.json}.  usage: reconvert_clothing_clips_03812.py OUTDIR [installed.package]
"""
from pathlib import Path
import sys,json,io,struct,re,inspect,math
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B/'tools'),str(B)]
import numpy as np
import reconvert_restaurant_scenes_0367 as rc
import measure_clip_jitter_0367 as jit
import measure_source_jitter_0367 as sjit
import measure_clip_fidelity_0367 as fid
from clip_verify import read_clip
from build_business_schedule_ui_0381 import dbpf
from s3py.animation import ClipResource
SOURCES=B/'research/clothing/animations/sources'
KEEP={'a_elanvrOFB_clotheschange_x','c_elanvrOFB_clotheschange_x'}
rc.SRC=[SOURCES]+list(rc.SRC);sjit.rc=rc;fid.rc=rc
PKG=Path('D:/Sims 3 Saves/Los Sims 3/Mods/Packages/Elanvr_OpenForBusiness_TS3.package')
PATTERN=re.compile(r'^[ac]_elanvrOFB_(clothingRack|clothingBooth|clotheschange)')
JOINTS=['b__R_Hand__','b__L_Hand__','b__R_Foot__','b__L_Foot__','b__Pelvis__','b__Head__']
def clip_name(raw):
 size,rel=struct.unpack_from('<II',raw,8);d=raw[12+rel:12+rel+size];p=struct.unpack_from('<6I',d,24)[4]
 return d[p:d.index(b'\0',p)].decode('ascii')
def installed(pkg):
 out={}
 for e in dbpf.read_index(str(pkg)):
  if e[0]!=0x6B20C4F3:continue
  raw=dbpf.read_resource(str(pkg),e);n=clip_name(raw)
  if PATTERN.match(n):out[n]=(e,raw)
 return out
def source_of(name):
 age,rest=name.split('_elanvrOFB_',1);role=rest[-1];stem=rest[:-2]
 src=('c2o-' if age=='c' else 'a2o-')+stem.replace('_','-')
 if not (SOURCES/(src+'_anim.bin')).exists():src='a2o-'+stem.replace('_','-')
 return src,role
def world(path_or_raw,age):
 c=read_clip(path_or_raw);sk=jit.RIG[age];return [jit.posed(sk,c,f) for f in range(jit.frames(c))]
OFFSET={}
def convert(out,name,role,src):
 """rc.convert with a pose hook: constant pelvis offset (OFFSET[name]) added before the clip is written."""
 code=inspect.getsource(rc.convert)
 anchor="scope['dynamic']=dynamic;scope['GRIP_GOAL']=grip_goal"
 assert anchor in code
 mk="key,raw=make_clip(name,tgt,poses,actor=a['role'])"
 code=code.replace(anchor,anchor+";code=code.replace(%r,%r);assert 'POSE_HOOK' in code;scope['POSE_HOOK']=POSE_HOOK"%(mk,"poses=POSE_HOOK(a,poses);"+mk),1)
 ns=dict(rc.__dict__);ns['POSE_HOOK']=pose_hook;exec(code,ns)
 return ns['convert'](out,name,src,role)
def pose_hook(a,poses):
 """Rigid yaw + translation (OFFSET[name] = (yaw, t)) on b__ROOT_bind__, the only translated bone."""
 fit=OFFSET.get(a['clip_name'])
 if fit is None:return poses
 yaw,t=fit;c,s=math.cos(yaw/2),math.sin(yaw/2);qy=np.array([0.,s,0.,c]);R=np.array([[math.cos(yaw),0,math.sin(yaw)],[0,1,0],[-math.sin(yaw),0,math.cos(yaw)]])
 from animation_retarget import multiply
 out=[]
 for pose in poses:
  pose=dict(pose);p,q=pose['b__ROOT_bind__'];pose['b__ROOT_bind__']=(R@np.asarray(p,float)+t,multiply(qy,np.asarray(q,float)));out.append(pose)
 return out
def rigid(ws,wn):
 """Yaw about +Y and translation mapping the new clip's joints onto the shipped clip's (all frames)."""
 A=[];Bm=[]
 for f in range(min(len(ws),len(wn))):
  for j in ('b__Pelvis__','b__L_Foot__','b__R_Foot__','b__Head__'):A.append(wn[f][j][0]);Bm.append(ws[f][j][0])
 A=np.array(A);Bm=np.array(Bm);ca=A.mean(0);cb=Bm.mean(0);a=A-ca;b=Bm-cb
 yaw=math.atan2(float(np.sum(a[:,2]*b[:,0]-a[:,0]*b[:,2])),float(np.sum(a[:,0]*b[:,0]+a[:,2]*b[:,2])))
 R=np.array([[math.cos(yaw),0,math.sin(yaw)],[0,1,0],[-math.sin(yaw),0,math.cos(yaw)]]);t=cb-R@ca;t[1]=0.
 return yaw,t
def keep_events(new_raw,shipped_raw):
 n=ClipResource();n.read(io.BytesIO(new_raw));s=ClipResource();s.read(io.BytesIO(shipped_raw))
 n.event_table=s.event_table;n.actor_name=s.actor_name
 st=io.BytesIO();n.write(st);return st.getvalue()
def contract(raw):
 c=ClipResource();c.read(io.BytesIO(raw));return sorted((e.id,round(e.time_code,3))for e in c.event_table.events),c.actor_name,c.clip.max_frame_count
def distance(wa,wb):
 n=min(len(wa),len(wb));out={}
 for j in JOINTS:
  d=[float(np.linalg.norm(wa[f][j][0]-wb[f][j][0]))for f in range(n)]
  out[j.strip('_').replace('b__','')]=[round(100*float(np.median(d)),1),round(100*float(np.percentile(d,95)),1),round(100*max(d),1)]
 return out
def main():
 out=Path(sys.argv[1]);out.mkdir(parents=True,exist_ok=True);pkg=Path(sys.argv[2])if len(sys.argv)>2 else PKG
 shipped=installed(pkg);rows=[];tmp=out/'pass1';tmp.mkdir(exist_ok=True)
 for name in sorted(shipped):
  e,raw=shipped[name];age=name[0];src,role=source_of(name)
  (tmp/(name+'.shipped.clip')).write_bytes(raw);old=jit.measure(tmp/(name+'.shipped.clip'))
  try:source=sjit.measure(src)['jerk_p95_mm']
  except Exception as ex:source=None
  OFFSET.pop(name,None);convert(tmp,name,role,src)
  ws=world(raw,age);w1=world((tmp/(name+'.clip')).read_bytes(),age)
  yaw,mean=rigid(ws,w1);spread=0.
  if np.linalg.norm(mean)>.001 or abs(yaw)>.002:OFFSET[name]=(yaw,mean)
  convert(out,name,role,src);final=out/(name+'.clip');final.write_bytes(keep_events(final.read_bytes(),raw))
  assert contract(final.read_bytes())==contract(raw),('event/actor/frames contract',name)
  new=jit.measure(final);dist=distance(ws,world(final.read_bytes(),age))
  hands=max(dist['R_Hand'][0],dist['L_Hand'][0]);feet=max(dist['R_Foot'][1],dist['L_Foot'][1])
  try:slide_old=fid.measure(src,str(tmp/(name+'.shipped.clip')))['planted_foot_slide_cm'];slide_new=fid.measure(src,str(tmp/(name+'.clip')))['planted_foot_slide_cm']
  except Exception as ex:slide_old=slide_new=None
  adopt=name not in KEEP and new['jerk_p95_mm']<old['jerk_p95_mm']*.8 and (slide_old is None or slide_new<=slide_old+1)
  rows.append(dict(clip=name,source=src,instance=e[2],group=e[1],old_jerk=old['jerk_p95_mm'],new_jerk=new['jerk_p95_mm'],source_jerk=source,
   offset_m=[round(float(v),4)for v in mean],offset_yaw_deg=round(math.degrees(yaw),2),distance_cm=dist,foot_slide_cm=[slide_old,slide_new],adopt=adopt))
  print('%-52s jerk %6.1f -> %6.1f (TS2 %s) off=%.3fm yaw=%.1f hands %.1f feet %.1f slide %s->%s %s'%(name,old['jerk_p95_mm'],new['jerk_p95_mm'],source,float(np.linalg.norm(mean)),math.degrees(yaw),hands,feet,slide_old,slide_new,'ADOPT' if adopt else 'keep'),flush=True)
 (out/'report.json').write_text(json.dumps(rows,indent=1),encoding='utf8')
 import hashlib
 res=[dict(type=0x6B20C4F3,group=r['group'],instance=r['instance'],file=r['clip']+'.clip',sha256=hashlib.sha256((out/(r['clip']+'.clip')).read_bytes()).hexdigest(),name=r['clip'],
  replaces_sha256=hashlib.sha256((tmp/(r['clip']+'.shipped.clip')).read_bytes()).hexdigest())for r in rows if r['adopt']]
 (out/'manifest.json').write_text(json.dumps(dict(version='0.38.12',tool='tools/reconvert_clothing_clips_03812.py',resources=res),indent=1),encoding='utf8')
 print('adopt',sum(r['adopt']for r in rows),'of',len(rows))
if __name__=='__main__':main()
