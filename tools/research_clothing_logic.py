"""Selective read-only TS2 clothing-rack and dressing-booth gameplay evidence."""
from pathlib import Path
import json,struct,re,hashlib
from ts2_reader import Package,BHAV,BCON,disassemble,constants,name,PRIMITIVES
from reconstruct_customer_rules import strings
B=Path(__file__).resolve().parents[1]; O=B/'research/clothing';O.mkdir(exist_ok=True)
GAME=Path('D:/SteamLibrary/steamapps/common/The Sims 2 Legacy Collection')
GROUPS={0x7FE10572:'shopping_semiglobal',0x7F48AF7A:'booth_semiglobal',0x7F8157FB:'rack_expensive',0x7FAB1298:'rack_expensive_dresses',0x7F78DB89:'rack_value',0x7F66753A:'rack_value_dresses',0x7FA739E2:'booth_colonial',0x7FA267EF:'booth_designer',0x7FD70E5F:'clothing_token',0x7F45A2F4:'clothing_npc_token',0x7F865E77:'clothes_accessory'}
OPS={0:'>',1:'<',2:'==',3:'+=',4:'-=',5:':=',6:'*=',7:'/=',8:'flag?',9:'setFlag',10:'clearFlag',11:'++ <',12:'%=',13:'&=',14:'>=',15:'<=',16:'!=',17:'-- >',18:'|=',19:'^=',20:'abs'}
SCOPES={0:'Attribute',1:'SO.Attribute',2:'SemiAttribute',3:'My',4:'SO',5:'SO.SemiAttribute',6:'Global',7:'Literal',8:'Temp',9:'Param',10:'StackID',14:'Motive',15:'SO.Motive',18:'Person',19:'SO.Person',21:'Definition',25:'Local',26:'Const',32:'Neighbor.Person',41:'ArrayIndex',43:'ArrayData',46:'Array[Temp]'}
for pack in ['EP3','EP9']:
 p=Package(GAME/pack/'TSData/Res/Objects/objects.package'); rows=[];names={};bcons={};strs={};objds=[];other=[]
 for e in p.entries:
  if e[0]==BHAV:names[e[1],e[2]]=name(p.read(e))
  elif e[0]==BCON:bcons[e[1],e[2]]=constants(p.read(e))
  elif e[0] in [0x53545223,0x54544173] and e[1] in list(GROUPS)+[0x7FD46CD0,0x7FE59FD0]:strs[e[1],e[2]]=strings(p.read(e))
 def operand(scope,value,grp):
  if scope==7:return str(struct.unpack('<h',struct.pack('<H',value))[0])
  if scope==26:
   if value<0x2000:cg,ci=grp,0x1000+(value>>7)
   elif value<0x4000:cg,ci=0x7FE10572 if grp in [0x7F8157FB,0x7FAB1298,0x7F78DB89,0x7F66753A] else 0x7F48AF7A if grp in [0x7FA739E2,0x7FA267EF] else grp,0x2000+((value-0x2000)>>7)
   elif value<0x6000:cg,ci=0x7FD46CD0,0x100+((value-0x4000)>>7)
   elif value>=0xC000:cg,ci=0x7FD46CD0,0x140+((value-0xC000)>>7)
   else:return f'ConstEncoded[{value:04X}]'
   ix=value&127;con=bcons.get((cg,ci));v=con['values'][ix] if con and ix<len(con['values']) else '?';return f'Const({cg:08X}:{ci:04X}:{ix:02X}={v})'
  si={3:0x8D,4:0x8D,6:0x81,14:0x86,15:0x86,18:0xC8,19:0xC8,32:0xC8,21:0xCC}.get(scope);ss=strs.get((0x7FE59FD0,si),[])if si else [];suffix=':'+ss[value]if value<len(ss)else ''
  return f'{SCOPES.get(scope,hex(scope))}[{value:04X}{suffix}]'
 for e in p.entries:
  if e[1]not in GROUPS:continue
  d=p.read(e); common=dict(tgi=f'{e[0]:08X}:{e[1]:08X}:{e[2]:016X}',group=f'{e[1]:08X}',instance=f'{e[2]:04X}',package_offset=e[3],packed_size=e[4],size=len(d),sha256=hashlib.sha256(d).hexdigest())
  if e[0]==0x4F424A44:
   objds.append(dict(common,name=name(d),guid=f'{struct.unpack_from("<I",d,64+28)[0]:08X}',price=struct.unpack_from('<H',d,64+36)[0]));continue
  if e[0]not in [BHAV,BCON]:
   if e[0] in [0x474C4F42,0x54544142,0x54544173,0x53545223]:
    other.append(dict(common,name=name(d),strings=strs.get((e[1],e[2]),[]) if e[0] in [0x53545223,0x54544173] else [],header_hex=d[64:120].hex()))
   continue
  r=disassemble(d)if e[0]==BHAV else constants(d);r.update(common)
  if 'nodes'in r:
   stride=(12 if int(r['signature'],16)<=0x8002 else 20 if int(r['signature'],16)<=0x8004 else 21 if int(r['signature'],16)<=0x8006 else 23);start=77 if r['signature']=='8009' else 76
   for n in r['nodes']:
    op=n['opcode'];n['resource_byte_offset']=start+n['index']*stride
    cg=e[1] if op>=0x1000 else 0x7FD46CD0
    if op>=0x2000 and cg not in [0x7FE10572,0x7F48AF7A]:cg=0x7FE10572 if cg in [0x7F8157FB,0x7FAB1298,0x7F78DB89,0x7F66753A] else 0x7F48AF7A if cg in [0x7FA739E2,0x7FA267EF] else cg
    n['operation']=PRIMITIVES.get(op,'primitive undecoded')if op<0x100 else names.get((cg,op),'external BHAV unresolved')
    if op==2:
     a=bytes.fromhex(n['operands']);x,y=struct.unpack_from('<HH',a);n['expression']=operand(a[6],x,e[1])+' '+OPS.get(a[5],hex(a[5]))+' '+operand(a[7],y,e[1])
    elif op==0x7E:
     a=bytes.fromhex(n['operands']);sid,ix=struct.unpack_from('<HH',a);cg=0x7FD46CD0 if a[4]==0xF9 else e[1];ss=strs.get((cg,sid),[]);n['lua_name']=ss[ix-1]if 0<ix<=len(ss)else f'Lua STR {cg:X}:{sid:X}:{ix}'
    elif op==0x1C:
     a=bytes.fromhex(n['operands']);ix=struct.unpack_from('<H',a,2)[0];ss=strs.get((e[1],0x12F),[]);n['tree_name']=f'CallNamedTree operands need context: {a.hex()}'
  rows.append(r)
 (O/(pack+'_logic.json')).write_text(json.dumps(dict(package=str(p.path),groups={f'{k:08X}':v for k,v in GROUPS.items()},objects=objds,other=other,resources=rows),ensure_ascii=False,indent=2),encoding='utf8')
 lines=[]
 for r in rows:
  lines+=['\n## '+r['group']+':'+r['instance']+' '+r['name'], 'BCON '+str(r['values'])if'values'in r else f'args={r["args"]} locals={r["locals"]}']
  for n in r.get('nodes',[]):lines.append(f'{n["index"]:03} @0x{n["resource_byte_offset"]:X} 0x{n["opcode"]:04X} {n["operation"]} T:{n["true"]} F:{n["false"]} '+n.get('expression',n.get('lua_name',n.get('tree_name',n['operands']))))
 (O/(pack+'_logic.txt')).write_text('\n'.join(lines),encoding='utf8')
 print(pack,len(rows),'BHAV/BCON',len(objds),'OBJDs',len(other),'other')

