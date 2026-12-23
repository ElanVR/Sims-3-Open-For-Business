import io,json
from animation_retarget import *
from s3py.animation.rig import SkeletonRig
from native_animation_slots import read_slots,slot_local
for age in ['a','c']:
    source=source_skeleton(('au'if age=='a'else'cu')+'Skel_controls.cres');target=target_skeleton(('au'if age=='a'else'cu')+'Rig.rig')
    anim=decode((RESEARCH/('a2o-shppingBag-carry_anim.bin'if age=='a'else'c2o-shoppingBag-carry_anim.bin')).read_bytes())
    sp,_=source_pose(source,anim,0,False);tp,_=retarget(source,target,sp,True,False);w=target.world(tp)
    print(age,'HAND',w['b__R_Hand__'],'ANCHOR',w['b__R_ThighTarget_slot'],'GRIP',source.bones['r_hand_grip'])
    r=SkeletonRig();r.read(io.BytesIO((RESEARCH/(('au'if age=='a'else'cu')+'Rig.rig')).read_bytes()))
    for chain in r.ik_chains:
        if any(b.name=='b__R_Hand__'for b in chain.bones):print('ARM CHAIN',[b.name for b in chain.bones],[b.name if b else None for b in chain.info_nodes],chain.pole.name,chain.slot_info.name,chain.slot_offset.name,chain.root.name)
    bind=target.world(target.bind());print('BIND HAND SLOT',bind['b__R_Hand_slot'])
