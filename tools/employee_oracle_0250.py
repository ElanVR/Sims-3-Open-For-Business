"""Execute original EP3 operands and Lua, substituting only native boundaries."""
from pathlib import Path
import json,struct,sys
from customer_lua_oracle import execute
O=Path('D:/TS3_Modding_Build/OFB/employees_0_25_0');R=json.loads((O/'original/EP3_logic.json').read_text(encoding='utf8'))['resources']
TREE=next(r for r in R if r['group']=='7FD46CD0'and r['instance']=='04E6')
CONS={int(r['instance'],16):r['values']for r in R if r['group']=='7FD46CD0'and'values'in r}
def run(start,values,wage=3,badge=0,pressure=0,owner=True,stop=None):
 v=dict(values);pc=start
 def get(scope,n):
  if scope==7:return n
  if scope in [0x1a,0x2f]:
   word=n&65535;table=(((word>>5)&0x400)|((word>>3)&0x3ff))if scope==0x2f else(((word>>9)&0x40)|((word>>7)&0x3f));table+={0:0x1000,1:0x2000,2:0x100,3:0}[(word>>13)&3];index=v.get((8,word&7),0)if scope==0x2f else word&127;return CONS[table][int(index)]
  return v.get((scope,n),0)
 for step in range(200):
  if pc==stop:return v
  if pc==86:return True
  n=TREE['nodes'][pc];op=n['opcode'];yes=True
  if op==2:
   b=bytes.fromhex(n['operands']);l,r=struct.unpack_from('<hh',b);operator,ls,rs=b[5:8];x,y=get(ls,l),get(rs,r)
   if operator==5:z=y
   elif operator==3:z=x+y
   elif operator==4:z=x-y
   elif operator==6:z=x*y
   elif operator==7:z=int(x/y)
   elif operator==0:yes=x>y
   elif operator==2:yes=x==y
   elif operator==15:yes=x<=y
   else:raise ValueError((pc,operator))
   if operator in [3,4,5,6,7]:v[ls,l]=z
  elif op==0x7e:v[8,0]=wage # Business - Get Wage Level
  elif op==0x4cc:v[8,0]=badge
  elif op==0x1f:yes=True # one business controller
  elif op==0x1a:v[8,0]=pressure # relationship countdown
  elif op==0x517:yes=owner
  elif op==0x4b4:yes=False # human, no TS3 Comfort equivalent
  else:raise ValueError((pc,op))
  branch=n['true'if yes else'false']
  if branch in ['TRUE','FALSE']:return branch=='TRUE'
  if branch=='ERROR':raise ValueError((pc,branch))
  pc=int(branch)
 raise ValueError('VM bound')
def main():
 rows=[];healthy={(15,n):100 for n in [3,5,6,7,8,9,14,15]}
 for wage in range(7):
  for badge in range(4):
   for owner in [False,True]:
    for pressure in [0,1,179,180,181,359,360,539,540]:
     v=run(16,healthy,wage,badge,pressure,owner,stop=46);rows.append(('M',wage,badge,int(owner),pressure,v[25,0]))
 # Native motive reads only; decisions execute the actual exit branches.
 motive_ids=[7,5,9,15,14,8,3]
 for modifier in range(-100,66,5):
  for index,id in enumerate(motive_ids):
   for value in [-100,-99,-98,-97,-96,-95,-94,-90,-85,-80,-79,-75,-74,-70,-69,-65,-60,-59,-55,-50,-40,-20,0,5,10,20,40,60,80,100]:
    motives=[100]*7;motives[index]=value;v=dict(healthy);v.update({(15,id):value,(25,0):modifier,(9,0):2,(3,11):1})
    # Hard emergency comparisons are before the modifier is computed.
    critical=run(92,v,stop=33)
    result=True if critical is True else run(120,v)
    rows.append(('N',modifier,*motives,int(result)))
 f=json.loads((O/'original/EP3_EmployeeQuit.json').read_text(encoding='utf8'));con=next(r['values']for r in R if r['group']=='7FC67B8C'and r['instance']=='1000'and'values'in r)
 for mood in [-100,-50,0,50,100]:
  for short in [-100,-50,0,50,100]:
   for long in [-100,-50,0,50,100]:
    for wage in range(7):
     for unpaid in [False,True]:
      t={0:mood,1:short,2:long,3:wage,4:1 if unpaid else 0};output={}
      execute(f,dict(GetTemp=lambda n:t[n],SetTemp=lambda n,v:output.__setitem__(n,v),GetConstant=lambda table,n:con[int(n)],printif=lambda *args:None,kCurrentUser='fixture'))
      rows.append(('Q',mood,short,long,wage,int(unpaid),output[0]))
 (O/'oracle.tsv').write_text('\n'.join('\t'.join(map(str,row))for row in rows)+'\n',encoding='utf8');print('Original employee BHAV/Lua cases:',len(rows))
if __name__=='__main__':main()
