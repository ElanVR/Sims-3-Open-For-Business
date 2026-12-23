"""Decode the owned final TS2 ticket object/controller without modifying them."""
from pathlib import Path
import json,struct,sys
from ts2_reader import Package,BHAV,BCON,name,constants,PRIMITIVES
from reconstruct_customer_rules import strings
from lua50_reader import Reader
B=Path(__file__).resolve().parents[1];R=B/'research/ticket_0_21_2'
OPS={0:'>',1:'<',2:'==',3:'+=',4:'-=',5:':=',6:'*=',7:'/=',8:'flag?',9:'setFlag',10:'clearFlag',11:'++ <',12:'%=',13:'&=',14:'>=',15:'<=',16:'!=',17:'-- >',18:'|=',19:'^=',20:'abs'}
SC={0:'Attribute',1:'SO.Attribute',2:'SemiAttribute',3:'My',4:'SO',6:'Global',7:'Literal',8:'Temp',9:'Param',10:'StackID',14:'Motive',15:'SO.Motive',18:'Person',19:'SO.Person',21:'Definition',25:'Local',26:'Const',32:'Neighbor.Person',41:'ArrayIndex',43:'ArrayData',46:'Array[Temp]'}
def main():
 R.mkdir(exist_ok=True);p=Package('D:/SteamLibrary/steamapps/common/The Sims 2 Legacy Collection/EP9/TSData/Res/Objects/objects.package');names={};cons={};ss={};globs={};records=json.loads((B/'research/commercial_objects/behaviors.json').read_text(encoding='utf8'));groups={r['tgi'][1]for r in records}
 for e in p.entries:
  if e[0]==BHAV:names[e[1],e[2]]=name(p.read(e))
  elif e[0]==BCON:cons[e[1],e[2]]=constants(p.read(e))
  elif e[0]==0x53545223 and(e[1]in groups or e[1]==0x7fe59fd0):ss[e[1],e[2]]=strings(p.read(e))
  elif e[0]==0x474c4f42 and e[1]in groups:globs[hex(e[1])]=p.read(e).hex()
 def operand(scope,value,group):
  if scope==7:return str(struct.unpack('<h',struct.pack('<H',value))[0])
  if scope==26:
   if value<0x2000:cg,ci=group,0x1000+(value>>7)
   elif value<0x4000:cg,ci=group,0x2000+((value-0x2000)>>7)
   elif value<0x6000:cg,ci=0x7fd46cd0,0x100+((value-0x4000)>>7)
   elif value>=0xc000:cg,ci=0x7fd46cd0,0x140+((value-0xc000)>>7)
   else:return 'ConstEncoded[%04X]'%value
   ix=value&127;c=cons.get((cg,ci));v=c['values'][ix]if c and ix<len(c['values'])else'?';return 'Const(%s:%04X:%d=%s)'%(c.get('name','?')if c else'?',ci,ix,v)
  ix={3:0x8d,4:0x8d,6:0x81,14:0x86,15:0x86,18:0xc8,19:0xc8,32:0xc8,21:0xcc}.get(scope);labels=ss.get((0x7fe59fd0,ix),[])if ix else[];label=labels[value]if value<len(labels)else'';return '%s[%04X%s]'%(SC.get(scope,str(scope)),value,':'+label if label else'')
 lines=[]
 for r in records[:60]:
  group=r['tgi'][1];lines.append('\n### %08X:%04X %s'%(group,r['tgi'][2],r['name']))
  if r['tgi'][0]==BCON:lines.append(str(r.get('values')));continue
  for n in r['nodes']:
   op=n['opcode'];raw=bytes.fromhex(n['operands']);text=PRIMITIVES.get(op,names.get((group,op),'Gosub[%04X]'%op))
   if op==2:
    a,b=struct.unpack_from('<HH',raw);text='%s %s %s'%(operand(raw[6],a,group),OPS.get(raw[5],str(raw[5])),operand(raw[7],b,group))
   elif op==0x7e:
    table,index=struct.unpack_from('<HH',raw);text+=' '+str(ss.get((group,table),[])[max(0,index-1):index])
   lines.append('%2d %-92s T:%s F:%s raw:%s'%(n['index'],text,n['true'],n['false'],n['operands']))
 (R/'flow.txt').write_text('\n'.join(lines),encoding='utf8');(R/'tables.json').write_text(json.dumps(dict(globs=globs,strings={f'{g:08X}:{i:04X}':v for(g,i),v in ss.items()},constants={f'{g:08X}:{i:04X}':v for(g,i),v in cons.items()if g in groups or g==0x7fd46cd0}),indent=2,ensure_ascii=False),encoding='utf8')
 scripts={}
 for pack in ['Base','EP3','EP9']:
  file=Path('D:/SteamLibrary/steamapps/common/The Sims 2 Legacy Collection')/pack/'TSData/Res/ObjectScripts/ObjectScripts.package'
  if not file.exists():continue
  source=Package(file)
  for e in source.entries:
   if e[0]not in [0x9012468a,0x9012468b]:continue
   raw=source.read(e);length=struct.unpack_from('<I',raw,4)[0];label=raw[8:8+length].decode('utf8')
   if label in ['LotValue','GetSubscriptionPrice','CreateBandatronCustomerTable','UpdateBandatronCustomer','VerifyBandatronCustomer','Shop2ShoppingMoitve']:scripts[label]=dict(name=label,package=str(file),function=Reader(raw[8+length:]).read())
 lua=list(scripts.values());(R/'original_lua.json').write_text(json.dumps(lua,indent=2),encoding='utf8');out=[]
 for r in lua:
  f=r['function'];out.append('\n### '+r['name']);k=f['constants']
  def rk(n):return repr(k[n-250])if n>=250 else'R'+str(n)
  for n in f['instructions']:
   a,b,c=n['A'],n['B'],n['C'];text=n['op']+' '+str(a)+','+str(b)+','+str(c)
   if n['op']in ['GETTABLE','SETTABLE','ADD','SUB','MUL','DIV','EQ','LT','LE']:text+=' ; '+rk(b)+' , '+rk(c)
   if 'constant'in n:text+=' ; '+repr(n['constant'])
   if n['op']in ['JMP','TFORPREP','FORLOOP']:text+=' ; ->'+str(n['pc']+1+n['sBx'])
   out.append('%3d %s'%(n['pc'],text))
 (R/'lua.txt').write_text('\n'.join(out),encoding='utf8');print('Original machine/controller tables and two Lua routines decoded')
if __name__=='__main__':main()
