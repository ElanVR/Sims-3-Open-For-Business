"""Freeze the original megaphone assets and rally/assessment clips in isolated staging."""
from pathlib import Path
import sys,json,hashlib
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B/'tools'),str(B)]
from ts2_reader import Package
from ts2_anim import decode
O=Path('D:/TS3_Modding_Build/OFB/perk_interactions_0_33_4');A=O/'research/scene'
def main():
 A.mkdir(parents=True,exist_ok=True);records=[];cache={}
 for source in ['research/animations/ts2_catalog.json','research/shop_fixtures/scene_index.json']:
  for row in json.loads((B/source).read_text(encoding='utf8')):
   n=row['name'];low=n.lower()
   if 'megaphone'not in low and low not in ['a-assess_anim','a-attraction-scoperoom_anim']:continue
   path=row['package'];p=cache.get(path)
   if p is None:p=Package(path);cache[path]=p
   tgi=tuple(int(x,16)if isinstance(x,str)else x for x in row['tgi']);e=next(e for e in p.entries if e[:3]==tgi);raw=p.read(e);digest=hashlib.sha256(raw).hexdigest();assert 'sha256'not in row or digest==row['sha256']
   filename=n+'.bin'if not n.endswith('_anim')else n+'.bin';target=A/filename
   if target.exists():assert target.read_bytes()==raw
   else:target.write_bytes(raw)
   records.append(dict(name=n,file=filename,package=path,tgi=list(tgi),sha256=digest))
   if tgi[0]==0xfb00791e:
    anim=decode(raw);print(n,anim['duration_ms'],anim['events'])
 (A/'assets.json').write_text(json.dumps(records,indent=2),encoding='utf8');print('Preserved',len(records),'original assets.')
if __name__=='__main__':main()
