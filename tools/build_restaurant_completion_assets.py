"""Independent original restaurant scene resources; preserve all retail IDs."""
from pathlib import Path
import sys,json,io,struct,hashlib,inspect,subprocess
import numpy as np
from PIL import Image
from animation_retarget import BASE,SkeletonRig,source_skeleton,target_skeleton,COORDINATES
from s3py.helpers import FNV32
from s3py.animation.rig import Bone
from s3py.animation import ClipResource
from build_business_animations import rcol_chunks,make_clip
from native_animation_slots import read_slots
import build_trade_objects as obj
import build_trade_animations as motion
import build_restaurant_models as materials
import restaurant_scene_motion as scene
from package_mod import fnv
B=BASE;A=B/'research/restaurant_completion/assets';S=B/'research/restaurant_completion/animations';O=B/'local_ts3_restaurant_completion'
OBJECTS={}
def original(name):
 rows=json.loads((A/'assets.json').read_text());found=next((r for r in rows if r['name'].lower()==name.lower()),None)
 if found:return A/found['file']
 if name.lower().startswith('stoverestaurant'):return materials.original(name)
 if name.lower().startswith('cashregister'):
  path=B/'research/register_port';row=next(r for r in json.loads((path/'assets.json').read_text())if r['name'].lower()==name.lower());return path/row['file']
 if name.lower().startswith('accessorymenu'):
  p=B/'research/restaurant_reception/assets';r=next(r for r in json.loads((p/'assets.json').read_text())if r['name'].lower()==name.lower());return p/r['file']
 raise ValueError('Missing original '+name)
def sha(path):return hashlib.sha256(path.read_bytes()).hexdigest()
def add(resources,typ,group,key,file):resources.append(dict(type=typ,group=group,instance=key,file=file,sha256=sha(O/file)))
def physics(record):
 from build_restaurant_pass import chunk
 slots=[];rig=SkeletonRig();rig.read(io.BytesIO((O/(record['label']+'.rig')).read_bytes()))
 if record['label']=='RestaurantTray':
  name='ElanvrOFBRestaurantDome';bone=next(b for b in rig.bones if b.name=='slot_tray_0')
  slots.append(dict(kind='container',name=FNV32.hash(name),bone=FNV32.hash(bone.name),flags=0x40018,matrix=np.column_stack((np.eye(3),[0,.2471335679,0])),offset=None))
 raw=(B/'research/restaurant_models/native/Stove.rslt').read_bytes();key=fnv('Elanvr.OFB.Restaurant.Scene.'+record['label']+'.Slots')
 head=bytearray(raw[:44]);block=chunk(slots);struct.pack_into('<Q',head,20,key);struct.pack_into('<I',head,40,len(block));file=record['label']+'.rslt';(O/file).write_bytes(bytes(head)+block);add(record['resources'],0xd3044521,0,key,file)
 proxy=O/(record['label']+'.vpxy');target=O/(record['label']+'.slotted.vpxy')
 subprocess.run([str(B/'build/object_tools/RestaurantScenePhysicsTool.exe'),str(proxy),str(target),f'{key:016X}'],check=True)
 proxy.write_bytes(target.read_bytes());target.unlink()
