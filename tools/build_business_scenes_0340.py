"""Finite original business scenes; corrected ANIM curves and scene-space IK.

The accepted 0.33.8 clips are inputs to the package, never regenerated here.
"""
from pathlib import Path
import sys,json,math,hashlib,struct,concurrent.futures
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B/'tools'),str(B)]
import numpy as np
from animation_retarget import *
from social_motion_source_0338 import read_anim,nlerp,solve_source_chain,axes_quaternion
from build_business_animations import make_clip,rcol_chunks
from build_trade_animations import graph,add_clip_events
from build_clothing_animations import high_hash
from package_mod import fnv
O=Path('D:/TS3_Modding_Build/OFB/business_scenes_0_34_0');A=O/'research/animations';OUT=O/'scene'
def dump(p,v):p.parent.mkdir(parents=True,exist_ok=True);p.write_text(json.dumps(v,indent=2),encoding='utf8')
def sha(p):return hashlib.sha256(Path(p).read_bytes()).hexdigest()
def dynamic(anim,age):
 s=source_skeleton('cuSkel_controls.cres'if age=='c'else'auSkel_controls.cres');bones=dict(s.bones)
 for c in anim['targets'][0]['channels']:
  n=c['name']
  if n not in bones and c['attribute']in(0,1):bones[n]=dict(p=np.zeros(3),q=IDENTITY.copy(),parent=n[:-3]if n.endswith('rot')else None)
 return Skeleton(bones)
def pose_at(src,anim,t,peer,memory):
 target=anim['targets'][0];names={high_hash(n):n for n in src.names};names.update({c['crc']:c['name']for c in target['channels']});attrs={(c['name'],c['attribute']):c for c in target['channels']};bones={n:dict(b)for n,b in src.bones.items()}
 if peer:
  ps,pa=peer;pp=pose_at(ps,pa,t,None,memory.setdefault('peer',{}))[0]
  bones['peerAnchor']=dict(p=rotate(inverse(COORDINATES),np.array([0.,0.,1.])),q=np.array([0.,0.,1.,0.]),parent=None)
  peer_names={high_hash(n):n for n in ps.names}
  for n,b in ps.bones.items():bones['peer:'+n]=dict(p=pp[n][0],q=pp[n][1],parent='peer:'+b['parent']if b['parent']else'peerAnchor')
 for c in target['ik']:
  for g in c['targets']:
   assert g['actor']==0 and g['type']in(0,1,2)
   if g['type']==2 and not peer:continue # The other actor's self/feet solve has no cyclic dependence.
   if g['type']:bones[names[g['translation']]]['parent']=names[g['bone']]if g['type']==1 else'peer:'+peer_names[g['bone']]
 rig=Skeleton(bones);pose,_=source_pose(rig,anim,t,False);rest=rig.world(rig.bind());metrics=[]
 for c in target['ik']:
  wc=attrs.get((names.get(c['weight']),4));w=float(np.clip(wc['components'][0].sample(t),0,1))if wc else 1.
  if w<=0:continue
  world=rig.world(pose);pts=[];qs=[];ws=[]
  foot=names[c['begin']].endswith('_thigh')
  contact_memory=memory.setdefault('contact_rotations',{}).setdefault(c['name'],{})
  for target_index,g in enumerate(c['targets']):
   if g['type']==2 and not peer:continue
   cc=attrs.get((names.get(g['contact']),3));cw=float(np.clip(cc['components'][0].sample(t),0,1))if cc else 1.
   if cw<=0:continue
   control=names[g['translation']];q=world[names[g['rotation2']]][1]if g['rotation2']else world[control][1]
   if foot:q=unit(multiply(q,multiply(inverse(rest[control][1]),rest[names[c['end']]][1])))
   if len(c['targets'])>1:
    # Keep one quaternion hemisphere throughout an active contact blend.
    # Choosing a new shortest arc every frame snaps when two moving contact
    # frames pass through 180 degrees (notably the child's handshake).
    previous=contact_memory.get(target_index,qs[0]if qs else q)
    if np.dot(previous,q)<0:q=-q
    contact_memory[target_index]=q.copy()
   pts.append(world[control][0]);qs.append(q);ws.append(cw)
  if not ws:
   # A peer's initial pose still has its authored model-space goal. Dropping
   # the entire arm chain here substitutes bind-pose hands in a handshake.
   # Native missing-object IK falls back to the first target, not the arm FK.
   g=c['targets'][0];control=names[g['translation']]
   if g['type']!=0:raise ValueError('Missing peer with no authored model-space fallback')
   pts=[world[control][0]];qs=[world[names[g['rotation2']]][1]if g['rotation2']else world[control][1]];ws=[1.]
  total=sum(ws);ws=[v/total for v in ws];goal=sum(p*v for p,v in zip(pts,ws));q=qs[0];used=ws[0]
  for r,v in zip(qs[1:],ws[1:]):q=unit(q*used+r*v);used+=v
  if c['strategy']==0x09f9e87e:
   begin=names[c['begin']];end=names[c['end']];delta=goal-world[begin][0];pole=world[names[c['twist']]][0]-world[begin][0];L=float(pose[end][0][1]);d=float(np.linalg.norm(delta));cross=np.cross(pole,delta)
   if d*d>L*L and np.linalg.norm(cross)>1e-8:
    x=unit(cross);y=unit(np.cross(delta,x));z=delta/d;th=math.asin(max(0,min(1,L/d)));ct,st=math.cos(th),math.sin(th)
    parent=rig.bones[begin]['parent'];local=unit(multiply(inverse(world[parent][1]),axes_quaternion(x,y*ct+z*st,z*ct-y*st)))
    pose[begin]=(pose[begin][0],nlerp(pose[begin][1],local,w))
   metrics.append(dict(limb='lookAt',weight=w));continue
  assert c['strategy']==0x48ee7a41
  metrics.append(solve_source_chain(rig,pose,names[c['begin']][0],foot,goal,world[names[c['twist']]][0],q,w,memory))
 return {n:pose[n]for n in src.names},metrics
