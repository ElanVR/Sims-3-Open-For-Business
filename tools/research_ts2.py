from pathlib import Path
import hashlib,json,re
from collections import Counter
from ts2_reader import Package,BHAV,BCON,name,disassemble,constants,PRIMITIVES

BASE=Path(__file__).resolve().parents[1]
GAME=Path(r'D:\SteamLibrary\steamapps\common\The Sims 2 Legacy Collection')
OUT=BASE/'research/ts2';OUT.mkdir(parents=True,exist_ok=True)
pattern=re.compile(r'business|employee|customer|loyalty|badge|talent|wholesale|restock|sale\s*-|sales\s*-|cash register|cashregister|ticket|robot|servo|toy|flower|salon|restaurant|perks|perk\s*-|price|buy\s*-|shopping|purchase',re.I)
reports=[]
for pack in ('EP3','EP9'):
  for folder,file in (('Objects','objects.package'),('ObjectScripts','ObjectScripts.package')):
    path=GAME/pack/'TSData/Res'/folder/file
    if not path.exists():continue
    p=Package(path);records=[];all_names=[];failures=[]
    for e in p.entries:
      if e[0] not in (BHAV,BCON):continue
      try:
        data=p.read(e);label=name(data)
        all_names.append(f'{e[0]:08X}:{e[1]:08X}:{e[2]:016X}\t{label}')
        if not pattern.search(label):continue
        result=disassemble(data) if e[0]==BHAV else constants(data)
        result.update(type=f'{e[0]:08X}',group=f'{e[1]:08X}',instance=f'{e[2]:016X}',resource_sha256=hashlib.sha256(data).hexdigest())
        records.append(result)
      except Exception as ex:failures.append({'tgi':str(e),'error':str(ex)})
    key=pack+'_'+folder
    (OUT/(key+'_index.tsv')).write_text('\n'.join(all_names),encoding='utf-8')
    (OUT/(key+'_disassembly.json')).write_text(json.dumps(records,ensure_ascii=False,indent=2),encoding='utf-8')
    lines=[]
    lookup={(r['group'],int(r['instance'],16)):r['name'] for r in records if r['type']==f'{BHAV:08X}'}
    for r in records:
      lines.append(f"\n## {r['name']}\n{r['type']}:{r['group']}:{r['instance']} SHA256 {r['resource_sha256']}")
      if 'values'in r:lines.append('BCON '+repr(r['values']));continue
      lines.append(f"BHAV {r['signature']} args={r['args']} locals={r['locals']} treeVersion={r['version']}")
      for n in r['nodes']:
        op=n['opcode'];target=PRIMITIVES.get(op,'primitive (undecoded)') if op<0x100 else lookup.get((r['group'],op),'BHAV call (external/unresolved)')
        lines.append(f"{n['index']:04d} 0x{op:04X} {target} T:{n['true']} F:{n['false']} operands:{n['operands']}")
    (OUT/(key+'_disassembly.txt')).write_text('\n'.join(lines),encoding='utf-8')
    report=dict(path=str(path),sha256=hashlib.sha256(p.data).hexdigest(),resources=len(p.entries),behaviors=len(all_names),matched=len(records),failures=failures)
    reports.append(report);print(key,{k:v for k,v in report.items() if k!='failures'},'failures',len(failures),flush=True)
(OUT/'inventory.json').write_text(json.dumps(reports,indent=2),encoding='utf-8')
