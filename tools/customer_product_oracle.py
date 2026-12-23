"""Differential fixtures from original EP9 Shopping - Find Something Better Lua."""
from pathlib import Path
import json
from customer_lua_oracle import execute,function,tables
B=Path(__file__).resolve().parents[1]
def fixture(history,categories):
 out={};picked=[];used=tables(history);cats=tables(categories)
 customer={'returnUsedObjectGUIDs':lambda self:used}
 business={'isCustomer':lambda self,sim:True,'getCustomerDataById':lambda self,sim:customer}
 def insert(t,v):t[len(t)+1]=v
 def remove(t,index):
  for n in range(int(index),len(t)):t[n]=t[n+1]
  t.pop(len(t),None)
 def choose(n):picked.extend(out.get('candidates',[]));return 1
 def rand(n):
  # Selection happens once after the exact original candidate construction.
  return 1
 env={'nShopping':{'nBuyBetterObjects':{'numCategories':len(categories),'betterObjects':cats}},
      'GetPrimitiveParameter':lambda n:1,'BusinessInfo':{'new':lambda n:business},
      'nEmployeeManagement':{'isInArray':lambda v,t:next((i for i,x in t.items()if x==v),None)},
      'table':{'insert':insert,'remove':remove,'getn':len},'math':{'random':rand},
      'BitwiseAnd':lambda x,y:int(x)&int(y),'BitShiftRight':lambda x,y:int(x)>>int(y),
      'SetTemp':lambda n,v:out.__setitem__(n,v),'SetScriptReturnValue':lambda v:out.__setitem__('return',v)}
 # Record the candidate array at the final table.getn call. Other table lengths
 # are read while constructing categories; capture only the following random.
 last=[None]
 def getn(t):last[0]=t;return len(t)
 def random(n):picked.extend(last[0].values());return 1
 env['table']['getn']=getn;env['math']['random']=random
 execute(function('Shopping - Find Something Better'),env)
 return sorted(set(picked))
def main():
 categories=[[1,2,3,4],[11,12,13],[21,22,23]];keys=[x for c in categories for x in c];rows=[]
 for mask in range(1<<len(keys)):
  history=[key for n,key in enumerate(keys)if mask&(1<<n)];result=fixture(history,categories)
  rows.append(';'.join([','.join(map(str,history)),'|'.join(','.join(map(str,c))for c in categories),','.join(map(str,result))]))
 (B/'tests/customer_products.tsv').write_text('\n'.join(rows)+'\n');print('Original product-selection fixtures:',len(rows))
if __name__=='__main__':main()
