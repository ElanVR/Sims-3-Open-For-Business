"""Read-only extraction of the original reward rules; not a release generator."""
from pathlib import Path
import sys,json,hashlib,re
B=Path(__file__).resolve().parents[1];sys.path.insert(0,str(B/'tools'))
from ts2_reader import Package,BHAV,BCON,name,constants,disassemble
O=Path('D:/TS3_Modding_Build/OFB/perk_audit_0_32_5')
def sha(data):return hashlib.sha256(data).hexdigest()
def main():
 O.mkdir(parents=True,exist_ok=True);reports=[]
 for pack in ['EP3','EP9']:
  path=Path('D:/SteamLibrary/steamapps/common/The Sims 2 Legacy Collection')/pack/'TSData/Res/Objects/objects.package';p=Package(path)
  wanted={}
  for e in p.entries:
   if e[0]not in(BHAV,BCON):continue
   label=name(p.read(e))
   if e[1]in[0x7f182a83,0x7f9d77cb,0x7fcecbbd,0x7f182a34] or e[1]==0x7ffd6d58 or e[1]==0x7fd46cd0 and (e[2]in[0x143,0x155,0x156,0x159,0x4d5,0x4d6,0x4fd,0x506,0x217,0x40f]or re.search('Reward|Influence',label,re.I)) or e[1]==0x7f01ec29 and re.search('Business Reward|Rally Forth|Assess Mood|Assess Desire|Scope For Mark|Network|Sales.*[Tt]un',label):wanted[e[:3]]=e
  # Resolve same-group and global BHAV/BCON calls for original selected trees.
  bykey={e[:3]:e for e in p.entries};queue=list(wanted.values());calls=[]
  for e in queue:
   if e[0]!=BHAV:continue
   data=disassemble(p.read(e))
   for node in data['nodes']:
    op=node['opcode'];group=0x7fd46cd0 if 0x100<=op<0x1000 else e[1];key=(BHAV,group,op)
    if key in bykey and key not in wanted and group in[0x7ffd6d58,0x7fd46cd0,0x7f01ec29]:
     # Record direct callees; broad social routing is not reimplemented here.
     calls.append(dict(caller=list(e[:3]),node=node['index'],callee=list(key),name=name(p.read(bykey[key]))))
  records=[]
  for key,e in wanted.items():
   raw=p.read(e);r=constants(raw)if e[0]==BCON else disassemble(raw);r.update(type=e[0],group=e[1],instance=e[2],sha256=sha(raw));records.append(r)
  report=dict(source=str(path),source_sha256=sha(p.data),records=records,direct_calls=calls,interpretation='Raw original SimAntics; undecoded operands are not treated as verified behavior.')
  (O/(pack+'.json')).write_text(json.dumps(report,indent=2,ensure_ascii=False),encoding='utf8');reports.append(dict(pack=pack,source_sha256=report['source_sha256'],records=len(records)))
  del p
 (O/'inventory.json').write_text(json.dumps(reports,indent=2),encoding='utf8');print(reports)
if __name__=='__main__':main()
