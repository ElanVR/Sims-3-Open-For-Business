"""Read-only native CAS/locomotion references for the original crafted robots."""
from pathlib import Path
import json,subprocess,hashlib
from research_workbenches_0350 import B,O,dump
from dbpf import read_index,read_resource

ROOT=Path('D:/The Sims 3 Ultimate Collection')
def main():
 stage=O/'research/servo_native';libs=B/'build/object_tools';exe=libs/'WorkbenchCasMeshProbe0350.exe'
 refs=['s3pi.Interfaces','s3pi.Helpers','s3pi.GenericRCOLResource','s3pi.RCOLChunks','s3pi.MeshChunks','System.Custom']
 r=subprocess.run(['C:/Windows/Microsoft.NET/Framework/v4.0.30319/csc.exe','/nologo','/out:'+str(exe),'/reference:System.Web.Extensions.dll',*['/reference:'+str(libs/(n+'.dll'))for n in refs],str(B/'tools/WorkbenchCasMeshProbe0350.cs')],capture_output=True,text=True)
 assert r.returncode==0,r.stdout+r.stderr
 metadata=json.loads((stage/'donor_metadata.json').read_text(encoding='utf8'));wanted={(k['type'],k['group'],int(k['instance'],16))for p in metadata for k in p['keys']if k['type']==0x736884f1};files=[];records=[]
 paths=sorted(ROOT.glob('*/GameData/Shared/Packages/*Build*.package'))
 for depth in range(2):
  found=set()
  for path in paths:
   entries=read_index(path)
   for e in entries:
    if e[:3]not in wanted or e[5]==0xffffffff:continue
    raw=read_resource(path,e);target=stage/('%08X_%08X_%016X.bin'%e[:3]);target.write_bytes(raw);files.append(target);found.add(e[:3]);records.append(dict(package=str(path),key=list(e[:3]),file=str(target),sha256=hashlib.sha256(raw).hexdigest()))
  assert wanted<=found,('Unresolved native CAS keys',wanted-found)
  result=subprocess.run([str(exe),*map(str,files)],capture_output=True,text=True);assert result.returncode==0,result.stdout+result.stderr
  probed=json.loads(result.stdout);dump(stage/'mesh_metadata.json',probed)
  wanted={(k['type'],k['group'],int(k['instance'],16))for p in probed for chunk in p['chunks']for k in chunk.get('keys',[])if k['type']==0x015a1849}-found
  if not wanted:break
 dump(stage/'native_mesh_sources.json',records)
 for p in probed:
  for c in p['chunks']:print(Path(p['file']).stem,c['tag'],c.get('shader',''),c.get('vertices',''),len(c.get('keys',[])))
 # Native locomotion tuning is read rather than inventing a style name for
 # Route.Start. Keep all hits and their source hashes for the route adapter.
 hits=[]
 paths2=sorted(ROOT.glob('*/Game/Bin/Gameplay/GameplayData.package'))+sorted(ROOT.glob('*/GameData/Shared/Packages/*Build*.package'))
 for path in paths2:
  for e in read_index(path):
   if e[0]not in[0x0333406c,0x73e93eeb]or e[5]==0xffffffff:continue
   raw=read_resource(path,e)
   if b'BirdFlyAround'not in raw and b'Locomotion'not in raw:continue
   target=O/'research/robot_navigation'/('%08X_%08X_%016X.bin'%e[:3]);target.parent.mkdir(exist_ok=True);target.write_bytes(raw);hits.append(dict(package=str(path),key=list(e[:3]),file=str(target),sha256=hashlib.sha256(raw).hexdigest()))
 dump(O/'research/robot_navigation/native_tuning.json',hits);print('Locomotion tuning hits:',len(hits))
if __name__=='__main__':main()
