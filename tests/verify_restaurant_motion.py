"""Original restaurant references, independent packed pose/mesh readback.
Offline geometry and resource tests, never a TS3 runtime certification.
"""
import io,json,sys,hashlib,struct,subprocess,math
from pathlib import Path
import numpy as np
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B/'tools'),str(B)]
from animation_retarget import source_skeleton,target_skeleton,Skeleton,SkeletonRig,rotate,multiply,inverse,unit,euler,COORDINATES,source_pose as old_pose
from restaurant_motion import source_pose,child_ratio
from ts2_anim import decode
from clip_verify import read_clip
from s3py.helpers import FNV32
from verify_trade_object_capabilities import components,ANIMATION,SACS
from gmdc_tools import load_resource
checks=0;tested={};details=[]
def check(ok,why):
 global checks
 if not ok:raise AssertionError(why)
 checks+=1
def digest(p):return hashlib.sha256(p.read_bytes()).hexdigest()
def rig_skeleton(raw):
 rig=SkeletonRig();rig.read(io.BytesIO(raw))
 return rig,Skeleton({b.name:dict(p=np.array(b.position),q=np.array(b.orientation),parent=b.parent.name if b.parent else None)for b in rig.bones})
def packed_pose(skel,clip,frame):
 pose=skel.bind()
 for bone in skel.names:
  p,q=pose[bone]
  for kind in (1,2):
   keys=clip['curves'].get((FNV32.hash(bone),kind))
   if keys:
    # Exported curves contain each sampled frame, or one constant value.
    value=next((v for f,v in reversed(keys)if f<=frame),keys[0][1])
    if kind==1:p=np.array(value)
    else:q=unit(value)
  pose[bone]=(p,q)
 return pose
