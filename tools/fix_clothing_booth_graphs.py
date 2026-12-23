"""Permit the already-inside fitting handoff to enter SecondIn directly.

Rebuilds two JAZZ resources only, preserving all meshes, rigs and CLIPs.
"""
from pathlib import Path
import hashlib,json,sys
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B/'tools'),str(B)]
import build_clothing_animations as clothing
import build_trade_animations as trade
O=B/'local_ts3_clothing_animations'
def main():
 manifest=json.loads((O/'manifest.json').read_text(encoding='utf8'));before={r['name']:r['sha256']for r in manifest['resources']};trade.RESOURCES=list(manifest['resources']);resources={r['name']:r for r in trade.RESOURCES};updated=[]
 for graph in manifest['graphs']:
  if not graph['name'].startswith('ElanvrOFBFittingBoothPair'):updated.append(graph);continue
  states={phase:{actor:resources[name]for actor,name in roots.items()}for phase,roots in graph['states'].items()};transitions=dict(graph['transitions']);transitions['Enter']=['FirstIn','SecondIn']
  trade.RESOURCES[:]=[r for r in trade.RESOURCES if r['name']!=graph['name']]
  record=clothing.state_graph(graph['name'],graph['actors'],states,transitions);record.update({key:value for key,value in graph.items()if key not in record});record['inside_handoff']='Enter -> SecondIn; existing lead is already hidden inside; do not replay FirstIn';updated.append(record)
 manifest['resources']=trade.RESOURCES;manifest['graphs']=updated;manifest['exporter_sha256']['build_clothing_animations.py']=hashlib.sha256((B/'tools/build_clothing_animations.py').read_bytes()).hexdigest();manifest['booth_graph_fix_sha256']=hashlib.sha256(Path(__file__).read_bytes()).hexdigest()
 changed=[r['name']for r in trade.RESOURCES if r['sha256']!=before[r['name']]]
 if changed and set(changed)!={'ElanvrOFBFittingBoothPair','ElanvrOFBFittingBoothPairModern'}:raise ValueError('Unexpected resource edits: '+str(changed))
 (O/'manifest.json').write_text(json.dumps(manifest,indent=2),encoding='utf8');print('Booth transitions updated; changed resources:',changed)
if __name__=='__main__':main()
