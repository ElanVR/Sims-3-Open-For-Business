from pathlib import Path
import json,re,struct,hashlib
from ts2_reader import Package
from lua50_reader import Reader,listing
BASE=Path(__file__).resolve().parents[1]
GAME=Path(r'D:\SteamLibrary\steamapps\common\The Sims 2 Legacy Collection')
OUT=BASE/'research/ts2'
for pack in ('EP3','EP9'):
    p=Package(GAME/pack/'TSData/Res/ObjectScripts/ObjectScripts.package');records=[];names=[];errors=[]
    for e in p.entries:
        if e[0]not in (0x9012468A,0x9012468B):continue
        d=p.read(e);n=struct.unpack_from('<I',d,4)[0];name=d[8:8+n].decode('utf8',errors='replace');names.append(name)
        if not re.search('business|shop|loyalty|customer|employee|badge|perk|reward|ticket|salary|wholesale',name,re.I):continue
        try:
            result=Reader(d[8+n:]).read();records.append(dict(name=name,tgi=f'{e[0]:08X}:{e[1]:08X}:{e[2]:016X}',sha256=hashlib.sha256(d).hexdigest(),function=result))
        except Exception as ex:errors.append(dict(name=name,error=str(ex)))
    (OUT/f'{pack}_Lua_index.txt').write_text('\n'.join(names),encoding='utf8')
    (OUT/f'{pack}_Lua_disassembly.json').write_text(json.dumps(records,ensure_ascii=False,indent=2),encoding='utf8')
    lines=[]
    for r in records:lines+=['\n## '+r['name'],r['tgi']]+listing(r['function'])
    (OUT/f'{pack}_Lua_disassembly.txt').write_text('\n'.join(lines),encoding='utf8')
    (OUT/f'{pack}_Lua_report.json').write_text(json.dumps(dict(scripts=len(names),related=len(records),failures=errors),indent=2),encoding='utf8')
    print(pack,len(names),'scripts;',len(records),'related;',len(errors),'errors',errors[:3],flush=True)
