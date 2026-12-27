"""0.40.10: toddlers and the Clown-in-a-Box (TS2 7FE1FE8A:2005/2007) and the lightning on the faulty kite (7FEF86EB:200A).

Toddlers never hold the crank by IK: their authored hand circles where the handle is, which gives the original
distance (0.675 m) and shows that the toy faces the Sim. `python build_toy_motion_0410.py clown` stages, in a folder
of its own, the adult and child clips rebuilt with that orientation: the shipped ones reach behind the back.
"""
from pathlib import Path
import sys,json,hashlib,inspect,concurrent.futures
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B/'tools'),str(B)]
import numpy as np
import integrate_original_toy_motion_0351 as toys
import build_workbench_secondary_motion_0352 as brick
from ts2_reader import Package
O=Path('D:/TS3_Modding_Build/OFB/elanvr_0_40_10');A=O/'animations';OUT=O/'toys';FIX=O/'clown_fix';T=toys.O/'research/toddler';REACH=.675
CLOWN=dict(Start='start',Crank='loopCrank',Good='endGood',Bad='endBad')
CRY=dict(Giggle='p-react-laughStrong-sitting-loopGiggle',CryStart='p-react-cry-sitting-start',CryBreath='p-react-cry-sitting-loopSuckBreath',CryBawl='p-react-cry-sitting-loopCryBawl',CryStop='p-react-cry-sitting-stop')
SHOCK=dict(Shock='a-react-electrocuted-loopStanding',Stop='a-react-electrocuted-stop-standing')
def sha(p):return hashlib.sha256(Path(p).read_bytes()).hexdigest()
def swap(code,*pairs):
 for a,b in pairs:assert a in code,a;code=code.replace(a,b)
 return code
AGES=[("'cuSkel_controls.cres' if age=='c' else 'auSkel_controls.cres'","SOURCE[age]")]
def toy(task):
 """The accepted toy converter, with toddler rigs, the turned clown and the kite's strike."""
 plan,phase,sim,obj,out=task;scope=dict(toys.__dict__,OUT=Path(out),SOURCE=dict(a='auSkel_controls.cres',c='cuSkel_controls.cres',p=str(T/'puSkel_controls.cres')),TARGET=dict(a='auRig.rig',c='cuRig.rig',p=str(T/'puRig.rig')))
 exec(swap(inspect.getsource(toys.dynamic),*AGES),scope)
 exec(swap(inspect.getsource(toys.convert),*AGES,("'cuRig.rig' if age=='c' else 'auRig.rig'","TARGET[age]"),("np.array(plan.get('anchor',[0,0,0]),dtype=float), IDENTITY.copy()","np.array(plan.get('anchor',[0,0,0]),dtype=float), np.array(plan.get('turn',IDENTITY),dtype=float)"),("duration = max(sim['duration_ms'] if sim else 0, obj['duration_ms'] if obj else 0)","duration = sim['duration_ms'] if phase=='Strike' else max(sim['duration_ms'] if sim else 0, obj['duration_ms'] if obj else 0)"),("Play3='loop03',Stop","Play3='loop03',Strike='loop01',Stop")),scope)
 for f in Path(out).glob(plan['age']+'_elanvrOFB0351_'+plan['kind']+'_'+phase+'.json'):f.unlink()
 return scope['convert']((plan,phase,sim,obj))
def reaction(task):
 kind,phase,source,age=task;scope=dict(brick.body.__dict__,OUT=OUT,A=A)
 code=swap(inspect.getsource(brick.convert),("inspect.getsource(body.convert)","inspect.getsource(body.convert).replace(\"('c'if a['target_age']=='c'else'a')+'_elanvr\",\"a['target_age']+'_elanvr\").replace(\"'cuRig.rig'if a['target_age']=='c'else'auRig.rig'\",\"TARGET[a['target_age']]\")"),("scope=dict(body.__dict__)","scope=dict(body.__dict__,TARGET=TARGET,dynamic=DYNAMIC)"),("body.OUT=OUT;body.A=ANIMS","body.OUT=OUT;body.A=ANIMS"))
 from build_workbench_twirl_motion_0350 import dynamic
 env=dict(brick.__dict__,OUT=OUT,ANIMS=A,DYNAMIC=dynamic,TARGET=dict(a='auRig.rig',p=str(T/'puRig.rig')));exec(code,env);return env['convert']((kind,phase,'x',source,age,None))
def extract():
 by={r['name'].lower().removesuffix('_anim'):r for r in json.loads((B/'research/animations/ts2_catalog.json').read_text(encoding='utf8'))};packages={}
 for name in[*CRY.values(),*SHOCK.values()]:
  row=by[name.lower()];p=packages.setdefault(row['package'],None)or Package(row['package']);packages[row['package']]=p;tgi=tuple(int(s,16)if isinstance(s,str)else s for s in row['tgi'])
  raw=p.read(next(e for e in p.entries if e[:3]==tgi));assert hashlib.sha256(raw).hexdigest()==row['sha256'];(A/(name+'_anim.bin')).write_bytes(raw)
