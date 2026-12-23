"""Compare serialized actor roots with original ANIMs in the actual RSLT frame."""
from pathlib import Path
import hashlib,json,struct,sys
ROOT=Path(__file__).resolve().parents[1]
sys.path[:0]=[str(ROOT),str(ROOT/'tools')]
import numpy as np
from animation_retarget import COORDINATES,source_skeleton,source_pose,rotate,multiply,inverse,unit
from build_salon_alignment_0282 import root_position_region
from build_trade_objects import skeleton
from build_workbench_animations_0350 import BY,KINDS,A
from social_motion_source_0338 import read_anim
from clip_verify import read_clip
from native_animation_slots import read_slots,slot_local
from dbpf import read_index,read_resource
from s3py.helpers import FNV32
from research_workbenches_0350 import O,dump

OUT=Path('D:/TS3_Modding_Build/OFB/workbench_alignment_0_35_4')
def sha(p):return hashlib.sha256(Path(p).read_bytes()).hexdigest()
def main():
    m=json.loads((OUT/'assets_manifest.json').read_text(encoding='utf8'))
    base=Path(m['base']);assert sha(base)==m['base_sha256'];index={e[:3]:e for e in read_index(base)}
    assets=json.loads((O/'assets/manifest.json').read_text(encoding='utf8'))['objects']
    labels={'Toys':'ToyWorkbench','Flowers':'FlowerWorkbench','Robotics':'RobotWorkbench'}
    source=source_skeleton('auSkel_controls.cres');checks=frames=0;results=[]
    for row in m['resources']:
        old=Path(row['previous_file']).read_bytes();raw=Path(row['file']).read_bytes()
        key=tuple(row[k] for k in ['type','group','instance'])
        assert read_resource(base,index[key])==old
        assert hashlib.sha256(old).hexdigest()==row['previous_sha256'] and sha(row['file'])==row['sha256']
        header,start,count,_=root_position_region(old);assert root_position_region(raw)[:3]==(header,start,count)
        masked=bytearray(raw);masked[header+8:header+16]=old[header+8:header+16];masked[start:start+count*8]=old[start:start+count*8]
        assert bytes(masked)==old,'Unrelated animation byte changed'
        before,after=read_clip(old),read_clip(raw)
        assert before['actor']==after['actor']=='x' and before['name']==after['name']==row['name']
        assert before['frames']==after['frames'] and before['dt']==after['dt']
        checks+=8
        obj=next(o for o in assets if o['label']==labels[row['kind']])
        rig,_=skeleton(BY[obj['stem'].lower()+'_cres']);route=next(r for r in obj['routes'] if r['slot_hash']==FNV32.hash('RoutingSlot_0'))
        op,oq=rig.world(rig.bind())[route['source']];center=np.array(obj['source_center'])
        slots=read_slots(read_resource(base,index[0xd3044521,0,obj['keys']['Slots']]))
        native_route=next(r for r in slots if r['name']==FNV32.hash('RoutingSlot_0'))
        rp,rq=slot_local(native_route)
        assert np.linalg.norm(rp-rotate(COORDINATES,op-center))<2e-6
        rawsource=A/(row['source']+'_anim.bin');assert sha(rawsource)==row['source_sha256']
        anim=read_anim(rawsource)
        oldroot=before['curves'][FNV32.hash('b__ROOT_bind__'),1];newroot=after['curves'][FNV32.hash('b__ROOT_bind__'),1]
        maximum=0.;old_errors=[];deltas=[]
        assert len(oldroot)==len(newroot)==before['frames']
        for (frame,oldp),(nextframe,newp) in zip(oldroot,newroot):
            assert frame==nextframe
            time=min(anim['duration_ms'],int(frame*1000/30+1/6))
            pose,_=source_pose(source,anim,time,False)
            authored=source.world(pose,['root_rot'])['root_rot'][0]
            expected=rotate(COORDINATES,op-center+rotate(oq,authored))
            original=rp+rotate(rq,np.array(oldp));corrected=rp+rotate(rq,np.array(newp))
            error=float(np.linalg.norm((corrected-expected)[[0,2]]));maximum=max(maximum,error)
            assert error<.012,(row['name'],frame,error)
            delta=corrected-original
            assert np.linalg.norm(delta-np.array([.5,0,0]))<.004,(row['name'],frame,delta)
            old_errors.append(float(np.linalg.norm((original-expected)[[0,2]])))
            deltas.append(delta.tolist());frames+=1;checks+=3
        assert min(old_errors)>.45,'Previous clip did not reproduce the reported half-meter shift'
        results.append(dict(name=row['name'],kind=row['kind'],phase=row['phase'],frames=len(newroot),
            max_horizontal_error_m=maximum,previous_min_horizontal_error_m=min(old_errors),
            average_world_correction_m=np.mean(deltas,axis=0).tolist()))
    assert len(results)==36
    report=dict(status='PASS',checks=checks,frames=frames,clips=len(results),previous_clips_rejected=len(results),
        max_horizontal_error_m=max(r['max_horizontal_error_m'] for r in results),results=results,
        native_game_executed=False,scope='All serialized actor root frames against original source channels and current native RSLT; other bytes identical',
        sources={'tools/build_workbench_alignment_0354.py':sha(ROOT/'tools/build_workbench_alignment_0354.py'),
                 'tools/verify_workbench_alignment_0354.py':sha(__file__)})
    dump(OUT/'verification.json',report)
    print('Workshop alignment PASS:',frames,'frames;',len(results),'previous clips rejected; max horizontal error',report['max_horizontal_error_m'],'m')
if __name__=='__main__':main()
