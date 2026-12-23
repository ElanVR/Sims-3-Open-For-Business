"""Compare actual C# rules with an interpreter of original EP3/EP9 BHAV nodes.

The oracle reads scope/opcode/branches from the saved primary bytecode; it
does not duplicate the production probability/decrement formulas.
"""
import json,struct,subprocess,hashlib,random
from research_workbenches_0350 import B,O,dump

def signed(value):return (value+32768)%65536-32768

def execute(row,params,objects,constants,sample=1,dorm=False,never=False,force=False,person=None):
 local={};temps={};stack=0;index=0;visited=set();steps=0;draws=iter(sample)if isinstance(sample,list)else None
 def read(scope,key):
  if scope==7:return signed(key)
  if scope==9:return params[key]
  if scope==25:return local.get(key,0)
  if scope==8:return temps.get(key,0)
  if scope==4:return objects.get(key,0)
  if scope==0:return 0
  if scope==10:return stack
  if scope==19:return (person or{}).get(key,0)
  if scope==26:
   if key<0x2000:return constants['private'][0x1000+(key>>7)][key&127]
   return constants['global'][0x100+((key-0x4000)>>7)][key&127]
  raise AssertionError(('unhandled read',scope,key))
 def write(scope,key,value):
  nonlocal stack
  value=signed(value)
  if scope==25:local[key]=value
  elif scope==8:temps[key]=value
  elif scope==9:params[key]=value
  elif scope==4:objects[key]=value
  elif scope==10:stack=value
  else:raise AssertionError(('unhandled write',scope,key))
 while True:
  steps+=1;assert steps<150,(row['name'],index);n=row['nodes'][index];visited.add(index);op=n['opcode'];raw=bytes.fromhex(n['operands']);test=True
  if op==2:
   a,b=struct.unpack_from('<HH',raw);left,right=read(raw[6],a),read(raw[7],b);kind=raw[5]
   if kind==0:test=left>right
   elif kind==1:test=left<right
   elif kind==2:test=left==right
   elif kind==5:write(raw[6],a,right)
   elif kind==3:write(raw[6],a,left+right)
   elif kind==4:write(raw[6],a,left-right)
   elif kind==6:write(raw[6],a,left*right)
   elif kind==7:write(raw[6],a,int(left/right))
   else:raise AssertionError(('unhandled expression',kind))
  elif op==8:write(raw[2],struct.unpack_from('<H',raw)[0],next(draws)if draws is not None else sample)
  elif op==0x3dc:test=dorm
  elif op==0x1f:test=never if struct.unpack_from('<I',raw)[0]==0xed204741 else force
  elif op in[0x37d,0x164]:pass # Wants/effect after the actual break mutation.
  elif op==0x178:test=True # Original repair tracker verifies the target actor.
  else:raise AssertionError(('unhandled opcode',hex(op),row['name']))
  branch=n['true']if test else n['false']
  if branch in['TRUE','FALSE']:return branch=='TRUE',objects,temps,visited
  assert branch!='ERROR',(row['name'],index);index=int(branch)

