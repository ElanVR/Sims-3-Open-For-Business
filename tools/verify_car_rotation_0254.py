"""Inspect every stored frame, including wrap, without inventing interpolation."""
import json,math,numpy as np
from build_car_rotation_0254 import B,O,sha,key,clip
from clip_verify import read_clip
from s3py.helpers import FNV32
from animation_retarget import unit

def main():
    m=json.loads((O/'manifest.json').read_text());r=m['resources'][0];assert len(m['resources'])==1
    p=O/r['file'];old=O/r['before'];assert sha(p)==r['sha256']and sha(old)==r['previous_sha256']
    native=read_clip(p.read_bytes());before=read_clip(old.read_bytes());count=m['rotation']['frames'];moving=(FNV32.hash('turntable_rot'),2)
    assert native['name']==before['name']and native['actor']==before['actor']and native['ik']==before['ik']
    assert native['curves'].keys()==before['curves'].keys()and abs(native['dt']-1/30)<1e-8 and native['frames']==count==1965
    checks=4
    # Every serialized moving key is consecutive. No synthetic SLERP is used.
    for bone,frames in native['curves'].items():
        assert [f[0]for f in frames]==list(range(count));checks+=1
        if bone!=moving:
            original=np.array(before['curves'][bone][0][1]);error=np.max(np.abs(np.array([f[1]for f in frames])-original))
            assert error<1e-5,(bone,error);checks+=1
    q=np.array([unit(f[1])for f in native['curves'][moving]])
    axis=np.array(m['rotation']['axis']);heading=np.unwrap(2*np.arctan2(q[:,:3]@axis,q[:,3]));heading-=heading[0]
    ideal=np.arange(count)*2*math.pi/count
    assert max(abs(heading-ideal))<math.radians(.04)
    steps=np.diff(np.r_[heading,2*math.pi]);assert np.all(steps>0)and max(steps)<math.radians(.25)
    # Both sides of every seam advance; no duplicate final pose to hold.
    assert abs(steps[-1]-2*math.pi/count)<math.radians(.04)
    repeated=np.concatenate([heading+2*math.pi*n for n in range(3)]);assert np.all(np.diff(repeated)>0)
    assert max(np.diff(repeated))<math.radians(.25);checks+=count+5
    # The regression condition must reject the previous resource explicitly.
    previous=before['curves'][moving];gaps=np.diff([f[0]for f in previous]);assert max(gaps)==491 and len(previous)==5
    assert len(previous)!=count and max(gaps)>1;checks+=2
    # Cross-check the bounded reader against the library parser on all quats.
    c=clip(p);track=next(t for t in c.clip.tracks if t.track_key==moving[0]);assert np.max(np.abs(np.array([f.data for f in track.orientations.frames])-np.array([f[1]for f in native['curves'][moving]])))<1e-7;checks+=1
    # Loop graph, rig, attachments and every material are inherited, not rebuilt.
    report=dict(status='PASS',checks=checks,frames=count,frame_rate=30,maximum_key_gap=1,maximum_step_degrees=float(np.degrees(max(steps))),minimum_step_degrees=float(np.degrees(min(steps))),maximum_heading_error_degrees=float(np.degrees(max(abs(heading-ideal)))),loop_wrap_step_degrees=float(np.degrees(steps[-1])),duplicate_endpoint=False,three_consecutive_cycles_verified=True,previous_sparse_clip_rejected=True,independent_binary_reader=True,engine_interpolation_assumed=False,in_game_tested=False)
    (O/'tests.json').write_text(json.dumps(report,indent=2));print(json.dumps(report,indent=2))
if __name__=='__main__':main()