def prop(label,cres,mesh):
 record=obj.build_one(label,cres,mesh,obj.dds(4,4,[bytes.fromhex('ffff000000000000')],4))
 groups=json.loads((O/(label+'.json')).read_text())
 for group in groups:
  mat=group['name']+'_txmt';props=dict(obj.load_resource(str(original(mat)),0).nodes[0].Mat_properties)
  # Omitted TXMT properties use the non-specular material defaults; never
  # discard a supplied original coefficient from chrome, water or glass.
  props.setdefault('stdMatAlphaBlendMode','none');props.setdefault('stdMatSpecCoef','0,0,0');props.setdefault('stdMatSpecPower','0')
  group.update(material=group['name'],properties=props)
 materials.O=O;materials.texture=obj.texture
 materials.atlas(groups,label)
 (O/(label+'.json')).write_text(json.dumps(groups))
 native=B/'research/retail_0_6/native'
 for file,source in [(label+'.modl',native/'01661233_18000001_0000000018D0EFEE.bin'),(label+'.mlod',native/'01D10F34_18000000_0000000018D0EFEE.bin')]:
  subprocess.run([str(B/'build/object_tools/RestaurantMeshTool.exe'),'convert',str(source),str(O/(label+'.json')),str(O/file),f'{record["model"]:016X}',f'{record["texture"]:016X}','0','animated',str(O/(label+'.skin.json'))],check=True,stdout=subprocess.DEVNULL)
 physics(record)
 if label=='RestaurantTray':
  keys=record['keys'];name=record['name'];native=B/'research/retail_0_6/native'
  subprocess.run([str(B/'build/object_tools/ObjectCatalogTool.exe'),'bagclone',str(native/'NativeSign.objd'),str(native/'NativeSign.objk'),str(O/label),name,f'{fnv("Elanvr.OpenForBusiness.CustomerBag.Name"):016X}',f'{fnv("Elanvr.OpenForBusiness.CustomerBag.Description"):016X}',f'{keys["OBJK"]:016X}',f'{record["model"]:016X}','Sims3.Gameplay.Objects.ElanvrBusiness.RestaurantTray'],check=True,stdout=subprocess.DEVNULL)
  # 0.36.11: NativeSign has no Animation/Sacs components; without them SACS
  # never plays the tray's CLIPs (hand-held tray on edge, dome sideways).
  from objk_components import ensure_components
  objk=O/(label+'.objk');objk.write_bytes(ensure_components(objk.read_bytes()))
 for r in record['resources']:r['sha256']=sha(O/r['file'])
 return record
def animation(name):
 path=S/(name+'_anim.bin')
 if not path.exists():raise ValueError('Missing original animation '+name)
 anim=scene.decode(path.read_bytes())
 if name=='o2a-servingTray-pickUp-inHand':anim['sample_offset']=833
 if name=='o2a-soc-tip-tipper-accept':anim['sample_offset']=900
 if name=='o2a-soc-tip-tippee-accept':anim['sample_offset']=3308
 if name in ['o2a-soc-dropTray-tray','o2a-soc-dropTray-dome']:anim['sample_offset']=2233
 return anim
def pose(skeleton,anim,time,ik=True):
 if not ik:
  return scene.fk_pose(skeleton,anim,max(0,time-anim.get('sample_offset',0)),False)
 return scene.source_pose(skeleton,anim,time,True)

def child_reaction(anim):
 # Adult-only source social uses auSkel as its generated-control parent.
 # The target child's real CRES root is cuSkel; retain every body curve.
 import copy
 a=copy.deepcopy(anim)
 for target in a['targets']:
  if target['name']=='auskel':target['name']='cuskel'
  for channel in target['channels']:
   if channel['name']=='auskel':channel['name']='cuskel';channel['crc']=scene.crc('cuskel')
 return a

def child_hand_goal(target,pose_,arm,hand,shoulder,elbow):
 # This adult-only reaction has no hand/object contact to preserve. Keep
 # the gesture relative to the child's shoulder and real segment lengths;
 # absolute adult contact coordinates must not straighten a child's arm.
 from animation_retarget import rotate,unit
 names=(arm+'UpperArm__',arm+'Forearm__',arm+'Hand__');world=target.world(pose_,names)
 a,b,c=[world[n][0]for n in names]
 length=np.linalg.norm(elbow-shoulder)+np.linalg.norm(hand-elbow)
 scale=(np.linalg.norm(b-a)+np.linalg.norm(c-b))/length
 axis=unit(hand-shoulder);hint=elbow-shoulder-axis*np.dot(elbow-shoulder,axis)
 return a+rotate(COORDINATES,hand-shoulder)*scale,a+rotate(COORDINATES,elbow-shoulder+unit(hint)*.5)*scale

