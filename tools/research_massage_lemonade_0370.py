"""Read-only TS2 evidence for the massage table and the lemonade stand (0.37.0).

Massage table: OBJD group 7F21F23E (GLOB TableMassageGlobals -> semiglobal
7F514EE5), 3 tiles; social 7FEEB375 (SocialGlobals); accessories oil bottle
7F6800F3 and stone 7F949598; learned-massage tokens 7FC61B49/7F22C62B/7F823867;
memory 7F3AAA03.  Lemonade stand: 7F9C13A1 (2 tiles), effect holder 7F05CDE9,
cup 7F3BAFBA (Food_Globals).

Writes, per pack, a JSON + text disassembly of every resource of those groups
and of the semiglobals they call (detected from the BHAV call targets), plus the
raw bytes, into D:/TS3_Modding_Build/OFB/massage_lemonade_0_37_0/research/original.
"""
from pathlib import Path
import sys,json,struct,hashlib,collections
sys.path.insert(0,str(Path(__file__).resolve().parent))
from ts2_reader import Package,BHAV,BCON,disassemble,constants,name,PRIMITIVES
from reconstruct_customer_rules import strings
B=Path(__file__).resolve().parents[1];O=Path('D:/TS3_Modding_Build/OFB/massage_lemonade_0_37_0/research/original');O.mkdir(parents=True,exist_ok=True)
GAME=Path('D:/SteamLibrary/steamapps/common/The Sims 2 Legacy Collection')
OBJECTS={0x7F21F23E:'massage_table',0x7FEEB375:'social_massage',0x7F6800F3:'massage_oil',0x7F949598:'massage_stone',0x7FC61B49:'token_acupressure',0x7F22C62B:'token_deep_tissue',0x7F823867:'token_hot_stone',0x7F3AAA03:'memory_learned_massage',
 0x7F9C13A1:'lemonade_stand',0x7F05CDE9:'lemonade_effect_holder',0x7F3BAFBA:'lemonade_cup'}
