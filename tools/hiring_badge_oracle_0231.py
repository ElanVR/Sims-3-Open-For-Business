"""Execute owned EP3 1004/1003 bytecode with explicit RNG/inventory boundaries."""
from pathlib import Path
import hashlib,json,random,struct,sys
B=Path(__file__).resolve().parents[1];sys.path.insert(0,str(B/'tools'))
from ts2_reader import Package,BHAV,BCON,constants,disassemble
O=Path('D:/TS3_Modding_Build/OFB/hiring_0_23_1')
GROUP=0x7f544eea
TOKENS={0xd05fdb91:5,0x905fdbb5:4,0x505fdbc6:6,0xb05fdc1b:0,0x505fdc28:1,0x105fdc52:2,0x705fdc8f:3}
def main():
 p=Package('D:/SteamLibrary/steamapps/common/The Sims 2 Legacy Collection/EP3/TSData/Res/Objects/objects.package')
 con={};trees={};evidence=[]
 for e in p.entries:
  if e[0]==BCON and (e[1]==GROUP or e[1]==0x7fd46cd0 and e[2]in[0x153,0x154]):con[e[1],e[2]]=constants(p.read(e))['values']
  if e[0]==BHAV and e[1]==GROUP and e[2]in[0x1003,0x1004]:trees[e[2]]=disassemble(p.read(e));evidence.append(dict(tgi=e[:3],sha256=hashlib.sha256(p.read(e)).hexdigest(),tree=trees[e[2]]))
 def run(tape):
  cursor=[0];draws=[];points=[0]*7;temp={}
  def execute(id,args):
   local={};pc=0;tree=trees[id]
   def get(scope,index):
    if scope==7:return index
    if scope==8:return temp.get(index,0)
    if scope==9:return args[index]if index<len(args)else 0
    if scope==25:return local.get(index,0)
    if scope==10:return 0 # neighbor ID, opaque native inventory boundary
    if scope==26:
     value=index&0xffff;group,table=(GROUP,0x1000+(value>>7))if value<0x2000 else(0x7fd46cd0,0x140+((value-0xc000)>>7));return con[group,table][value&127]
    raise ValueError((scope,index))
   def put(scope,index,value):
    if scope==8:temp[index]=value
    elif scope==25:local[index]=value
    elif scope!=10:raise ValueError((scope,index))
   for _ in range(250):
    n=tree['nodes'][pc];b=bytes.fromhex(n['operands']);op=n['opcode'];yes=True
    if op==2:
     l,r=struct.unpack_from('<hh',b);operation,ls,rs=b[5:8];x,y=get(ls,l),get(rs,r)
     if operation==5:put(ls,l,y)
     elif operation==3:put(ls,l,x+y)
     elif operation==4:put(ls,l,x-y)
     elif operation==0:yes=x>y
     elif operation==1:yes=x<y
     elif operation==2:yes=x==y
     elif operation==14:yes=x>=y
     else:raise ValueError(operation)
    elif op==8:
     target,scope,bound=struct.unpack_from('<HHH',b);upper=get(b[6],bound);raw=tape[cursor[0]];cursor[0]+=1;draws.append(upper);put(scope,target,raw%upper)
    elif op==0x1003:execute(op,[temp[0],0])
    elif op==0x33:
     assert b[0]==11 and id==0x1003;guid=struct.unpack_from('<I',b,5)[0];points[TOKENS[guid]]=get(25,1)
    else:raise ValueError(op)
    branch=n['true'if yes else'false']
    if branch in['TRUE','FALSE']:return
    assert branch!='ERROR';pc=int(branch)
   raise ValueError('Loop bound')
  execute(0x1004,[]);return points,draws
 rows=[];rng=random.Random(0x231)
 tapes=[[budget]+[value]*12 for budget in range(6)for value in range(21)]+[[rng.randrange(10000)for _ in range(13)]for _ in range(2000)]
 for tape in tapes:
  points,draws=run(tape);rows.append(','.join(map(str,tape))+'\t'+','.join(map(str,points))+'\t'+','.join(map(str,draws)))
 (O/'badge_oracle.tsv').write_text('\n'.join(rows)+'\n',encoding='utf8')
 (O/'badge_oracle_evidence.json').write_text(json.dumps(dict(source=str(p.path),trees=evidence,constants=[dict(group=g,table=t,values=v)for(g,t),v in con.items()],cases=len(rows),random_boundary='integer in [0, limit)',inventory_boundary='original token property set',native_game_executed=False),indent=2),encoding='utf8')
 print(len(rows),'original random badge controller cases generated')
if __name__=='__main__':main()
