"""0.36.3: extract additional original TS2 ANIMs into a NEW research folder.
Read-only on TS2 packages; never touches research/restaurant_completion."""
from pathlib import Path
import json,hashlib,sys
B=Path(__file__).resolve().parents[1];sys.path.insert(0,str(B/'tools'))
from ts2_reader import Package
from ts2_anim import decode
O=B/'research/restaurant_parity_0363/animations'
NAMES=['a2o-stove-simmer-start','a2o-stove-simmer-loopSeason','a2o-stove-simmer-loopStir','a2o-stove-simmer-loopTaste','a2o-stove-simmer-stop',
 'o2a-stove-simmer-onStove-utensilLargePot-pose','o2a-stove-simmer-utensilSpiceshaker-Lhand-pose','o2a-stove-simmer-utensilWoodenSpoon-Rhand-pose','o2a-stove-simmer-loopTaste-WoodenSpoon-anim']
def main(extra=()):
 O.mkdir(parents=True,exist_ok=True)
 catalog=json.loads((B/'research/animations/ts2_catalog.json').read_text());src=O/'sources.json';rows=json.loads(src.read_text())if src.exists()else[];packs={}
 for n in list(NAMES)+list(extra):
  r=next(r for r in catalog if r['name']==n+'_anim');p=packs.setdefault(r['package'],Package(r['package']));t=tuple(int(x,16)for x in r['tgi']);raw=p.read(next(e for e in p.entries if e[:3]==t))
  if hashlib.sha256(raw).hexdigest()!=r['sha256']:raise ValueError(n)
  file=n+'_anim.bin';(O/file).write_bytes(raw);rows=[a for a in rows if a['name']!=r['name']];a=decode(raw);rows.append(dict(r,file=file,duration_ms=a['duration_ms'],events=a['events']))
 src.write_text(json.dumps(rows,indent=2));print('0.36.3 original animations:',len(rows))
if __name__=='__main__':main(sys.argv[1:])