GLOBAL=0x7FD46CD0;STR,OBJD,TTAB,TTAS,GLOB,CTSS=0x53545223,0x4F424A44,0x54544142,0x54544173,0x474C4F42,0x43545353
OPS={0:'>',1:'<',2:'==',3:'+=',4:'-=',5:':=',6:'*=',7:'/=',8:'flag?',9:'setFlag',10:'clearFlag',11:'++ <',12:'%=',13:'&=',14:'>=',15:'<=',16:'!=',17:'-- >',18:'|=',19:'^=',20:'abs'}
SCOPES={0:'Attribute',1:'SO.Attribute',2:'SemiAttribute',3:'My',4:'SO',5:'SO.SemiAttribute',6:'Global',7:'Literal',8:'Temp',9:'Param',10:'StackID',14:'Motive',15:'SO.Motive',18:'Person',19:'SO.Person',21:'Definition',25:'Local',26:'Const',32:'Neighbor.Person'}
def main(pack='EP9'):
 p=Package(GAME/pack/'TSData/Res/Objects/objects.package')
 by=collections.defaultdict(list)
 for e in p.entries:by[e[1]].append(e)
 bhav_names={(e[1],e[2]):name(p.read(e)) for e in p.entries if e[0]==BHAV}
 objd_groups={e[1] for e in p.entries if e[0]==OBJD}
 # semiglobal of each object group: the OBJD-less group holding every 0x2000+ call target
 calls=collections.defaultdict(set)
 for g in OBJECTS:
  for e in by[g]:
   if e[0]==BHAV:
    for n in disassemble(p.read(e))['nodes']:
     if n['opcode']>=0x2000:calls[g].add(n['opcode'])
 semi={}
 for g,ops in calls.items():
  cands=[h for h in by if h not in objd_groups and ops<= {e[2] for e in by[h] if e[0]==BHAV}]
  semi[g]=cands[0] if len(cands)==1 else None
 # call-set coverage is ambiguous; known GLOB targets (index names): TableMassageGlobals, SocialGlobals
 semi.update({0x7F21F23E:0x7F514EE5,0x7FEEB375:0x7FEABABA})
 groups=dict(OBJECTS);groups.update({s:'semiglobal_of_'+OBJECTS[g] for g,s in semi.items() if s})
 bcons={(e[1],e[2]):constants(p.read(e)) for g in list(groups)+[GLOBAL] for e in by[g] if e[0]==BCON}
 strs={(e[1],e[2]):strings(p.read(e)) for g in list(groups)+[GLOBAL,0x7FE59FD0] for e in by[g] if e[0] in(STR,TTAS,CTSS)}
 def operand(scope,value,grp):
  if scope==7:return str(struct.unpack('<h',struct.pack('<H',value))[0])
  if scope==26:
   sg=semi.get(grp) or grp
   if value<0x2000:cg,ci=grp,0x1000+(value>>7)
   elif value<0x4000:cg,ci=sg,0x2000+((value-0x2000)>>7)
   elif value<0x6000:cg,ci=GLOBAL,0x100+((value-0x4000)>>7)
   elif value>=0xC000:cg,ci=GLOBAL,0x140+((value-0xC000)>>7)
   else:return f'ConstEncoded[{value:04X}]'
   ix=value&127;con=bcons.get((cg,ci));v=con['values'][ix] if con and ix<len(con['values']) else '?'
   return f'Const({cg:08X}:{ci:04X}:{ix:02X}{"/"+con["name"] if con else ""}={v})'
  si={3:0x8D,4:0x8D,6:0x81,14:0x86,15:0x86,18:0xC8,19:0xC8,32:0xC8,21:0xCC}.get(scope);ss=strs.get((0x7FE59FD0,si),[])if si else [];suffix=':'+ss[value]if value<len(ss)else ''
  return f'{SCOPES.get(scope,hex(scope))}[{value:04X}{suffix}]'
 rows=[];objds=[];other=[]
 for g in groups:
  for e in sorted(by[g],key=lambda x:(x[0],x[2])):
   d=p.read(e);common=dict(tgi=f'{e[0]:08X}:{e[1]:08X}:{e[2]:016X}',group=f'{e[1]:08X}',role=groups[g],instance=f'{e[2]:04X}',size=len(d),sha256=hashlib.sha256(d).hexdigest())
   raw=O/'raw'/pack/f'{e[0]:08X}_{e[1]:08X}_{e[2]:016X}.bin';raw.parent.mkdir(parents=True,exist_ok=True);raw.write_bytes(d)
   if e[0]==OBJD:
    objds.append(dict(common,name=name(d),guid=f'{struct.unpack_from("<I",d,64+28)[0]:08X}',price=struct.unpack_from('<H',d,64+36)[0]));continue
   if e[0] not in(BHAV,BCON):
    other.append(dict(common,name=name(d),strings=strs.get((e[1],e[2]),[]),header_hex=d[64:128].hex()));continue
   r=disassemble(d) if e[0]==BHAV else constants(d);r.update(common)
   for n in r.get('nodes',[]):
    op=n['opcode']
    if op<0x100:n['operation']=PRIMITIVES.get(op,'primitive undecoded')
    else:
     cg=GLOBAL if op<0x1000 else (semi.get(g) or g) if op>=0x2000 else g
     n['operation']=bhav_names.get((cg,op),f'external BHAV {cg:08X}:{op:04X}')
    a=bytes.fromhex(n['operands'])
    if op==2:
     x,y=struct.unpack_from('<HH',a);n['expression']=operand(a[6],x,g)+' '+OPS.get(a[5],hex(a[5]))+' '+operand(a[7],y,g)
    elif op>=0x100 and len(a)>=13 and a[12]==1:
     n['call_args']=[operand(a[3*k],struct.unpack_from('<H',a,3*k+1)[0],g) for k in range(4)]
    elif op==0x7E:
     sid,ix=struct.unpack_from('<HH',a);cg=GLOBAL if a[4]==0xF9 else g;ss=strs.get((cg,sid),[]);n['lua_name']=ss[ix-1] if 0<ix<=len(ss) else f'Lua STR {cg:X}:{sid:X}:{ix}'
   rows.append(r)
 (O/(pack+'_logic.json')).write_text(json.dumps(dict(package=str(p.path),groups={f'{k:08X}':v for k,v in groups.items()},semiglobals={f'{k:08X}':(f'{v:08X}' if v else None) for k,v in semi.items()},objects=objds,other=other,resources=rows),ensure_ascii=False,indent=1),encoding='utf8')
 lines=[]
 for o in objds:lines.append(f'OBJD {o["tgi"]} {o["name"]} guid={o["guid"]} price={o["price"]}')
 for o in other:lines.append(f'{o["tgi"]} {o["name"]} {o["strings"]}')
 for r in rows:
  lines+=['\n## '+r['group']+':'+r['instance']+' '+r['name']+' ('+r['role']+')','BCON '+str(r['values']) if 'values' in r else f'args={r["args"]} locals={r["locals"]}']
  for n in r.get('nodes',[]):lines.append(f'{n["index"]:03} 0x{n["opcode"]:04X} {n["operation"]} T:{n["true"]} F:{n["false"]} '+n.get('expression',n.get('lua_name',('args('+', '.join(n['call_args'])+')') if 'call_args' in n else n['operands'])))
 (O/(pack+'_logic.txt')).write_text('\n'.join(lines),encoding='utf8')
 print(pack,'semiglobals',{f'{k:08X}':(f'{v:08X}' if v else None) for k,v in semi.items()},len(rows),'BHAV/BCON',len(objds),'OBJD',len(other),'other')
if __name__=='__main__':main(*(sys.argv[1:] or ['EP9']))