def clown(age):return dict(kind='Jack',age=age,stem='jackInBox',anchor=[0,REACH,0],turn=[0.,0.,1.,0.])
def clown_tasks(age,out):
 return[(clown(age),ph,f'{age}2o-jackInTheBox-{s}',f'o2{age}-jackInTheBox-{s}',str(out))for ph,s in CLOWN.items()]+[(clown(age),ph,None,s,str(out))for ph,s in(('CloseGood','o-jackInTheBox-endGood-closeSelf'),('CloseBad','o-jackInTheBox-endBad-closeSelf'))]
def graph(out,name,rows,extra=None):
 toys.graphs.OUT=out;states=dict(extra or{})
 for r in rows:
  states[r['phase']]={x['role']:x for x in r['resources']};states[r['phase']+'2']=dict(states[r['phase']])
 return toys.graphs.graph(name,states,sorted({a for s in states.values()for a in s}))
def recipes(ages):
 return[dict(name=f'Jack{age}_{ph}',kind='solo',zoom=1.5 if age=='p'else 1,toy=dict(original='jackInBox',source=f'o2{age}-jackInTheBox-{s}',label='CraftJackBox',clip=f'{age}_elanvrOFB0351_Jack_{ph}_product',reach=REACH),actors=[dict(role='x',source=f'{age}2o-jackInTheBox-{s}',source_age=age,target_age=age,clip=f'{age}_elanvrOFB0351_Jack_{ph}_x')])for age in ages for ph,s in CLOWN.items()]
def save(out,resources,recipes):
 assert len({(r['type'],r['instance'])for r in resources})==len(resources);toys.dump(out/'manifest.json',dict(version='0.40.10',resources=resources,recipes=recipes,native_game_executed=False))
 for r in resources:print(r['name'],r.get('frames',''),'hand',round(r.get('max_hand_error_m',r.get('max_hand_error',0))or 0,4),'foot',round(r.get('max_foot_error_m',r.get('max_foot_error',0))or 0,4))
 print('DONE',len(resources))
def main():
 fix='clown'in sys.argv
 for d in(A,OUT,FIX):d.mkdir(parents=True,exist_ok=True)
 with concurrent.futures.ProcessPoolExecutor(max_workers=5)as pool:
  if fix:
   rows=list(pool.map(toy,[t for age in'ac'for t in clown_tasks(age,FIX)]));res=[x for r in rows for x in r['resources']]+[graph(FIX,'ElanvrOFB0351ToyJack'+age,[r for r in rows if r['age']==age])for age in'ac'];save(FIX,res,recipes('ac'));return
  extract();kite=dict(next(p for p in toys.plans()if p['kind']=='Kite'and p['age']=='a'))
  a=pool.map(toy,clown_tasks('p',OUT)+[(kite,'Strike','a2o-kite-fly-loop01','o2a-kite-fly-loopElectrocute',str(OUT))]);b=pool.map(reaction,[('JackWatchp',ph,s,'p')for ph,s in CRY.items()]+[('KiteShocka',ph,s,'a')for ph,s in SHOCK.items()]);a=list(a);b=list(b)
 res=[x for r in a for x in r['resources']]+b
 # The kite keeps its shipped phases; only the strike is new.
 old=[r for r in json.loads((toys.OUT/'manifest.json').read_text(encoding='utf8'))['resources']if r.get('name','').startswith(('a_elanvrOFB0351_Kite_','a2o_elanvrOFB0350_0351Kite'))and'Heldc'not in r['name']and'Kitec'not in r['name']and r['type']==0x6b20c4f3]
 states={}
 for r in old:states.setdefault(r['phase'],{})[r['role']]=r
 for ph in list(states):states[ph+'2']=dict(states[ph])
 shipped=next(r for r in json.loads((toys.OUT/'manifest.json').read_text(encoding='utf8'))['resources']if r['name']=='ElanvrOFB0351ToyKitea');assert{k:{a:r['name']for a,r in v.items()}for k,v in states.items()}=={k:v for k,v in shipped['states'].items()if v},'kite phases differ from the shipped graph'
 res.append(graph(OUT,'ElanvrOFB0351ToyKitea',[r for r in a if r['kind']=='Kite'],states));res.append(graph(OUT,'ElanvrOFB0351ToyJackp',[r for r in a if r['kind']=='Jack']))
 for name in('JackWatchp','KiteShocka'):res.append(graph(OUT,'ElanvrOFB0352'+name,[dict(phase=r['phase'],resources=[r])for r in b if r['kind']==name]))
 solo=lambda k,ph,s,age:dict(name=k+'_'+ph,kind='solo',zoom=1.5 if age=='p'else 1,actors=[dict(role='x',source=s,source_age=age,target_age=age)])
 save(OUT,res,recipes('p')+[solo('JackWatchp',ph,s,'p')for ph,s in CRY.items()]+[solo('KiteShocka',ph,s,'a')for ph,s in SHOCK.items()])
if __name__=='__main__':main()
