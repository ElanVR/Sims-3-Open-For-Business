from pathlib import Path
import json
from ts2_reader import Package,disassemble,constants,BHAV,BCON,name
B=Path(__file__).resolve().parents[1]
p=Package('D:/SteamLibrary/steamapps/common/The Sims 2 Legacy Collection/EP9/TSData/Res/Objects/objects.package')
rows=[]
for e in p.entries:
 if e[0]not in(BHAV,BCON):continue
 if (e[1],e[2])not in [(0x7FD46CD0,0x142),(0x7FE69E23,0x2007),(0x7FA3147D,0x1002),(0x7F37475A,0x1003),(0x7F545E8D,0x2001),(0x7F9A625F,0x2001),(0x7FD05A1E,0x2002),(0x7F8A5209,0x2002),(0x7FB8B012,0x2014)]:continue
 data=constants(p.read(e))if e[0]==BCON else disassemble(p.read(e));data.update(type=e[0],group=e[1],instance=e[2]);rows.append(data);print(json.dumps(data))
(B/'research/customer_audit/quality_flows.json').write_text(json.dumps(rows,indent=2))
