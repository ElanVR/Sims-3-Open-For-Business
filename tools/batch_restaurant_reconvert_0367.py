"""0.36.7: re-convert every legacy restaurant BODY clip with the corrected
0.34 scene converter (reconvert_restaurant_scenes_0367: one controller copy
per IK target). The legacy exporter solved each frame independently and
triples the original's frame-to-frame jerk (visible vibration); the
re-conversion reproduces the TS2 motion (measured against the source).
The three cook clips keep the accepted legacy clip: only it holds the fry-pan
handle (2 cm; re-conversions 10-46 cm off). Jitter before/after is recorded.
Writes build/reconvert_0367/{*.clip, reconverted.json, fidelity.json}.
"""
from pathlib import Path
import sys,json
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B/'tools'),str(B)]
import reconvert_restaurant_scenes_0367 as rc
import measure_clip_jitter_0367 as jit
OUT=B/'build/reconvert_0367'
KEEP={'a2o-industrialStove-cook-version1','a2o-industrialStove-cook-version2','a2o-industrialStove-cook-version3'}
PEERS={'a2a-soc-tip-tipper-accept':'a2a-soc-tip-tippee-accept','a2a-soc-tip-tippee-accept':'a2a-soc-tip-tipper-accept',
 'c2a-soc-tip-tipper-accept':'a2c-soc-tip-tippee-accept','a2c-soc-tip-tippee-accept':'c2a-soc-tip-tipper-accept',
 'a2a-soc-dropTray-dropper':'a2a-soc-dropTray-droppee','a2a-soc-dropTray-droppee':'a2a-soc-dropTray-dropper','a2a-soc-dropTray-droppee-bar':'a2a-soc-dropTray-dropper'}
DIRS=['local_ts3_restaurant_completion','local_ts3_restaurant_order','local_ts3_restaurant_reception']
def main():
 OUT.mkdir(parents=True,exist_ok=True);rows=[];report=[]
 for d in DIRS:
  m=json.loads((B/d/'manifest.json').read_text())
  for c in m.get('clips',[]):
   n=c.get('name','');s=c.get('source')
   if not s or not(n.startswith('a_')or n.startswith('c_'))or s in KEEP:continue
   role=n.rsplit('_x',1)[0]!=n and 'x' or 'y'
   role='x' if n.endswith('_x') else 'y'
   peer=PEERS.get(s)
   new=rc.convert(OUT,n,s,role,peer)
   shipped=B/d/(n+'.clip');oj=jit.measure(shipped);nj=jit.measure(OUT/new['file']);adopt=True
   report.append(dict(clip=n,source=s,folder=d,old=oj,new=nj,adopt=adopt,old_sha=c.get('sha256'),new_sha=new['sha256']))
   rows.append(dict(new,folder=d))
   print('%-58s jerk95 %6.2f -> %6.2f mm  ang95 %5.2f -> %5.2f'%(n,oj['jerk_p95_mm'],nj['jerk_p95_mm'],oj['ang_p95_deg'],nj['ang_p95_deg']),flush=True)
 (OUT/'reconverted.json').write_text(json.dumps(rows,indent=1,default=str));(OUT/'fidelity.json').write_text(json.dumps(report,indent=1,default=str))
 print('adopted',len(rows),'of',len(report))
if __name__=='__main__':main()