def contact_hand_goal(target,pose_,arm,hand,shoulder,elbow,wanted,src,sp,anim,time):
 from animation_retarget import rotate,unit
 from s3py.animation.rig import BoneDelta
 goal=rotate(COORDINATES,hand);axis=unit(hand-shoulder);hint=elbow-shoulder-axis*np.dot(elbow-shoulder,axis)
 if 'industrialStove-cook-version'in anim['name']:
  side=arm[3].lower();channels=anim['targets'][0]['channels'];names={c['crc']:c['name']for c in channels};attrs={(c['crc'],c['attribute']):c for c in channels}
  chain=next(c for c in anim['targets'][0]['ik']if names.get(c['targets'][0]['translation'],'').startswith(side+'_hand'))
  weights=[(g['type'],float(np.clip(attrs[g['contact'],3]['components'][0].sample(time),0,1))if(g['contact'],3)in attrs else 1.)for g in chain['targets']]
  total=sum(w for typ,w in weights);contact=sum(w for typ,w in weights if typ==2)/total if total else 0.
  if contact:
   # External objects cannot follow a CAS hand slot. Preserve the original
   # contact at the grip, accounting for TS3's shorter hand and native BOND.
   if not hasattr(contact_hand_goal,'bond'):
    bond=BoneDelta();bond.read(io.BytesIO((B/'research/animations/afBottomPantsSkinnyLegLowRise_longnormal.bond').read_bytes()));contact_hand_goal.bond=bond
   delta=contact_hand_goal.bond.deltas[FNV32.hash(arm+'Hand_slot')]
   native_grip=target.bones[arm+'Hand_slot']['p']+np.array(delta.position)
   sw=src.world(sp,(side+'_hand',));source_offset=src.bones[side+'_hand_grip']['p']
   goal+=contact*(rotate(COORDINATES,rotate(sw[side+'_hand'][1],source_offset))-rotate(wanted,native_grip))
 return goal,rotate(COORDINATES,elbow+unit(hint)*.5)

def configure_bodies():
 motion.restaurant_child_reaction=child_reaction;motion.restaurant_child_hand_goal=child_hand_goal;motion.restaurant_contact_hand_goal=contact_hand_goal
 bodycode=inspect.getsource(motion.body_clip).replace("anim=source(name);src=", "anim=source(name);anim=restaurant_child_reaction(anim)if age=='c'and name.startswith('a2a-soc-dropTray-droppee')else anim;src=")
 old="result=solve(tgt,tp,arm+'UpperArm__',arm+'Forearm__',end,rotate(COORDINATES,hand),rotate(COORDINATES,elbow+unit(hint)*.5),wanted)"
 new="goal,pole=restaurant_child_hand_goal(tgt,tp,arm,hand,shoulder,elbow)if age=='c'and name.startswith('a2a-soc-dropTray-droppee')else restaurant_contact_hand_goal(tgt,tp,arm,hand,shoulder,elbow,wanted,src,sp,anim,min(frame*1000/30,anim['duration_ms']));result=solve(tgt,tp,arm+'UpperArm__',arm+'Forearm__',end,goal,pole,wanted)"
 if old not in bodycode:raise ValueError('Restaurant body exporter contract changed')
 bodycode=bodycode.replace(old,new).replace('hand_goals_retargeted=True','hand_goal_reference="child_shoulder_scaled_reaction"if age=="c"and name.startswith("a2a-soc-dropTray-droppee")else"original_contact",hand_goals_retargeted=True')
 exec(bodycode,motion.__dict__)
 motion.CONVERSION_FINGERPRINT=hashlib.sha256(Path(scene.__file__).read_bytes()+Path(__file__).read_bytes()).hexdigest()
def object_clip(name,label,actor,grip=None,duration=None,variant=''):
 return motion.object_clip(name,label,actor,grip,duration=duration,variant=variant)

def falling_object(name,label,actor,parent):
 # These original accessories leave the hand at 2233 ms. The tray uses
 # the Sim locator and the dome the animated ankle, never a CAS hand BOND.
 import math
 from animation_retarget import Skeleton,rotate,multiply,inverse,unit
 body=animation('a2a-soc-dropTray-dropper');s=source_skeleton();bones=dict(s.bones)
 for c in body['targets'][0]['channels']:
  n=c['name']
  if n not in bones and 'handcontrol'in n and c['attribute']in(0,1):bones[n]=dict(p=np.zeros(3),q=np.array([0.,0.,0.,1.]),parent=n[:-3]if n.endswith('rot')else body['targets'][0]['name'])
 s=Skeleton(bones);anim=animation(name);model,_=obj.skeleton(original('accessoryRestaurantTray_cres'if label=='RestaurantTray'else'accessoryRestaurantTrayDome_cres'));poses=[]
 for f in range(math.ceil(8033*.03)+1):
  t=f*1000/30;sp,_=pose(model,anim,t,False);world=s.world(scene.source_pose(s,body,min(t,8033))[0]);p,q=world[parent]
  target={n:(rotate(obj.D,v[0]),unit(multiply(multiply(obj.D,v[1]),inverse(obj.D))))for n,v in sp.items()}
  target['OFB_attachment']=(rotate(COORDINATES,p),unit(multiply(multiply(COORDINATES,q),inverse(obj.D))));poses.append(target)
 clipname='a2o_elanvrOFB_restaurant_'+actor+'_drop';key,raw=make_clip(clipname,None,poses,positions=True,actor=actor)
 return motion.save(clipname,key,raw,dict(source=name,frames=len(poses),duration_ms=8033,parent_source=parent,original_events=anim['events']))
