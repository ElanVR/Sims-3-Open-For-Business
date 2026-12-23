"""Read packed prop CLIPs and check their hand-relative transforms.

Compare direct TS2 grip/CRES composition with TS3 rig/CLIP/BOND composition.
The ANIM sampler remains provisional; this verifies coordinate conversion and
attachment calibration, not runtime blending or original temporal fidelity.
"""
import io,json,math
import numpy as np
from animation_retarget import BASE,Skeleton,source_skeleton,source_pose,rotate,multiply,inverse,unit
from build_trade_objects import skeleton,original,axes,D
from clip_verify import read_clip
from s3py.animation.rig import SkeletonRig,BoneDelta
from s3py.helpers import FNV32
from ts2_anim import decode

def main():
    objects=json.loads((BASE/'local_ts3_trade_objects/manifest.json').read_text())['objects']
    labels={o['label']:o for o in objects};byactor={'register':('Register',None),'clipboard':('Clipboard','l'),'pen':('Pen','r'),'customerCash':('Cash','l'),'cashierCash':('Cash','r')}
    checks=0;max_position=0.;max_angle=0.;samples=[]
    for record in json.loads((BASE/'local_ts3_trade_animations/manifest.json').read_text())['clips']:
        if not record['source'].startswith('o2') or record.get('age_namespace_alias_of'):continue
        decoded=read_clip((BASE/'local_ts3_trade_animations'/record['file']).read_bytes());label,side=byactor[decoded['actor']]
        native=SkeletonRig();native.read(io.BytesIO((BASE/'local_ts3_trade_objects'/(label+'.rig')).read_bytes()))
        target=Skeleton({b.name:dict(p=np.array(b.position),q=unit(np.array(b.orientation)),parent=b.parent.name if b.parent else None)for b in native.bones})
        src,_=skeleton(original({'Register':'cashRegister_cres','Clipboard':'accessoryClipBoard_cres','Cash':'cashRegisterBills_cres','Pen':'accessoryPen_cres'}[label]))
        anim=decode((BASE/'research/register_port'/(record['source']+'_anim.bin')).read_bytes())
        gp=np.zeros(3);gq=np.array([0.,0.,0.,1.]);dp=gp;dq=gq
        if side:
            child=record['source'].startswith('o2c-');sim=source_skeleton('cuSkel_controls.cres'if child else'auSkel_controls.cres');grip=sim.bones[side+'_hand_grip'];gp,gq=grip['p'],grip['q']
            bond=BoneDelta();bond.read(io.BytesIO((BASE/'research/animations'/('cfShoesLowHeel_strapsBownormal.bond'if child else'afBottomPantsSkinnyLegLowRise_longnormal.bond')).read_bytes()))
            delta=bond.deltas[FNV32.hash('b__'+side.upper()+'_Hand_slot')];dp=np.array(delta.position);dq=unit(np.array(delta.orientation))
        for frame in sorted({0,decoded['frames']//4,decoded['frames']//2,decoded['frames']*3//4,decoded['frames']-1}):
            tp=target.bind()
            for n in tp:
                h=FNV32.hash(n);p,q=tp[n]
                if(h,1)in decoded['curves']:p=np.array(decoded['curves'][h,1][frame][1])
                if(h,2)in decoded['curves']:q=unit(np.array(decoded['curves'][h,2][frame][1]))
                tp[n]=p,q
            target_world=target.world(tp);sp,_=source_pose(src,anim,min(frame*1000/30,anim['duration_ms']),False);source_world=src.world(sp)
            for n,(p,q)in source_world.items():
                ap,aq=target_world[n]
                if side:
                    expected_p=gp+rotate(gq,p);expected_q=unit(multiply(multiply(gq,q),inverse(D)))
                    actual_p=dp+rotate(dq,ap);actual_q=unit(multiply(dq,aq))
                else:
                    axis=axes(label)
                    scene_offset=np.array(labels[label].get('registration',{}).get('scene_offset_from_containment',[0,0,0]))
                    expected_p=rotate(axis,p)+scene_offset;expected_q=unit(multiply(multiply(axis,q),inverse(axis)));actual_p,actual_q=ap,aq
                error=float(np.linalg.norm(actual_p-expected_p));angle=math.degrees(2*math.acos(np.clip(abs(np.dot(expected_q,actual_q)),0,1)))
                assert error<.002,(record['file'],frame,n,'position',error)
                assert angle<.4,(record['file'],frame,n,'orientation',angle)
                checks+=2;max_position=max(max_position,error);max_angle=max(max_angle,angle)
            samples.append(dict(clip=record['name'],frame=frame,object=label))
    report=dict(assertions=checks,clips=len({s['clip']for s in samples}),sampled_frames=len(samples),max_position_error_m=max_position,max_orientation_error_degrees=max_angle,
                in_game_tested=False,limitations=['Original ANIM interpolation remains provisional','Runtime skinning, CAS morph variation and phase synchronization require TS3'])
    (BASE/'build/trade_prop_contacts_report.json').write_text(json.dumps(report,indent=2),encoding='utf8');print(json.dumps(report,indent=2))

if __name__=='__main__':main()
