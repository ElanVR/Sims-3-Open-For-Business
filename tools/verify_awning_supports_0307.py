"""Production placement plus independent readback of all 13 styles, both LODs."""
from pathlib import Path
import json,sys,subprocess,hashlib
import numpy as np
B=Path(__file__).resolve().parents[1];O=Path('D:/TS3_Modding_Build/OFB/awning_supports_0_30_7');T=O/'tests';sys.path[:0]=[str(B/'tools'),str(B)]
from localization_test_support_0300 import compiler_args

def sha(p):return hashlib.sha256(Path(p).read_bytes()).hexdigest()
def run(name,test,old=False):
 sources=[B/'tests/AwningRuntimeBoundary.cs']+[B/('src/'+s+'.cs')for s in ['AwningGrid','AwningBuilder','AwningCatalog']]+[B/test]
 if old:sources[2]=O/'baseline/src/AwningBuilder.cs'
 exe=T/(name+'.exe');args=compiler_args(['C:/Windows/Microsoft.NET/Framework/v3.5/csc.exe','/nologo','/out:'+str(exe),*map(str,sources)])
 r=subprocess.run(args,capture_output=True,text=True);assert r.returncode==0,r.stdout+r.stderr
 output=T/(name+'.csv');r=subprocess.run([str(exe),str(output)]+(['--export']if name=='BaselineGeometry0306'else[]),capture_output=True,text=True)
 return dict(exit_code=r.returncode,stdout=r.stdout,stderr=r.stderr,inputs={str(p):sha(p)for p in sources}),output

def distances(point,tri):
 # Closest point on each triangle: interior projection or an edge segment.
 a,b,c=tri[:,0],tri[:,1],tri[:,2];v=b-a;w=c-a;n=np.cross(v,w);nn=(n*n).sum(1);valid=nn>1e-16;a,b,c,v,w,n,nn=[x[valid]for x in [a,b,c,v,w,n,nn]]
 p=point-a;d=(p*n).sum(1)/nn;project=p-d[:,None]*n
 vv=(v*v).sum(1);ww=(w*w).sum(1);vw=(v*w).sum(1);pv=(project*v).sum(1);pw=(project*w).sum(1);den=vv*ww-vw*vw
 u=(pv*ww-pw*vw)/den;t=(pw*vv-pv*vw)/den;inside=(u>=0)&(t>=0)&(u+t<=1)
 result=np.where(inside,np.abs(d)*np.sqrt(nn),np.inf)
 for x,y in [(a,b),(b,c),(c,a)]:
  edge=y-x;f=((point-x)*edge).sum(1)/(edge*edge).sum(1);closest=x+np.clip(f,0,1)[:,None]*edge;result=np.minimum(result,np.linalg.norm(closest-point,axis=1))
 return float(result.min())

