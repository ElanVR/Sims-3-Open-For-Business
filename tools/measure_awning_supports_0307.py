"""Read original CRES/GMDC and current LODs; no asset exporter is executed."""
from pathlib import Path
import sys,json,hashlib,subprocess
import numpy as np
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B/'tools'),str(B)]
O=Path('D:/TS3_Modding_Build/OFB/awning_supports_0_30_7')
import build_commercial_objects as C
from build_trade_objects import skeleton
from animation_retarget import rotate,COORDINATES
from package_mod import fnv

def sha(p):return hashlib.sha256(Path(p).read_bytes()).hexdigest()
def original(style,piece):
 stem=style+piece;rig,_=skeleton(C.original(stem+'_cres'));pos,rot=rig.world(rig.bind())[rig.names[0]]
 assert np.linalg.norm(pos)<1e-5 and abs(rot[3])>.99999,(stem,pos,rot)
 groups=C.subsets(stem+'_tslocator_gmdc','root_rot');tri=[]
 for g in groups:
  v=np.array([rotate(COORDINATES,rotate(rot,np.array(v))+pos)for v in g['vertices']]);tri.extend(v[np.array(g['faces'])])
 return np.array(tri),[dict(path=str(p),sha256=sha(p))for p in [C.original(stem+'_cres'),C.original(stem+'_tslocator_gmdc')]]
def section_center(tri,height,sign):
 # Intersect the corner's diagonal brace with the plane at the pole's tip.
 # The widest non-degenerate positive interval is its solid beam section.
 values=[]
 for a,b,c in tri:
  v,w=b-a,c-a;matrix=np.array([[v[1],w[1]],[v[0]-sign*v[2],w[0]-sign*w[2]]])
  if abs(np.linalg.det(matrix))<1e-9:continue
  u,t=np.linalg.solve(matrix,[height-a[1],sign*a[2]-a[0]])
  if u>=-1e-5 and t>=-1e-5 and u+t<=1.00001:
   z=(a+u*v+t*w)[2]
   if 0<z<=.501:values.append(float(z))
 unique=[]
 for value in sorted(values):
  if not unique or value-unique[-1]>5e-5:unique.append(value)
 assert unique
 if len(unique)==1:return unique[0],unique
 i=max(range(len(unique)-1),key=lambda i:unique[i+1]-unique[i]);return (unique[i]+unique[i+1])/2,unique

def cap_center(tri,height,x):
 values=[]
 for a,b,c in tri:
  v,w=b-a,c-a;matrix=np.array([[v[1],w[1]],[v[0],w[0]]])
  if abs(np.linalg.det(matrix))<1e-9:continue
  u,t=np.linalg.solve(matrix,[height-a[1],x-a[0]])
  if u>=-1e-5 and t>=-1e-5 and u+t<=1.00001:values.append(float((a+u*v+t*w)[2]))
 unique=[]
 for value in sorted(values):
  if not unique or value-unique[-1]>5e-5:unique.append(value)
 assert unique
 # Separate the back beam from the front beam; never average across the void.
 start=len(unique)-1
 while start>0 and unique[start]-unique[start-1]<.1:start-=1
 front=unique[start:]
 if len(front)==1:return front[0],unique
 i=max(range(len(front)-1),key=lambda i:front[i+1]-front[i]);return (front[i]+front[i+1])/2,unique

def main():
 manifest=json.loads((B/'local_ts3_commercial_objects/manifest.json').read_text(encoding='utf8'));rows=[]
 for style in manifest['awning_styles']:
  meshes={};sources=[]
  for piece in ['Pole','HCap','HCapPole','QCap','HCorner']:
   meshes[piece],src=original(style,piece);sources+=src
  height=float(meshes['Pole'][:,:,1].max());v=meshes['HCapPole'].reshape(-1,3);feet=v[v[:,1]<.1]
  left=feet[feet[:,0]<0];right=feet[feet[:,0]>0];a=(left.min(0)+left.max(0))/2;b=(right.min(0)+right.max(0))/2
  assert abs(a[0]+b[0])<1e-4 and abs(a[2]-b[2])<1e-4
  width=float(b[0]);cap_z,cap_sections=cap_center(meshes['HCap'],height,width);hcap=meshes['HCap'];lo=float(hcap[:,:,2].min());hi=float(hcap[:,:,2].max())
  isolated_z=(cap_z-lo)*.5/(hi-lo)
  q,qs=section_center(meshes['QCap'],height,1);corner,cs=section_center(meshes['HCorner'],height,-1)
  profile=[round(n,6)for n in [width,cap_z,isolated_z,q,corner]]
  rows.append(dict(style=style,profile=profile,pole_tip_height=height,qcap_section=qs,hcorner_section=cs,hcap_section=cap_sections,sources=sources))
 result=dict(status='MEASURED',profiles=rows,notes=['Cap support width is measured from HCapPole; depth comes from HCap beam section, since these are different meshes.','Isolated applies the existing HCap stretch/mirror to those same feet.','Corner positions are inferred from original beam sections at the unmodified pole-tip height.','These measurements are not a capture of the TS2 native placement algorithm.'])
 (O/'support_profiles.json').write_text(json.dumps(result,indent=2),encoding='utf8')
 for r in rows:print(r['style'],r['profile'])
if __name__=='__main__':main()