def finite_graph(raw):
 # These scenes are advanced by blocking RequestState calls. LoopAsNeeded
 # and a Looping state prevent that call from returning to the meal logic.
 # The native carrying graph has its own controller and never passes here.
 data=bytearray(raw)
 for offset,size in rcol_chunks(data):
  tag=bytes(data[offset:offset+4])
  if tag==b'Play':
   flags=struct.unpack_from('<I',data,offset+92)[0]
   struct.pack_into('<I',data,offset+92,flags&~0x82)
  elif tag==b'S_St':
   flags=struct.unpack_from('<I',data,offset+12)[0]
   struct.pack_into('<I',data,offset+12,flags&~8)
 return bytes(data)

def graph(name,clips):
 states={'Enter':{},'Start':clips,'Exit':{}}
 raw=finite_graph(motion.graph(name,list(clips),states));file=name+'.jazz';(O/file).write_bytes(raw);add(motion.RESOURCES,0x02d5df13,0,fnv(name),file)
def kitchen_slots(resources):
 from build_restaurant_pass import chunk
 directory=B/'local_ts3_restaurant_pass';manifest=json.loads((directory/'manifest.json').read_text());rslt=(directory/'Stove.rslt').read_bytes();slots=read_slots(rslt)
 model=json.loads((B/'local_ts3_restaurant_models/manifest.json').read_text());record=next(r for r in model['objects']if r['label']=='Stove')
 rig=SkeletonRig();rig.read(io.BytesIO((directory/'Stove.rig').read_bytes()));root=next(b for b in rig.bones if b.name=='transformBone')
 source,_=obj.skeleton(original('stoveRestaurant_cres'));world=source.world(source.bind())
 for label,kind,bone_name in [('ElanvrOFBRestaurantTrayPass','container','slot_counter_std_0'),('ElanvrOFBRestaurantChefRoute','route','route_stove_0_n'),('ElanvrOFBRestaurantTrayRoute','route','route_counter_std_0_n')]:
  p,q=world[bone_name];p=obj.rotate(COORDINATES,p)+np.array(record['placement']);q=obj.unit(obj.multiply(obj.multiply(COORDINATES,q),obj.inverse(COORDINATES)))
  rotation=np.column_stack([obj.rotate(q,np.eye(3)[i])for i in range(3)]);matrix=np.column_stack((rotation,p))
  b=Bone(rig);b.name=label;b.parent=root;b.position=list(p);b.orientation=list(q);b.flags=root.flags;rig.bones.append(b);b.opposite=b
  slots.append(dict(kind=kind,name=FNV32.hash(label),bone=FNV32.hash(label),flags=0x40018 if kind=='container'else 0,matrix=matrix,offset=None))
 head=bytearray(rslt[:44]);block=chunk(slots);struct.pack_into('<I',head,40,len(block));(O/'Stove.rslt').write_bytes(bytes(head)+block)
 stream=io.BytesIO();rig.write(stream);(O/'Stove.rig').write_bytes(stream.getvalue())
 for name in ['Stove.rslt','Stove.rig']:
  r=next(r for r in manifest['resources']if r['file']==name);add(resources,r['type'],r['group'],r['instance'],name)
