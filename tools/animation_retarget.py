"""TS2 PC -> TS3 skeleton retargeting, in meters, with FK and two-bone IK.

Tools only: uses s3py (GPL-3.0) for the TS3 container, gmdc_tools (MIT)
for CRES. Source animations stay traceable; unsupported IK fails explicitly.
"""
import io
import math
import sys
from pathlib import Path
import numpy as np
from ts2_anim import decode

BASE = Path(__file__).resolve().parents[1]
RESEARCH = BASE/'research/animations'
sys.path[:0] = [str(RESEARCH/'vendor'), str(BASE/'build/gmdc_source')]
from s3py.animation.rig import SkeletonRig
from s3py.helpers import FNV32
from gmdc_tools import load_resource

IDENTITY = np.array([0.,0.,0.,1.])
COORDINATES = np.array([0., math.sqrt(.5), math.sqrt(.5), 0.])

def unit(v):
    n = np.linalg.norm(v)
    if n < 1e-10: raise ValueError('Degenerate vector/quaternion')
    return np.asarray(v)/n
def inverse(q): return np.array([-q[0],-q[1],-q[2],q[3]])/np.dot(q,q)
def multiply(a,b):
    x,y,z,w=a;X,Y,Z,W=b
    return np.array([w*X+x*W+y*Z-z*Y,w*Y+y*W+z*X-x*Z,
                     w*Z+z*W+x*Y-y*X,w*W-x*X-y*Y-z*Z])
def rotate(q,v):
    x,y,z,w=q;X,Y,Z=v
    a,b,c = y*Z-z*Y,z*X-x*Z,x*Y-y*X
    return np.array([X+2*(y*c-z*b+w*a),Y+2*(z*a-x*c+w*b),Z+2*(x*b-y*a+w*c)])
def euler(xyz):
    x,y,z = np.radians(xyz)/2
    sx,sy,sz = np.sin([x,y,z]);cx,cy,cz = np.cos([x,y,z])
    return np.array([cz*cy*sx-sz*cx*sy,cz*cx*sy+sz*cy*sx,
                     sz*cx*cy-cz*sx*sy,cz*cx*cy+sz*sx*sy])
def between(a,b):
    a,b = unit(a),unit(b)
    d = np.clip(np.dot(a,b),-1.,1.)
    if d > .99999999: return IDENTITY.copy()
    if d < -.99999999:
        v = np.eye(3)[np.argmin(np.abs(a))]
        return np.r_[unit(np.cross(a,v)),0.]
    return unit(np.r_[np.cross(a,b),1+d])
def blend(a,b,t):
    if np.dot(a,b) < 0: b = -b
    d = np.clip(np.dot(a,b),-1.,1.)
    if d > .9995: return unit(a*(1-t)+b*t)
    theta = math.acos(d)
    return (math.sin((1-t)*theta)*a+math.sin(t*theta)*b)/math.sin(theta)

class Skeleton:
    def __init__(self,bones):
        self.bones = bones
        self.names = list(bones)
    def bind(self):
        return {n:(b['p'].copy(), b['q'].copy()) for n,b in self.bones.items()}
    def world(self,pose,names=None):
        done = {}
        def visit(n):
            if n in done: return done[n]
            p,q = pose[n];parent = self.bones[n]['parent']
            if parent:
                pp,pq = visit(parent);p,q = pp+rotate(pq,p),unit(multiply(pq,q))
            done[n] = (p,q)
            return done[n]
        for n in self.names if names is None else names: visit(n)
        return done
    def set_world_rotation(self,pose,name,q):
        parent = self.bones[name]['parent']
        parentq = self.world(pose,(parent,))[parent][1] if parent else IDENTITY
        pose[name] = (pose[name][0], unit(multiply(inverse(parentq),q)))

