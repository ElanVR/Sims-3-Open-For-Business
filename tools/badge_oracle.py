"""Differential fixtures from original EP3 Lua and SimAntics expressions.

The build-only VM reads original instruction operands. Inventory, age and engine
constants are explicit fixtures; it is not a substitute for the TS2/TS3 runtime.
"""
from pathlib import Path
import json,struct,sys
from customer_lua_oracle import execute
B=Path(__file__).resolve().parents[1]
R=json.loads((B/'research/badges/original_rules.json').read_text(encoding='utf8'))
def bhav(group,id):return next(x for x in R if x['tgi']==[0x42484156,group,id])
def resolve(group,word,temp=False):
 word&=0xffff
 index=word&(7 if temp else 127)
 table=(((word>>5)&0x400)|((word>>3)&0x3ff)) if temp else (((word>>9)&0x40)|((word>>7)&0x3f))
 scope=(word>>13)&3;table+={0:0x1000,1:0x2000,2:0x100,3:0}[scope]
 if scope==2:group=0x7fd46cd0
 values=next(x['values']for x in R if x['tgi']==[0x42434f4e,group,table])
 return values,index
def vm(tree,values,constants=None,stop=None,start=0,native_level=0):
 values=dict(values);constant=constants;pc=start;group=tree['tgi'][1]
 def get(scope,index):
  if scope==7:return index
  if scope==0x1a:
   if constant is not None:return constant[index&0xffff]
   table,n=resolve(group,index);return table[n]
  if scope==0x2f:
   table,n=resolve(group,index,True);return table[values[(8,n)]]
  return values.get((scope,index),0)
 for _ in range(150):
  if stop is not None and pc==stop:return values
  node=tree['nodes'][pc];op=node['opcode']
  if op==2:
   b=bytes.fromhex(node['operands']);l,r=struct.unpack_from('<hh',b);operator,ls,rs=b[5:8];x,y=get(ls,l),get(rs,r);yes=True
   if operator==5:v=y
   elif operator==3:v=x+y
   elif operator==4:v=x-y
   elif operator==6:v=x*y
   elif operator==7:v=int(x/y)
   elif operator==12:v=x-int(x/y)*y
   elif operator==0:yes=x>y;v=x
   elif operator==1:yes=x<y;v=x
   elif operator==2:yes=x==y;v=x
   elif operator==14:yes=x>=y;v=x
   elif operator==15:yes=x<=y;v=x
   else:raise NotImplementedError(operator)
   if operator in (3,4,5,6,7,12):values[ls,l]=v
  elif op==15:yes=True # original debug breakpoint branch
  elif op==0x4cc:values[8,0]=native_level;yes=True # explicit inventory level boundary
  else:raise NotImplementedError(op)
  branch=node['true' if yes else 'false']
  if branch in ('TRUE','FALSE'):return values
  if branch=='ERROR':raise ValueError(branch)
  pc=int(branch)
 raise ValueError('BHAV loop bound')
def main():
 rows=[];lua=json.loads((B/'research/ts2/EP3_Lua_disassembly.json').read_text())
 f=next(x['function']for x in lua if x['name']=='Badges - Calc Skill Mod')
 for skill in range(11):
  output={};execute(f,dict(GetPrimitiveParameter=lambda n:skill if n==0 else 100,SetTemp=lambda n,v:output.__setitem__(n,v)))
  for rate in (32,50,75,100,200,640,1000,10000):
   speed=vm(bhav(0x7fd46cd0,0x4ce),{(9,0):rate,(9,1):int(output[0])})[8,0]
   for level in range(4):
    interval=vm(bhav(0x7f8c9c15,0x1004),{(9,0):level,(0,1):int(10000/speed)})[8,0]
    rows.append(('P',level,rate,skill,speed,interval))
 # Read the actual choice expressions in the original award functions.
 for level in range(4):
  tree=bhav(0x7fde81dc,0x202b)
  # Entry 19 follows the native inventory read: use its fixture badge level.
  v=vm(tree,{},stop=2,start=19,native_level=level)
  rows.append(('C',level,v[0x19,2]))
 for level in range(4):
  tree=bhav(0x7fd46cd0,0x515)
  v=vm(tree,{},stop=1,native_level=level)
  rows.append(('R',level,v.get((0x19,2),0)))
 groups=[0x7f862133,0x7fafbcc0,0x7ff1df47,0x7fc25194,0x7f582072,0x7f9d77cb,0x7f53eac7]
 for technique,group in enumerate(groups):
  base=next(x for x in R if x['tgi'][1]==group and 'Base Points' in x['name'])
  bonus=next(x for x in R if x['tgi'][1]==group and 'Skill Bonus' in x['name'])
  for level in range(4):
   for accepted in (False,True):
    amount=vm(base,{(9,0):int(accepted)},native_level=level).get((8,0),0)
    for skill in range(11):
     boost=vm(bonus,{(0x12,0xb):skill*100})[8,0]
     addition=vm(bhav(0x7fd90edb,0x2098),{(9,0):amount,(9,2):boost},start=4,stop=3)[0x19,2]
     rows.append(('S',level,technique,int(accepted),skill,0 if level==3 else addition))
 path=B/'tests/badge_oracle.tsv';path.write_text('\n'.join('\t'.join(map(str,row))for row in rows)+'\n')
 print('Original badge Lua/BHAV differential cases:',len(rows))
if __name__=='__main__':main()
