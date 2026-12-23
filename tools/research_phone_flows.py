"""Read-only interpretation of original phone/home-business/hiring control flows.

Raw disassembly is private research. Unresolved engine primitives stay unresolved.
"""
from pathlib import Path
import json
from ts2_reader import Package,BHAV,disassemble,name,PRIMITIVES
BASE=Path(__file__).resolve().parents[1]
GAME=Path(r'D:/SteamLibrary/steamapps/common/The Sims 2 Legacy Collection')
WANTED={
 (0x7FB06133,0x1006):'start_home',
 (0x7FD46CD0,0x528):'hire_employee',
 (0x7FD46CD0,0x4EF):'fair_wage',
 (0x7FA27AF4,0x1006):'phone_hire_test',
 (0x7FA27AF4,0x1008):'phone_hire',
 (0x7FA27AF4,0x1009):'phone_hire_here',
 (0x7FA27AF4,0x100C):'phone_hire_home',
 (0x7F028F29,0x1069):'open_close_sign_test',
}
def main():
 out=BASE/'research/ts2';out.mkdir(parents=True,exist_ok=True);report=[]
 for pack in ('EP3','EP9'):
  p=Package(GAME/pack/'TSData/Res/Objects/objects.package')
  names={(e[1],e[2]):name(p.read(e))for e in p.entries if e[0]==BHAV}
  for e in p.entries:
   if e[0]!=BHAV or (e[1],e[2])not in WANTED:continue
   flow=disassemble(p.read(e));flow.update(pack=pack,tgi=f'{e[0]:08X}:{e[1]:08X}:{e[2]:08X}',purpose=WANTED[e[1],e[2]])
   for node in flow['nodes']:
    op=node['opcode'];group=e[1]if op>=0x1000 else 0x7FD46CD0
    node['resolved_name']=PRIMITIVES.get(op,'ENGINE PRIMITIVE UNRESOLVED')if op<0x100 else names.get((group,op),'EXTERNAL BHAV UNRESOLVED')
   report.append(flow)
 (out/'phone_flow_disassembly.json').write_text(json.dumps(report,indent=2,ensure_ascii=False),encoding='utf8')
 for flow in report:
  calls=sorted({n['resolved_name']for n in flow['nodes']if n['opcode']>=0x100})
  print(flow['pack'],flow['purpose'],flow['name'],'nodes',len(flow['nodes']),'calls',calls)
if __name__=='__main__':main()
