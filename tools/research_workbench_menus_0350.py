"""Read original TTAB age/autonomy flags using the pinned PJSE wire schema."""
import json,struct,hashlib
from pathlib import Path
from research_workbenches_0350 import O,GAME,dump
from ts2_reader import Package
from workbench_text_0350 import decode_table
class Reader:
 def __init__(self,raw):self.raw=raw;self.pos=0
 def take(self,size):p=self.pos;self.pos+=size;assert self.pos<=len(self.raw);return self.raw[p:self.pos]
 def get(self,fmt):return struct.unpack('<'+fmt,self.take(struct.calcsize('<'+fmt)))
def parse(raw):
 r=Reader(raw);r.take(64);magic,version,unknown=r.get('III');assert magic==0xffffffff;count=r.get('H')[0];result=[]
 for ordinal in range(count):
  start=r.pos;action,guard=r.get('HH');counts=list(r.get('i'*(1 if version<0x44 else 7)))if version<0x54 else None;flags,flags2=r.get('HH');index,attenuation,distance,autonomy,join=r.get('IIfII');extra={}
  if version>=0x45:
   extra['ui_display']=r.get('H')[0]
   if version>=0x46:
    if version>=0x4a:
     extra['face_animation']=r.get('I')[0]
     if version>=0x4c:extra['memory_multiplier'],extra['object_type']=r.get('fI')
    extra['model_table']=r.get('I')[0]
  def motives(kind,counts):
   groups=len(counts)if counts is not None else r.get('i')[0];assert 0<=groups<32;out=[]
   for g in range(groups):
    entries=counts[g]if counts is not None else r.get('i')[0];assert 0<=entries<128;values=[]
    for i in range(entries):
     n=1 if kind=='human'else r.get('i')[0];assert 0<=n<128;values.append([r.get('hhh')for k in range(n)])
    out.append(values)
   return out
  human=motives('human',counts);animal=motives('animal',None)if version>=0x54 else[]
  # PJSE doFlags flips bits 4/5/6 for pre-Pets tables. Raw zero permits an
  # adult/child there; post-Pets encodes their allowance positively.
  allowance=flags^0x70 if version<0x54 else flags
  ages=[name for name,bit in [('child',4),('adult',6),('toddler',9),('elder',10),('teen',11)]if allowance&(1<<bit)]
  result.append(dict(ordinal=ordinal,action=action,guardian=guard,string_index=index,flags=f'{flags:04X}',flags2=f'{flags2:04X}',ages=ages,autonomy=autonomy,autonomous=autonomy!=100,visitor=bool(flags&1),debug=bool(flags&128),immediate=bool(flags&4),byte_offset=start,byte_end=r.pos,human_motives=human,animal_motives=animal,**extra))
 # PJSE preserves a trailing opaque footer; it is not padding and can be
 # nonzero. Keep it as evidence instead of interpreting it as another entry.
 footer=r.take(len(raw)-r.pos)
 return dict(version=f'{version:08X}',unknown=unknown,interactions=result,opaque_footer=footer.hex())
def main():
 evidence=json.loads((O/'research/original/EP3_logic.json').read_text(encoding='utf8'));groups={int(g,16):label for g,label in evidence['groups'].items()};groups[0x7f544eea]='badge_controller';rows=[]
 for ep in ['EP3','EP9']:
  p=Package(GAME/ep/'TSData/Res/Objects/objects.package');strings={e[1:3]:decode_table(p.read(e))for e in p.entries if e[0]==0x54544173 and e[1]in groups}
  for e in p.entries:
   if e[0]!=0x54544142 or e[1]not in groups:continue
   raw=p.read(e);table=parse(raw);labels=strings.get(e[1:3],{}).get('strings',{}).get('1',[])
   for action in table['interactions']:action['label']=labels[action['string_index']]if action['string_index']<len(labels)else None
   row=dict(ep=ep,tgi=list(e[:3]),group=groups[e[1]],sha256=hashlib.sha256(raw).hexdigest(),**table);rows.append(row)
   if ep=='EP3':print(groups[e[1]],hex(e[2]),[(a['ordinal'],a['label'],a['ages'],a['autonomous'])for a in table['interactions']if not a['debug']])
 dump(O/'research/use/menus.json',dict(primary_schema='PJSE ac4e224dc925e9df85dd276a3a0b3693d7b7fa44 TtabWrapper.cs and TtabForm.resx',tables=rows,native_game_executed=False))
 print('Parsed original TTAB tables:',len(rows))
if __name__=='__main__':main()
