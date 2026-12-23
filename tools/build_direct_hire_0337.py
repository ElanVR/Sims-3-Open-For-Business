"""Isolated conversion of the four original Offer Job social clips."""
from pathlib import Path
import sys,json,hashlib,struct,inspect
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B/'tools'),str(B)]
from ts2_reader import Package
from ts2_anim import decode
from package_mod import fnv
import build_trade_animations as motion
from build_rally_pose_0336 import physical_feet
import numpy as np
from animation_retarget import Skeleton,source_pose,source_skeleton,solve,blend,unit,rotate,inverse,COORDINATES
from build_clothing_animations import high_hash
O=Path('D:/TS3_Modding_Build/OFB/direct_business_0_33_7');A=O/'research/scene';D=O/'scene'
DISTANCE=1.0;IK_METRICS=[]
def sha(p):return hashlib.sha256(Path(p).read_bytes()).hexdigest()
def dynamic(src,anim):
 bones=dict(src.bones)
 for c in anim['targets'][0]['channels']:
  n=c['name']
  if n not in bones and 'handcontrol'in n and c['attribute']in[0,1]:bones[n]=dict(p=np.zeros(3),q=np.array([0.,0.,0.,1.]),parent=n[:-3]if n.endswith('rot')else anim['targets'][0]['name'])
 return Skeleton(bones)
def hire_pose(src,anim,time,peer=True):
 names={high_hash(n):n for n in src.names};names.update({c['crc']:c['name']for c in anim['targets'][0]['channels']});attrs={(c['name'],c['attribute']):c for c in anim['targets'][0]['channels']};bones={n:dict(v)for n,v in src.bones.items()}
 if peer and any(g['type']==2 for c in anim['targets'][0]['ik']for g in c['targets']):
  other=anim['name'].removesuffix('_anim').replace('employee','employer');pa=decode((A/(other+'_anim.bin')).read_bytes());ps=dynamic(source_skeleton(),pa);pp,_=hire_pose(ps,pa,time,False)
  bones['peerAnchor']=dict(p=rotate(inverse(COORDINATES),np.array([0.,0.,DISTANCE])),q=np.array([0.,0.,1.,0.]),parent=None)
  for n,b in ps.bones.items():bones['peer:'+n]=dict(p=pp[n][0],q=pp[n][1],parent='peer:'+b['parent']if b['parent']else'peerAnchor')
 for c in anim['targets'][0]['ik']:
  for g in c['targets']:
   assert g['actor']==0 and g['type']in[0,1,2]
   if g['type']:
    reference=('peer:'if g['type']==2 else'')+names[g['bone']];assert reference in bones
    bones[names[g['translation']]]['parent']=reference
 rig=Skeleton(bones);pose,_=source_pose(rig,anim,time,False);results=[]
 for c in anim['targets'][0]['ik']:
  first=names[c['targets'][0]['translation']];foot='_foot_'in first;root=attrs.get(('root_trans',3))
  if foot and root is not None and root['components'][0].sample(time)<=0:continue
  world=rig.world(pose);positions=[];rotations=[];weights=[]
  for g in c['targets']:
   n=names[g['translation']];rotation=names[g['rotation2']]if g['rotation2']else n;contact=attrs.get((names.get(g['contact']),3))if g['contact']else attrs.get((n+'_a',3));weights.append(float(np.clip(contact['components'][0].sample(time),0,1))if contact else 1/len(c['targets']));positions.append(world[n][0]);rotations.append(world[rotation][1])
  total=sum(weights)
  if total<=1e-10:continue
  weights=[w/total for w in weights];wanted=sum(p*w for p,w in zip(positions,weights));rotation=rotations[0];used=weights[0]
  for q,w in zip(rotations[1:],weights[1:]):
   if w>0:rotation=blend(rotation,q,w/(used+w));used+=w
  side=first[0];start,mid,end=(side+'_thigh',side+'_calf',side+'_foot')if foot else(side+'_upperarm',side+'_forearm',side+'_hand');pole=names.get(c['twist'],side+('_foot_ikpole'if foot else'_hand_ikpole'));r=solve(rig,pose,start,mid,end,wanted,world[pole][0],rotation,min(1,total),rotation_weight=1);r['spaces']=[g['type']for g in c['targets']];results.append(r)
 IK_METRICS.append(dict(source=anim['name'],time_ms=time,max_error_m=max([0]+[r['error']for r in results]),spaces=[r['spaces']for r in results]));return pose,results
def main():
 A.mkdir(exist_ok=True);catalog=json.loads((B/'research/animations/ts2_catalog.json').read_text(encoding='utf8'));rows=[]
 for row in catalog:
  if not row['name'].startswith('a2a-soc-offerJob-'):continue
  p=Package(row['package']);key=tuple(int(v,16)if isinstance(v,str)else v for v in row['tgi']);e=next(e for e in p.entries if e[:3]==key);raw=p.read(e);f=A/(row['name']+'.bin');f.write_bytes(raw);anim=decode(raw);rows.append(dict(name=row['name'],file=f.name,sha256=sha(f),package=row['package'],tgi=key,duration_ms=anim['duration_ms'],ik=anim['targets'][0]['ik'],events=anim['events']));del p
 assert len(rows)==4;(A/'manifest.json').write_text(json.dumps(rows,indent=2),encoding='utf8')
 motion.A=A;motion.OUT=D;motion.CACHE={};motion.RESOURCES=[];motion.CLIPS=[];motion.CONVERSION_FINGERPRINT=sha(__file__)
 # Preserve physical feet and knee planes for these source motions. No shared
 # exporter or previously accepted resource is regenerated.
 code=inspect.getsource(motion.body_clip).replace('source_pose(src,anim,','hire_pose(src,anim,').replace('retarget(src,tgt,sp)','physical_feet(src,tgt,sp)');motion.physical_feet=physical_feet;motion.hire_pose=hire_pose;exec(code,motion.__dict__)
 graphs=[]
 for phase in ['accept','reject']:
  clips={actor:motion.body_clip('a2a-soc-offerJob-'+phase+'-'+part,actor)for actor,part in [('x','employer'),('y','employee')]}
  name='ElanvrOFBHire'+phase.title();raw=bytearray(motion.graph(name,['x','y'],{'Enter':{},'Start':clips,'Exit':{}}));parts=motion.rcol_chunks(raw);pos,length=parts[0];marker=raw[pos:pos+length].index(struct.pack('<I',0xdeadbeef));struct.pack_into('<I',raw,pos+marker+4,9)
  for pos,length in parts:
   if raw[pos:pos+4]==b'Play':struct.pack_into('<f',raw,pos+108,0)
  path=D/(name+'.jazz');path.write_bytes(raw);graphs.append(dict(type=0x02d5df13,group=0,instance=fnv(name),file=path.name,name=name,sha256=sha(path)))
 (D/'manifest.json').write_text(json.dumps(dict(version='0.33.7',resources=motion.RESOURCES+graphs,clips=motion.CLIPS,source_assets=rows,paired_distance_m=DISTANCE,ik_metrics=IK_METRICS,native_game_executed=False),indent=2),encoding='utf8');print('Converted4 OfferJob clips and2 finite paired graphs; all self/partner IK spaces resolved.')
if __name__=='__main__':main()
