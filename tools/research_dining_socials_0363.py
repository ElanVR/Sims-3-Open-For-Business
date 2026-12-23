"""0.36.3 D1 research: read-only catalog of the original EP2 dining-chair socials.

Writes research/restaurant_parity_0363/d1/catalog.json: anim string tables,
BCON constants, the GUID objects created by Event - Animation, and every
Animate Sim / Animate Object node of each SubQueue routine.
"""
from pathlib import Path
import sys,json,struct,hashlib,glob
B=Path(__file__).resolve().parents[1];sys.path.insert(0,str(B/'tools'))
from ts2_reader import Package,BHAV,BCON,name,disassemble,constants
ROOT='D:/SteamLibrary/steamapps/common/The Sims 2 Legacy Collection/'
O=B/'research/restaurant_parity_0363/d1'
STR,OBJD,TTAB,TTAS,GLOB=0x53545223,0x4F424A44,0x54544142,0x54544173,0x474C4F42
GROUPS=[0x7F1FCAC0,0x7FECE1E3]
def strings(raw):
 if len(raw)<68:return {}
 fmt,n=struct.unpack_from('<HH',raw,64);pos=68;per={}
 if fmt!=0xFFFD:return {}
 for _ in range(n):
  lang=raw[pos];pos+=1;e=raw.index(b'\0',pos);s=raw[pos:e].decode('utf8','replace');pos=raw.index(b'\0',e+1)+1;per.setdefault(lang,[]).append(s)
 return per
def main():
 O.mkdir(parents=True,exist_ok=True);out={'packages':[],'groups':{}}
 pkgs=[p for p in sorted(glob.glob(ROOT+'EP*/TSData/Res/Objects/objects.package'))]
 for path in pkgs:
  p=Package(path);hit=False
  for e in p.entries:
   if e[1]not in GROUPS:continue
   hit=True;g=out['groups'].setdefault('%08X'%e[1],{'strings':{},'bcon':{},'bhav':{},'objd':[]});raw=p.read(e);h=hashlib.sha256(raw).hexdigest()
   if e[0]==STR:g['strings']['%04X'%e[2]]=dict(package=path,sha256=h,english=strings(raw).get(1,[]))
   elif e[0]==BCON:
    try:g['bcon']['%04X'%e[2]]=dict(name=name(raw),values=constants(raw),sha256=h)
    except Exception as ex:g['bcon']['%04X'%e[2]]=dict(name=name(raw),error=str(ex))
   elif e[0]==BHAV:
    try:d=disassemble(raw)
    except Exception as ex:d={'error':str(ex)}
    g['bhav']['%04X'%e[2]]=dict(name=name(raw),sha256=h,nodes=d.get('nodes',[]))
   elif e[0]==OBJD:g['objd'].append(dict(instance='%04X'%e[2],name=name(raw),guid='%08X'%struct.unpack_from('<I',raw,0x5C)[0]if len(raw)>0x60 else None,package=path))
  if hit:out['packages'].append(path)
 # Animate Sim (0x6A) / Animate Object (0x69) / New Object (0x2A) nodes of every routine
 for gk,g in out['groups'].items():
  g['animate']={}
  for bk,b in g['bhav'].items():
   rows=[]
   for n in b['nodes']:
    if n['opcode']in(0x69,0x6A,0x2A,0x71):
     op=bytes.fromhex(n['operands']);rows.append(dict(node=n['index'],opcode=n['opcode'],anim_index=struct.unpack_from('<H',op,0)[0],operands=n['operands']))
   if rows:g['animate'][bk]=dict(name=b['name'],nodes=rows)
 (O/'catalog.json').write_text(json.dumps(out,indent=1,ensure_ascii=False),encoding='utf8')
 for gk,g in out['groups'].items():print(gk,'strings',sorted(g['strings']),'bcon',len(g['bcon']),'bhav',len(g['bhav']),'objd',[(o['name'],o['guid'])for o in g['objd']])
if __name__=='__main__':main()