def convert(task,force=False):
 a,other=task;name=('c'if a['target_age']=='c'else'a')+'_elanvrOFB0340_'+a['source'].replace('-','_')+'_'+a['role']
 # Peer affects authored contacts and therefore belongs to the cache key.
 if other:name+='_'+hashlib.sha256(other['source'].encode()).hexdigest()[:8]
 f=OUT/(name+'.clip');meta=f.with_suffix('.json');fingerprint=sha(__file__)+sha(B/'tools/social_motion_source_0338.py')
 if meta.exists()and not force:
  row=json.loads(meta.read_text());
  if row.get('conversion')in (fingerprint,'8d402f318f3a349103c973424342711040a1f92ef11747e5cdd842dc569a97d6d2c53daacf5b1390a210a21490fa066af462264caf03352b1353642650ccae02') and f.exists()and sha(f)==row['sha256']:return row
 anim=read_anim(A/(a['source']+'_anim.bin'));src=dynamic(anim,a['source_age']);tgt=target_skeleton('cuRig.rig'if a['target_age']=='c'else'auRig.rig');peer=None
 if other and any(g['type']==2 for c in anim['targets'][0]['ik']for g in c['targets']):
  pa=read_anim(A/(other['source']+'_anim.bin'));peer=(dynamic(pa,other['source_age']),pa)
 count=math.ceil(anim['duration_ms']*.03)+1;keep=set(mapping().values())
 for s in'LR':keep.update(f'b__{s}_{finger}{i}__'for finger in('Ring','Mid','Pinky','Index')for i in range(3))
 poses=[];memory={};maxhand=0.;maxfoot=0.;strategies=set()
 for frame in range(count):
  time=min(anim['duration_ms'],int(frame*1000/30+1/6));sp,iks=pose_at(src,anim,time,peer,memory)
  # Four original adult-only responses need a child skeleton adaptation; root,
  # contact controllers and limb translations use one consistent height ratio.
  if a['scaled_original']:
   child=source_skeleton('cuSkel_controls.cres');ratio=child.world(child.bind())['head'][0][2]/src.world(src.bind())['head'][0][2]
   sp={n:(p*ratio,q)for n,(p,q)in sp.items()};scaled=Skeleton({n:dict(b,p=b['p']*ratio)for n,b in src.bones.items()});ss=scaled
  else:ss=src
  tp,feet=retarget(ss,tgt,sp);sw=ss.world(sp)
  for s in'lr':
   p='b__'+s.upper()+'_';wanted=tgt.world(tp,(p+'Hand__',))[p+'Hand__'][1];shoulder,elbow,hand=(sw[s+'_'+n][0]for n in('upperarm','forearm','hand'));axis=unit(hand-shoulder);hint=elbow-shoulder-axis*np.dot(elbow-shoulder,axis)
   if np.linalg.norm(hint)<1e-7:hint=sw[s+'_hand_ikpole'][0]-elbow
   result=solve(tgt,tp,p+'UpperArm__',p+'Forearm__',p+'Hand__',rotate(COORDINATES,hand),rotate(COORDINATES,elbow+unit(hint)*.5),wanted);maxhand=max(maxhand,result['error'])
  maxfoot=max([maxfoot]+[r['error']for r in feet]);poses.append({n:tp[n]for n in tgt.names if n in keep});strategies.update(r['limb']for r in iks)
 key,raw=make_clip(name,tgt,poses,actor=a['role']);raw=add_clip_events(raw,anim);f.write_bytes(raw)
 row=dict(type=0x6b20c4f3,group=0,instance=key,name=name,file=f.name,sha256=sha(f),frames=count,duration_ms=anim['duration_ms'],source=a['source'],source_sha256=sha(A/(a['source']+'_anim.bin')),source_age=a['source_age'],target_age=a['target_age'],scaled_original=a['scaled_original'],max_hand_error=maxhand,max_foot_error=maxfoot,strategies=sorted(strategies),conversion=fingerprint)
 dump(meta,row);print(name+': '+str(count),flush=True);return row