def main():
 result,csv=run('Supports0307','tests/AwningSupportTests0307.cs');assert result['exit_code']==0,result;print(result['stdout'].strip())
 old,_=run('Baseline0306','tests/AwningSupportTests0307.cs',True);assert old['exit_code']!=0 and 'new support layout version'in old['stderr'],old
 geometry_old,old_csv=run('BaselineGeometry0306','tests/AwningSupportTests0307.cs',True);assert geometry_old['exit_code']==0,geometry_old
 runtime,_=run('Runtime','tests/AwningRuntimeTests.cs');assert runtime['exit_code']==0,runtime;print(runtime['stdout'].strip())
 # Production positions are compared to independent current MODL/MLOD readers.
 manifest=json.loads((B/'local_ts3_commercial_objects/manifest.json').read_text(encoding='utf8'));extra=json.loads(Path('D:/TS3_Modding_Build/OFB/awning_tool_0_22_0/manifest.json').read_text(encoding='utf8'))
 lock=json.loads((O/'baseline/current_resource_lock.json').read_text(encoding='utf8'));ix={(r['type'],r['group'],r['instance']):r for r in lock['resources']};reader=Path('D:/TS3_Modding_Build/OFB/awning_orientation_0_27_1/research/AwningReadOnlyGeometry0271.exe');cache={};resources={}
 def geometry(s,piece,typ):
  key=s,piece,typ
  if key not in cache:
   if piece=='Isolated':obj=next(o for o in extra['additional_parts']if o['label']=='AwningTool'+str(s).zfill(2)+'Isolated')
   else:obj=next(o for o in manifest['objects']if o.get('style')==manifest['awning_styles'][s]and o.get('piece')==piece)
   row=ix[typ,0x18000001 if typ==0x01661233 else 0x18000000,obj['keys']['Model']];path=B/row['path'];assert sha(path)==row['sha256'];raw=json.loads(subprocess.check_output([str(reader),'geometry',str(path)],text=True));tri=[]
   for g in raw:
    v=np.array([a['position']for a in g['vertices']]);tri.extend(v[np.array(g['indices']).reshape(-1,3)])
   cache[key]=np.array(tri);resources[str(path)]=sha(path)
  return cache[key]
 contacts=[]
 for line in csv.read_text(encoding='utf8').splitlines():
  s,piece,turn,x,z=line.split(';');s=int(s);turn=int(turn);x,z=float(x),float(z)
  for _ in range(turn):x,z=-z,x # Undo native +Z to +X quarter turns.
  for typ in [0x01661233,0x01d10f34]:
   pole=geometry(s,'Pole',typ);tip=float(pole[:,:,1].max());roof=geometry(s,piece,typ);roof=roof[roof[:,:,1].min(1)>1]
   distance=distances(np.array([x,tip,z]),roof);assert distance<.055,(s,piece,typ,x,z,distance)
   contacts.append(dict(style=s,piece=piece,lod=hex(typ),offset=[x,z],tip_distance_m=distance))
 assert len(contacts)==286,len(contacts)
 old_contacts=[]
 for line in old_csv.read_text(encoding='utf8').splitlines():
  si,piece,turn,x,z=line.split(';');si=int(si);x,z=float(x),float(z)
  for _ in range(int(turn)):x,z=-z,x
  tip=geometry(si,'Pole',0x01661233)[:,:,1].max();d=distances(np.array([x,tip,z]),geometry(si,piece,0x01661233))
  old_contacts.append(dict(style=si,piece=piece,tip_distance_m=d))
 rejected=[r for r in old_contacts if r['tip_distance_m']>=.055]
 assert {r['style']for r in rejected}==set(range(13)),rejected
 # Make the old floating posts measurable without relying on a missing version field.
 before=[]
 for s in range(13):
  tri=geometry(s,'QCap',0x01661233);tip=geometry(s,'Pole',0x01661233)[:,:,1].max();d=distances(np.array([.5,tip,.5]),tri)
  before.append(dict(style=s,old_grid_corner_distance_m=d))
 assert before[2]['old_grid_corner_distance_m']>.2,before[2]
 # UI and localization must stay byte exact from the user-confirmed 0.30.6.
 for n in ['AwningToolUI','AwningSceneInput','AwningMarker','OFBLocalization','OFBLayoutLocalization','AwningCatalog']:
  assert (B/'src'/(n+'.cs')).read_bytes()==(O/'baseline/src'/(n+'.cs')).read_bytes(),n
 profiles=O/'support_profiles.json';measure=B/'tools/measure_awning_supports_0307.py'
 report=dict(status='PASS',version='0.30.7',production=result,negative_control=old,old_geometry_export=geometry_old,old_geometry_rejections=rejected,runtime=runtime,contacts=contacts,old_corner_distances=before,max_tip_distance_m=max(r['tip_distance_m']for r in contacts),resources=resources,inputs={str(Path(__file__)):sha(__file__),str(profiles):sha(profiles),str(measure):sha(measure)},reader=dict(path=str(reader),sha256=sha(reader)),native_game_executed=False)
 (O/'verification.json').write_text(json.dumps(report,indent=2),encoding='utf8');print('PASS 286 contacts, both LODs / all 13 styles; exact old-builder negative control; UI and localization unchanged')
if __name__=='__main__':main()
