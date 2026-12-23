"""0.36.3 ADDITIVE restaurant scene resources.

Never regenerates or rewrites accepted 0.36.2 resources: every new CLIP,
JAZZ, prop and name map is written to local_ts3_restaurant_parity_0363 with
new private names. Existing CLIPs are referenced by their published instance.

Original sources (TS2, read-only extractions):
- 7FDFFE55:2037 Menu - Loop: pullout, loops, fade, pullout played BACKWARD.
- 7FDFFE55:2057 Glass - Anim - Loop: breathe 50% / loop01 25% / loop02 25%,
  2056/2055 start/stop only when the glass is toggled (207B).
- 7F2B8FB4:1007/1015 + Stove_Globals 201D: simmer-start, N x random
  season/stir/taste, simmer-stop (N = BCON 1000 [10,7,3,1]).
"""
from pathlib import Path
import sys,json,hashlib,inspect,copy
import numpy as np
T=Path(__file__).resolve().parent;sys.path.insert(0,str(T))
import build_restaurant_completion_assets as base
from build_restaurant_completion_assets import B,obj,motion,materials,scene,fnv
P=B/'research/restaurant_parity_0363';O=B/'local_ts3_restaurant_parity_0363'
ACCEPTED=json.loads((B/'local_ts3_restaurant_completion/manifest.json').read_text())
ACCEPTED_CLIPS={c['name']:c for c in ACCEPTED['clips']}
NEW_LABELS={'RestaurantPot':'utensilLargePot_cres'}
BASE_ANIMATION=base.animation;BASE_ORIGINAL=base.original

def original(name):
 rows=json.loads((P/'assets/assets.json').read_text());found=next((r for r in rows if r['name'].lower()==name.lower()),None)
 return P/'assets'/found['file'] if found else BASE_ORIGINAL(name)

class Reverse:
 """TS2 Animate Sim backward flag: sample the same original curve at d-t."""
 def __init__(self,component,duration):self.component=component;self.duration=duration
 def sample(self,t):return self.component.sample(max(0.,self.duration-t))
def reverse(anim):
 a=copy.copy(anim);a['events']=[];d=anim['duration_ms']/1000.
 # Component.sample uses seconds or ms consistently with source_pose; detect.
 a['targets']=[]
 for target in anim['targets']:
  t=dict(target);t['channels']=[]
  for c in target['channels']:
   c2=dict(c);c2['components']=[Reverse(v,REVERSE_SCALE*anim['duration_ms'])for v in c['components']];t['channels'].append(c2)
  a['targets'].append(t)
 return a
REVERSE_SCALE=1.0
def animation(name):
 if 'restaurantMenu-putawayReversed' in name:
  a=reverse(animation(name.replace('putawayReversed','pullout')));a['name']=name;return a
 path=P/'animations'/(name+'_anim.bin')
 if path.exists():
  a=scene.decode(path.read_bytes());return a
 return BASE_ANIMATION(name)

def accepted(name):
 c=ACCEPTED_CLIPS.get(name)
 if c is None:raise ValueError('Accepted clip missing: '+name)
 return {k:c[k]for k in('type','group','instance','file','name','sha256')}

def graph(name,actors,states):
 raw=base.finite_graph(motion.graph(name,actors,states));file=name+'.jazz';(O/file).write_bytes(raw)
 RES.append(dict(type=0x02d5df13,group=0,instance=fnv(name),file=file,sha256=hashlib.sha256(raw).hexdigest(),name=name))

def label(age,bar):return('Child'if age=='c'else'')+('Bar'if bar else'')

def seated(age,bar):
 lab=label(age,bar);suffix='-bar'if bar else''
 acc_menu='accessoryMenu'+lab;acc_water='accessoryWater'+lab
 pre=('c2o'if age=='c'else'a2o')+'_elanvrOFB_'
 def acc(kind,phase):
  # Accepted 0.36.2 accessory clips, published under the diner age namespace.
  return accepted(pre+('accessoryMenu_Rhand_pose_'if kind=='Menu'else'glasswareBlueGlass_drinkDN_pose_')+('accessory'+kind+lab)+phase)
 body=lambda n:accepted(age+'_elanvrOFB_'+n.replace('-','_')+'_x')
 pull=body('restaurantMenu-pullout'+suffix);loop=body('restaurantMenu-loop'+suffix)
 putaway=motion.body_clip(age+'2o-restaurantMenu-putawayReversed'+suffix,'x',age=age)
 states={'Enter':{},'Start':{'x':pull,'accessory':acc('Menu','Start')}}
 for i in (1,2,3):states['Loop%d'%i]={'x':loop,'accessory':acc('Menu','Loop1')}
 # 2037 node 8 fades the accessory before the backward pullout: no prop actor.
 states['End']={'x':putaway};states['Exit']={}
 graph('ElanvrOFBRestaurantMenuRead'+lab,['x','accessory'],states)
 src=(age+'2o-glasswareBlueGlass-drinkDN-breathe'+suffix)
 breathe=motion.body_clip(src,'x',age=age);dur=animation(src)['duration_ms']
 breathe_acc=motion.object_clip('o2'+age+'-glasswareBlueGlass-drinkDN-pose','RestaurantWaterGlass','accessory','r_hand_grip',age=age,duration=dur,variant='WaterBreathe'+lab)
 states={'Enter':{},'Start':{'x':body('glasswareBlueGlass-drinkDN-start'+suffix),'accessory':acc('Water','Start')}}
 for v,(x,a) in enumerate([(breathe,breathe_acc),(body('glasswareBlueGlass-drinkDN-loop01'+suffix),acc('Water','Loop1')),(body('glasswareBlueGlass-drinkDN-loop02'+suffix),acc('Water','Loop2'))],1):
  for ab in 'AB':states['Loop%d%s'%(v,ab)]={'x':x,'accessory':a}
 states['End']={'x':body('glasswareBlueGlass-drinkDN-stop'+suffix),'accessory':acc('Water','End')};states['Exit']={}
 graph('ElanvrOFBRestaurantGlass'+lab,['x','accessory'],states)

