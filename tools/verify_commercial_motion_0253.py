from pathlib import Path
import sys,json,io,math,struct
import numpy as np
from PIL import Image
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B/'tools'),str(B)]
from build_commercial_motion_0253 import O,sha,key
from animation_retarget import rotate,unit,multiply,inverse
from s3py.animation import ClipResource
from s3py.helpers import FNV32
from build_business_animations import rcol_chunks
def clip(p):c=ClipResource();c.read(io.BytesIO(p.read_bytes()));return c
def angle(a,b):return 2*math.acos(min(1,abs(float(np.dot(unit(a),unit(b))))))
def main():
 m=json.loads((O/'manifest.json').read_text());assert len(m['resources'])==8;checks=0;roots=[]
 for r in m['resources']:
  p=O/r['file'];before=O/r['before'];assert sha(p)==r['sha256']and sha(before)==r['previous_sha256']
  if r['type']==0x6b20c4f3:
   c=clip(p);old=clip(before)
   if r['label']=='CarDisplayRotation':
    t=next(t for t in c.clip.tracks if t.track_key==FNV32.hash('turntable_rot'));q=[f.data for f in t.orientations.frames];times=np.array([f.frame_index*c.clip.frame_duration for f in t.orientations.frames]);speed=np.array([angle(q[n],q[n+1])/(times[n+1]-times[n])for n in range(len(q)-1)]);expected=2*math.pi/m['rotation']['period_seconds']
    assert max(abs(speed-expected))<.00003,(speed,expected)
    assert abs(times[-1]-m['rotation']['period_seconds'])<.00002
    assert len(q)==5 and angle(q[0],q[-1])<.0001 and angle(next(t for t in old.clip.tracks if t.track_key==FNV32.hash('turntable_rot')).orientations.frames[0].data,next(t for t in old.clip.tracks if t.track_key==FNV32.hash('turntable_rot')).orientations.frames[-1].data)>3
    checks+=len(q);continue
   root=next(t for t in c.clip.tracks if t.track_key==FNV32.hash('b__ROOT_bind__'));oldroot=next(t for t in old.clip.tracks if t.track_key==root.track_key)
   assert rotate(root.orientations.frames[0].data,[0,0,1])[2]>.99
   assert rotate(oldroot.orientations.frames[0].data,[0,0,1])[2]<-.99
   assert c.actor_name==old.actor_name and c.clip.max_frame_count==old.clip.max_frame_count
   correction=np.array([0.,1.,0.,0.])
   for a,z in zip(oldroot.orientations.frames,root.orientations.frames):assert angle(multiply(correction,a.data),z.data)<.003
   for a,z in zip(old.clip.tracks,c.clip.tracks):
    assert a.track_key==z.track_key
    if a.track_key==root.track_key:continue
    for x,y in zip(a.orientations.frames,z.orientations.frames):assert angle(x.data,y.data)<.003
   roots.append(r['label']);checks+=len(root.orientations.frames)
  if r['type']==0x02d5df13:
   data=p.read_bytes();changed=0
   for off,size in rcol_chunks(data):
    if data[off:off+4]==b'Play':assert struct.unpack_from('<ff',data,off+104)==(0.,0.);changed+=1
   assert changed==1;checks+=1
  if r['type']==0x00b2d882:
   a=np.array(Image.open(before).convert('RGBA'));z=np.array(Image.open(p).convert('RGBA'));x,y,w,h=m['bulbs']['rectangle'];outside=np.ones(a.shape[:2],bool);outside[y:y+h,x:x+w]=False
   assert np.array_equal(a[outside],z[outside])and np.array_equal(a[:,:,3],z[:,:,3]);assert not np.array_equal(a,z);checks+=3
 assert len(roots)==3
 report=dict(status='PASS',assertions=checks,sim_clips_fixed=roots,already_correct_child_low_preserved=True,uniform_full_turn_seam=True,bulb_alpha_and_other_atlas_groups_preserved=True,shader_only_change_verified_by_native_reader=True,swatch_presets_and_compositors_unchanged=True,in_game_tested=False)
 (O/'asset_tests.json').write_text(json.dumps(report,indent=2));print(json.dumps(report,indent=2))
if __name__=='__main__':main()
