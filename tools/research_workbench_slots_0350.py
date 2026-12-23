"""Primary SLOT offsets, constraints and bone links; no inferred route bones."""
import json,struct,hashlib
from research_workbenches_0350 import O,GAME,dump
from ts2_reader import Package
from workbench_text_0350 import decode_table
from research_workbench_menus_0350 import Reader
def parse(raw):
 r=Reader(raw);r.take(64);magic,version,unknown,count=r.get('IIII');assert magic==0x534c4f54;rows=[]
 for index in range(count):
  typ=r.get('H')[0];position=r.get('fff');standing,sitting,ground,flags,target=r.get('iiiii');row=dict(index=index,type=typ,position=position,standing=standing,sitting=sitting,ground=ground,controller_flags=f'{flags&0xffffffff:08X}',target_container=target)
  if version>=5:row['minimum'],row['maximum'],row['optimal'],row['unknown_v5_int']=r.get('fffi')
  if version>=6:
   low,high=r.get('HH');row['bone_flags']=low|(high<<16);row['bone_linked']=bool(row['bone_flags']&0x20000)
  if version>=7:row['gradient']=r.get('f')[0]
  if version>=8:row['max_size']=r.get('i')[0]
  if version>=9:row['facing']=r.get('i')[0]
  if version>=0x10:row['spacing']=r.get('f')[0]
  if version>=0x40:row['bone_index'],row['entry_name']=r.get('ii')
  rows.append(row)
 assert r.pos==len(raw),(version,r.pos,len(raw));return dict(version=version,rows=rows)
def main():
 d=json.loads((O/'research/original/EP3_logic.json').read_text(encoding='utf8'));groups={int(g,16):name for g,name in d['groups'].items()};p=Package(GAME/'EP3/TSData/Res/Objects/objects.package');tables={e[1]:decode_table(p.read(e))['strings']['1']for e in p.entries if e[0]==0x53545223 and e[2]==0x90 and e[1]in groups};result=[]
 for e in p.entries:
  if e[0]!=0x534c4f54 or e[1]not in groups:continue
  raw=p.read(e);r=dict(group=groups[e[1]],tgi=list(e[:3]),sha256=hashlib.sha256(raw).hexdigest(),**parse(raw));names=tables.get(e[1],[])
  for slot in r['rows']:
   i=slot.get('bone_index',-1);slot['bone_name_entry']=names[i]if 0<=i<len(names)else None;slot['bone']=slot['bone_name_entry']if slot.get('bone_linked')else None
  result.append(r);print(r['group'],hex(e[2]),[(s['index'],s['type'],s['bone'],s['position'],s.get('minimum'),s.get('optimal'),s.get('facing'))for s in r['rows']])
 dump(O/'research/use/slots.json',dict(schema='SimPE ed29e84 SlotItem.cs; https://db.modthesims.info/wiki.php?title=534C4F54',resources=result))
if __name__=='__main__':main()
