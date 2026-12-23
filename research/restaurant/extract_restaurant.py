from pathlib import Path
import sys,json,struct,hashlib,re
BASE=Path(__file__).resolve().parents[2];sys.path.insert(0,str(BASE/'tools'))
from ts2_reader import *
from reconstruct_customer_rules import strings
OUT=BASE/'research/restaurant'
groups={0x7FDFFE55,0x7F57A034,0x7FE2EAAA,0x7F4178FD,0x7F827001,0x7F6D549B,0x7F1F9E13,0x7F38AAD5,0x7F4A60B2,0x7F3C9675,0x7F1B05F2,0x7F2B8FB4,0x7F2D4127,0x7FE3E694,0x7FD46CD0,0x7FC2FFB7,0x7F849456,0x7FBD8997,0x7F46B637}
for pack in ['EP3','EP9']:
 p=Package(Path('D:/SteamLibrary/steamapps/common/The Sims 2 Legacy Collection')/pack/'TSData/Res/Objects/objects.package');records=[];bn={};names={};strs={}
 for e in p.entries:
  if e[0]==BCON:bn[e[1],e[2]]=constants(p.read(e))
  if e[0]==BHAV:names[e[1],e[2]]=name(p.read(e))
  if e[0]==0x53545223 and (e[1] in groups or e[1] in [0x7FD46CD0,0x7FE59FD0]):strs[e[1],e[2]]=strings(p.read(e))
 for e in p.entries:
  if e[1] not in groups or e[0] not in [BHAV,BCON]:continue
  if e[1]==0x7FD46CD0 and e[2]not in [0x452,0x484,0x14D,0x157,0x13A,0x104,0x106,0x132,0x130]:continue
  d=p.read(e);r=disassemble(d) if e[0]==BHAV else constants(d)
  r.update(group=f'{e[1]:08X}',instance=f'{e[2]:04X}',type=f'{e[0]:08X}',sha256=hashlib.sha256(d).hexdigest());records.append(r)
 (OUT/(pack+'_restaurant.json')).write_text(json.dumps(records,indent=2),encoding='utf8')
 (OUT/(pack+'_strings.json')).write_text(json.dumps({f'{g:08X}:{i:04X}':s for(g,i),s in strs.items()},indent=2),encoding='utf8')
 ops={0:'>',1:'<',2:'==',3:'+=',4:'-=',5:':=',6:'*=',7:'/=',8:'flag?',9:'setFlag',10:'clearFlag',11:'++ <',12:'%=',13:'&=',14:'>=',15:'<=',16:'!=',17:'-- >',18:'|=',19:'^=',20:'abs'}
 scopes={0:'Attribute',1:'SO.Attribute',2:'SemiAttribute',3:'My',4:'SO',6:'Global',7:'Literal',8:'Temp',9:'Param',10:'StackID',14:'Motive',15:'SO.Motive',18:'Person',19:'SO.Person',21:'Definition',25:'Local',26:'Const',32:'Neighbor.Person',41:'ArrayIndex',43:'ArrayData',46:'Array[Temp]'}
 def operand(scope,value,group):
  if scope==7:return str(struct.unpack('<h',struct.pack('<H',value))[0])
  if scope==26:
   if value<0x2000:cg,ci=group,0x1000+(value>>7)
   elif value<0x4000:cg,ci=group,0x2000+((value-0x2000)>>7)
   elif value<0x6000:cg,ci=0x7FD46CD0,0x100+((value-0x4000)>>7)
   elif value>=0xC000:cg,ci=0x7FD46CD0,0x140+((value-0xC000)>>7)
   else:return f'ConstEncoded[{value:04X}]'
   ix=value&127;con=bn.get((cg,ci));v=con['values'][ix] if con and ix<len(con['values']) else '?';return f'Const({cg:08X}:{ci:04X}:{ix:02X}={v})'
  si={0:0x100,1:0x100,2:0x101,3:0x8D,4:0x8D,6:0x81,14:0x86,15:0x86,18:0xC8,19:0xC8,32:0xC8,21:0xCC}.get(scope)
  sg=group if scope in[0,1,2] else 0x7FE59FD0
  label=strs.get((sg,si),[]) if si else [];suffix=':'+label[value] if value<len(label) else '';return f'{scopes.get(scope,hex(scope))}[{value:04X}{suffix}]'
 lines=[]
 for r in records:
  lines.append('\n## '+r['group']+':'+r['instance']+' '+r['name'])
  if 'values' in r:lines.append('BCON '+repr(r['values']));continue
  group=int(r['group'],16)
  for n in r['nodes']:
   op=n['opcode'];d=bytes.fromhex(n['operands']);extra=''
   if op==2:lhs,rhs=struct.unpack_from('<HH',d);extra=operand(d[6],lhs,group)+' '+ops.get(d[5],hex(d[5]))+' '+operand(d[7],rhs,group)
   elif op==0x7E:sid,index=struct.unpack_from('<HH',d);sg=0x7FD46CD0 if d[4]==0xF9 else group;s=strs.get((sg,sid),[]);extra=s[index-1] if 0<index<=len(s) else f'Lua STR {sg:X}:{sid:X}:{index}'
   else:extra=PRIMITIVES.get(op,names.get((group if op>=0x1000 else 0x7FD46CD0,op),names.get((0x7FDFFE55,op),'unresolved')))
   lines.append(f"{n['index']:03d} {op:04X} {extra} T:{n['true']} F:{n['false']} raw:{n['operands']}")
 (OUT/(pack+'_restaurant_decoded.txt')).write_text('\n'.join(lines),encoding='utf8')
 print(pack,len(records),'records')