def simmer():
 phases=[('Start','a2o-stove-simmer-start'),('Loop1','a2o-stove-simmer-loopSeason'),('Loop2','a2o-stove-simmer-loopStir'),('Loop3','a2o-stove-simmer-loopTaste'),('End','a2o-stove-simmer-stop')]
 states={'Enter':{}}
 for phase,src in phases:
  dur=animation(src)['duration_ms'];clips={'x':motion.body_clip(src,'x')}
  clips['potStove']=motion.object_clip('o2a-stove-simmer-onStove-utensilLargePot-pose','RestaurantPot','potStove',duration=dur,variant='Simmer'+phase)
  clips['spoon']=motion.object_clip('o2a-stove-simmer-loopTaste-WoodenSpoon-anim'if phase=='Loop3'else'o2a-stove-simmer-utensilWoodenSpoon-Rhand-pose','RestaurantSpoon','spoon','r_hand_grip',duration=dur,variant='Simmer'+phase)
  if phase=='Start':clips['potHand']=motion.object_clip('o2a-utensilLargePot-carry','RestaurantPot','potHand','r_hand_grip',duration=dur,variant='SimmerStart')
  if phase=='Loop1':clips['shaker']=motion.object_clip('o2a-stove-simmer-utensilSpiceshaker-Lhand-pose','RestaurantShaker','shaker','l_hand_grip',duration=dur,variant='SimmerSeason')
  if phase.startswith('Loop'):
   for ab in 'AB':states[phase+ab]=clips
  else:states[phase]=clips
 states['Exit']={}
 graph('ElanvrOFBRestaurantSimmer',['x','potHand','potStove','spoon','shaker'],states)

RES=[]
def main():
 O.mkdir(exist_ok=True)
 base.O=O;base.original=original;base.animation=animation;obj.OUT=O;obj.original=original
 materials.O=O;materials.texture=obj.texture
 # Pot: the original TS2 utensilLargePot through the accepted prop pipeline.
 pot=base.prop('RestaurantPot','utensilLargePot_cres','utensilLargePot_root_rot_gmdc')
 RES.extend(pot['resources'])
 data=b''.join([__import__('struct').pack('<II',1,1),__import__('struct').pack('<QQ',fnv(pot['name']),pot['keys']['OBJD'])])
 (O/'RestaurantParityProps.ngmp').write_bytes(data);RES.append(dict(type=0xf3a38370,group=0,instance=fnv('Elanvr.OFB.Restaurant.Parity0363.Products'),file='RestaurantParityProps.ngmp',sha256=hashlib.sha256(data).hexdigest()))
 motion.OUT=O;motion.A=P/'animations';motion.CACHE={};motion.CLIPS=[];motion.RESOURCES=[];motion.original=original;motion.source=animation;motion.source_pose=base.pose
 code=inspect.getsource(motion.object_clip).replace("'Cash':'cashRegisterBills_cres'","'Cash':'cashRegisterBills_cres','RestaurantTray':'accessoryRestaurantTray_cres','RestaurantDome':'accessoryRestaurantTrayDome_cres','RestaurantSpoon':'utensilWoodenSpoon_cres','RestaurantShaker':'utensilSpiceShaker_cres','RestaurantWaterGlass':'glasswareBlueGlass_cres','RestaurantStove':'stoveRestaurant_cres','RestaurantMenu':'accessoryMenu_cres','RestaurantPot':'utensilLargePot_cres'")
 code=code.replace("anim=source(source_name);","anim=source(source_name);")
 code=code.replace("details=dict(source=source_name", "raw=add_clip_events(raw,anim);details=dict(source=source_name")
 exec(code,motion.__dict__)
 base.configure_bodies()
 for age in 'ac':
  for bar in (False,True):seated(age,bar)
 simmer()
 RES.extend(r for r in motion.RESOURCES if not any(x['instance']==r['instance']and x['type']==r['type']for x in RES))
 keys=[(r['type'],r['group'],r['instance'])for r in RES]
 if len(set(keys))!=len(keys):raise ValueError('Duplicate 0.36.3 resource')
 accepted_keys={(r['type'],r['group'],r['instance'])for r in ACCEPTED['resources']}
 clash=[k for k in keys if k in accepted_keys]
 if clash:raise ValueError('0.36.3 must not overwrite accepted resources: %r'%clash[:5])
 manifest=dict(version='0.36.3',resources=RES,clips=motion.CLIPS,objects=[pot],in_game_tested=False,
  source_policy='Additive. Original TS2 ANIM/CRES/GMDC/TXMT. Reversed pullout reproduces the TS2 Animate Sim backward flag. Accepted 0.36.2 CLIPs referenced, never rewritten.')
 (O/'manifest.json').write_text(json.dumps(manifest,indent=2,default=str));print('0.36.3 additive resources',len(RES),'clips',len(motion.CLIPS),flush=True)
if __name__=='__main__':main()
