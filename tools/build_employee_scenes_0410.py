"""0.40.10: original Lay Off, Complain, Can't Afford and Servo Tune Up scenes (EP3), with the finite converter accepted in 0.34.0."""
from pathlib import Path
import sys,json,hashlib,concurrent.futures
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B/'tools'),str(B)]
import build_business_scenes_0340 as base
from ts2_reader import Package
from social_motion_source_0338 import read_anim
O=Path('D:/TS3_Modding_Build/OFB/elanvr_0_40_10');A=O/'animations';OUT=O/'scene'
TOOL='o-screwdriver-pose-rh-servo-repair'
def actor(role,source,age='a'):return dict(role=role,source=source,target_age=age,source_age=age,scaled_original=False)
def recipes():
 rows=[]
 for mood in ('angry','disappointed'):
  rows.append(dict(name='LayOff'+mood.title()+'Adult',kind='pair',actors=[actor('x','a2a-soc-layoff-'+mood+'-employer'),actor('y','a2a-soc-layoff-'+mood+'-employee')]))
 for outcome in ('accept','reject'):
  p='-soc-sell-complain-'+outcome+'-'
  rows.append(dict(name='Complain'+outcome.title()+'Adult',kind='pair',actors=[actor('x','a2a'+p+'complainer'),actor('y','a2a'+p+'complainee')]))
  # The complainer is the child here; the person listening is always teen or older.
  rows.append(dict(name='ComplainChild'+outcome.title()+'Adult',kind='pair',actors=[actor('x','c2a'+p+'complainer','c'),actor('y','a2c'+p+'complainee')]))
  # Here x is the seller, who starts the talk in the mod; the original customer answers.
  p='-soc-sell-cantAfford-'+outcome+'-'
  rows.append(dict(name='CantAfford'+outcome.title()+'Adult',kind='pair',actors=[actor('x','a2a'+p+'seller'),actor('y','a2a'+p+'sellee')]))
  rows.append(dict(name='CantAfford'+outcome.title()+'Child',kind='pair',actors=[actor('x','a2c'+p+'seller'),actor('y','c2a'+p+'sellee','c')]))
  p='a2a-soc-servo-tuneUp-'+outcome+'-'
  rows.append(dict(name='TuneUp'+outcome.title()+'Adult',kind='pair',tool=TOOL,actors=[actor('x',p+'tuner'),actor('y',p+'tunee')]))
 return rows
def screwdriver(name,duration):
 """The original hand pose of the screwdriver, held for the whole scene (static clip on the prop rig)."""
 import build_workbench_animations_0350 as motion
 motion.A=A;motion.OUT=OUT;original=motion.read_anim
 def held(path):anim=original(path);anim['duration_ms']=duration;return anim
 motion.read_anim=held
 try:return motion.prop_clip('TuneUp',name,'tool','accessoryToolsScrewDriver',TOOL,'r_hand_grip')
 finally:motion.read_anim=original
def setup():base.A=A;base.OUT=OUT
def work(task):setup();return base.convert(task)
def main():
 for d in(A,OUT):d.mkdir(parents=True,exist_ok=True)
 by={r['name'].lower().removesuffix('_anim'):r for r in json.loads((B/'research/animations/ts2_catalog.json').read_text(encoding='utf8'))}
 rs=recipes();packages={};sources=[]
 for name in sorted({a['source']for r in rs for a in r['actors']}|{TOOL}):
  row=by[name.lower()];path=row['package'];p=packages.setdefault(path,None)or Package(path);packages[path]=p
  tgi=tuple(int(s,16)if isinstance(s,str)else s for s in row['tgi']);raw=p.read(next(e for e in p.entries if e[:3]==tgi))
  f=A/(name+'_anim.bin');f.write_bytes(raw);anim=read_anim(f)
  sources.append(dict(name=name,sha256=hashlib.sha256(raw).hexdigest(),duration_ms=anim['duration_ms'],ik=[[c['strategy']]+[g['type']for g in c['targets']]for c in anim['targets'][0]['ik']]))
 tasks=[(a,next(b for b in r['actors']if b is not a))for r in rs for a in r['actors']]
 with concurrent.futures.ProcessPoolExecutor(max_workers=4)as pool:rows=list(pool.map(work,tasks))
 ref={(t[0]['source'],t[0]['role']):r for t,r in zip(tasks,rows)};graphs=[]
 for r in rs:
  name='ElanvrOFB0340'+r['name'];state={a['role']:ref[a['source'],a['role']]for a in r['actors']}
  if r.get('tool'):state['tool']=screwdriver(r['name'],max(v['duration_ms']for v in state.values()));rows.append(state['tool'])
  raw=base.finite(name,list(state),state)
  f=OUT/(name+'.jazz');f.write_bytes(raw);graphs.append(dict(type=0x02d5df13,group=0,instance=base.fnv(name),name=name,file=f.name,sha256=base.sha(f)))
 resources=list({r['instance']:r for r in rows}.values())+graphs
 base.dump(OUT/'manifest.json',dict(version='0.40.10',resources=resources,recipes=rs,sources=sources,native_game_executed=False))
 for r in rows:print(r['name'],r['frames'],r.get('duration_ms',''),'hand',round(r.get('max_hand_error',0),4),'foot',round(r.get('max_foot_error',0),4))
 print('DONE',len(resources))
if __name__=='__main__':main()
