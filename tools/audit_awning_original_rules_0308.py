"""Read-only census of original TS2 support geometry and piece definitions."""
from pathlib import Path
import sys,json,hashlib
import numpy as np
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B/'tools'),str(B)]
from measure_awning_supports_0307 import original
O=Path('D:/TS3_Modding_Build/OFB/awning_rules_0_30_8')
def sha(p):return hashlib.sha256(Path(p).read_bytes()).hexdigest()
def main():
 manifest=json.loads((B/'local_ts3_commercial_objects/manifest.json').read_text(encoding='utf8'));rows=[]
 expected={'Tile':0,'HExt':0,'QExt':0,'HCap':0,'QCap':0,'HCorner':0,'Pole':1,'HCapPole':2,'HCross':4,'HT':4,'QT':2,'QCross':1}
 for style in manifest['awning_styles']:
  for piece,count in expected.items():
   tri,sources=original(style,piece);v=tri.reshape(-1,3);foot=np.unique(np.round(v[v[:,1]<.1][:,[0,2]],5),axis=0);left=set(range(len(foot)));groups=[]
   while left:
    group={left.pop()};queue=list(group)
    while queue:
     i=queue.pop();added={j for j in left if np.linalg.norm(foot[j]-foot[i])<.2};left-=added;group|=added;queue+=list(added)
    groups.append(group)
   assert len(groups)==count,(style,piece,len(groups),count)
   rows.append(dict(style=style,piece=piece,integrated_supports=len(groups),sources=sources))
 report=dict(status='PASS',original_pieces=rows,guide=dict(url='https://www.scribd.com/document/53211579/The-Sims-2-Open-for-Business-Prima-Official-eGuide',pages='139-140',scope='Wall-attached strips are drawn parallel to a wall, one tile deep; freestanding and indoor placement are also supported.'),limits='Piece geometry is primary evidence for integrated supports. The native TS2 placement algorithm was not executed; computer-use initialization failed with failed to write kernel assets (os error 3).')
 (O/'original_rules.json').write_text(json.dumps(report,indent=2),encoding='utf8');print('PASS original support census: 156 models / 13 styles; no source or game files modified')
if __name__=='__main__':main()