def source_skeleton(filename='auSkel_controls.cres'):
    r = load_resource(str(RESEARCH/filename),0)
    nodes = {n.index:n for n in r.nodes if hasattr(n,'T_loc') and n.obj_string}
    byindex = {n.index:n.obj_string for n in nodes.values()}
    bones = {}
    for n in nodes.values():
        parent = next((p.index for p in r.nodes if (1,0,n.index) in getattr(p,'child_nodes',[])),None)
        bones[n.obj_string] = dict(p=np.array(n.T_loc),q=unit(np.array(n.T_rot)),parent=byindex.get(parent))
    skeleton = Skeleton(bones)
    # TS2 hand goals are animated in model space despite their CRES parent
    # being root_trans. OpenTS2's SimCharacterComponent.SetupAnimationRig
    # reparents these two goals before applying curves. Keeping root_trans
    # here applies the pelvis translation and its axis rotation a second
    # time, making the cashier reach over a metre beyond the keyboard.
    # Preserve the CRES world bind transform for unanimated goal components.
    world = skeleton.world(skeleton.bind())
    for name in ('l_handcontrol0', 'r_handcontrol0'):
        if name not in bones or bones[name]['parent'] != 'root_trans':
            continue
        root = bones['root_trans']['parent']
        rp, rq = world[root]
        p, q = world[name]
        bones[name] = dict(p=rotate(inverse(rq), p-rp),
                           q=unit(multiply(inverse(rq), q)), parent=root)
    return Skeleton(bones)

def target_skeleton(filename='auRig.rig'):
    r = SkeletonRig();r.read(io.BytesIO((RESEARCH/filename).read_bytes()))
    return Skeleton({b.name:dict(p=np.array(b.position),q=unit(np.array(b.orientation)),
                                parent=b.parent.name if b.parent else None,hash=FNV32.hash(b.name)) for b in r.bones})

def mapping():
    m = {'root_rot':'b__ROOT_bind__','pelvis':'b__Pelvis__','spine0':'b__Spine0__',
         'spine1':'b__Spine1__','spine2':'b__Spine2__','neck':'b__Neck__','head':'b__Head__'}
    for s in 'lr':
        for src,dst in [('thigh','Thigh'),('calf','Calf'),('foot','Foot'),('toe','Toe'),
                        ('clavicle','Clavicle'),('upperarm','UpperArm'),('bicep','Bicep'),
                        ('forearm','Forearm'),('wrist','Wrist'),('hand','Hand')]:
            m[f'{s}_{src}'] = f'b__{s.upper()}_{dst}__'
        for src,dst in [('index','Index'),('mid','Mid'),('pinky','Pinky'),('thumb','Thumb')]:
            for i in range(3 if src=='thumb' else 2):
                m[f'{s}_{src}{i}'] = f'b__{s.upper()}_{dst}{i}__'
    return m

def solve(skeleton,pose,start,middle,end,target,pole,rotation=None,weight=1,rotation_weight=None):
    """Analytic IK: bone lengths fixed; bend follows source hint, not an axis guess."""
    world = skeleton.world(pose,(start,middle,end))
    a,b,c = (world[n][0] for n in (start,middle,end))
    l1,l2 = np.linalg.norm(b-a),np.linalg.norm(c-b)
    # A partial IK influence interpolates the goal before solving. Blending
    # both joint rotations afterwards applies a different nonlinear motion.
    # Position and rotation weights remain explicit; the source WeightIk
    # semantics are not inferred from OpenTS2's separate ContactIk curves.
    weight = float(np.clip(weight, 0, 1))
    rotation_weight = weight if rotation_weight is None else float(np.clip(rotation_weight, 0, 1))
    target = c+(np.asarray(target)-c)*weight
    dvec = target-a; d = np.linalg.norm(dvec)
    if d < 1e-7: return dict(error=0,unreachable=False)
    axis = dvec/d
    distance = np.clip(d,abs(l1-l2)+1e-6,l1+l2-1e-6)
    hint = pole-a; hint -= axis*np.dot(hint,axis)
    if np.linalg.norm(hint) < 1e-7:
        hint = b-a-axis*np.dot(b-a,axis)
    if np.linalg.norm(hint) < 1e-7:
        fallback = np.eye(3)[np.argmin(np.abs(axis))]
        hint = np.cross(axis,fallback)
    along = (l1*l1-l2*l2+distance*distance)/(2*distance)
    elbow = a+axis*along+unit(hint)*math.sqrt(max(0,l1*l1-along*along))
    goal = a+axis*distance
    q0 = world[start][1]
    q1 = multiply(between(b-a,elbow-a),q0)
    skeleton.set_world_rotation(pose,start,q1)
    world = skeleton.world(pose,(start,middle,end));a,b,c = (world[n][0] for n in (start,middle,end))
    q0 = world[middle][1]; q1 = multiply(between(c-b,goal-b),q0)
    skeleton.set_world_rotation(pose,middle,q1)
    if rotation is not None:
        q0 = skeleton.world(pose,(end,))[end][1]
        skeleton.set_world_rotation(pose,end,blend(q0,rotation,rotation_weight))
    error = float(np.linalg.norm(skeleton.world(pose,(end,))[end][0]-target))
    return dict(error=error,unreachable=d>l1+l2 or d<abs(l1-l2))

