"""Preserve original hidden-NPC main/shutdown and resolved named calls.

The 1-based STR# 12F encoding is checked against PJSE's pinned author source.
Opaque text-list footer bytes are retained in the raw resource, not discarded.
"""
import hashlib
from research_workbenches_0350 import GAME,O,dump
from ts2_reader import Package,BHAV,name,disassemble
from reconstruct_customer_rules import strings

def main():
 root=O/'research/robot_runtime';root.mkdir(exist_ok=True);reports=[]
 for pack in ['EP3','EP9']:
  p=Package(GAME/pack/'TSData/Res/Objects/objects.package');group=0x7f743d18;index={e[:3]:e for e in p.entries};table=p.read(index[0x53545223,group,0x12f]);calls=strings(table);rows=[]
  for e in p.entries:
   if e[1]!=group or e[0]not in[BHAV,0x53545223]:continue
   raw=p.read(e);f=root/(pack+'_%08X_%08X_%016X.bin'%e[:3]);f.write_bytes(raw);row=dict(tgi=list(e[:3]),file=str(f),sha256=hashlib.sha256(raw).hexdigest())
   if e[0]==BHAV:
    row.update(disassemble(raw))
    for node in row['nodes']:
     if node['opcode']==0x1c:
      ops=bytes.fromhex(node['operands']);ordinal=ops[4]+(((ops[2]>>6)&1)<<8);node['named_tree_ordinal']=ordinal;node['named_tree']=calls[ordinal-1]if ordinal else None
   rows.append(row)
  main=next(r for r in rows if r.get('name')=='Function - Main');callmap={n['index']:n.get('named_tree')for n in main['nodes']if n['opcode']==0x1c};assert callmap[10]=='CT - Run NPC Behavior'and callmap[12]=='CT - Do Something?'and callmap[30]=='CT - Get Out'and callmap[33]=='CT - Idle';reports.append(dict(pack=pack,package=str(p.path),resources=rows,main_named_calls=callmap))
 dump(root/'primary.json',dict(reports=reports,rtbn_schema_source='https://raw.githubusercontent.com/simtactics/PJSE/ac4e224dc925e9df85dd276a3a0b3693d7b7fa44/pjseCoderPlugin/SimPe%20BHAV/BhavOperandWiz0x001c.cs',native_game_executed=False))
 for report in reports:print(report['pack'],'robot NPC main named calls:',report['main_named_calls'])

if __name__=='__main__':main()
