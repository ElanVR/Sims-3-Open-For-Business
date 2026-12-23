from pathlib import Path
import json,hashlib,sys
B=Path(__file__).resolve().parents[1];sys.path.insert(0,str(B/'tools'))
from ts2_reader import Package
from ts2_anim import decode
O=B/'research/restaurant_completion/animations'
NAMES=['o2a-accessoryMenu-Rhand-pose','o2c-accessoryMenu-Rhand-pose','a-soc-talkLectureStrong-loop1xTalkIForbid','a-soc-talkLectureMild-loop2xListenYoureRight','c-soc-talkLectureMild-loop2xListenYoureRight','o-industrialStove-spiceShaker-lh']
def main():
 catalog=json.loads((B/'research/animations/ts2_catalog.json').read_text());rows=json.loads((O/'sources.json').read_text());packs={}
 for n in NAMES:
  r=next(r for r in catalog if r['name']==n+'_anim');p=packs.setdefault(r['package'],Package(r['package']));t=tuple(int(x,16)for x in r['tgi']);raw=p.read(next(e for e in p.entries if e[:3]==t))
  if hashlib.sha256(raw).hexdigest()!=r['sha256']:raise ValueError(n)
  file=n+'_anim.bin';(O/file).write_bytes(raw);rows=[a for a in rows if a['name']!=r['name']];a=decode(raw);rows.append(dict(r,file=file,duration_ms=a['duration_ms'],events=a['events']))
 (O/'sources.json').write_text(json.dumps(rows,indent=2));print('Original extra scenes:',len(NAMES))
if __name__=='__main__':main()
