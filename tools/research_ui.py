"""Read-only inventory of original TS2 business interface resources."""
from pathlib import Path
from collections import Counter
import json,re,hashlib
from ts2_reader import Package
BASE=Path(__file__).resolve().parents[1]
GAME=Path(r'D:\SteamLibrary\steamapps\common\The Sims 2 Legacy Collection')
OUT=BASE/'research/ts2_ui';OUT.mkdir(parents=True,exist_ok=True)
reports=[]
for expansion in ('EP3','EP9'):
    path=GAME/expansion/'TSData/Res/UI/ui.package';package=Package(path)
    hits=[];errors=[];types=Counter(e[0]for e in package.entries)
    for e in package.entries:
        try:data=package.read(e)
        except Exception as error:errors.append(str(error));continue
        if not re.search(rb'business|wholesale|loyalty|employee|perk|shop.*rank',data,re.I):continue
        tgi=f'{e[0]:08X}_{e[1]:08X}_{e[2]:016X}'
        text=data.decode('utf8',errors='replace')
        textlike=b'<LEGACY'in data or b'<graph'in data or b'<window'in data or b'<object'in data
        (OUT/f'{expansion}_{tgi}.txt').write_text(text,encoding='utf8')
        excerpts=[text[max(0,m.start()-80):m.end()+130]for m in list(re.finditer(r'business|wholesale|loyalty|employee|perk',text,re.I))[:8]]
        hits.append({'tgi':tgi,'bytes':len(data),'xml_like':textlike,'sha256':hashlib.sha256(data).hexdigest(),'excerpts':excerpts})
    report={'expansion':expansion,'path':str(path),'sha256':hashlib.sha256(package.data).hexdigest(),'types':{f'{k:08X}':v for k,v in types.items()},'hits':hits,'errors':errors}
    reports.append(report);print(expansion,report['types'],'hits',len(hits),'errors',len(errors),flush=True)
    for hit in hits[:18]:print(hit['tgi'],hit['bytes'],hit['xml_like'],repr(hit['excerpts'][:1]),flush=True)
(OUT/'inventory.json').write_text(json.dumps(reports,ensure_ascii=False,indent=2),encoding='utf8')