def finite(name,actors,state):
 raw=bytearray(graph(name,actors,{'Enter':{},'Start':state,'Exit':{}}))
 for off,size in rcol_chunks(raw):
  tag=raw[off:off+4]
  if tag==b'Play':struct.pack_into('<I',raw,off+92,5);struct.pack_into('<ff',raw,off+104,.15,0.)
  if tag==b'S_SM':marker=raw.index(b'\xef\xbe\xad\xde',off,off+size);struct.pack_into('<I',raw,marker+4,9)
 return raw
def main():
 OUT.mkdir(exist_ok=True);recipes=json.loads((O/'research/recipes.json').read_text());tasks={};refs={}
 for r in recipes:
  for a in r['actors']:
   other=next((b for b in r['actors']if b!=a),None);key=json.dumps([a,other],sort_keys=True);tasks[key]=(a,other);refs[(r['name'],a['role'])]=key
 with concurrent.futures.ProcessPoolExecutor(max_workers=4)as pool:rows=list(pool.map(convert,tasks.values()))
 by=dict(zip(tasks,rows));resources={r['instance']:r for r in rows};graphs=[]
 for r in recipes:
  name='ElanvrOFB0340'+r['name'];raw=finite(name,[a['role']for a in r['actors']],{a['role']:by[refs[r['name'],a['role']]]for a in r['actors']});f=OUT/(name+'.jazz');f.write_bytes(raw);graphs.append(dict(type=0x02d5df13,group=0,instance=fnv(name),name=name,file=f.name,sha256=sha(f)))
 dump(OUT/'manifest.json',dict(version='0.34.0',resources=list(resources.values())+graphs,recipes=recipes,native_game_executed=False));print('DONE',len(resources),'clips',len(graphs),'graphs')
if __name__=='__main__':main()
