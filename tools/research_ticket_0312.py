"""Read owned TS2 controller and resolve the alternate visitor's original browse call."""
from pathlib import Path
import sys,json,hashlib
B=Path(__file__).resolve().parents[1];sys.path.insert(0,str(B/'tools'))
from ts2_reader import Package,BHAV,BCON,name,disassemble,constants
from reconstruct_customer_rules import strings
O=Path('D:/TS3_Modding_Build/OFB/ticket_flow_0_30_12')
def sha(p):return hashlib.sha256(Path(p).read_bytes()).hexdigest()
def main():
 out=O/'research';out.mkdir(parents=True,exist_ok=True)
 path=Path('D:/SteamLibrary/steamapps/common/The Sims 2 Legacy Collection/EP9/TSData/Res/Objects/objects.package')
 p=Package(path);names={};tables={};selected=[]
 for e in p.entries:
  if e[0]==BHAV:names[e[1],e[2]]=name(p.read(e))
  if e[0]==0x53545223 and e[2]==0x12f:tables[e[1]]=strings(p.read(e))
 for e in p.entries:
  if e[0]!=BHAV:continue
  label=names[e[1],e[2]]
  if e[1]in (0x7fe4c91e,0x7ffa8bdf) or (e[1]==0x7f4a60b2 and e[2]in(0x1006,0x100e,0x100f,0x1010,0x1011,0x1040)) or ('brows' in label.lower() and e[1]==0x7fd46cd0) or any(w in label.lower()for w in ['bandatron','band-a-tron','ticket','subscribe']):
   row=disassemble(p.read(e));row.update(tgi=e[:3],sha256=hashlib.sha256(p.read(e)).hexdigest())
   for n in row['nodes']:
    n['callee']=names.get((e[1],n['opcode']),names.get((0x7fd46cd0,n['opcode'])))
   selected.append(row)
 # Preserve raw RTBN operands; do not pretend its variable-name operand is
 # a literal string-table index. The custom route and subscription branches
 # below are independently readable without guessing that dispatch.
 labels={f'{g:08X}':s for g,s in tables.items()if g in(0x7fe4c91e,0x7ffa8bdf,0x7f4a60b2)}
 report=dict(source=str(path),source_sha256=sha(path),named_tree_strings=labels,behaviors=selected)
 (out/'original.json').write_text(json.dumps(report,indent=2,ensure_ascii=False),encoding='utf8')
 print(json.dumps(dict(behaviors=len(selected),source_sha256=report['source_sha256']),ensure_ascii=False))
if __name__=='__main__':main()
