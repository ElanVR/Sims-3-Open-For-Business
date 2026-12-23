"""Execute extracted Lua 5.0 bytecode for differential tests; no reconstructed formula.
Native object/motive access is substituted with explicit fixture inputs only.
"""
from pathlib import Path
import json,math,random,functools
B=Path(__file__).resolve().parents[1]
def tables(value):
 if isinstance(value,list):return {n+1:tables(v)for n,v in enumerate(value)}
 if isinstance(value,dict):return {k:tables(v)for k,v in value.items()}
 return value
def truth(x):return x is not None and x is not False
def get(t,k):return t.get(k) if isinstance(t,dict)else getattr(t,k)
def nextpair(t,k):
 keys=list(t)
 if k is not None and k not in t:
  following=[key for key in keys if isinstance(key,(float,int))and key>k]
  return (following[0],t[following[0]])if following else(None,None)
 n=0 if k is None else keys.index(k)+1
 return (keys[n],t[keys[n]])if n<len(keys)else(None,None)
def execute(f,env):
 r={};k=f['constants'];pc=0;steps=0;top=0
 def rk(v):return k[v-250]if v>=250 else r.get(v)
 while pc<len(f['instructions']):
  steps+=1
  if steps>50000:raise RuntimeError('Lua loop limit')
  n=f['instructions'][pc];pc+=1;a,b,c,op=n['A'],n['B'],n['C'],n['op'];bx=n['Bx']
  if op=='MOVE':r[a]=r.get(b)
  elif op=='LOADK':r[a]=k[bx]
  elif op=='LOADBOOL':r[a]=bool(b);pc+=bool(c)
  elif op=='LOADNIL':
   for i in range(a,b+1):r[i]=None
  elif op=='GETGLOBAL':r[a]=env[k[bx]]
  elif op=='SETGLOBAL':env[k[bx]]=r.get(a)
  elif op=='GETTABLE':r[a]=get(r[b],rk(c))
  elif op=='SETTABLE':r[a][rk(b)]=rk(c)
  elif op=='SELF':r[a+1]=r[b];r[a]=get(r[b],rk(c))
  elif op=='NEWTABLE':r[a]={}
  elif op in ('ADD','SUB','MUL','DIV','POW'):
   x,y=rk(b),rk(c);r[a]={'ADD':lambda:x+y,'SUB':lambda:x-y,'MUL':lambda:x*y,'DIV':lambda:x/y,'POW':lambda:x**y}[op]()
  elif op=='UNM':r[a]=-r[b]
  elif op=='NOT':r[a]=not truth(r[b])
  elif op=='JMP':pc=n['jump']
  elif op in ('EQ','LT','LE'):
   x,y=rk(b),rk(c);v=x==y if op=='EQ'else x<y if op=='LT'else x<=y
   if v!=bool(a):pc+=1
  elif op=='TEST':
   if truth(r.get(b))==bool(c):r[a]=r.get(b)
   else:pc+=1
  elif op=='CALL':
   result=r[a](*[r.get(i)for i in range(a+1,a+b if b else top)]);values=result if isinstance(result,tuple)else(result,)
   count=c-1 if c else len(values)
   for i in range(count):r[a+i]=values[i]if i<len(values)else None
   if c==0:top=a+count
  elif op=='TFORPREP':
   if isinstance(r[a],dict):r[a],r[a+1],r[a+2]=nextpair,r[a],None
   pc=n['jump']
  elif op=='TFORLOOP':
   values=r[a](r[a+1],r.get(a+2));r[a+2],r[a+3]=values
   if values[0]is None:pc+=1
  elif op=='RETURN':return [r.get(i)for i in range(a,a+b-1)]
  elif op=='FORPREP':r[a]-=r[a+2];pc=n['jump']
  elif op=='FORLOOP':
   r[a]+=r[a+2]
   if (r[a]<=r[a+1]if r[a+2]>0 else r[a]>=r[a+1]):pc=n['jump']
  else:raise NotImplementedError(op)
 return []

@functools.lru_cache(None)
def function(label):
 source=json.loads((B/'research/ts2/EP9_Lua_disassembly.json').read_text(encoding='utf8'))
 functions={x['name']:x['function']for x in source}
 return functions[label]if label in functions else json.loads((B/'research/customer_audit'/('lua_'+label+'.json')).read_text())