def source_pose(skeleton,anim,time,ik=True):
    pose = skeleton.bind()
    channels = anim['targets'][0]['channels']
    hashes = {c['crc']:c['name'] for c in channels}
    byattr = {(c['name'],c['attribute']):c for c in channels}
    for c in channels:
        if c['name'] not in pose or c['attribute'] not in (0,1): continue
        values = np.array([v.sample(time) for v in c['components']])
        p,q = pose[c['name']]
        if c['attribute']==0 and c['type']==3: q = euler(values)
        elif c['attribute']==1 and c['type']==4: p = values
        else: raise ValueError('Unsupported skeletal channel')
        pose[c['name']] = (p,q)
    results = []
    if ik:
        for chain in anim['targets'][0]['ik']:
            first = chain['targets'][0]
            control = hashes.get(first['translation'])
            if control not in pose:
                raise ValueError(f'IK controller not in CRES: {control}')
            side = control[0]
            limb = 'foot' if '_foot_' in control else 'hand'
            if limb=='hand' and len(chain['targets'])>1:
                # Two interacting actors need scene-space offsets. Keep FK in
                # prototypes until the other actor/object is supplied.
                results.append(dict(deferred='paired hand target',control=control))
                continue
            start,mid,end = ((f'{side}_thigh',f'{side}_calf',f'{side}_foot') if limb=='foot'
                             else (f'{side}_upperarm',f'{side}_forearm',f'{side}_hand'))
            pole = hashes.get(chain['twist'],f'{side}_{limb}_ikpole')
            rotation_control = hashes.get(first['rotation2']) if first['rotation2'] else None
            w = skeleton.world(pose, (control,pole,rotation_control) if rotation_control else (control,pole))
            weight = 1.
            if limb=='hand':
                c = byattr.get((hashes.get(chain['weight']),4))
                if c: weight = float(np.clip(c['components'][0].sample(time),0,1))
            # Hand Rotation2 is an additional wrist orientation controller;
            # it is serialized separately from the positional goal. The
            # original base goal plus its rotation child define the actual
            # hand frame. Ignoring this child loses the -90 degree hand-axis
            # calibration present in every checkout/restock clip.
            rotation_control = hashes.get(first['rotation2']) if first['rotation2'] else None
            rotation = w[rotation_control][1] if rotation_control in w else w[control][1]
            # OpenTS2 maps the target's ContactIk channel to positional
            # influence. Preserve the existing WeightIk influence separately;
            # its full native TS2 semantics have not yet been certified.
            contact = byattr.get((hashes.get(first['contact']),3)) if first['contact'] else None
            contact_weight = float(np.clip(contact['components'][0].sample(time),0,1)) if contact else 1.
            result = solve(skeleton,pose,start,mid,end,w[control][0],w[pole][0],rotation,
                           weight*contact_weight,rotation_weight=weight)
            result.update(control=control,limb=limb,weight=weight,contact_weight=contact_weight)
            results.append(result)
    return pose,results

def toe_rest(source,target,src,dst):
    """Rest frames for the toe transfer (cached on the skeleton objects)."""
    cache = source.__dict__.setdefault('_toe_rest',{})
    key = (id(target),src,dst)
    if key not in cache:
        sw = source.world(source.bind());tw = target.world(target.bind())
        parent = source.bones[src]['parent']
        cache[key] = (unit(multiply(inverse(sw[parent][1]),sw[src][1])),unit(multiply(COORDINATES,sw[src][1])),
                      tw[dst][1],target.bind()[dst][1],target)
    return cache[key][:4]

