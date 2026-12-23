"""Replay every toy-station frame and its reset against serialized RIG/RSLT."""
from pathlib import Path
import sys,json,io,subprocess
ROOT=Path(__file__).resolve().parents[1];sys.path[:0]=[str(ROOT),str(ROOT/'tools')]
import numpy as np
from build_toy_output_03511 import STAGE,BASE,HASH,sha
from animation_retarget import Skeleton,rotate,inverse,FNV32
from s3py.animation.rig import SkeletonRig
from native_animation_slots import read_slots,slot_local
from verify_workbench_twirl_motion_0350 import pose
from clip_verify import read_clip
from dbpf import read_index,read_resource
from research_workbenches_0350 import O
def native(raw):
 r=SkeletonRig();r.read(io.BytesIO(raw));return r,Skeleton({b.name:dict(p=np.array(b.position),q=np.array(b.orientation),parent=b.parent.name if b.parent else None) for b in r.bones})
def point(skeleton,world,slot):
 names={FNV32.hash(n):n for n in skeleton.names};name=names[slot['bone']];bp,bq=skeleton.world(skeleton.bind(),(name,))[name];p,q=world[name];sp,sq=slot_local(slot);return p+rotate(q,rotate(inverse(bq),sp-bp))
def main():
 m=json.loads((STAGE/'assets_manifest.json').read_text());assert sha(BASE)==HASH;rows=m['resources'];assert len(rows)==2;idx={e[:3]:e for e in read_index(BASE)};checks=0
 for row in rows:assert sha(row['file'])==row['sha256'] and read_resource(BASE,idx[tuple(row[k] for k in ['type','group','instance'])])==Path(row['previous_file']).read_bytes();checks+=2
 rigrow=next(r for r in rows if r['type']==0x8eaf13de);oldreader,old=native(Path(rigrow['previous_file']).read_bytes());newreader,new=native(Path(rigrow['file']).read_bytes());assert old.names==new.names
 for before,after in zip(oldreader.bones,newreader.bones):
  if before.name=='ContainmentSlot_0':assert before.parent.name=='slot_containment' and after.parent.name=='b__ROOT__';continue
  assert before.name==after.name and before.flags==after.flags and before.position==after.position and before.orientation==after.orientation and (before.parent.name if before.parent else None)==(after.parent.name if after.parent else None);checks+=1
 slotrow=next(r for r in rows if r['type']==0xd3044521);raw=Path(slotrow['file']).read_bytes();before=Path(slotrow['previous_file']).read_bytes();offset=m['rslt_matrix_offset'];assert raw[:offset]==before[:offset] and raw[offset+48:]==before[offset+48:];checks+=1
 olds={s['name']:s for s in read_slots(before) if s['kind']=='container'};news={s['name']:s for s in read_slots(raw) if s['kind']=='container'};output=FNV32.hash('ContainmentSlot_0');goal=np.array(m['position']);bound=point(old,old.world(old.bind()),olds[output]);fixed=point(new,new.world(new.bind()),news[output]);drop=float(goal[1]-bound[1]);assert .43<drop<.45 and np.max(abs(fixed-goal))<1e-6;checks+=2
 frames=0;maximum=0.;manifest=json.loads((O/'animations/manifest.json').read_text(encoding='utf8'))
 for r in manifest['resources']:
  if r.get('kind')!='Toys' or r.get('prop') or not r['name'].startswith('a2o_'):continue
  clip=read_clip(read_resource(BASE,idx[r['type'],r['group'],r['instance']]))
  assert (FNV32.hash('b__ROOT__'),1) not in clip['curves'] and (FNV32.hash('ContainmentSlot_0'),1) not in clip['curves']
  for frame in range(clip['frames']):
   ow=old.world(pose(old,clip,frame));nw=new.world(pose(new,clip,frame));actual=point(new,nw,news[output]);error=float(np.max(abs(actual-goal)));maximum=max(maximum,error);assert error<1e-6;checks+=1
   for slot in ['ContainmentSlot_10','ContainmentSlot_11']:
    h=FNV32.hash(slot);assert np.max(abs(point(old,ow,olds[h])-point(new,nw,news[h])))<1e-7;checks+=1
   if r['phase'] in ['Low','Medium','High','LoopStop','Success','Failure','ReadyStop','Leave']:assert np.max(abs(point(old,ow,olds[output])-goal))<.002;checks+=1
   frames+=1
 # Resetting the station to bind must preserve the finished toy while raw
 # material slots return to their original, lower starting location.
 assert abs(point(new,new.world(new.bind()),news[output])[1]-goal[1])<1e-6
 assert abs(point(old,old.world(old.bind()),olds[output])[1]-goal[1])>.43;checks+=2
 report=dict(status='PASS',version='0.35.11',resources=2,checks=checks,station_frames=frames,previous_reset_drop_m=drop,maximum_fixed_output_error=maximum,old_reset_rejected=True,material_animation_preserved=True,native_game_executed=False,sources={n:sha(ROOT/n) for n in ['tools/build_toy_output_03511.py','tools/verify_toy_output_03511.py','modules/core/lifecycle/Bootstrap.cs']})
 (STAGE/'verification.json').write_text(json.dumps(report,indent=2)+'\n',encoding='utf8');print(json.dumps(report,indent=2))
if __name__=='__main__':main()
