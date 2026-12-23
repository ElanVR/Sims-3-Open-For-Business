"""Private TS2 menu prop and podium browse scenes; preserve retail exporters.
Original facial/sound channels remain pending runtime work.
"""
import inspect,json,hashlib,struct,sys
from pathlib import Path
from animation_retarget import BASE
import build_trade_objects as objects
import build_trade_animations as motion
import restaurant_motion
from ts2_reader import Package
sys.path.insert(0,str(BASE))
from package_mod import fnv
A=BASE/'research/restaurant_reception/assets';S=BASE/'research/restaurant_reception/animation_sources';O=BASE/'local_ts3_restaurant_reception'
def original(name):
 records=json.loads((A/'assets.json').read_text());r=next(r for r in records if r['name'].lower()==name.lower());return A/r['file']
def main():
 O.mkdir(exist_ok=True);objects.original=original;objects.OUT=O
 menu=objects.build_one('RestaurantMenu','accessoryMenu_cres','accessoryMenu_root_rot_gmdc',objects.texture('accessorymenu-matte_txtr'))
 resources=list(menu['resources']);raw=struct.pack('<IIQQ',1,1,fnv(menu['name']),menu['keys']['OBJD']);(O/'RestaurantMenu.ngmp').write_bytes(raw);resources.append(dict(type=0xf3a38370,group=0,instance=fnv('Elanvr.OpenForBusiness.Restaurant.Reception.Products'),file='RestaurantMenu.ngmp',sha256=hashlib.sha256(raw).hexdigest()))
 motion.A=S;motion.OUT=O;motion.CACHE={};motion.RESOURCES=[];motion.CLIPS=[];motion.original=original
 motion.source_pose=restaurant_motion.source_pose
 motion.CONVERSION_FINGERPRINT=hashlib.sha256((motion.CONVERSION_FINGERPRINT+hashlib.sha256(Path(restaurant_motion.__file__).read_bytes()).hexdigest()).encode()).hexdigest()
 # Extend only the in-memory prop lookup for this independent exporter.
 source=inspect.getsource(motion.object_clip).replace("'Cash':'cashRegisterBills_cres'","'Cash':'cashRegisterBills_cres','RestaurantMenu':'accessoryMenu_cres'")
 exec(source,motion.__dict__)
 graph_source=inspect.getsource(motion.graph)
 old=next(line for line in graph_source.splitlines()if 'next_states=('in line)
 graph_source=graph_source.replace(old,"        next_states={'Enter':['Begin'],'Begin':['Read'],'Read':['Read','End'],'End':['Exit'],'Exit':[]}.get(state,[])")
 graph_source=graph_source.replace("if state!='Exit':next_states+=['Exit']","if state!='Exit' and 'Exit'not in next_states:next_states+=['Exit']")
 exec(graph_source,motion.__dict__)
 graphs=[]
 original_source=motion.source
 for age in ('a','c'):
  def aged_source(name):
   anim=original_source(name)
   if age=='c' and name.startswith('a2o-podium-'):anim['targets'][0]['name']='cuskel';anim['restaurant_adapt_from_adult']=True
   return anim
  motion.source=aged_source
  states={'Enter':{}}
  for phase,suffix in [('Begin','begin'),('Read','loop'),('End','end')]:
   body='a2o-podium-browse-menu-general-'+suffix;duration=motion.source(body)['duration_ms']
   states[phase]={'x':motion.body_clip(body,'x',age=age,duration=duration),'menu':motion.object_clip('o-accessoryMenu-podium-rh-pose','RestaurantMenu','menu','r_hand_grip',age=age,duration=duration,variant=phase+age)}
  states['Exit']={};name='ElanvrOFBRestaurantBrowse'+('Child'if age=='c'else'');raw=motion.graph(name,['x','menu'],states);file=name+'.jazz';(O/file).write_bytes(raw);motion.RESOURCES.append(dict(type=0x02d5df13,group=0,instance=fnv(name),file=file,name=name,sha256=hashlib.sha256(raw).hexdigest()));graphs.append(dict(name=name,age=age,show_event=101,hide_event=102,phases=['Begin','Read','End']))
 resources+=motion.RESOURCES
 if len({(r['type'],r['group'],r['instance'])for r in resources})!=len(resources):raise ValueError('Duplicate reception resource key')
 result=dict(resources=resources,objects=[menu],clips=motion.CLIPS,graphs=graphs,sources=json.loads((S/'sources.json').read_text()),in_game_tested=False,limitations=['No original facial or sound channels','Child standing browse is adapted from the adult standing source, not a distinct original child browse clip','Host guidance uses native TS3 group-follow routing semantics; original host social gesture remains pending'])
 (O/'manifest.json').write_text(json.dumps(result,indent=2));print('Reception resources:',len(resources))
if __name__=='__main__':main()