def carry(resources):
 import build_business_animations as carry_module
 raw=(B/'research/customer_audit/carry_graphs/A935EDD8147081B8.jazz').read_bytes();g=bytearray(raw);chunks=rcol_chunks(g)
 root=chunks[0][0];name='ElanvrOFBCarryRestaurantTray';maskname='Elanvr.OFB.Restaurant.Tray.RightArm'
 struct.pack_into('<Q',g,20,fnv(name));struct.pack_into('<I',g,root+8,FNV32.hash(name))
 # Reuse the independently validated native controller protocol, with the
 # restaurant's own original pose. Retail resources and exporter stay intact.
 env=dict(carry_module.__dict__);env['S']=S
 code=inspect.getsource(carry_module.carry_pose).replace('def carry_pose(age):','def tray_carry_pose(age):').replace('raw=(RESEARCH/filename).read_bytes()','raw=(S/"a2o-servingTray-carry_anim.bin").read_bytes()')
 exec(code,env);src,tgt,sp,tp,masked,native,info=env['tray_carry_pose']('a')
 clipname='a2o_elanvrOFB_restaurant_tray_carry_x';key,raw=make_clip(clipname,tgt,[{n:tp[n]for n in masked}]*6,native.ik_info,positions=True)
 body=motion.save(clipname,key,raw,dict(source='a2o-servingTray-carry',frames=6,duration_ms=0,native_carry_ik=True,controller_bones=masked))
 propclip=object_clip('o2a-servingTray-carry','RestaurantTray','trashpile','r_hand_grip',duration=33)
 offset=chunks[39][0];struct.pack_into('<Q',g,offset+8,body['instance']);struct.pack_into('<Q',g,offset+24,fnv(maskname))
 for i in [37,40]:struct.pack_into('<Q',g,chunks[i][0]+8,propclip['instance'])
 native=bytearray((B/'local_ts3_animations/ShoppingBagCarry.tkmk').read_bytes());struct.pack_into('<Q',native,20,fnv(maskname));(O/'RestaurantTrayCarry.tkmk').write_bytes(native);add(resources,0x033260e3,0,fnv(maskname),'RestaurantTrayCarry.tkmk')
 (O/'RestaurantTrayCarry.jazz').write_bytes(g);add(resources,0x02d5df13,0,fnv(name),'RestaurantTrayCarry.jazz')