def main():
 out=O/'tests/robot_rules';out.mkdir(parents=True,exist_ok=True);fixtures=[];coverage={};rng=random.Random(350)
 for pack in ['EP3','EP9']:
  primary=json.loads((O/'research/robot_repair'/(pack+'.json')).read_text(encoding='utf8'));original=json.loads((O/'research/original'/(pack+'_logic.json')).read_text(encoding='utf8'));generic=next(r for r in primary['resources']if r.get('name')=='Repair - Should I break?');decrement=next(r for r in primary['resources']if r['tgi'][1]==0x7f1e64d3 and r.get('name')=='Calculate Decrement')
  # Only global constants referenced by these two bytecodes. Their real raw
  # values are checked from objects.package before the oracle is run.
  from ts2_reader import Package,BCON,constants
  package=Package(original['package']);global_tables={e[2]:constants(package.read(e))['values']for e in package.entries if e[0]==BCON and e[1]==0x7fd46cd0};private={r['tgi'][2]:r['values']for r in primary['resources']if r['tgi'][1]==0x7f1e64d3 and'values'in r};tables=dict(global_=global_tables);tables={'global':global_tables,'private':private};seen=set()
  for recipe,group in[(14,'7F4A54F6'),(15,'7F7A90F3'),(16,'7F60F6CF'),(17,'7FF275F8')]:
   tuning=next(r['values']for r in original['resources']if r['group']==group and r['instance']=='1000'and'values'in r)
   call=next(r for r in primary['robot_break_calls']if r['group']==group);assert call['arguments'][1].endswith('='+str(tuning[0])+')')and call['arguments'][2]=='SO[0053]'
   wears=[-32768,-100,-51,-50,-49,-1,0,1,49,50,99,100,1000,10000,19900,20000,30000,32717,32718,32750,32767]+[rng.randrange(-32768,32768)for _ in range(160)]
   for wear in wears:
    advanced=signed(wear+50)
    for sample in[1,2,3,4,5,50,100,198,199]:
     for flags in[(0,0,0,0),(1,0,0,0),(0,1,0,0),(0,0,1,0),(0,0,0,1),(1,1,1,1)]:
      protection,dorm,never,force=flags;result,obj,_,visited=execute(generic,[advanced,tuning[0],protection,7],{14:advanced},tables,sample,dorm,never,force);seen|=visited;fixtures.append('\t'.join(map(str,['B',recipe,wear,protection,sample,dorm,never,force,int(result),obj[14]])))
  coverage[pack]=sorted(seen)
  assert set(range(21))<=seen,('missing break nodes',set(range(21))-seen)
  zero,obj,_,_=execute(generic,[50,1,0,7],{14:50},tables,[0,199]);assert not zero and obj[14]==50,'Original zero sample is rerolled'
  # Repair score is continuous in TS2. Check every attainable value, not only
  # the displayed integer levels. Native TS3 Handiness conversion is separate.
  for skill in range(1001):
   _,_,temps,_=execute(decrement,[],{},tables,person={12:skill});fixtures.append('R\t'+str(skill)+'\t'+str(temps[0]))
 fixture=out/'original.tsv';fixture.write_text('\n'.join(fixtures)+'\n',encoding='utf8');source=B/'modules/services/crafting/WorkbenchRobotRules.cs';test=B/'tests/WorkbenchRobotRules0350Tests.cs';csc='C:/Windows/Microsoft.NET/Framework/v3.5/csc.exe'
 def run(code,name):
  exe=out/(name+'.exe');r=subprocess.run([csc,'/nologo','/out:'+str(exe),str(code),str(test)],capture_output=True,text=True);assert r.returncode==0,r.stdout+r.stderr;return subprocess.run([str(exe),str(fixture)],capture_output=True,text=True,timeout=20)
 r=run(source,'Rules');assert r.returncode==0,r.stdout+r.stderr;result=r.stdout.strip();print(result);negative=[]
 for label,old,new in [('shared_break_rate','case 14:return 1;','case 14:return 4;'),('missing_wear','+testedWear/100',''),('inclusive_threshold','return sample<BaseBreakThreshold','return sample<=BaseBreakThreshold'),('lost_signed_data','unchecked((short)(wear+50))','wear+50'),('repair_division_order','int amount=(325-150)/10;amount=amount*skill/100;','int amount=(325-150)*skill/1000;'),('no_protection','if(protection>0)return false;',''),('no_dorm_rule','if(dormitory||neverBreak)','if(neverBreak)'),('clamp_before_special_cases','if(dormitory||neverBreak)return false;','if(wear<0)wear=30000;if(dormitory||neverBreak)return false;')]:
  s=source.read_text(encoding='utf8');assert s.count(old)==1,label;p=out/(label+'.cs');p.write_text(s.replace(old,new),encoding='utf8');r=run(p,label);assert r.returncode!=0 and'FAIL:'in r.stdout+r.stderr,'Survived: '+label;negative.append(label)
 dump(O/'tests/robot_rules_verification.json',dict(status='PASS',result=result,fixtures=len(fixtures),coverage=coverage,negative_controls=negative,sources={str(p.relative_to(B)):hashlib.sha256(p.read_bytes()).hexdigest()for p in[source,test, B/'tools/verify_workbench_robot_rules_0350.py']},primary_sources={pack:hashlib.sha256((O/'research/robot_repair'/(pack+'.json')).read_bytes()).hexdigest()for pack in['EP3','EP9']},native_game_executed=False,scope='Actual production arithmetic against original BHAV interpreter; native timing, protection countdown, Handiness learning, animations and runtime repair controller are separate.'))
 print('Robot rules negative controls rejected:',len(negative))

if __name__=='__main__':main()
