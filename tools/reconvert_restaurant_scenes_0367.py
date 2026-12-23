"""0.36.7 trial/build: re-convert restaurant BODY clips with the 0.34 scene
converter used by the accepted Hire scene and the workbench robot repair
(build_business_scenes_0340.convert: explicit AnimCurve tangents, 30 Hz clock,
per-chain IK weights, independent foot ContactIk, continuous wrist twist,
LookAt head). Output keeps the restaurant clip NAME (same instance), so the
shipped graphs, events and props are unchanged.

usage: reconvert_restaurant_scenes_0367.py OUTDIR clipname=source:role[:peer] ...
"""
from pathlib import Path
import sys,json,inspect,hashlib,shutil
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B/'tools'),str(B)]
import build_business_scenes_0340 as body
import numpy as np
# The accepted 0.34 solver, with one correction for these sources: several
# targets of one chain may SHARE a translation controller (seated TS2 hands:
# r_handcontrol1_noxyzoffset -> mouth_grip, thigh surface, eye grips; cook:
# l_handcontrol1 model space AND on the stove). The 0.34 code reparents the
# shared controller once, so the LAST target's bone wins for all of them
# (drinking hand ends on the thigh). Each type 1/2 target gets its own copy of
# the controller, parented to its own bone, posed with the same channels.
PATCHED_POSE_AT=None
OBJECT_CONTACT_FK=False
OBJECT_REFERENCES=True
OBJECT_ARM_FROM_LEGACY=False  # measured 0.36.8: brings the legacy jitter back (jerk 80-154 mm)
def patched_pose_at_source():
 import inspect
 src=inspect.getsource(body.pose_at)
 old="   if g['type']:bones[names[g['translation']]]['parent']=names[g['bone']]if g['type']==1 else'peer:'+peer_names[g['bone']]"
 assert old in src
 src=src.replace(old,"""   if g['type']:
    ctl=names[g['translation']];parent=names[g['bone']]if g['type']==1 else'peer:'+peer_names[g['bone']];clone=ctl+'@'+parent
    bones[clone]=dict(bones[ctl],parent=parent);clones[(c['name'],id(g))]=clone;copies[clone]=ctl""")
 src=src.replace(" target=anim['targets'][0];"," target=anim['targets'][0];clones={};copies={};",1)
 old2=" rig=Skeleton(bones);pose,_=source_pose(rig,anim,t,False);rest=rig.world(rig.bind());metrics=[]"
 assert old2 in src
 src=src.replace(old2,old2+"\n for clone,ctl in copies.items():pose[clone]=pose[ctl]")
 old3="   control=names[g['translation']];q=world[names[g['rotation2']]][1]if g['rotation2']else world[control][1]"
 assert old3 in src
 src=src.replace(old3,"   control=clones.get((c['name'],id(g)),names[g['translation']]);q=world[names[g['rotation2']]][1]if g['rotation2']else world[control][1]")
 # Peer anchor (TS2 axes): distance along the actor's forward and facing.
 old4="bones['peerAnchor']=dict(p=rotate(inverse(COORDINATES),np.array([0.,0.,1.])),q=np.array([0.,0.,1.,0.]),parent=None)"
 assert old4 in src
 src=src.replace(old4,"bones['peerAnchor']=dict(p=rotate(inverse(COORDINATES),np.array([0.,0.,PEER_DISTANCE])),q=np.array([0.,0.,1.,0.]),parent=None)")
 # Measured and rejected (0.36.7): reading an unpartnered object contact in
 # model space puts the cook's hand 46 cm and the tray hand 45 cm off the
 # handle; the 0.34 behaviour (drop that target) is kept.
 # Measured and rejected (0.36.8): keeping the arm FK leaves the cook's grip
 # 55 cm off the pan (the FK is not on the handle).
 if OBJECT_CONTACT_FK:
  loop=" for c in target['ik']:\n  wc=attrs.get("
  assert loop in src
  src=src.replace(loop," for c in target['ik']:\n  if not peer and any(g['type']==2 for g in c['targets']):metrics.append(dict(limb='object_contact_fk',weight=0.));continue\n  wc=attrs.get(",1)
 # 0.36.8: OBJECT contacts (type 2) without a Sim partner resolve against the
 # accepted legacy object references (restaurant_scene_motion.external: the
 # original stove CRES + its o2a ANIM at route_stove_0_n; the tray on the
 # counter / in the right hand). That is how the accepted cook clip holds the
 # fry-pan handle; the 0.34 solve then removes the per-frame noise.
 if OBJECT_REFERENCES:
  skip1="   if g['type']==2 and not peer:continue # The other actor's self/feet solve has no cyclic dependence.\n"
  assert skip1 in src
  src=src.replace(skip1,"""   if g['type']==2 and not peer:
    ctl=names[g['translation']];syn='obj:%x'%g['bone'];bones.setdefault(syn,dict(p=np.zeros(3),q=np.array([0.,0.,0.,1.]),parent=None));clone=ctl+'@'+syn
    bones[clone]=dict(bones[ctl],parent=syn);clones[(c['name'],id(g))]=clone;copies[clone]=ctl;objects[syn]=g['bone'];continue
""",1)
  src=src.replace(" target=anim['targets'][0];clones={};copies={};"," target=anim['targets'][0];clones={};copies={};objects={};",1)
  src=src.replace("\n for clone,ctl in copies.items():pose[clone]=pose[ctl]","\n for clone,ctl in copies.items():pose[clone]=pose[ctl]\n if objects:\n  refs=OBJECT_EXTERNAL(anim['name'].removesuffix('_anim'),t,rig.world(pose))\n  for syn,h in objects.items():pose[syn]=refs[h]",1)
  skip2="   if g['type']==2 and not peer:continue\n   cc="
  assert skip2 in src
  src=src.replace(skip2,"   if g['type']==2 and not peer and (c['name'],id(g)) not in clones:continue\n   cc=",1)
 # The arm that touches the object takes the accepted legacy source solve
 # (restaurant_scene_motion.source_pose blends the object/model goals the way
 # the accepted cook clip holds the pan). Body, other arm and TS3 retarget stay
 # on the 0.34 path.
 if OBJECT_ARM_FROM_LEGACY:
  end=" return {n:pose[n]for n in src.names},metrics"
  assert end in src
  src=src.replace(end,"""
 if objects and not peer:
  for side,arm in LEGACY_OBJECT_ARM(anim,t).items():
   for n,v in arm.items():
    if n in pose:pose[n]=v
"""+end,1)
 return src