def main():
 O.mkdir(exist_ok=True);obj.OUT=O;obj.original=original
 deps=['s3pi.Interfaces','s3pi.Helpers','s3pi.Settings','System.Custom','s3pi.GenericRCOLResource','s3pi.MeshChunks','s3pi.RCOLChunks']
 subprocess.run([r'C:\Windows\Microsoft.NET\Framework\v4.0.30319\csc.exe','/nologo','/reference:System.Core.dll','/out:'+str(B/'build/object_tools/RestaurantScenePhysicsTool.exe')]+['/reference:'+str(B/'build/object_tools'/(d+'.dll'))for d in deps]+[str(B/'tools/RestaurantScenePhysicsTool.cs')],check=True)
 props=[prop(*args)for args in [('RestaurantTray','accessoryRestaurantTray_cres','accessoryRestaurantTray_root_rot_gmdc'),('RestaurantDome','accessoryRestaurantTrayDome_cres','accessoryRestaurantTrayDome_root_rot_gmdc'),('RestaurantSpoon','utensilWoodenSpoon_cres','utensilWoodenSpoon_root_rot_gmdc'),('RestaurantShaker','utensilSpiceShaker_cres','utensilSpiceShaker_root_rot_gmdc'),('RestaurantWaterGlass','glasswareBlueGlass_cres','glasswareBlueGlass_root_rot_gmdc')]]
 resources=[r for p in props for r in p['resources']]
 data=struct.pack('<II',1,len(props))+b''.join(struct.pack('<QQ',fnv(p['name']),p['keys']['OBJD'])for p in props);(O/'RestaurantSceneProps.ngmp').write_bytes(data);add(resources,0xf3a38370,0,fnv('Elanvr.OFB.Restaurant.Scene.Products'),'RestaurantSceneProps.ngmp')
 motion.OUT=O;motion.A=S;motion.CACHE={};motion.CLIPS=[];motion.RESOURCES=[];motion.original=original;motion.source=animation;motion.source_pose=pose
 code=inspect.getsource(motion.object_clip).replace("'Cash':'cashRegisterBills_cres'","'Cash':'cashRegisterBills_cres','RestaurantTray':'accessoryRestaurantTray_cres','RestaurantDome':'accessoryRestaurantTrayDome_cres','RestaurantSpoon':'utensilWoodenSpoon_cres','RestaurantShaker':'utensilSpiceShaker_cres','RestaurantWaterGlass':'glasswareBlueGlass_cres','RestaurantStove':'stoveRestaurant_cres','RestaurantMenu':'accessoryMenu_cres'")
 code=code.replace("axis=axes(label)","axis=COORDINATES if label=='RestaurantStove'else axes(label)").replace("pose['OFB_attachment']=attachment","if label!='RestaurantStove':pose['OFB_attachment']=attachment")
 code=code.replace("anim=source(source_name);", "anim=source(source_name);anim=dict(anim,sample_offset=766)if age=='c'and source_name=='o2a-soc-tip-tipper-accept'else anim;")
 code=code.replace("min(frame*1000/30,anim['duration_ms'])", "min(frame*1000/30,anim['duration_ms']+anim.get('sample_offset',0))")
 # Original kitchen visibility markers are on the stove's OBJECT clip,
 # not the Sim clip. Losing them prevents the real preparation from ending.
 code=code.replace("details=dict(source=source_name", "raw=add_clip_events(raw,dict(anim,events=[dict(e,time_ms=e['time_ms']+anim.get('sample_offset',0))for e in anim['events']]));details=dict(source=source_name")
 code=code.replace("save(alias,alias_key,alias_raw", "alias_raw=add_clip_events(alias_raw,dict(anim,events=[dict(e,time_ms=e['time_ms']+anim.get('sample_offset',0))for e in anim['events']]));save(alias,alias_key,alias_raw")
 exec(code,motion.__dict__)
 configure_bodies()
 for v in [1,2,3]:
  source='a2o-industrialStove-cook-version'+str(v);duration=animation(source)['duration_ms'];clips={'x':motion.body_clip(source,'x',duration=duration),'stove':object_clip('o2a-industrialStove-cook-version'+str(v),'RestaurantStove','stove',duration=duration)}
  for actor,label,name,grip in [('spoon','RestaurantSpoon','o-industrialStove-woodenSpoon-rh','r_hand_grip'),('shaker','RestaurantShaker','o-industrialStove-spiceShaker-lh'if v==1 else'o-industrialStove-utensilSpiceShaker-rh','l_hand_grip'if v==1 else'r_hand_grip'),('trayHand','RestaurantTray','o-industrialStove-tray-rh','r_hand_grip'),('domeHand','RestaurantDome','o-industrialStove-tray-lid-rh',None),('trayCounter','RestaurantTray','o-industrialStove-tray-counter',None),('domeCounter','RestaurantDome','o-industrialStove-tray-lid-counter',None)]:
   clips[actor]=object_clip(name,label,actor,grip,duration=duration,variant='Cook'+str(v))
  graph('ElanvrOFBRestaurantCook'+str(v),clips)
 duration=animation('a2o-servingTray-pickUp')['duration_ms']
 graph('ElanvrOFBRestaurantPickup',{'x':motion.body_clip('a2o-servingTray-pickUp','x'), 'tray':object_clip('o2a-servingTray-pickUp-inHand','RestaurantTray','tray','r_hand_grip',duration=duration)})
 for tier in ['lowScale','upScale']:
  body='a2o-servingTray-serveFood-'+tier;duration=animation(body)['duration_ms']
  graph('ElanvrOFBRestaurantServe'+('High'if tier=='upScale'else'Low'),{'x':motion.body_clip(body,'x'),'tray':object_clip('o2a-servingTray-serveFood-'+tier,'RestaurantTray','tray','r_hand_grip',duration=duration),'dome':object_clip('o2a-servingTray-serveFood-'+tier+'-dome-inHand','RestaurantDome','dome','l_hand_grip',duration=duration)})
 graph('ElanvrOFBRestaurantWelcome',{'x':motion.body_clip('a2a-NPCRestaurantHost-seat','x')})
 for age in ['a','c']:
  tipper=('c2a'if age=='c'else'a2a')+'-soc-tip-tipper-accept';tippee=('a2c'if age=='c'else'a2a')+'-soc-tip-tippee-accept'
  graph('ElanvrOFBRestaurantTip'+('Child'if age=='c'else''),{'x':motion.body_clip(tipper,'x',age=age),'y':motion.body_clip(tippee,'y'),'giverCash':motion.object_clip('o2a-soc-tip-tipper-accept','Cash','giverCash','r_hand_grip',age=age,duration=6000,variant='Tip'+age),'receiverCash':motion.object_clip('o2a-soc-tip-tippee-accept','Cash','receiverCash','r_hand_grip',duration=6000,variant='Tip'+age)})
  for bar in [False,True]:
   suffix='-bar'if bar else'';label=('Child'if age=='c'else'')+('Bar'if bar else'')
   for kind in ['Menu','Water']:
    states={'Enter':{}};parts=[('Start','pullout'),('Loop1','loop')]if kind=='Menu'else[('Start','start'),('Loop1','loop01'),('Loop2','loop02'),('End','stop')]
    for phase,suffix_ in parts:
     body=age+'2o-'+('restaurantMenu-'if kind=='Menu'else'glasswareBlueGlass-drinkDN-')+suffix_+suffix
     dur=animation(body)['duration_ms'];propname='o2'+age+'-'+('accessoryMenu-Rhand-pose'if kind=='Menu'else'glasswareBlueGlass-drinkDN-pose')
     states[phase]={'x':motion.body_clip(body,'x',age=age),'accessory':motion.object_clip(propname,'RestaurantMenu'if kind=='Menu'else'RestaurantWaterGlass','accessory','r_hand_grip',age=age,duration=dur,variant=kind+label+phase)}
    states['Exit']={};name='ElanvrOFBRestaurantSeated'+kind+label;file=name+'.jazz';(O/file).write_bytes(finite_graph(motion.graph(name,['x','accessory'],states)));add(motion.RESOURCES,0x02d5df13,0,fnv(name),file)
 for age in ['a','c']:
  lecturer='a-soc-talkLectureStrong-loop1xTalkIForbid';diner=age+'-soc-talkLectureMild-loop2xListenYoureRight';dur=max(animation(lecturer)['duration_ms'],animation(diner)['duration_ms'])
  graph('ElanvrOFBRestaurantCaught'+('Child'if age=='c'else''),{'x':motion.body_clip(lecturer,'x',duration=dur),'y':motion.body_clip(diner,'y',age=age,duration=dur)})
 for bar in [False,True]:
  duration=8033;clips={'x':motion.body_clip('a2a-soc-dropTray-dropper','x'),'y':motion.body_clip('a2a-soc-dropTray-droppee'+('-bar'if bar else''),'y')}
  for actor,label,name,grip in [('tray','RestaurantTray','o2a-soc-dropTray-tray-inHand','r_hand_grip'),('dome','RestaurantDome','o2a-soc-dropTray-dome-inHand',None)]:
   clips[actor]=object_clip(name,label,actor,grip,duration=duration,variant='Drop'+str(bar))
  for actor,label,parent in [('fallingTray','RestaurantTray','auskel'),('fallingDome','RestaurantDome','l_ankle_grip')]:
   name='o2a-soc-dropTray-'+('tray'if label=='RestaurantTray'else'dome')
   # Both recipient variants share the dropper's exact actor-floor curve.
   record=next((r for r in motion.RESOURCES if r.get('name')=='a2o_elanvrOFB_restaurant_'+actor+'_drop'),None)
   clips[actor]=record or falling_object(name,label,actor,parent)
  graph('ElanvrOFBRestaurantDrop'+('Bar'if bar else''),clips)
  # TS2 only supplies an adult droppee motion. Retarget that same reaction
  # onto the child's real skeleton; never leave a missing native age key.
  child=dict(clips);child['y']=motion.body_clip('a2a-soc-dropTray-droppee'+('-bar'if bar else''),'y',age='c')
  graph('ElanvrOFBRestaurantDropChild'+('Bar'if bar else''),child)
 carry(resources);kitchen_slots(resources);resources+=motion.RESOURCES
 if len({(r['type'],r['group'],r['instance'])for r in resources})!=len(resources):raise ValueError('Duplicate private scene resource')
 manifest=dict(resources=resources,objects=props,clips=motion.CLIPS,in_game_tested=False,source_policy='Original owned TS2 meshes, CRES palettes, material coefficients and ANIM scene events. Independent restaurant IDs. No retail regeneration.',limitations=['Original facial/sound tracks still need their independent adapters; this asset manifest is not a complete restaurant release'])
 (O/'manifest.json').write_text(json.dumps(manifest,indent=2));print('Restaurant scenes',len(resources),'resources',len(motion.CLIPS),'clips',flush=True)
if __name__=='__main__':main()

