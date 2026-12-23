from pathlib import Path
import json,hashlib
from ts2_reader import Package,BHAV,BCON,disassemble,constants,name,PRIMITIVES
BASE=Path(__file__).resolve().parents[1];OUT=BASE/'research/ts2'
GAME=Path(r'D:\SteamLibrary\steamapps\common\The Sims 2 Legacy Collection')
groups={0x7FFD6D58:'business_perks',0x7F4A60B2:'paintings_retail_example',0x7FDE81DC:'register',0x7F028F29:'customer_population',0x7FED29A2:'reporter',0x7FFA8BDF:'ticket_machine'}
versions={}
for pack in ('EP3','EP9'):
    p=Package(GAME/pack/'TSData/Res/Objects/objects.package');records=[];allnames={}
    for e in p.entries:
        if e[0]==BHAV:allnames[(e[1],e[2])]=name(p.read(e))
    for e in p.entries:
        if e[1]not in groups or e[0]not in (BHAV,BCON):continue
        d=p.read(e);r=disassemble(d)if e[0]==BHAV else constants(d)
        r.update(group=f'{e[1]:08X}',instance=f'{e[2]:X}',type=f'{e[0]:08X}',sha256=hashlib.sha256(d).hexdigest())
        records.append(r)
    versions[pack]={(r['type'],r['group'],r['instance']):r for r in records}
    lines=[]
    for r in records:
        lines+=['\n## '+r['name'],r['type']+':'+r['group']+':'+r['instance']]
        if 'values'in r:lines+=['BCON '+repr(r['values'])];continue
        for n in r['nodes']:
            op=n['opcode'];grp=int(r['group'],16)if op>=0x1000 else 0x7FD46CD0
            label=PRIMITIVES.get(op,'primitive undecoded')if op<0x100 else allnames.get((grp,op),'BHAV external / unresolved')
            lines.append(f"{n['index']:04d} 0x{op:04X} {label} T:{n['true']} F:{n['false']} operands:{n['operands']}")
    (OUT/f'{pack}_groups.json').write_text(json.dumps(records,indent=2,ensure_ascii=False),encoding='utf8')
    (OUT/f'{pack}_groups.txt').write_text('\n'.join(lines),encoding='utf8')
    print(pack,len(records),'resources',flush=True)
diff=[]
for tgi,a in versions['EP3'].items():
    b=versions['EP9'].get(tgi)
    if b is not None and b['sha256']!=a['sha256']:diff.append(dict(tgi=':'.join(tgi),name=a['name'],status='changed'))
(OUT/'EP9_overrides.json').write_text(json.dumps(diff,indent=2),encoding='utf8')
print(len(diff),'EP9 overrides')
