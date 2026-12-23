"""Differential oracle executes original food enumerator and selection BHAVs."""
import json,struct,random,hashlib,subprocess
from research_workbenches_0350 import B,O,dump
from ts2_reader import BHAV,BCON

def run_count(row,persons,foods,threshold):
 objects={};serial=1
 for selectable,hunger in persons:objects[serial]=dict(person=True,selectable=selectable,hunger=hunger);serial+=1
 for kind,portions,a,b in foods:
  obj=dict(person=False,kind=kind,portions=portions,clean=bool(a),points=portions,flags=a+2*b,guid={1:0xad57fb7b,2:0xce9e5615,3:0xae9d1492}.get(kind,0))
  objects[serial]=obj;serial+=1
 local={};temps={};params={};stack=0;index=0;seen=set()
 def read(scope,key):
  if scope==7:return (key+32768)%65536-32768
  if scope==25:return local.get(key,0)
  if scope==8:return temps.get(key,0)
  if scope==9:return params.get(key,0)
  if scope==10:return stack
  if scope==15:assert key==7;return objects[stack]['hunger']
  if scope==5:return objects[stack]['points']if key==2 else objects[stack]['flags']if key==17 else None
  if scope==1:assert key==1;return objects[stack]['portions']
  if scope==26:return threshold if key==0x2200 else 36 if key==0x4324 else None
  raise AssertionError((scope,key))
 def write(scope,key,value):
  nonlocal stack
  if scope==25:local[key]=value
  elif scope==8:temps[key]=value
  elif scope==9:params[key]=value
  elif scope==10:stack=value
  else:raise AssertionError((scope,key))
 for step in range(1000):
  seen.add(index);n=row['nodes'][index];raw=bytes.fromhex(n['operands']);op=n['opcode'];value=True
  if op==2:
   a,b=struct.unpack_from('<HH',raw);lhs,rhs=read(raw[6],a),read(raw[7],b);kind=raw[5]
   if kind==5:write(raw[6],a,rhs)
   elif kind==3:write(raw[6],a,lhs+rhs)
   elif kind==0:value=lhs>rhs
   elif kind==1:value=lhs<rhs
   elif kind==15:value=lhs<=rhs
   elif kind==8:value=bool(lhs&(1<<(rhs-1)))
   else:raise AssertionError(kind)
  elif op==0x1f:
   selector=raw[4];guid=struct.unpack_from('<I',raw)[0]
   candidates=[k for k,o in objects.items()if k>stack and (o['person']if selector==0x81 else not o['person']and o['kind']==0 if selector==0x86 else not o['person']and o['guid']==guid)]
   value=bool(candidates)
   if value:stack=min(candidates)
  elif op==0x2fe:value=bool(objects[stack]['selectable'])
  elif op==0x1c:assert n['named_tree']=='Interaction - Clean Up - TEST';value=objects[stack]['clean']
  else:raise AssertionError(hex(op))
  branch=n['true']if value else n['false']
  if branch in['TRUE','FALSE']:return branch=='TRUE',local,seen
  assert branch!='ERROR',(index,op);index=int(branch)
 raise AssertionError('Oracle did not terminate')

def choose(row,university,sample):
 index=12;temp=0
 for step in range(12):
  n=row['nodes'][index];op=n['opcode'];raw=bytes.fromhex(n['operands']);value=True
  if op==0x404:value=university
  elif op==8:assert struct.unpack_from('<H',raw,4)[0]==1000;temp=sample
  elif op==2:assert raw[5]==0;value=temp>struct.unpack_from('<h',raw,2)[0]
  elif op==0x2a:
   guid=struct.unpack_from('<I',raw)[0];assert guid in[0xae9d1492,0x47c5fb62];return guid==0xae9d1492
  else:raise AssertionError((index,op))
  index=int(n['true']if value else n['false'])
 raise AssertionError('Choice oracle did not terminate')

