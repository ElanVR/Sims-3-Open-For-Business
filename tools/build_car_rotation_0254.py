"""Bake every native frame of the full turn; never assume sparse interpolation."""
from pathlib import Path
import sys,json,io,copy,math,shutil,hashlib
import numpy as np
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B/'tools'),str(B)]
import animation_retarget
from s3py.animation import ClipResource
from s3py.helpers import FNV32
from precise_object_clip_0215 import PreciseObjectClip
O=Path('D:/TS3_Modding_Build/OFB/car_rotation_0_25_4')
R=Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.25.4')
def sha(p):return hashlib.sha256(p.read_bytes()).hexdigest()
def key(r):return r['type'],r['group'],r['instance']
def clip(p):c=ClipResource();c.read(io.BytesIO(p.read_bytes()));return c

def main():
    (O/'baseline').mkdir(parents=True,exist_ok=True);(O/'after').mkdir(exist_ok=True)
    for name in ['current_resource_lock.json','current_release.json']:
        p=O/'baseline'/name
        if not p.exists():shutil.copyfile(B/'.project'/name,p)
    lock=json.loads((O/'baseline/current_resource_lock.json').read_text(encoding='utf8'))
    assert lock['version']=='0.25.3' and lock['package_sha256']=='3894e51333151e344c189ecdf71dfe94c108c833df323db43db270ce196b61e9'
    motion=json.loads((B/'local_ts3_commercial_animations/manifest.json').read_text(encoding='utf8'))
    original=next(r for r in motion['clips']if r['source']=='o-displayCarRotating-rotate360')
    row=next(r for r in lock['resources']if key(r)==key(original));source=B/row['path'];assert sha(source)==row['sha256']
    c=clip(source);before=O/'baseline/CarDisplayRotation_0.25.3.clip'
    if not before.exists():shutil.copyfile(source,before)
    assert sha(before)==row['sha256']
    moving=next(t for t in c.clip.tracks if t.track_key==FNV32.hash('turntable_rot'))
    # Preserve the direction actually used by the corrected full-turn resource.
    axis=np.array(moving.orientations.frames[1].data[:3]);axis/=np.linalg.norm(axis)
    period_seconds=65.5;intervals=round(period_seconds*30);count=intervals
    for track in c.clip.tracks:
        for curve in track:
            first=copy.deepcopy(curve.frames[0]);frames=[]
            for i in range(count):
                f=copy.deepcopy(first);f.frame_index=i
                if track is moving and curve is track.orientations:
                    theta=math.pi*i/intervals;f.data=list(axis*math.sin(theta))+[math.cos(theta)]
                frames.append(f)
            curve.frames=frames
    c.clip.max_frame_count=count;c.clip.frame_duration=1/30;c.clip=PreciseObjectClip(c.clip)
    s=io.BytesIO();c.write(s);out=O/'after/CarDisplayRotation.clip';out.write_bytes(s.getvalue())
    resource=dict(type=row['type'],group=row['group'],instance=row['instance'],label='CarDisplayRotation',file='after/'+out.name,before='baseline/'+before.name,previous_sha256=row['sha256'],previous_path=row['path'],sha256=sha(out))
    manifest=dict(version='0.25.4',baseline_sha256=lock['package_sha256'],resources=[resource],rotation=dict(period_seconds=period_seconds,source_period_seconds=65.499,period_rounding_ms=1,frames=count,frame_duration=1/30,maximum_key_gap_frames=1,sparse_interpolation_required=False,duplicate_endpoint=False,axis=axis.tolist()),assembly_unchanged=True,swatches_and_other_0253_changes_unchanged=True,video_evidence=dict(path='C:/Users/adaf2/Videos/2026-10-22 16-12-38.mkv',sha256=sha(Path('C:/Users/adaf2/Videos/2026-10-22 16-12-38.mkv')),observed='Held headings followed by quarter-turn jumps; five sparse frame keys in 0.25.3'),in_game_tested=False)
    (O/'manifest.json').write_text(json.dumps(manifest,indent=2));print('Built full turn:',count,'consecutive native frames at 30 fps; one CLIP replaced')
if __name__=='__main__':main()
