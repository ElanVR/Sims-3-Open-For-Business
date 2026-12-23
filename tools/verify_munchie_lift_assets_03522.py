"""Independent poses/curves and unchanged graph semantics for one visible Munchie."""
from pathlib import Path
import sys,io,json,hashlib,struct
ROOT=Path(__file__).resolve().parents[1];sys.path[:0]=[str(ROOT/'tools'),str(ROOT)]
import numpy as np
from animation_retarget import SkeletonRig,FNV32
from verify_workbench_robot_motion_0350 import native_rig
from verify_workbench_twirl_motion_0350 import pose
from clip_verify import read_clip
from dbpf import read_index,read_resource
from package_mod import fnv
from build_business_animations import rcol_chunks
from verify_trade_synchronization import inspect
from s3py.animation import ClipResource
S=Path('D:/TS3_Modding_Build/OFB/munchie_lift_0_35_22')
def sha(p):return hashlib.sha256(Path(p).read_bytes()).hexdigest()
def main():
 m=json.loads((S/'assets_manifest.json').read_text());base=Path(m['base']);assert sha(base)==m['base_sha256'];idx={e[:3]:e for e in read_index(base)};old=native_rig(S/'assets/MunchieOriginal.rig');new=native_rig(S/'assets/MunchieLift.rig');checks=0;frames=0;maximum=0.;rotation=0.
 assert new.names[:len(old.names)]==old.names and len(new.names)==len(old.names)+1;checks+=1
 assert old.bones['OFB_attachment']['parent']=='transformBone' and new.bones['OFB_attachment']['parent']==m['bone'] and new.bones[m['bone']]['parent']=='transformBone';checks+=1
 assert all(n== 'OFB_attachment' or old.bones[n]['parent']==new.bones[n]['parent'] for n in old.names);checks+=1
 assert all(np.array_equal(old.bones[n][f],new.bones[n][f])for n in old.names for f in ['p','q']);checks+=1
 assert abs(new.world(new.bind())['body_rot'][0][1]-m['original_flight_body_height'])<1e-6;checks+=1
 curves=FNV32.hash('OFB_attachment'),1;negative=[]
 for row in m['clips']:
  before=read_resource(base,idx[tuple(row['original_key'])]);after=Path(row['file']).read_bytes();a=read_clip(before);b=read_clip(after);assert a['frames']==b['frames'] and a['dt']==b['dt'] and a['actor']==b['actor']=='robot' and a['ik']==b['ik'];checks+=1
  assert set(a['curves'])==set(b['curves']) and all(key[0]!=FNV32.hash(m['bone'])for key in b['curves']);checks+=1
  for key,values in a['curves'].items():
   got=b['curves'][key];assert len(values)==len(got)
   for (frame,x),(other,y)in zip(values,got):
    expected=np.array(x);expected=expected-np.array([0,m['height'],0])if key==curves else expected
    assert frame==other and np.max(abs(expected-y))<.0001,(row['phase'],key,expected,y);checks+=1
  aa=ClipResource();aa.read(io.BytesIO(before));bb=ClipResource();bb.read(io.BytesIO(after));assert [(e.__class__.__name__,e.id,e.time_code,e.name)for e in aa.event_table.events]==[(e.__class__.__name__,e.id,e.time_code,e.name)for e in bb.event_table.events];checks+=1
  for frame in range(a['frames']):
   x=old.world(pose(old,a,frame));y=new.world(pose(new,b,frame));frames+=1
   for name in old.names:
    err=float(np.max(abs(x[name][0]-y[name][0])));qerr=float(min(np.max(abs(x[name][1]-y[name][1])),np.max(abs(x[name][1]+y[name][1]))));maximum=max(maximum,err);rotation=max(rotation,qerr);assert err<.0002 and qerr<.0002,(row['phase'],frame,name,err,qerr);checks+=1
  if row['phase']=='LoopWalk':
   missing=new.bind();missing[m['bone']]=(np.zeros(3),missing[m['bone']][1]);assert abs(new.world(missing)['body_rot'][0][1]-m['original_flight_body_height'])>.8;negative.append('missing_static_lift')
   doubled=new.world(pose(new,a,0));assert abs(doubled['body_rot'][0][1]-x['body_rot'][0][1])>.8;negative.append('uncompensated_original_clip')
 oldgraph=read_resource(base,idx[(0x02D5DF13,0,fnv('ElanvrOFB0350Munchie'))]);graph=(S/'assets'/(m['graph']+'.jazz')).read_bytes();allowed=set(range(20,28));parts=rcol_chunks(oldgraph)
 for off,size in parts:
  tag=oldgraph[off:off+4]
  if tag==b'S_SM':allowed.update(range(off+8,off+12))
  elif tag==b'Play':allowed.update(range(off+8,off+16))
 assert len(graph)==len(oldgraph) and all(a==b or i in allowed for i,(a,b)in enumerate(zip(oldgraph,graph)));checks+=1
 a,b=inspect(oldgraph),inspect(graph);assert set(a)==set(b);checks+=1
 for state in a:
  assert a[state]['flags']==b[state]['flags'] and len(a[state]['plays'])==len(b[state]['plays']);checks+=1
  for x,y in zip(a[state]['plays'],b[state]['plays']):assert all(x[k]==y[k]for k in x if k!='instance')and y['timing_priority']==10000;checks+=1
 for r in m['resources']:assert sha(r['file'])==r['sha256']and tuple(r[k]for k in ['type','group','instance'])not in idx;checks+=1
 report=dict(status='PASS',checks=checks,frames=frames,max_world_position_error=maximum,max_rotation_error=rotation,static_bind_flight_height=m['original_flight_body_height'],lift=m['height'],private_resources=len(m['resources']),food_slot_frames=frames,food_slot='ContainmentSlot_1',food_slot_poses_preserved=True,negative_controls=negative,native_game_executed=False,sources={str(Path(__file__).relative_to(ROOT)):sha(__file__)},scope='Original animated poses/events preserved; lifted unanimated bind; normal graph priority; no native render/route execution')
 (S/'asset_verification.json').write_text(json.dumps(report,indent=2)+'\n',encoding='utf8');print(json.dumps(report,indent=2))
if __name__=='__main__':main()