def main():
 out=O/'tests/munchie_rules';out.mkdir(exist_ok=True);fixture=[];coverage={};rng=random.Random(35017)
 for pack in ['EP3','EP9']:
  primary=json.loads((O/'research/munchie'/(pack+'.json')).read_text(encoding='utf8'));rows=primary['resources']
  count=next(r for r in rows if r['tgi']==[BHAV,0x7f9bfa55,0x201f]);delivery=next(r for r in rows if r['tgi']==[BHAV,0x7ff275f8,0x1005]);run=next(r for r in rows if r['tgi']==[BHAV,0x7ff275f8,0x1002]);visited=set();threshold=primary['hunger_threshold']
  for selectable in[0,1]:
   for hunger in range(-100,101):
    result,loc,seen=run_count(count,[(selectable,hunger)],[],threshold);visited|=seen;fixture.append('H\t%d\t%d\t%d'%(selectable,hunger,result))
  for points in[-32768,-1,0,1,50,32767]:
   for burnt in[0,1]:
    for spoiled in[0,1]:
     result,loc,seen=run_count(count,[(1,-100)],[(0,points,burnt,spoiled)],threshold);visited|=seen;fixture.append('F\t%d\t%d\t%d\t%d'%(points,burnt,spoiled,loc.get(1,0)))
  for clean in[0,1]:
   for portions in range(9):
    for kind in[1,2,3]:
     result,loc,seen=run_count(count,[(1,-100)]*10,[(kind,portions,clean,0)],threshold);visited|=seen;fixture.append('T\t%d\t%d\t%d'%(clean,portions if kind==3 else 1,loc.get(1,0)))
  for university in[False,True]:
   for sample in range(1000):fixture.append('C\t%d\t%d\t%d'%(university,sample,choose(delivery,university,sample)))
  for i in range(1500):
   persons=[(rng.randrange(2),rng.randrange(-100,101))for _ in range(rng.randrange(17))];foods=[(rng.randrange(4),rng.randrange(9),rng.randrange(2),rng.randrange(2))for _ in range(rng.randrange(15))]
   foods=[(kind,portions if kind in[0,3]else 1,a,b)for kind,portions,a,b in foods];result,loc,seen=run_count(count,persons,foods,threshold);visited|=seen
   fixture.append('L\t'+';'.join('%d,%d'%p for p in persons)+'\t'+';'.join('%d,%d,%d,%d'%f for f in foods)+'\t'+str(int(result)))
  assert len(visited)==len(count['nodes']),('uncovered original nodes',set(range(len(count['nodes'])))-visited);coverage[pack]=sorted(visited)
  for funds in[-1,0,39,40,41,2147483647]:fixture.append('P\t%d\t%d'%(funds,funds>=primary['delivery_price']))
  retries=struct.unpack_from('<H',bytes.fromhex(run['nodes'][2]['operands']),2)[0];ticks=struct.unpack_from('<H',bytes.fromhex(run['nodes'][1]['operands']))[0];assert retries==5 and ticks==30
 source=B/'modules/services/crafting/WorkbenchMunchieRules.cs';test=B/'tests/WorkbenchMunchieRules0350Tests.cs';file=out/'original.tsv';file.write_text('\n'.join(fixture)+'\n',encoding='utf8')
 def run(actual,label):
  exe=out/(label+'.exe');r=subprocess.run(['C:/Windows/Microsoft.NET/Framework/v3.5/csc.exe','/nologo','/out:'+str(exe),str(actual),str(test)],capture_output=True,text=True);assert r.returncode==0,r.stdout+r.stderr
  return subprocess.run([str(exe),str(file),str(primary['delivery_price']),str(retries),str(ticks)],capture_output=True,text=True,timeout=20)
 r=run(source,'Rules');assert r.returncode==0,r.stdout+r.stderr;print(r.stdout.strip());negative=[]
 for label,old,new in [('visitor_hunger','selectable&&hunger','hunger'),('strict_hunger','hunger<=HungerThreshold','hunger<HungerThreshold'),('empty_food','foodPoints>0','foodPoints>=0'),('spoiled_food','&&!spoiled',''),('burnt_food','&&!burnt',''),('cleanup_ignored','canCleanUp?0:portions','portions'),('equal_food','available<hungry','available<=hungry'),('even_choice','sample>500','sample>=500'),('university_gate','if(!universityInstalled)return false;',''),('wrong_price','DeliveryPrice=40','DeliveryPrice=25')]:
  code=source.read_text(encoding='utf8');assert code.count(old)==1,(label,code.count(old));p=out/(label+'.cs');p.write_text(code.replace(old,new),encoding='utf8');r=run(p,label);assert r.returncode!=0 and 'FAIL:'in r.stdout+r.stderr,'Survived: '+label;negative.append(label)
 dump(O/'tests/munchie_rules_verification.json',dict(status='PASS',fixtures=len(fixture),coverage=coverage,negative_controls=negative,sources={str(p.relative_to(B)):hashlib.sha256(p.read_bytes()).hexdigest()for p in[source,test,B/'tools/verify_workbench_munchie_rules_0350.py']},native_game_executed=False,scope='Actual production decisions versus original EP3/EP9 food-enumeration and selection bytecode. Native food/routing/billing/containers and scenes are separate.'))
 print('MunchieBot negative controls rejected:',len(negative))

if __name__=='__main__':main()