def oracle(label,price=100,value=100,shopping=-60,hunger=0,loyalty=0,crap=0,dining=False,award=False,current=-1,minutes=0,force=0,magnitude=5,positive=True,points=15,profit=0):
 f=function(label)
 env=tables(json.loads((B/'research/customer_audit/original_customer_tuning.json').read_text()))
 props={'For-Sale Price':price,'Object Value':value,'Force Good Deal':force,'Original Price':None}
 props['GetProperty']=lambda self,name:self.get(name)
 props['SetProperty']=lambda self,name,v:self.__setitem__(name,v)
 temps={0:1001,1:1002,2:current,3:0,4:minutes*30,5:loyalty,6:int(dining)}
 out={}
 def rand(*args):return magnitude if args else .75 if positive else .25
 env.update(GetTemp=lambda n:temps.get(n,0),SetTemp=lambda n,v:out.__setitem__(int(n),v),
  GetPersonMotive=lambda sim,m:shopping if m==0 else hunger,MotiveIndex={'Shopping':0,'Hunger':7},
  GenericDataTable={'new':lambda *args:props,'SalesTable':{x:x for x in props},'CustomerInfo':{'Best Award Boost':'award'}},
  gObjectDataTableID={'Sales Info':1,'Customer Info':2},GetObjectData=lambda *args:crap,ObjData={'Crapness Score':0},
  GlobalObjManager={'getObjectGUIDFromObjectId':lambda *args:123,'getObjectIdFromGUID':lambda *args:0,'verifyObjectId':lambda *args:True},
  GetRunningObjectId=lambda:42,nDataTable={'GetObjectTableValue':lambda obj,table,prop:price if table==1 else award},GetObjectAttribute=lambda *args:0,
  pairs=lambda t:(nextpair,t,None,None),math={'random':rand,'floor':math.floor,'ceil':math.ceil,'abs':abs},table={'getn':len},
  GetPrimitiveParameter=lambda n:1001 if n==0 else points,SetScriptReturnValue=lambda v:out.__setitem__('return',v),
  GetConstantsTableByGuid=lambda *args:tables([-50,-20,5,15,25,50,100]))
 if label=='GetLoyaltyGainFromProfit':env['GetPrimitiveParameter']=lambda n:profit
 execute(f,env)
 return props['For-Sale Price']if label=='ShoppingBargain'else out[0]

def main():
 rng=random.Random(1486);rows=[]
 for initial in [True,False]:
  for _ in range(600):
   args=dict(price=rng.choice([1,49,50,199,200,499,500,999,1000,1500,1999,2000,5000,10000,99999]),value=rng.choice([1,50,100,500,1000]),shopping=rng.randint(-99,100),hunger=rng.randint(-99,100),loyalty=rng.randint(-1000,1000),crap=rng.choice([-1,0,9,10,49,50]),dining=bool(rng.getrandbits(1)),award=bool(rng.getrandbits(1)),current=-1 if initial else rng.choice([-50,0,1,35,80,99]),minutes=rng.randint(0,90),force=rng.randint(0,4),magnitude=rng.randint(1,10),positive=bool(rng.getrandbits(1)))
   result=oracle('CustomerInterestLevel',**args)
   rows.append(['I'if initial else'A',args['price'],args['value'],args['shopping'],args['hunger'],args['loyalty'],args['crap'],int(args['dining']),int(args['award']),args['current'],args['minutes'],args['force'],args['magnitude'],int(args['positive']),result])
 for profit in [-101,-100,-99,-51,-50,-49,-31,-30,-29,-11,-10,-9,0,9,10,24,25,39,40,54,55,69,70,84,85,99,100,199,200,299,300,999]:
  rows.append(['L',profit,oracle('GetLoyaltyGainFromProfit',profit=profit)])
 for price in [1,49,50,199,200,499,500,999,1000,1499,1500,2000,5000,10000,20000,99999]:
  for points in [-80,-40,-10,0,15,35,100]:rows.append(['S',price,points,oracle('SocialModifier',price=price,points=points)])
 for value in [50,100,1000]:
   for price in [25,50,75,80,90,100,105,115,125,150,175,200,1000,1500]:rows.append(['D',price,value,oracle('ShoppingBargain',price=price,value=value,points=0)])
 for price in [1,49,50,199,200,499,500,999,1000,1999,2000,10000]:
  for value in [1,50,100,1000]:
   for points in [0,10,50,100]:rows.append(['G',price,value,points,oracle('ShoppingAdModify',price=price,value=value,points=points)])
 path=B/'tests/customer_oracle.tsv';path.write_text('\n'.join('\t'.join(map(str,row))for row in rows)+'\n')
 (B/'research/customer_audit/oracle_manifest.json').write_text(json.dumps(dict(cases=len(rows),source='Local EP9 original Lua 5.0 instructions executed in a build-only VM. Engine-facing properties are explicit inputs; no C# formulas used.'),indent=2))
 print('Original Lua fixture cases:',len(rows))
if __name__=='__main__':main()
