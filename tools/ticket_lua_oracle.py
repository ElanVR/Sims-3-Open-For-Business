"""Differential fixtures from owned TS2 Lua bytecode, not translated formulas."""
from pathlib import Path
import sys,json,random,subprocess
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B/'tools')]
from customer_lua_oracle import execute,tables,nextpair
NAMES=['Hunger','Comfort','Bladder','Energy','Fun','Social','Hygiene','Environment','Shopping']
FUNCTIONS={r['name']:r['function']for r in json.loads((B/'research/ticket_0_21_2/original_lua.json').read_text())}
TUNING=tables(json.loads((B/'research/customer_audit/original_customer_tuning.json').read_text()))['Shop2Tuning']

for label in ['StayOnLotThreshold','NegativeRankStayOnLotThreshold']:TUNING[label]={float(k):v for k,v in TUNING[label].items()}

def env(before,now,rank=0,price=100,value=100,shopping=0):
 props=dict(zip(NAMES,before));props['Current Points']=0;props['Cost']=price
 props['GetProperty']=lambda self,key:self.get(key)
 props['SetProperty']=lambda self,key,v:self.__setitem__(key,v)
 motives=dict(zip(NAMES,now));motives['getMotive']=lambda self,key:self.get(key,0)
 motives['setMotive']=lambda self,key,v:self.__setitem__(key,v)
 sales={'For-Sale Price':price,'Object Value':value}
 sales['GetProperty']=lambda self,key:self.get(key)
 result={'return':True};parameter=[1,price//10000,price%10000]
 def new(obj,table,*args):return props if table==1 else sales
 base=dict(Shop2Tuning=TUNING,GetPrimitiveParameter=lambda n:parameter[int(n)],
  CachedPerson={'new':lambda *a:motives},GenericDataTable={'new':new,'Bandatron':{k:k for k in NAMES+['Current Points','Cost','Mood']},'SalesTable':{k:k for k in sales}},
  gObjectDataTableID={'Bandatron Customer':1,'Sales Info':2},MotiveIndex={k:k for k in NAMES+['Mood']},
  pairs=lambda t:(nextpair,t,None,None),GetConstant=lambda *args:10,
  nBusiness={'LotHasBusiness':lambda *args:True},GetSimulatorGlobal=lambda *args:1,SimulatorGlobal={'Current House':1},
  BusinessInfo={'new':lambda *args:{'getRank':lambda *args:rank}},
  SetScriptReturnValue=lambda v:result.__setitem__('return',v),
  SetTemp=lambda k,v:result.__setitem__(int(k),int(v)),math={'round':lambda x:int(x),'mod':lambda x,y:x%y})
 base['CreateBandatronCustomerTable']=lambda:execute(FUNCTIONS['CreateBandatronCustomerTable'],base)
 return base,result,props,motives,parameter

def main():
 rng=random.Random(210212);rows=[]
 for _ in range(600):
  before=[rng.randint(-100,100)for n in NAMES];now=[rng.randint(-100,100)for n in NAMES];rank=rng.choice([-5,-1,0,1,5,9,10])
  e,out,props,motives,params=env(before,now,rank=rank,price=10015);execute(FUNCTIONS['UpdateBandatronCustomer'],e)
  assert 'return'in out
  if out['return']and rank!=10:assert props['Cost']==10015 and all(props[k]==motives[k]for k in NAMES)
  if rank==10:assert all(props[k]==before[i]for i,k in enumerate(NAMES))
  rows.append(['R',rank,','.join(map(str,before)),','.join(map(str,now)),int(out['return'])])
 for price in [1,25,50,70,90,100,110,125,140,155,170,185,200,300,400,999999]:
  for value in [1,50,100,1000]:
   for current in [-100,-60,0,99]:
    e,out,props,motives,params=env([0]*9,[0]*9,price=price,value=value);motives['Shopping']=current;params[:]=[1,99,0]
    execute(FUNCTIONS['Shop2ShoppingMoitve'],e);rows.append(['S',current,price,value,motives['Shopping']])
 # Execute Create/GetSubscriptionPrice repeatedly with changed quote parameters.
 for price in [1,10,9999,10000,10015,999999]:
  e,out,props,motives,params=env([0]*9,[0]*9,price=price);props['Cost']=None
  execute(FUNCTIONS['CreateBandatronCustomerTable'],e);assert props['Cost']==price
  params[:]=[1,99,9999];execute(FUNCTIONS['CreateBandatronCustomerTable'],e);assert props['Cost']==price
  execute(FUNCTIONS['GetSubscriptionPrice'],e);assert out[0]*10000+out[1]==price,(price,out)
 path=B/'tests/ticket_oracle.tsv';path.write_text('\n'.join('\t'.join(map(str,r))for r in rows)+'\n')
 exe=B/'build/TicketOracleTests.exe'
 p=subprocess.run([r'C:\Windows\Microsoft.NET\Framework\v3.5\csc.exe','/nologo','/out:'+str(exe),str(B/'src/TicketAdmissionRules.cs'),str(B/'src/OriginalCustomerTuning.cs'),str(B/'tests/TicketOracleTests.cs')],capture_output=True,text=True)
 if not p.returncode:p=subprocess.run([str(exe),str(path)],capture_output=True,text=True)
 print(p.stdout,p.stderr)
 result=dict(exit_code=p.returncode,cases=len(rows),subscription_price_cases=6,source='Original installed EP9 Lua 5.0 bytecode; native properties supplied as fixture inputs',native_game_executed=False)
 (B/'build/ticket_oracle_tests.json').write_text(json.dumps(result,indent=2));sys.exit(p.returncode)
if __name__=='__main__':main()
