"""Read-only evidence for the original purchased-by-visitor pet token."""
from pathlib import Path
import hashlib,json,sys
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B/'tools'),str(B)]
from ts2_reader import Package,BHAV,BCON,name,disassemble,constants
from research_localization_ts2_0300 import strings
O=Path('D:/TS3_Modding_Build/OFB/pet_shops_0_32_0/research/original')
P=Path('D:/SteamLibrary/steamapps/common/The Sims 2 Legacy Collection/EP9/TSData/Res/Objects/objects.package')

def main():
 p=Package(P);names={(e[1],e[2]):name(p.read(e))for e in p.entries if e[0]==BHAV};uses=[];token=[]
 for e in p.entries:
  d=None
  if e[1]==0x7FC12BFC:
   d=p.read(e);r=dict(tgi='%08X:%08X:%016X'%e[:3],name=name(d),sha256=hashlib.sha256(d).hexdigest())
   if e[0]in[0x53545223,0x43545353,0x54544173]:r['localized']=strings(d)
   token.append(r)
  if e[0]==BHAV:
   d=p.read(e)if d is None else d
   if 'Visitor Purchased'not in name(d)and bytes.fromhex('8f68a031')not in d:continue
   r=disassemble(d);r.update(tgi='%08X:%08X:%016X'%e[:3],sha256=hashlib.sha256(d).hexdigest())
   for node in r['nodes']:
    op=node['opcode'];node['operation']=names.get((e[1]if op>=0x1000 else 0x7FD46CD0,op),'primitive')
   uses.append(r)
  elif e[1]!=0x7FC12BFC:continue
  if d is not None:
   out=O/'raw/EP9'/('%08X_%08X_%016X.bin'%e[:3]);out.parent.mkdir(parents=True,exist_ok=True);out.write_bytes(d)
 (O/'visitor_purchase_token.json').write_text(json.dumps(dict(package=str(P),group='7FC12BFC',resources=token),ensure_ascii=False,indent=2),encoding='utf8')
 (O/'visitor_purchase_token_uses.json').write_text(json.dumps(uses,ensure_ascii=False,indent=2),encoding='utf8')
 print('Token resources:',len(token),'; token-using routines:',len(uses))
if __name__=='__main__':main()
