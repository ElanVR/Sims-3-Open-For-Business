"""Read-only MunchieBot decisions, containers, routing and billing evidence.

Keep raw resources from both original releases alongside the decoded records.
In particular the food count is NOT the number of hungry visitors or a check
for an empty fridge. Named-tree ordinals belong to the private robot table.
"""
import hashlib,json,struct
from research_workbenches_0350 import O,GAME,dump
from ts2_reader import Package,BHAV,BCON,name,disassemble,constants
from reconstruct_customer_rules import strings

BOT=0x7ff275f8;ROBOT=0x7f9bfa55;GLOBAL=0x7fd46cd0
FOODS={0x7fccd535:'pizza_slice',0x7f7c2d30:'pizza_box',0x7f095b41:'chinese_box',0x7f63a28c:'chinese_tray',0x7f6aec7a:'serving_platter'}

def main():
 root=O/'research/munchie';root.mkdir(exist_ok=True)
 for pack in ['EP3','EP9']:
  p=Package(GAME/pack/'TSData/Res/Objects/objects.package');rows=[]
  original=json.loads((O/'research/original'/(pack+'_logic.json')).read_text(encoding='utf8'))
  enhanced={r['tgi']:r for r in original['resources']}
  for e in p.entries:
   wanted=e[1]==BOT or e[1]==ROBOT and e[2]in[0x2004,0x201f,0x2021] or e[1]==GLOBAL and e[2]in[0x2fe,0x4e9,0x4c7,0x175,0x106] or e[1]in FOODS or e[1]in[0x7f3c9675,0x7f8834c8]and e[2]in[0x100,0x2013,0x201d,0x201e]
   if not wanted or e[0]not in[BHAV,BCON,0x53545223,0x4f424a44,0x54544142]:continue
   raw=p.read(e);file=root/(pack+'_%08X_%08X_%016X.bin'%e[:3]);file.write_bytes(raw)
   row=dict(tgi=list(e[:3]),file=str(file),sha256=hashlib.sha256(raw).hexdigest(),name=name(raw))
   if e[0]==BHAV:
    row.update(disassemble(raw));key='%08X:%08X:%016X'%e[:3]
    if key in enhanced:row['nodes']=enhanced[key]['nodes']
   elif e[0]==BCON:row.update(constants(raw))
   elif e[0]==0x53545223:row['strings']=strings(raw)
   elif e[0]==0x4f424a44:row['guid']='%08X'%struct.unpack_from('<I',raw,92)[0]
   rows.append(row)
  private=next(r['strings']for r in rows if r['tgi']==[0x53545223,BOT,0x12f])
  count=next(r for r in rows if r['tgi']==[BHAV,ROBOT,0x201f])
  for node in count['nodes']:
   if node['opcode']==0x1c:
    ops=bytes.fromhex(node['operands']);ordinal=ops[4]+((ops[2]>>6)<<8)
    assert ops[2]&3==0
    node['named_tree']=private[ordinal-1]
  assert {n.get('named_tree')for n in count['nodes']if n['opcode']==0x1c}=={'Interaction - Clean Up - TEST'}
  cost=next(r['values'][0]for r in rows if r['tgi']==[BCON,BOT,0x1008]);assert cost==40
  hunger=next(r['values'][0]for r in rows if r['tgi']==[BCON,ROBOT,0x2004]);assert hunger==-10
  report=dict(pack=pack,package=str(p.path),resources=rows,delivery_price=cost,hunger_threshold=hunger,food_groups={'%08X'%g:n for g,n in FOODS.items()},native_game_executed=False)
  dump(root/(pack+'.json'),report);lines=[]
  for row in rows:
   if 'nodes'not in row:continue
   lines+=['\n%08X:%04X %s'%(row['tgi'][1],row['tgi'][2],row['name'])]
   for n in row['nodes']:lines.append('%d %s T:%s F:%s %s'%(n['index'],n.get('expression',n.get('operation','%04X'%n['opcode'])),n['true'],n['false'],n.get('named_tree',n['operands'])))
  (root/(pack+'.txt')).write_text('\n'.join(lines),encoding='utf8')
  print(pack,'MunchieBot primary:',len(rows),'resources; price',cost,'hunger',hunger)

if __name__=='__main__':main()