# Object partners (TS2 o2a ANIM on the object's own skeleton). The TS3 rig of
# the converted original object keeps the TS2 bone names; map it back to TS2
# axes. The object stands PEER_DISTANCE ahead facing the actor (route slot).
OBJECT_RIGS={'o2a-industrialStove-cook':B/'modules/restaurant/objects/stove/models/rig/Stove.rig'}
def object_skeleton(rig_path):
 import io
 from animation_retarget import Skeleton,COORDINATES,rotate,inverse,multiply
 from s3py.animation.rig import SkeletonRig
 rig=SkeletonRig();rig.read(io.BytesIO(Path(rig_path).read_bytes()));ci=inverse(COORDINATES);bones={}
 for b in rig.bones:
  q=np.array(b.orientation,float);bones[b.name]=dict(p=rotate(ci,np.array(b.position,float)),q=multiply(multiply(ci,q),COORDINATES),parent=b.parent.name if b.parent else None)
 return Skeleton(bones)
SRC=[B/'research/restaurant_completion/animations',B/'research/restaurant_reception/animation_sources',B/'research/restaurant_native/order_sources',B/'research/restaurant_parity_0363/animations']
def source_dir(name):
 for d in SRC:
  if (d/(name+'_anim.bin')).exists():return d
 raise FileNotFoundError(name)
_legacy={}
def legacy_object_arm(anim,t):
 """Local pose of the arm(s) whose IK chain targets an object, from the
 accepted legacy restaurant source solve (same skeleton construction as
 build_restaurant_completion_assets.pose)."""
 import restaurant_scene_motion as scene
 from animation_retarget import source_skeleton,Skeleton
 name=anim['name'].removesuffix('_anim')
 if name not in _legacy:
  an=scene.decode((source_dir(name)/(name+'_anim.bin')).read_bytes());sk=source_skeleton('auSkel_controls.cres');bones=dict(sk.bones)
  for c in an['targets'][0]['channels']:
   n=c['name']
   if n not in bones and c['attribute'] in(0,1):bones[n]=dict(p=np.zeros(3),q=np.array([0.,0.,0.,1.]),parent=n[:-3] if n.endswith('rot') else an['targets'][0]['name'])
  sides=[]
  cn={c['crc']:c['name']for c in an['targets'][0]['channels']}
  for ch in an['targets'][0]['ik']:
   if any(g['type']==2 for g in ch['targets']):sides.append(cn.get(ch['targets'][0]['translation'],'?')[0])
  _legacy[name]=(an,Skeleton(bones),sides)
 an,sk,sides=_legacy[name];pose,_=scene.source_pose(sk,an,t,True);out={}
 for s in sides:out[s]={n:pose[n] for n in (s+'_upperarm',s+'_forearm',s+'_hand') if n in pose}
 return out
