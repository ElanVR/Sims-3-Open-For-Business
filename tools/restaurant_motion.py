"""Restaurant-only IK reference spaces; leave approved retail conversion intact.

Browse-menu ANIM targets are type 1 with BoneCrc=spine2. Their controller
translations and twist vectors are local to that animated bone, not model
space (type 0). Treating both kinds alike puts the hands near the floor and
crosses the arms. Resolve the serialized reference before the existing solver.
"""
import numpy as np
from animation_retarget import Skeleton,source_skeleton,rotate,inverse,source_pose as model_pose
_ADULT=source_skeleton()

def child_ratio(skeleton,side):
    names=(side+'_forearm',side+'_hand')
    return sum(np.linalg.norm(skeleton.bones[n]['p'])for n in names)/sum(np.linalg.norm(_ADULT.bones[n]['p'])for n in names)

class SampledComponent:
    def __init__(self,value):self.value=value
    def sample(self,time):return self.value

def source_pose(skeleton,anim,time,ik=True):
    if not ik:return model_pose(skeleton,anim,time,False)
    channels=anim['targets'][0]['channels'];names={c['crc']:c['name']for c in channels}
    bones={n:dict(v)for n,v in skeleton.bones.items()}
    for chain in anim['targets'][0]['ik']:
        for target in chain['targets']:
            if target['type']!=1:continue
            if target['actor']!=0:raise ValueError('External restaurant IK actor needs a scene transform')
            reference=names.get(target['bone']);control=names.get(target['translation'])
            if reference not in bones or control not in bones:raise ValueError('Unresolved restaurant bone-relative hand target')
            bones[control]['parent']=reference
        if chain['twist_bone']:
            reference=names.get(chain['twist_bone']);pole=names.get(chain['twist'])
            if reference not in bones or pole not in bones:raise ValueError('Unresolved restaurant bone-relative twist vector')
            bones[pole]['parent']=reference
    if anim.get('restaurant_adapt_from_adult'):
        # No distinct original child standing browse exists in this source set.
        # Adapt reach from each shoulder. Scaling from the torso origin would
        # also scale its shoulder offset, and still overextend the child arm.
        child=Skeleton(bones);cfk,_=model_pose(child,anim,time,False);afk,_=model_pose(_ADULT,anim,time,False)
        cw=child.world(cfk);aw=_ADULT.world(afk)
        target=dict(anim['targets'][0]);adapted=[]
        for channel in channels:
            copy=dict(channel)
            if channel['attribute']==1 and channel['name'].startswith(('l_handcontrol','r_handcontrol','l_hand_ikpole','r_hand_ikpole')):
                side=channel['name'][0];ref=bones[channel['name']]['parent'];local=np.array([c.sample(time)for c in channel['components']])
                ap,aq=aw[ref];cp,cq=cw[ref];goal=ap+rotate(aq,local)
                wanted=cw[side+'_upperarm'][0]+(goal-aw[side+'_upperarm'][0])*child_ratio(skeleton,side)
                local=rotate(inverse(cq),wanted-cp)
                copy['components']=[SampledComponent(v)for v in local]
            adapted.append(copy)
        target['channels']=adapted;anim=dict(anim,targets=[target]+anim['targets'][1:])
    return model_pose(Skeleton(bones),anim,time,True)
