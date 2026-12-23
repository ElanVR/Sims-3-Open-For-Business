"""Fixtures execute the original EP9 window-shopping Lua bytecode."""
from pathlib import Path
import json,itertools
from customer_lua_oracle import execute,function
B=Path(__file__).resolve().parents[1]
def oracle(products):
 out=[];last=[None]
 data={1:dict(category=22),90:dict(room=10)}
 data.update({p['id']:p for p in products})
 def ids(self,query,*args):
  return {1:90}if query=='parts'else {i+1:p['id']for i,p in enumerate(products)if p['room']==args[1]}
 manager={'verifyObjectId':lambda self,n:n in data and data[n].get('valid',True),'getObjectIds':ids,
  'kQuery_ForPartsofMultiTileObject':'parts','kQuery_ByObjectDataField':'room',
  'getDistanceBetweenObjects':lambda self,a,b:data[a]['distance']}
 def insert(t,v):t[len(t)+1]=v
 def getn(t):last[0]=t;return len(t)
 def random(n):out.extend(last[0].values());return 1
 env={'GlobalObjManager':manager,'GetPrimitiveParameter':lambda n:1,
  'GetObjectData':lambda n,key:data[n][key],
  'ObjData':{'category':'category','room':'room','For Sale Flags':'flags'},
  'SetScriptReturnValue':lambda v:None,'SetTemp':lambda n,v:None,
  'ipairs':lambda t:(t,), 'table':{'insert':insert,'getn':getn},'math':{'random':random}}
 execute(function('Shopping - Find Obj For Window Shopping'),env)
 return out
def main():
 rows=[]
 # Every combination of room, exact sale flag, and inside/outside the radius.
 states=[(10,1,2.9),(10,1,3),(10,1,3.001),(10,2,1),(11,1,1),(10,0,1)]
 for state in itertools.product(states,repeat=3):
  products=[dict(id=n+100,room=s[0],flags=s[1],distance=s[2],valid=True)for n,s in enumerate(state)]
  expected=oracle(products);rows.append(';'.join([','.join(map(str,[p['id'],p['room'],p['flags'],p['distance']]))for p in products])+'\t'+','.join(map(str,expected)))
 (B/'tests/customer_windows.tsv').write_text('\n'.join(rows)+'\n')
 print('Original window-shopping fixtures:',len(rows))
if __name__=='__main__':main()
