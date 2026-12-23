"""Primary hidden-NPC carrier frame used by the four original utility robots."""
import json,hashlib
from pathlib import Path
from research_workbenches_0350 import B,O,GAME,dump
from ts2_reader import Package
from research_workbench_slots_0350 import parse
from workbench_text_0350 import decode_table
from animation_retarget import source_skeleton
def main():
 package=Package(GAME/'EP3/TSData/Res/Objects/objects.package');index={e[:3]:e for e in package.entries};group=0x7f743d18
 slotraw=package.read(index[0x534c4f54,group,0x80]);slots=[r for r in parse(slotraw)['rows']if r['type']==0];raw=package.read(index[0x53545223,group,0x90]);names=decode_table(raw)['strings']['1'];slot=slots[14];assert names[slot['bone_index']].lower()=='root_grip'and slot['bone_linked'];rig=source_skeleton();assert'root_grip'in rig.bones
 logic=json.loads((O/'research/original/EP3_logic.json').read_text(encoding='utf8'));main=next(r for r in logic['resources']if r['group']=='7F9BFA55'and r['instance']=='2002'and'nodes'in r);node=main['nodes'][7];ops=bytes.fromhex(node['operands']);assert node['opcode']==0x71 and ops[6]==14
 # Off and bad-walk table cells are reserved; the carrier retains its robot
 # NPC pose. Root-grip constancy is independently checked by the motion gate.
 raw=package.read(index[0x53545223,group,0x81]);npc=decode_table(raw)['strings']['1'];fallback=npc[1];wanted={fallback.lower()+'_anim'}
 for r in logic['other']:
  if r['group']in['7F4A54F6','7F7A90F3','7F60F6CF','7FF275F8']and r['instance']=='0081':wanted.update(s.lower()+'_anim'for s in r['strings']if s and s!='.')
 catalog=json.loads((B/'research/animations/ts2_catalog.json').read_text(encoding='utf8'));sources=[r for r in catalog if r['name'].lower()in wanted];packages={}
 for r in sources:
  f=O/'research/animations'/(r['name']+'.bin')
  if f.exists()and hashlib.sha256(f.read_bytes()).hexdigest()==r['sha256']:continue
  p=packages.get(r['package'])
  if p is None:packages.clear();p=Package(r['package']);packages[r['package']]=p
  key=tuple(int(n,16)for n in r['tgi']);e=next(e for e in p.entries if e[:3]==key);data=p.read(e);assert hashlib.sha256(data).hexdigest()==r['sha256'];f.write_bytes(data)
 assert any(r['name'].lower()==fallback.lower()+'_anim'for r in sources),fallback
 dump(O/'research/robot_carrier.json',dict(slot_index=14,bone='root_grip',native_slot_name=names[slot['bone_index']],npc_group=f'{group:08X}',slot_resource_sha256=hashlib.sha256(slotraw).hexdigest(),snap_node=node,default_pose=fallback,sources=sources,explanation='RobotGlobals.Main snaps the visible robot into slot 14 of a hidden robot NPC. Object ANIM body translations include compensation for that animated root_grip frame. Bake both transforms when replacing the NPC with a GameObject.',native_game_executed=False))
 print('Original robot carrier: slot 14 -> root_grip;',len(sources),'paired Sim animation sources')
if __name__=='__main__':main()
