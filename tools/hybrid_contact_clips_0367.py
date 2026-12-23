"""0.36.7: cook / tray pick-up hybrid.

Their LEFT hand holds an object bone (stove fry-pan handle slot_fry1_ik_surface,
tray handle slot_handle_ik_0_e) that the 0.34 solver cannot follow without the
object's placement. The accepted legacy clip already tracks that contact. The
hybrid keeps the legacy root/pelvis/spine and left arm chain (so the left
hand's world path is identical) and takes every other track from the corrected re-conversion (no added
jitter). Optional sigma smooths only the copied left-arm tracks.
usage: hybrid_contact_clips_0367.py OUTDIR sigma legacy.clip reconverted.clip ...
"""
import sys,io,json,hashlib
from pathlib import Path
T=Path(__file__).resolve().parent;sys.path.insert(0,str(T))
import numpy as np
import animation_retarget  # adds the vendored s3py path
from s3py.helpers import FNV32
from s3py.animation import ClipResource
import smooth_legacy_clips_0367 as sm
LEFT=['b__L_Clavicle__','b__L_UpperArm__','b__L_UpperArmTwist__','b__L_Forearm__','b__L_ForearmTwist__','b__L_Hand__']+['b__L_'+f+str(i)+'__' for f in('Thumb','Index','Mid','Ring','Pinky') for i in range(3)]
# Trunk keeps the left hand's world path identical to the legacy clip.
TRUNK=['b__ROOT_bind__','b__Pelvis__','b__Spine0__','b__Spine1__','b__Spine2__']
LH={FNV32.hash(n) for n in LEFT+TRUNK};ROOT=FNV32.hash('b__ROOT_bind__')
def hybrid(old_raw,new_raw,sigma):
 old=ClipResource();old.read(io.BytesIO(old_raw));new=ClipResource();new.read(io.BytesIO(new_raw))
 src={t.track_key:t for t in old.clip.tracks};n=0
 for t in new.clip.tracks:
  if t.track_key in LH and t.track_key in src and src[t.track_key].orientations is not None and t.orientations is not None:
   o=src[t.track_key].orientations.frames
   if len(o)!=len(t.orientations.frames):raise ValueError('frame count mismatch')
   q=[list(f.data) for f in o]
   if sigma>0:q=sm.smooth_series(q,sigma)
   for f,v in zip(t.orientations.frames,q):f.data=[float(x) for x in v]
   if t.track_key==ROOT and src[t.track_key].positions is not None and t.positions is not None:
    for f,g in zip(t.positions.frames,src[t.track_key].positions.frames):f.data=list(g.data)
   n+=1
 s=io.BytesIO();new.write(s);return s.getvalue(),n
if __name__=='__main__':
 out=Path(sys.argv[1]);sigma=float(sys.argv[2]);out.mkdir(parents=True,exist_ok=True);rows=[];args=sys.argv[3:]
 for o,nw in zip(args[::2],args[1::2]):
  raw,n=hybrid(Path(o).read_bytes(),Path(nw).read_bytes(),sigma);p=out/Path(o).name;p.write_bytes(raw)
  rows.append(dict(name=p.stem,file=p.name,legacy=o,reconverted=nw,left_tracks=n,sigma=sigma,sha256=hashlib.sha256(raw).hexdigest()));print(p.name,'left tracks',n)
 (out/'hybrid.json').write_text(json.dumps(rows,indent=1))