for folder in ['local_ts3_restaurant_reception','local_ts3_restaurant_order']:
 O=B/folder;m=json.loads((O/'manifest.json').read_text(encoding='utf8'))
 for r in m['resources']:
  file=O/r['file'];check(digest(file)==r['sha256'],'Exact checked restaurant resource '+r['file']);tested[str(file.relative_to(B))]=digest(file)
 for obj in m['objects']:
  label=obj['label'];rig,skel=rig_skeleton((O/(label+'.rig')).read_bytes());world=skel.world(skel.bind());byhash={FNV32.hash(n):v for n,v in world.items()}
  assets=B/('research/restaurant_reception/assets'if label=='RestaurantMenu'else'research/restaurant_native/order_assets');records=json.loads((assets/'assets.json').read_text(encoding='utf8'));entry=next(r for r in records if r['sha256']==obj['source_gmdc_sha256']);original=load_resource(str(assets/entry['file']),0).nodes[0].geometry;uv_groups=[]
  check(digest(assets/entry['file'])==entry['sha256'],'Exact original TS2 prop geometry')
  for group in original.index_groups:
   if 'shadow'in group.name.lower()or'null'in group.name.lower():continue
   data=original.data_groups[group.data_group_index];used=sorted({i for f in group.indices for i in f});uv_groups.append(np.array([data.tex_coords[i]for i in used]))
  check(all(b.flags==0x23 and b.opposite is b for b in rig.bones),'Enabled native prop bone policy')
  key=(O/(label+'.objk')).read_bytes();check(ANIMATION in components(key)and SACS in components(key),'Object actors have actual animation components')
  for ext in ('modl','mlod'):
   meshes=json.loads(subprocess.check_output([str(B/'build/object_tools/RestockMeshTool.exe'),'geometry',str(O/(label+'.'+ext))],text=True));errors=[]
   check(sum(len(x['indices'])//3 for x in meshes)==sum(len(g['faces'])for g in json.loads((O/(label+'.json')).read_text())),'Original prop triangle count')
   for mesh,original_uv in zip(meshes,uv_groups):
    skin={v['hash']:np.array(v['matrix']).reshape(4,3)for v in mesh['skin_bones']}
    check(all(h in byhash for h in mesh['joints']),'Every packed prop bone exists')
    check(np.max(np.abs(original_uv-np.array([v['uv'][0][:2]for v in mesh['vertices']])))<.00005,'Packed UV matches original atlas addressing including native pen edge margins')
    for v in mesh['vertices']:
     p=np.array(v['position']);result=np.zeros(3)
     check(all(math.isfinite(x)for uv in v['uv']for x in uv),'Finite prop UV')
     for index,w in zip(v['blend_indices'],v['blend_weights']):
      if not w:continue
      h=mesh['joints'][index];mat=skin[h];bp,bq=byhash[h];result+=(rotate(bq,p@mat[:3]+mat[3])+bp)*w
     errors.append(np.linalg.norm(result-p))
   check(max(errors)<.001,'Packed prop inverse binds reproduce rest geometry')
  for c in m['clips']:
   if c.get('source','').startswith('o'):
    clip=read_clip((O/c['file']).read_bytes());actor={'menu':'RestaurantMenu','clipboard':'RestaurantNotepad','pen':'RestaurantPen'}[clip['actor']]
    if actor==label:check(all(h in byhash for h,kind in clip['curves']),'Prop animation binds only real matching bones')
 if folder.endswith('reception'):
  for c in m['clips']:
   if not c['name'].startswith(('a_elanvr','c_elanvr')):continue
   age=c['name'][0];anim=decode((B/'research/restaurant_reception/animation_sources'/(c['source']+'_anim.bin')).read_bytes());src=source_skeleton('cuSkel_controls.cres'if age=='c'else'auSkel_controls.cres');tgt=target_skeleton('cuRig.rig'if age=='c'else'auRig.rig')
   if age=='c':anim['targets'][0]['name']='cuskel';anim['restaurant_adapt_from_adult']=True
   bones={n:dict(v)for n,v in src.bones.items()}
   for channel in anim['targets'][0]['channels']:
    n=channel['name']
    if n not in bones and 'handcontrol'in n and channel['attribute']in(0,1):bones[n]=dict(p=np.zeros(3),q=np.array([0.,0.,0.,1.]),parent=n[:-3]if n.endswith('rot')else anim['targets'][0]['name'])
   src=Skeleton(bones);channels=anim['targets'][0]['channels'];names={v['crc']:v['name']for v in channels};byattr={(v['name'],v['attribute']):v for v in channels};clip=read_clip((O/c['file']).read_bytes());error=0.;quat_error=0.
   for frame in range(clip['frames']):
    time=min(frame*1000/30,anim['duration_ms']);sp,_=source_pose(src,anim,time);sw=src.world(sp);tp=packed_pose(tgt,clip,frame);tw=tgt.world(tp)
    for chain in anim['targets'][0]['ik']:
     target=chain['targets'][0];check(target['type']==1 and names[target['bone']]=='spine2','Original browse target is explicitly relative to spine2')
     control=names[target['translation']];refp,refq=sw['spine2'];local=np.array([v.sample(time)for v in byattr[control,1]['components']]);wanted=refp+rotate(refq,local)
     if age=='c':
      adult=source_skeleton();ap,_=old_pose(adult,anim,time,False);aw=adult.world(ap);wanted=sw[control[0]+'_upperarm'][0]+(aw['spine2'][0]+rotate(aw['spine2'][1],local)-aw[control[0]+'_upperarm'][0])*child_ratio(src,control[0])
     wanted=rotate(COORDINATES,wanted);side=control[0].upper();hand=tw['b__'+side+'_Hand__'][0]
     source_hand_position=rotate(COORDINATES,sw[control[0]+'_hand'][0]);error=max(error,float(np.linalg.norm(hand-wanted)))
     check(np.linalg.norm(hand-source_hand_position)<.004,'Packed hand reproduces solved source pose within4mm')
     # Child adaptation has different proportions: the source solver clamps
     # begin/end reach by at most 8.6mm instead of stretching the skeleton.
     check(np.linalg.norm(hand-wanted)<(.01 if age=='c'else .004),f'Decoded reading goal {c["name"]}/{frame}/{side}: error={np.linalg.norm(hand-wanted):.6f}')
     source_hand=sw[control[0]+'_hand'][1];desired=unit(multiply(COORDINATES,source_hand));actual=tw['b__'+side+'_Hand__'][1];angle=math.degrees(2*math.acos(min(1,abs(np.dot(desired,actual)))));quat_error=max(quat_error,angle);check(angle<.25,'Packed wrist orientation preserves original reading grip')
   details.append(dict(clip=c['name'],frames=clip['frames'],max_goal_error_m=error,max_wrist_angle_degrees=quat_error))
  # Demonstrate the previous interpretation defect with an original frame.
  anim=decode((B/'research/restaurant_reception/animation_sources/a2o-podium-browse-menu-general-loop_anim.bin').read_bytes());src=source_skeleton();old,_=old_pose(src,anim,1500);new,_=source_pose(src,anim,1500);ow,nw=src.world(old),src.world(new)
  check(np.linalg.norm(ow['r_hand'][0]-nw['r_hand'][0])>.4,'Old unreferenced hand goal regression reproduced')
 else:
  check({o['name']for o in m['objects']}=={'ElanvrOFBPropRestaurantNotepad','ElanvrOFBPropRestaurantPen'},'Dining props have private restaurant identities')
  check(digest(O/'RestaurantNotepad.dds')!=digest(B/'local_ts3_trade_objects/Clipboard.dds'),'Restaurant pad has its own original texture')
  check(digest(O/'RestaurantPen.dds')==digest(B/'local_ts3_trade_objects/Pen.dds'),'Shared TS2 pen retains the already validated original texture')
  product=(O/'RestaurantOrderProps.ngmp').read_bytes();version,count=struct.unpack_from('<II',product);pairs={struct.unpack_from('<QQ',product,8+i*16)for i in range(count)}
  check(version==1 and count==2 and pairs=={( __import__('package_mod').fnv(o['name']),o['keys']['OBJD'])for o in m['objects']},'Product names map to exact dining models')
  records=json.loads((B/'research/restaurant/EP9_restaurant.json').read_text(encoding='utf8'))
  for num in ['2034','2035']:
   tree=next(r for r in records if r['group']=='7FDFFE55'and r['instance']==num);guids={struct.unpack_from('<I',bytes.fromhex(n['operands']))[0]for n in tree['nodes']if n['opcode']==0x2a};check(guids=={0x6dc13e11,0x6f75034b},'Original waiter event creates pen and restaurant pad')
  scene=(B/'src/RestaurantNative.cs').read_text(encoding='utf8').split('internal sealed class RestaurantOrderScene',1)[1]
  check('"ElanvrOFBPropClipboard"'not in scene and '"ElanvrOFBPropPen"'not in scene,'Order cannot create restock prop products')
  for name in ('RestaurantNotepad','RestaurantPen'):check('"ElanvrOFBProp'+name+'"'in scene,'Runtime creates matching dining object '+name)
report=dict(status='PASS',checks=checks,resources=tested,poses=details,native_game_executed=False,limitations=['Offline reconstruction; native blending/body morphs/lighting require user verification','Original facial and sound channels remain pending'])
(B/'build/restaurant_motion_audit.json').write_text(json.dumps(report,indent=2),encoding='utf8');print(json.dumps(dict(status='PASS',checks=checks,pose_clips=len(details),native_game_executed=False)))
