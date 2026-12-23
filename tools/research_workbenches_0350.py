"""Read-only primary evidence for the three original EP3 crafting stations.

Never runs an old exporter or mutates original packages. Output is versioned.
"""
from pathlib import Path
import collections, hashlib, json, struct
from ts2_reader import Package, BHAV, BCON, name, disassemble, constants, PRIMITIVES
from reconstruct_customer_rules import strings
from research_localization_ts2_0300 import strings as multilingual
B=Path(__file__).resolve().parents[1]
O=Path('D:/TS3_Modding_Build/OFB/workbenches_0_35_0')
GAME=Path('D:/SteamLibrary/steamapps/common/The Sims 2 Legacy Collection')
GROUPS={0x7F067AA0:'crafting_globals',0x7FF12AA5:'toy_bench',0x7F380FCE:'robot_bench',0x7F5D4939:'flower_bench',0x7F48FD30:'tracker',0x7F03F75D:'material',0x7FDDC673:'brick',0x7FB2BFA0:'firetruck',0x7F074107:'jackbox',0x7FF15457:'jackbox_evil',0x7FBEE6CE:'kite',0x7FB1A3CB:'kite_evil',0x7FC9CFF0:'twirl',0x7F9BAD3A:'sprinkler',0x7F68E188:'sprinkler_evil',0x7F15FF26:'toyrobot',0x7F7A90F3:'cleanbot',0x7F4A54F6:'hydrobot',0x7FF275F8:'munchiebot',0x7F60F6CF:'sentrybot',0x7FFB8474:'servo',0x7FC35F6C:'rover_base',0x7F0BEAE0:'hover_base',0x7F38B13A:'daisies',0x7FDE86D3:'wildflowers',0x7F5F292D:'tulips',0x7FFA8A18:'mixed',0x7F61ECAF:'roses',0x7F0A24FD:'snapdragon',0x7F75EE7F:'robot_badge',0x7F1CA6F1:'flower_badge'}
OPS={0:'>',1:'<',2:'==',3:'+=',4:'-=',5:':=',6:'*=',7:'/=',8:'flag?',9:'setFlag',10:'clearFlag',11:'++ <',12:'%=',13:'&=',14:'>=',15:'<=',16:'!=',17:'-- >',18:'|=',19:'^=',20:'abs'}
GROUPS.update({0x7FE1FE8A:'jackbox_globals',0x7FEF86EB:'kite_globals',0x7F05E901:'sprinkler_globals',0x7F53A5B5:'craft_hammer'})
GROUPS.update({0x7F9BFA55:'robot_globals',0x7F5EB8AB:'servo_broken',0x7F79182B:'servo_controller',0x7FC03E4B:'servo_template'})
GROUPS.update({0x7F64C585:'remote_control'})
def group_hash(value):
 # SimPE GroupHash / CRC24, verified against CraftingGlobals and RobotGlobals.
 crc=0xB704CE
 for byte in value.strip().lower().encode('ascii'):
  crc^=byte<<16
  for bit in range(8):
   crc<<=1
   if crc&0x1000000:crc^=0x1864CFB
 return 0x7F000000|(crc&0xFFFFFF)
SCOPES={0:'Attribute',1:'SO.Attribute',2:'SemiAttribute',3:'My',4:'SO',5:'SO.SemiAttribute',6:'Global',7:'Literal',8:'Temp',9:'Param',10:'StackID',14:'Motive',15:'SO.Motive',18:'Person',19:'SO.Person',21:'Definition',25:'Local',26:'Const',32:'Neighbor.Person',41:'ArrayIndex',43:'ArrayData',46:'Array[Temp]'}
def dump(path,value):
 path.parent.mkdir(parents=True,exist_ok=True);path.write_text(json.dumps(value,ensure_ascii=False,indent=2),encoding='utf8')