_bond=None
def grip_goal(anim,side,time,src,sp,sw,tgt,wanted,goal):
 global _bond
 import io
 from animation_retarget import COORDINATES,rotate
 from s3py.animation.rig import BoneDelta
 from s3py.helpers import FNV32
 t=anim['targets'][0];names={c['crc']:c['name']for c in t['channels']};attrs={(c['crc'],c['attribute']):c for c in t['channels']}
 chain=next((c for c in t['ik'] if names.get(c['targets'][0]['translation'],'').startswith(side+'_hand')),None)
 # Legacy parity: the grip correction belongs to the cook contact only.
 if 'industrialStove-cook-version' not in anim.get('name',''):return goal
 if chain is None or not any(g['type']==2 for g in chain['targets']):return goal
 w=[(g['type'],float(np.clip(attrs[(g['contact'],3)]['components'][0].sample(time),0,1)) if (g['contact'],3) in attrs else 1.) for g in chain['targets']]
 total=sum(v for _,v in w);contact=sum(v for ty,v in w if ty==2)/total if total else 0.
 if not contact or side+'_hand_grip' not in src.bones:return goal
 if _bond is None:
  _bond=BoneDelta();_bond.read(io.BytesIO((B/'research/animations/afBottomPantsSkinnyLegLowRise_longnormal.bond').read_bytes()))
 arm='b__'+side.upper()+'_';delta=_bond.deltas[FNV32.hash(arm+'Hand_slot')]
 native_grip=tgt.bones[arm+'Hand_slot']['p']+np.array(delta.position)
 source_offset=src.bones[side+'_hand_grip']['p']
 return goal+contact*(rotate(COORDINATES,rotate(sw[side+'_hand'][1],source_offset))-rotate(wanted,native_grip))
def convert(out,clip,source,role,peer=None,peer_distance=1.):
 out.mkdir(parents=True,exist_ok=True);body.OUT=out;body.A=source_dir(source)
 if peer and not (body.A/(peer+'_anim.bin')).exists():raise FileNotFoundError(peer)
 age='c' if source.startswith('c') else 'a';target='c' if clip.startswith('c_') else 'a'
 # Same converter body; only the output clip name changes to the shipped one.
 code=inspect.getsource(body.convert)
 old="name=('c'if a['target_age']=='c'else'a')+'_elanvrOFB0340_'+a['source'].replace('-','_')+'_'+a['role']\n # Peer affects authored contacts and therefore belongs to the cache key.\n if other:name+='_'+hashlib.sha256(other['source'].encode()).hexdigest()[:8]"
 assert old in code
 code=code.replace(old,"name=a['clip_name']")
 # Object contacts (type 2 on a stove/tray bone): the TS2 goal places the
 # WRIST; TS3's hand is shorter and grips at its CAS hand slot (normal BOND).
 # Same correction as the accepted legacy restaurant exporter: move the TS3
 # wrist goal so its grip lands on the original grip, weighted by contact.
 solve_old="result=solve(tgt,tp,p+'UpperArm__',p+'Forearm__',p+'Hand__',rotate(COORDINATES,hand),"
 assert solve_old in code
 code=code.replace(solve_old,"result=solve(tgt,tp,p+'UpperArm__',p+'Forearm__',p+'Hand__',GRIP_GOAL(anim,s,time,ss,sp,sw,tgt,wanted,rotate(COORDINATES,hand)),")
 scope=dict(body.__dict__);scope['PEER_DISTANCE']=peer_distance
 def dynamic(anim,age,_human=body.dynamic):
  for prefix,rig in OBJECT_RIGS.items():
   if anim.get('name','').startswith(prefix):return object_skeleton(rig)
  return _human(anim,age)
 scope['dynamic']=dynamic;scope['GRIP_GOAL']=grip_goal
 import restaurant_scene_motion as legacy_scene
 scope['OBJECT_EXTERNAL']=legacy_scene.external;scope['LEGACY_OBJECT_ARM']=legacy_object_arm;exec(compile(patched_pose_at_source(),body.__file__,'exec'),scope);exec(code,scope)
 # Adult-only originals on a child keep the 0.34 adaptation: one consistent
 # head-height ratio for root, contacts and limb translations.
 a=dict(source=source,source_age=age,target_age=target,role=role,scaled_original=target!=age,clip_name=clip)
 other=dict(source=peer,source_age='c' if peer.startswith('c') else 'a',target_age='c' if peer.startswith('c') else 'a',role='y' if role=='x' else 'x',scaled_original=False) if peer else None
 return scope['convert']((a,other),force=True)
if __name__=='__main__':
 out=Path(sys.argv[1]);rows=[]
 for arg in sys.argv[2:]:
  clip,_,spec=arg.partition('=');parts=spec.split(':');source,role=parts[0],parts[1];peer=parts[2] if len(parts)>2 else None;dist=float(parts[3]) if len(parts)>3 else 1.
  rows.append(convert(out,clip,source,role,peer,dist))
 (out/'reconverted.json').write_text(json.dumps(rows,indent=1,default=str))
