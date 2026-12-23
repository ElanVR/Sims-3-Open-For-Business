"""Primary repair tracker, globals and robot failure-call operands.

BHAV call arguments are three-byte scope/value descriptors. Do not read the
SO[0053] argument as constant 5304: that gives the wrong break rate for 3 bots.
"""
import struct,hashlib
from research_workbenches_0350 import O,GAME,dump,OPS,SCOPES,group_hash
from ts2_reader import Package,BHAV,BCON,name,disassemble,constants,PRIMITIVES
from reconstruct_customer_rules import strings

def main():
 root=O/'research/robot_repair';root.mkdir(exist_ok=True)
 for pack in ['EP3','EP9']:
  p=Package(GAME/pack/'TSData/Res/Objects/objects.package');index={e[:3]:e for e in p.entries};global_group=0x7fd46cd0;tracker=0x7f1e64d3;names={(e[1],e[2]):name(p.read(e))for e in p.entries if e[0]==BHAV};tables={(e[1],e[2]):constants(p.read(e))for e in p.entries if e[0]==BCON};semis={}
  for e in p.entries:
   if e[0]==0x474c4f42:
    raw=p.read(e);semis[e[1]]=group_hash(raw[65:65+raw[64]].decode('ascii'))
  def operand(scope,value,group):
   if scope==7:return str(struct.unpack('<h',struct.pack('<H',value))[0])
   if scope==26:
    if value<0x2000:cg,ci=group,0x1000+(value>>7)
    elif value<0x4000:cg,ci=semis.get(group,group),0x2000+((value-0x2000)>>7)
    elif value<0x6000:cg,ci=global_group,0x100+((value-0x4000)>>7)
    elif value>=0xc000:cg,ci=global_group,0x140+((value-0xc000)>>7)
    else:return 'ConstEncoded[%04X]'%value
    ix=value&127;table=tables.get((cg,ci));actual=table['values'][ix]if table and ix<len(table['values'])else'?';return 'Const(%08X:%04X:%02X=%s)'%(cg,ci,ix,actual)
   return '%s[%04X]'%(SCOPES.get(scope,hex(scope)),value)
  selected=[]
  for e in p.entries:
   wanted=e[1]==tracker or e[1]==global_group and e[0]==BHAV and('Repair'in names[e[1],e[2]]or e[2]in[0x26b,0x1e2,0x1d9,0x25e])
   if not wanted or e[0]not in[BHAV,BCON,0x53545223]:continue
   raw=p.read(e);file=root/(pack+'_%08X_%08X_%016X.bin'%e[:3]);file.write_bytes(raw);row=dict(tgi=list(e[:3]),file=str(file),sha256=hashlib.sha256(raw).hexdigest())
   row.update(disassemble(raw)if e[0]==BHAV else constants(raw)if e[0]==BCON else dict(strings=strings(raw)))
   for node in row.get('nodes',[]):
    op=node['opcode'];node['operation']=PRIMITIVES.get(op,'primitive')if op<0x100 else names.get((global_group if op<0x1000 else e[1]if op<0x2000 else semis.get(e[1],e[1]),op),'external')
    rawops=bytes.fromhex(node['operands'])
    if op==2:
     a,b=struct.unpack_from('<HH',rawops);node['expression']=operand(rawops[6],a,e[1])+' '+OPS.get(rawops[5],hex(rawops[5]))+' '+operand(rawops[7],b,e[1])
    elif op>=0x100:node['arguments']=[operand(rawops[i*3],struct.unpack_from('<H',rawops,i*3+1)[0],e[1])for i in range(4)]
   selected.append(row)
  original=__import__('json').loads((O/'research/original'/(pack+'_logic.json')).read_text(encoding='utf8'));calls=[]
  for row in original['resources']:
   if row['group']not in['7F4A54F6','7F7A90F3','7F60F6CF','7FF275F8']:continue
   for node in row.get('nodes',[]):
    if node['opcode']==0x26b:
     rawops=bytes.fromhex(node['operands']);calls.append(dict(group=row['group'],function=row['instance'],node=node['index'],operands=node['operands'],arguments=[operand(rawops[i*3],struct.unpack_from('<H',rawops,i*3+1)[0],int(row['group'],16))for i in range(4)]))
  report=dict(pack=pack,source=str(p.path),tracker_group='%08X'%tracker,resources=selected,robot_break_calls=calls,native_game_executed=False);dump(root/(pack+'.json'),report);lines=[]
  for row in selected:
   if'nodes'not in row:continue
   lines+=['\n%08X:%04X %s'%(row['tgi'][1],row['tgi'][2],row['name'])]
   for node in row['nodes']:lines.append('%d %s %s T:%s F:%s'%(node['index'],node['operation'],node.get('expression',str(node.get('arguments',node['operands']))),node['true'],node['false']))
  (root/(pack+'.txt')).write_text('\n'.join(lines),encoding='utf8');print(pack,'repair primary:',len(selected),'resources; break calls:',calls)

if __name__=='__main__':main()