def main():
 for pack in ['EP3','EP9']:
  p=Package(GAME/pack/'TSData/Res/Objects/objects.package');names={};bcons={};strs={};semiglobals={}
  for e in p.entries:
   if e[0]==BHAV:names[e[1],e[2]]=name(p.read(e))
   elif e[0]==BCON:bcons[e[1],e[2]]=constants(p.read(e))
   elif e[0] in [0x53545223,0x54544173] and e[1] in list(GROUPS)+[0x7FD46CD0,0x7FE59FD0]:strs[e[1],e[2]]=strings(p.read(e))
   elif e[0]==0x474C4F42:
    raw=p.read(e);label=raw[65:65+raw[64]].decode('ascii');semiglobals[e[1]]=group_hash(label)
  def operand(scope,value,grp):
   if scope==7:return str(struct.unpack('<h',struct.pack('<H',value))[0])
   if scope==26:
    if value<0x2000:cg,ci=grp,0x1000+(value>>7)
    elif value<0x4000:cg,ci=semiglobals.get(grp,grp),0x2000+((value-0x2000)>>7)
    elif value<0x6000:cg,ci=0x7FD46CD0,0x100+((value-0x4000)>>7)
    elif value>=0xC000:cg,ci=0x7FD46CD0,0x140+((value-0xC000)>>7)
    else:return f'ConstEncoded[{value:04X}]'
    ix=value&127;con=bcons.get((cg,ci));v=con['values'][ix] if con and ix<len(con['values']) else '?';return f'Const({cg:08X}:{ci:04X}:{ix:02X}={v})'
   return f'{SCOPES.get(scope,hex(scope))}[{value:04X}]'
  rows=[];other=[]
  for e in p.entries:
   if e[1]not in GROUPS:continue
   d=p.read(e);common=dict(tgi=f'{e[0]:08X}:{e[1]:08X}:{e[2]:016X}',group=f'{e[1]:08X}',instance=f'{e[2]:04X}',name=name(d),size=len(d),sha256=hashlib.sha256(d).hexdigest())
   raw=O/'research/original/raw'/pack/f'{e[0]:08X}_{e[1]:08X}_{e[2]:016X}.bin';raw.parent.mkdir(parents=True,exist_ok=True);raw.write_bytes(d)
   if e[0]not in [BHAV,BCON]:
    if e[0]in[0x4F424A44,0x474C4F42,0x54544142,0x54544173,0x53545223,0x43545353]:
     if e[0]==0x4F424A44:common.update(guid=f'{struct.unpack_from("<I",d,92)[0]:08X}',price=struct.unpack_from('<H',d,100)[0])
     if e[0]in[0x53545223,0x54544173,0x43545353]:common.update(strings=strings(d),localized=multilingual(d))
     other.append(common)
    continue
   r=disassemble(d)if e[0]==BHAV else constants(d);r.update(common)
   for n in r.get('nodes',[]):
    op=n['opcode'];cg=semiglobals.get(e[1],e[1]) if op>=0x2000 else e[1]if op>=0x1000 else 0x7FD46CD0
    n['operation']=PRIMITIVES.get(op,'primitive undecoded')if op<0x100 else names.get((cg,op),'external BHAV unresolved')
    if op==2:
     a=bytes.fromhex(n['operands']);x,y=struct.unpack_from('<HH',a);n['expression']=operand(a[6],x,e[1])+' '+OPS.get(a[5],hex(a[5]))+' '+operand(a[7],y,e[1])
   rows.append(r)
  dump(O/f'research/original/{pack}_logic.json',dict(package=str(p.path),groups={f'{k:08X}':v for k,v in GROUPS.items()},semiglobals={f'{k:08X}':f'{v:08X}'for k,v in semiglobals.items()if k in GROUPS},other=other,resources=rows))
  lines=[]
  for r in rows:
   lines+=['\n## '+r['group']+':'+r['instance']+' '+r['name'],'BCON '+str(r['values'])if'values'in r else f'args={r["args"]} locals={r["locals"]}']
   for n in r.get('nodes',[]):lines.append(f'{n["index"]:03} 0x{n["opcode"]:04X} {n["operation"]} T:{n["true"]} F:{n["false"]} '+n.get('expression',n['operands']))
  (O/f'research/original/{pack}_logic.txt').write_text('\n'.join(lines),encoding='utf8');print(pack,len(rows),'logic resources')
if __name__=='__main__':main()
