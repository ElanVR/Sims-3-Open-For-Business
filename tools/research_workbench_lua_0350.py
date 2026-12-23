"""Read the original workbench/robot Lua helpers; never execute them in TS3."""
import re,json,struct,hashlib
from research_workbenches_0350 import O,GAME,dump
from ts2_reader import Package
from lua50_reader import Reader,listing
def main():
 for pack in ['EP3','EP9']:
  package=Package(GAME/pack/'TSData/Res/ObjectScripts/ObjectScripts.package');records=[]
  for entry in package.entries:
   if entry[0]not in[0x9012468A,0x9012468B]:continue
   raw=package.read(entry);size=struct.unpack_from('<I',raw,4)[0];name=raw[8:8+size].decode('utf8')
   if not re.search(r'robot|servo|craft|objectlevels',name,re.I):continue
   function=Reader(raw[8+size:]).read();records.append(dict(name=name,tgi=f'{entry[0]:08X}:{entry[1]:08X}:{entry[2]:016X}',source_sha256=hashlib.sha256(raw).hexdigest(),function=function))
  dump(O/f'research/{pack}_crafting_lua.json',dict(source=str(package.path),records=records));lines=[]
  for row in records:lines+=['\n## '+row['name'],row['tgi']]+listing(row['function'])
  (O/f'research/{pack}_crafting_lua.txt').write_text('\n'.join(lines),encoding='utf8');print(pack,len(records),'original crafting/robot scripts')
if __name__=='__main__':main()
