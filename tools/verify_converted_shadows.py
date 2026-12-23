"""Inspect ALL draw groups, including unskinned native drop-shadow groups."""
from pathlib import Path
import json,subprocess,hashlib
B=Path(__file__).resolve().parents[1]
def main():
 checks=0;models=[]
 for folder in ('local_ts3_restock_signs','local_ts3_open_closed','local_ts3_customer_bags'):
  directory=B/folder;manifest=json.loads((directory/'manifest.json').read_text())
  for resource in manifest['resources']:
   if resource['type'] not in (0x01661233,0x01d10f34):continue
   path=directory/resource['file'];assert hashlib.sha256(path.read_bytes()).hexdigest()==resource['sha256'];checks+=1
   data=json.loads(subprocess.check_output([str(B/'build/object_tools/RestockMeshTool.exe'),'inspect',str(path)],text=True));visible=0
   for chunk in data['chunks']:
    for mesh in chunk['meshes']:
     if mesh['shader']=='DropShadow':assert mesh['vertices']==0 and mesh['faces']==0;checks+=1
     else:assert mesh['vertices']>0 and mesh['faces']>0 and mesh['flags']&0x10==0;checks+=1;visible+=1
   assert visible==1;checks+=1;models.append(str(path.relative_to(B)))
 report=dict(assertions=checks,models=models,scope='Baked donor shadow groups disabled, donor ShadowCaster flag removed; native visible geometry preserved. Runtime appearance requires TS3.')
 (B/'build/converted_shadows_report.json').write_text(json.dumps(report,indent=2));print(json.dumps(dict(assertions=checks,models=len(models))))
if __name__=='__main__':main()