# Compact numeric fixture comes from actual category comparison and assignment nodes.
report=json.loads((O/'EP9_logic.json').read_text(encoding='utf8'));res=report['resources']
prices=next(r for r in res if r['group']=='7FE10572' and r['instance']=='2002' and 'values' in r)
category_tree=next(r for r in res if r['group']=='7FE10572' and r['instance']=='2001' and 'nodes' in r)
map_names=['Everyday','Swim','Formal','Sleep','Athletic','Underwear','Outerwear'];tariffs=[]
for label,comparison,assignment in zip(map_names,[0,2,4,6,8,10,13],[1,3,5,7,9,11,14]):
 cmp=category_tree['nodes'][comparison];asn=category_tree['nodes'][assignment]
 category=int(cmp['expression'].rsplit('=',1)[1][:-1]);encoded=struct.unpack_from('<H',bytes.fromhex(asn['operands']),2)[0];price=prices['values'][encoded&127]
 tariffs.append(dict(category=label,original_category=category,community_price=price,bhav_tgi=category_tree['tgi'],comparison_node=comparison,assignment_node=assignment,assignment_byte_offset=asn['resource_byte_offset'],price_bcon_tgi=prices['tgi'],price_bcon_index=encoded&127))
(O/'category_price_evidence.json').write_text(json.dumps(tariffs,indent=2),encoding='utf8')
(O/'rules_oracle.tsv').write_text(''.join(f"{t['category']}\t{t['original_category']}\t{t['community_price']}\n"for t in tariffs),encoding='utf8')