def toe_local(source,target,src,dst,bend):
    """TS3 toe local rotation for a TS2 toe local rotation `bend` (relative to l/r_foot).

    TS2 toe frames are level at rest while TS3's follow the pitched foot, so copying
    the world rotation (as for the other bones) bent every toe about 100 degrees down
    (seen in game, 0.37.3). The TS2 toe bend relative to its bind is carried into the
    TS3 toe rest frame instead: a TS2 toe at bind gives the TS3 rest toe, as native
    TS3 standing clips have it."""
    L0,A,T,R = toe_rest(source,target,src,dst)
    G = multiply(multiply(A,multiply(inverse(L0),bend)),inverse(A))
    return unit(multiply(R,multiply(multiply(inverse(T),G),T)))

def retarget(source,target,pose,arms_only=False,feet=True):
    world = source.world(pose)
    out = target.bind()
    m = mapping()
    reverse = {v:k for k,v in m.items()}
    done = {}
    for dst,bone in target.bones.items():
        src = reverse.get(dst)
        parent = bone['parent']
        pp,parentq = done[parent] if parent else (np.zeros(3),IDENTITY)
        p,q = out[dst]
        if src in world and (not arms_only or src.startswith('r_')):
            desired = unit(multiply(COORDINATES,world[src][1]))
            if src.endswith('_foot'):
                desired = multiply(desired,between(target.bones[dst.replace('Foot','Toe')]['p'],np.array([0.,1.,0.])))
            if src=='root_rot': p = rotate(COORDINATES,world[src][0])
            q = unit(multiply(inverse(parentq),desired))
            if src.endswith('_toe') and source.bones[src]['parent'] in world:
                q = toe_local(source,target,src,dst,unit(multiply(inverse(world[source.bones[src]['parent']][1]),world[src][1])))
            out[dst] = (p,q)
        done[dst] = (pp+rotate(parentq,p),unit(multiply(parentq,q)))
    # TS2 has two phalanges; distribute the distal bend over TS3's two distal
    # joints. Copy middle to ring, the additional TS3 finger, to keep a grip.
    for s in ('R',) if arms_only else ('R','L'):
        for finger in ('Index','Mid','Pinky'):
            n = f'b__{s}_{finger}1__';q = out[n][1]
            half = blend(IDENTITY,q,.5)
            out[n] = (out[n][0],half)
            n2 = f'b__{s}_{finger}2__';out[n2] = (out[n2][0],half)
        for i in range(3):
            n = f'b__{s}_Ring{i}__';other = f'b__{s}_Mid{i}__'
            out[n] = (out[n][0],out[other][1].copy())
    errors = []
    if feet and not arms_only:
        # Keep the source's ground contacts with TS3's shorter leg segments.
        # Lower the pelvis just enough for both legs to reach; never stretch.
        tw = target.world(out,[f'b__{s}_{joint}__' for s in 'LR' for joint in ('Thigh','Calf','Foot')]);lower = 0.
        for s in 'lr':
            begin = f'b__{s.upper()}_Thigh__';mid = f'b__{s.upper()}_Calf__';end = f'b__{s.upper()}_Foot__'
            goal = rotate(COORDINATES,world[f'{s}_foot_ikctr'][0])
            length = np.linalg.norm(tw[mid][0]-tw[begin][0])+np.linalg.norm(tw[end][0]-tw[mid][0])
            horizontal = np.linalg.norm((tw[begin][0]-goal)[[0,2]])
            vertical = math.sqrt(max(0,(length-1e-5)**2-horizontal**2))
            lower = max(lower,tw[begin][0][1]-goal[1]-vertical)
        if lower>0:
            p,q = out['b__ROOT_bind__'];p=p.copy();p[1]-=lower
            out['b__ROOT_bind__']=(p,q)
        for s in 'lr':
            ctrl = world[f'{s}_foot_ikctr'][0]
            pole = world[f'{s}_foot_ikpole'][0]
            end = f'b__{s.upper()}_Foot__'
            desiredq = target.world(out,(end,))[end][1]
            r = solve(target,out,f'b__{s.upper()}_Thigh__',f'b__{s.upper()}_Calf__',end,
                      rotate(COORDINATES,ctrl),rotate(COORDINATES,pole),desiredq)
            r['side'] = s;errors.append(r)
    return out,errors
