"""Regenerate only the three JAZZ graphs whose entry routes changed."""
from pathlib import Path
import hashlib,json,sys
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B/'tools'),str(B)]
import build_clothing_animations as export
import build_trade_animations as trade
O=B/'local_ts3_clothing_animations'
def main():
 m=json.loads((O/'manifest.json').read_text(encoding='utf8'));resources={r['name']:r for r in m['resources']};changes=[]
 trade.OUT=O;trade.RESOURCES=[]
 for g in m['graphs']:
  if g['name'].startswith('ElanvrOFBFittingBoothPair'):entries=['FirstIn','SecondIn','FirstOut','SecondOut']
  elif g['name']=='ElanvrOFBClothingStepStoolChild':entries=['StepOn','StepOff']
  else:continue
  r=resources[g['name']];old=(O/r['file']).read_bytes();g['transitions']['Enter']=entries
  states={s:{a:resources[name]for a,name in roles.items()}for s,roles in g['states'].items()}
  export.state_graph(g['name'],g['actors'],states,g['transitions'])
  new=(O/r['file']).read_bytes();r['sha256']=hashlib.sha256(new).hexdigest()
  changes.append(dict(name=g['name'],previous_sha256=hashlib.sha256(old).hexdigest(),sha256=r['sha256'],entry_states=entries))
 if len(changes)!=3:raise ValueError('Expected two pair graphs and one stool graph')
 m['entry_route_fix']=changes;m['exporter_sha256']['build_clothing_animations.py']=hashlib.sha256((B/'tools/build_clothing_animations.py').read_bytes()).hexdigest()
 (O/'manifest.json').write_text(json.dumps(m,indent=2),encoding='utf8');print(json.dumps(changes,indent=2))
if __name__=='__main__':main()
