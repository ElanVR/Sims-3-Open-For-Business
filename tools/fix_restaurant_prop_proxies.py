"""Repair five private VPXY slot links without regenerating meshes or motion."""
from pathlib import Path
import hashlib,json,subprocess
B=Path(__file__).resolve().parents[1];O=B/'local_ts3_restaurant_completion';T=B/'build/object_tools'
deps=['s3pi.Interfaces','s3pi.Helpers','s3pi.Settings','System.Custom','s3pi.GenericRCOLResource','s3pi.MeshChunks','s3pi.RCOLChunks']
subprocess.run([r'C:\Windows\Microsoft.NET\Framework\v4.0.30319\csc.exe','/nologo','/reference:System.Core.dll','/out:'+str(T/'RestaurantScenePhysicsTool.exe')]+['/reference:'+str(T/(d+'.dll'))for d in deps]+[str(B/'tools/RestaurantScenePhysicsTool.cs')],check=True)
m=json.loads((O/'manifest.json').read_text());changed=[]
for obj in m['objects']:
 label=obj['label'];file=label+'.vpxy';target=O/file;before=hashlib.sha256(target.read_bytes()).hexdigest()
 subprocess.run([str(T/'RestockMeshTool.exe'),'convert',str(B/'research/retail_0_6/native/NativeSign.vpxy'),str(O/(label+'.json')),str(target),f'{obj["model"]:016X}',f'{obj["texture"]:016X}','0','animated',str(O/(label+'.skin.json'))],check=True,capture_output=True)
 rslt=next(r for r in m['resources']if r['file']==label+'.rslt');tmp=O/(label+'.fixed.vpxy')
 subprocess.run([str(T/'RestaurantScenePhysicsTool.exe'),str(target),str(tmp),f'{rslt["instance"]:016X}'],check=True);target.write_bytes(tmp.read_bytes());tmp.unlink()
 after=hashlib.sha256(target.read_bytes()).hexdigest()
 for resources in [m['resources'],obj['resources']]:
  next(r for r in resources if r['file']==file)['sha256']=after
 changed.append(dict(file=file,before=before,after=after))
m['proxy_slot_fix']=dict(reason='Replace active native RSLT TGI; remove malformed appended ITG reference',resources=changed,in_game_tested=False)
(O/'manifest.json').write_text(json.dumps(m,indent=2));print(json.dumps(changed,indent=2))
