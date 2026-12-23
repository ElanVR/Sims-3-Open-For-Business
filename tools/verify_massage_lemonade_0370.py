"""0.37.0 contract for the TS2 massage table and lemonade stand port.

Checks, without the game:
- every staged resource (objects, clips, graphs, STBLs) exists with its recorded
  SHA-256, keys are unique and none collides with the base package;
- every graph state the C# drives exists in its graph, and each actor clip of the
  state carries the completion marker the C# waits for (MassageLemonadeScene.Marker);
- every MassageLemonadeText key is present in all 23 STBLs;
- the TS2 tuning constants (EP9 BHAV/BCON) are kept in MassageRules/LemonadeRules.
"""
from pathlib import Path
import sys,json,hashlib,re,struct
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B/'tools'),str(B)]
S=Path('D:/TS3_Modding_Build/OFB/massage_lemonade_0_37_0')
M=B/'modules/services/massage_lemonade'
def sha(p):return hashlib.sha256(Path(p).read_bytes()).hexdigest()
def load(p):return json.loads(Path(p).read_text(encoding='utf8'))
def marker(phase,role):
 if phase.endswith('2'):phase=phase[:-1]
 h=17
 for c in phase:h=(h*31+ord(c))&0xffffffff
 return 50000+(h%997)*2+role
def stbl_keys(raw):
 from build_localization_stbl_0300 import read_table
 return set(read_table(raw))
def resources():
 a=load(S/'assets/manifest.json');n=load(S/'animations/manifest.json');l=load(S/'localization/manifest.json')
 rows=[(S/'assets'/r['file'],r)for r in a['resources']]+[(S/'animations'/r['file'],r)for r in n['resources']]+[(S/'localization'/r['file'],r)for r in l['resources']]
 return rows,n,l
def required_states():
 kinds=['Swedish','Acupressure','DeepTissue','HotStoneFemale','HotStoneMale']
 massage={'GetOn','GetOff','Stretch'}
 for k in kinds:
  for t in('','Teach'):
   massage|={k+t+'Start',k+t+'Stop'}|{k+t+'Loop%d'%i for i in(1,2,3)}
 req={'ElanvrOFBMassage':massage}
 for age in('Adult','Child'):
  req['ElanvrOFBLemonadeStand'+age]={'GetIn','Make','SellAdult','SellChild','Clean','GetOut','Smashed'}
  req['ElanvrOFBLemonadeCustomer'+age]={'Clean','Smash'}
  req['ElanvrOFBLemonadeDrink'+age]={'Sip','Icky'}
 return req
def main(argv=None):
 fails=[];rows,anim,loc=resources();seen={}
 for path,r in rows:
  key=(r['type'],r['group'],r['instance'])
  if key in seen:fails.append('duplicate key %r (%s, %s)'%(key,seen[key],path.name))
  seen[key]=path.name
  if not path.is_file():fails.append('missing '+str(path));continue
  if sha(path)!=r['sha256']:fails.append('hash '+path.name)
 base=Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.36.32/Elanvr_OpenForBusiness_TS3.package')
 if base.is_file():
  import package_workbenches_0350 as writer
  clash=set(seen)&set(writer.table(base))
  if clash:fails.append('keys already in 0.36.32: %d'%len(clash))
 print('staged resources:',len(rows),'unique keys:',len(seen))
 # graph states and markers
 clips={r['name']:r for r in anim['resources']if r['file'].endswith('.clip')}
 graphs={g['name']:g for g in anim['graphs']};checked=0
 for graph,states in required_states().items():
  g=graphs.get(graph)
  if not g:fails.append('missing graph '+graph);continue
  for state in sorted(states):
   actors=g['states'].get(state)
   if not actors:fails.append('%s lacks state %s'%(graph,state));continue
   for role,actor in((0,'x'),(1,'y')):
    if actor not in actors:continue
    clip=clips.get(actors[actor])
    if clip is None:fails.append('%s.%s: clip %s not staged'%(graph,state,actors[actor]));continue
    if marker(state,role)not in clip.get('events_added',[]):fails.append('%s.%s.%s lacks marker %d'%(graph,state,actor,marker(state,role)))
    checked+=1
 print('graph state actors with completion marker:',checked)
 code='\n'.join(p.read_text(encoding='utf8')for p in M.glob('*.cs'))
 # text keys
 keys=dict((n,int(v,16))for n,v in re.findall(r'internal const ulong (\w+)=0x([0-9A-F]+)UL',(M/'MassageLemonadeText.cs').read_text(encoding='utf8')))
 helpers=set(re.findall(r'static\s+[\w<>\[\]]+\s+(\w+)\s*\(',(M/'MassageLemonadeText.cs').read_text(encoding='utf8')))
 for n in set(re.findall(r'MassageLemonadeText\.(\w+)',code)):
  if n not in keys and n not in helpers:fails.append('code uses unknown text '+n)
 for r in loc['resources']:
  missing=set(keys.values())-stbl_keys((S/'localization'/r['file']).read_bytes())
  if missing:fails.append('%s lacks %d keys'%(r['locale'],len(missing)))
 print('text keys:',len(keys),'locales:',len(loc['resources']))
 # TS2 tuning
 expect={'DefaultPrice=100':'MassageService.cs','LearnCost=500':'MassageService.cs','Loops=12':'MassageService.cs','AlwaysBuy=60,NeverBuy=220':'MassageService.cs',
  'DefaultPrice=13,SupplyCost=5,Cups=8,LemonsForFresh=2':'LemonadeService.cs','SpoilMinutes=480':'LemonadeService.cs','CookingPointsPerHour=30f':'LemonadeService.cs',
  'SmashLiking=8f-30f':'LemonadeService.cs','HungerPerHour=30f,FreshHungerPerHour=50f,BladderPerHour=-50f':'LemonadeService.cs','Sips=4':'LemonadeService.cs','WalkbyRadius=5f':'LemonadeService.cs'}
 for text,file in expect.items():
  if text not in(M/file).read_text(encoding='utf8'):fails.append('TS2 tuning changed: '+text)
 # 0.37.1: autonomous smash only by Mean-Spirited Sims (TS2 Immaturity), same TS2 test otherwise
 inter=(M/'LemonadeInteractions.cs').read_text(encoding='utf8');svc=(M/'LemonadeService.cs').read_text(encoding='utf8')
 if '(!auto||LemonadeService.Mean(a))&&LemonadeService.Near(a,t)&&LemonadeService.Usable(t)&&t.Operator!=a&&!t.SmashRequested&&(t.Operator!=null||!t.Making)' not in inter:fails.append('Smash test no longer matches TS2 Smash - TEST')
 if 'TraitNames.MeanSpirited' not in svc or 'Available(sim,stand,true)' not in svc:fails.append('Autonomous smash not gated by Mean-Spirited + autonomous test')
 for f in fails:print('FAIL',f)
 print('PASS'if not fails else'FAILED');return 1 if fails else 0
if __name__=='__main__':raise SystemExit(main(sys.argv[1:]))
