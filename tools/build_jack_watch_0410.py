"""0.40.10: what the Sims watching a Clown-in-a-Box do (TS2 7F074107:1002 and 7FF15457:1002).

Good clown: reaction 3, Cheer. Faulty clown: a Sim with little niceness laughs at the victim (reaction 10);
everybody else is startled (22) or shocked (27), half and half. Same converter as the brick spectator of 0.35.2.
"""
from pathlib import Path
import sys,json,hashlib,concurrent.futures
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B/'tools'),str(B)]
import build_workbench_secondary_motion_0352 as brick
from ts2_reader import Package
O=Path('D:/TS3_Modding_Build/OFB/elanvr_0_40_10');A=O/'animations';OUT=O/'watch'
def sources(age):
 laugh='a-react-laughStrong-%s-standing'if age=='a'else None
 return dict(LaughStart=laugh%'start'if laugh else'c-react-laugh-start-standingFullBody',LaughStop=laugh%'stop'if laugh else'c-react-laughStrong-stop-standingFullBody',
  **{'Laugh'+n:age+'-react-laughAt-loop'+n+('-standing'if laugh else'-standingFullBody')for n in('Giggle','Guffaw','Hilarity')},
  CheerStart=age+'-react-cheer-start-standing',**{'Cheer'+n:age+'-react-cheer-loop'+n+'-standing'for n in('Breathe','Clap','WooHoo')},CheerStop=age+'-react-cheer-stop-standing',
  Startle=age+'-react-startle-standing',Shocked=age+'-react-shocked-standing')
def specs():return[('JackWatch'+age,phase,'x',source,age,None)for age in'ac'for phase,source in sources(age).items()]
def work(spec):brick.OUT=OUT;brick.ANIMS=A;return brick.convert(spec)
def main():
 for d in(A,OUT):d.mkdir(parents=True,exist_ok=True)
 by={r['name'].lower().removesuffix('_anim'):r for r in json.loads((B/'research/animations/ts2_catalog.json').read_text(encoding='utf8'))};packages={}
 for spec in specs():
  row=by[spec[3].lower()];p=packages.setdefault(row['package'],None)or Package(row['package']);packages[row['package']]=p
  tgi=tuple(int(s,16)if isinstance(s,str)else s for s in row['tgi']);raw=p.read(next(e for e in p.entries if e[:3]==tgi))
  assert hashlib.sha256(raw).hexdigest()==row['sha256'];(A/(spec[3]+'_anim.bin')).write_bytes(raw)
 with concurrent.futures.ProcessPoolExecutor(max_workers=4)as pool:rows=list(pool.map(work,specs()))
 # The cheer of the brick spectator is already in the package.
 old={r['instance']:r for r in json.loads((brick.O/'secondary_motion_0352/manifest.json').read_text())['resources']};resources={r['instance']:r for r in rows if r['instance']not in old}
 brick.graphs.OUT=OUT;brick.motion.OUT=OUT
 for age in'ac':
  phases={r['phase']:{'x':r}for r in rows if r['kind']=='JackWatch'+age}
  for phase in list(phases):phases[phase+'2']=dict(phases[phase])
  g=brick.graphs.graph('ElanvrOFB0352JackWatch'+age,phases,['x']);resources[g['instance']]=g
 recipes=[dict(name=k+'_'+phase,kind='solo',actors=[dict(role='x',source=s,source_age=age,target_age=age,scaled_original=False)])for k,phase,_,s,age,_ in specs()]
 brick.dump(OUT/'manifest.json',dict(version='0.40.10',resources=list(resources.values()),converted=rows,recipes=recipes,native_game_executed=False))
 for r in rows:print(r['kind'],r['phase'],r['frames'],'hand',round(r.get('max_hand_error',0),4),'foot',round(r.get('max_foot_error',0),4),'shipped'if r['instance']in old else'')
 print('DONE',len(resources))
if __name__=='__main__':main()
