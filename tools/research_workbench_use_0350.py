"""Supplement primary toy/robot use and global remote evidence, read-only."""
import json,re,hashlib,struct
from pathlib import Path
from research_workbenches_0350 import B,O,GAME,dump,group_hash
from ts2_reader import Package,BHAV,name,disassemble,constants,BCON
from reconstruct_customer_rules import strings
def main():
 logic=json.loads((O/'research/original/EP3_logic.json').read_text(encoding='utf8'));package=Package(GAME/'EP3/TSData/Res/Objects/objects.package');global_group=0x7fd46cd0;groups=set();resources=[]
 for group,semi in logic['semiglobals'].items():
  if group in['7FDDC673','7FB2BFA0','7FC9CFF0','7F15FF26']and semi not in logic['groups']:groups.add(int(semi,16))
 groups.add(0x7f544eea) # Original random badges shared by townies and Servo.
 selected_globals={0x4c1,0x529,0x26b,0x1e2,0x25e,0x1d9,0x4e7};index={e[:3]:e for e in package.entries};names={(e[1],e[2]):name(package.read(e))for e in package.entries if e[0]==BHAV}
 for entry in package.entries:
  if entry[1]not in groups and not(entry[1]==global_group and entry[2]in selected_globals and entry[0]==BHAV):continue
  if entry[0]not in[BHAV,BCON,0x53545223,0x54544173]:continue
  raw=package.read(entry);row=dict(tgi=list(entry[:3]),name=name(raw),sha256=hashlib.sha256(raw).hexdigest());p=O/'research/use/raw'/('%08X_%08X_%016X.bin'%entry[:3]);p.parent.mkdir(parents=True,exist_ok=True);p.write_bytes(raw);row['file']=str(p)
  if entry[0]in[BHAV,BCON]:
   row.update(disassemble(raw)if entry[0]==BHAV else constants(raw))
   for n in row.get('nodes',[]):n['operation']=names.get((global_group if n['opcode']<0x1000 else entry[1],n['opcode']),'primitive')
  else:row['strings']=strings(raw)
  resources.append(row)
 dump(O/'research/use/logic.json',dict(source=str(package.path),resources=resources,semiglobal_groups=[f'{g:08X}'for g in sorted(groups)]))
 sources=set()
 for row in logic['other']:
  if row['tgi'].startswith('53545223')and row['instance']in['0081','0082','0086']:
   for value in row.get('strings',[]):
    for part in value.split(','):
     value=re.sub(r'\([^)]*\)','',part).strip()
     if value:sources.add(value.lower()+'_anim')
 for row in resources:
  if row['tgi'][0]==0x53545223 and row['tgi'][2]in[0x81,0x82,0x86]:sources.update(s.lower()+'_anim'for s in row['strings']if s)
 # Animate Sim/Object resolves age variants at runtime. Those real ANIMs
 # need not appear as literal p2o/o2p strings in an object's STR table.
 for source_name in list(sources):
  prefix=source_name.split('-',1)[0]
  if prefix in['a2o','c2o','p2o']:
   sources.update(p+'-'+source_name.split('-',1)[1]for p in['a2o','c2o','p2o'])
  elif prefix in['o2a','o2c','o2p']:
   sources.update(p+'-'+source_name.split('-',1)[1]for p in['o2a','o2c','o2p'])
 # Original remote operations refer to global adult animations by literal
 # index; retain that complete table as evidence, extract only remote clips.
 entry=index.get((0x53545223,global_group,0x81));global_strings=strings(package.read(entry));dump(O/'research/use/global_adult_strings.json',global_strings)
 catalog=json.loads((B/'research/animations/ts2_catalog.json').read_text(encoding='utf8'));selected=[r for r in catalog if r['name'].lower()in sources or re.search(r'(?:^|-)remote(?:-|\b)',r['name'],re.I)];out=O/'research/animations';packages={}
 for row in sorted(selected,key=lambda r:r['package']):
  file=out/(row['name']+'.bin')
  if file.exists()and hashlib.sha256(file.read_bytes()).hexdigest()==row['sha256']:continue
  source=row['package'];p=packages.get(source)
  if p is None:packages.clear();p=Package(source);packages[source]=p
  key=tuple(int(v,16)for v in row['tgi']);entry=next(e for e in p.entries if e[:3]==key);raw=p.read(entry);assert hashlib.sha256(raw).hexdigest()==row['sha256'];file.write_bytes(raw)
 dump(O/'research/use/animation_sources.json',selected)
 print('Toy/shared use:',len(resources),'primary resources;',len(selected),'original animation sources;',len(groups),'additional semiglobals')
 for row in resources:
  if row['tgi'][1]==global_group:
   print(row['name'])
   for n in row.get('nodes',[]):
    if n['opcode']==0x6a:ix=struct.unpack_from('<H',bytes.fromhex(n['operands']))[0];print('Animate',ix,global_strings[ix]if ix<len(global_strings)else'?')
if __name__=='__main__':main()
