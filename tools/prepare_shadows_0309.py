from pathlib import Path
import sys,json,hashlib,shutil,subprocess,collections
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B),str(B/'tools')]
from dbpf import read_index,read_resource
O=Path('D:/TS3_Modding_Build/OFB/shadows_0_30_9')
def sha(p):return hashlib.sha256(Path(p).read_bytes()).hexdigest()
def main():
 for n in ['baseline','research','assets','candidate']:(O/n).mkdir(parents=True,exist_ok=True)
 base=Path('D:/TS3_Modding_Build/OFB/awning_rules_0_30_8/candidate/Elanvr_OpenForBusiness_TS3.package')
 assert sha(base)=='50d9033e8421decdba05cd9546fd7d1fb58b09325ef225525028c3e998ec4c59'
 if not (O/'baseline/Elanvr_OpenForBusiness_TS3.package').exists():
  shutil.copyfile(base,O/'baseline/Elanvr_OpenForBusiness_TS3.package')
  shutil.copyfile(B/'.project/current_resource_lock.json',O/'baseline/current_resource_lock.json')
  shutil.copytree('D:/TS3_Modding_Build/OFB/awning_rules_0_30_8/sources',O/'baseline',dirs_exist_ok=True)
 t=B/'build/object_tools'
 subprocess.run(['C:/Windows/Microsoft.NET/Framework/v4.0.30319/csc.exe','/nologo','/reference:System.Web.Extensions.dll','/reference:System.Core.dll','/out:'+str(t/'ShadowResourceTool0309.exe')]+['/reference:'+str(t/(n+'.dll'))for n in ['s3pi.Interfaces','s3pi.Helpers','s3pi.Settings','System.Custom','s3pi.GenericRCOLResource','s3pi.RCOLChunks','s3pi.MeshChunks']]+[str(B/'tools/ShadowResourceTool0309.cs')],check=True)
 lock=json.loads((O/'baseline/current_resource_lock.json').read_text(encoding='utf8'))
 rows=[r for r in lock['resources']if r['type']in [0x01661233,0x01d10f34]]
 paths=[]
 for r in rows:
  p=B/r['path'];assert sha(p)==r['sha256'];paths.append(str(p))
 (O/'research/current_paths.txt').write_text('\n'.join(paths),encoding='utf8')
 with (O/'research/current_models.jsonl').open('w',encoding='utf8')as f:subprocess.run([str(t/'ShadowResourceTool0309.exe'),'batch',str(O/'research/current_paths.txt')],stdout=f,check=True)
 native=Path('D:/The Sims 3 Ultimate Collection/The Sims 3/GameData/Shared/Packages/FullBuild0.package')
 index=read_index(native);selected=[]
 for e in index:
  if e[0]==0x01d10f34 and e[1]&0xffff in [0,1,2]and e[1]&0x10000:
   p=O/'research'/('native_%08X_%08X_%016X.rcol'%e[:3]);p.write_bytes(read_resource(native,e));selected.append(str(p))
   if len(selected)>=80:break
 (O/'research/native_paths.txt').write_text('\n'.join(selected),encoding='utf8')
 with (O/'research/native_models.jsonl').open('w',encoding='utf8')as f:subprocess.run([str(t/'ShadowResourceTool0309.exe'),'batch',str(O/'research/native_paths.txt')],stdout=f,check=True)
 current=[json.loads(s)for s in (O/'research/current_models.jsonl').read_text(encoding='utf8').splitlines()]
 print('Current resources',len(rows),'MODL',sum(r['type']==0x01661233 for r in rows))
 print('Shaders',collections.Counter(m['shader']for r in current for c in r['chunks']for m in c['meshes']or []))
 natives=[json.loads(s)for s in (O/'research/native_models.jsonl').read_text(encoding='utf8').splitlines()]
 print('Native shadow layouts',collections.Counter(str(m['layouts'])for r in natives for c in r['chunks']for m in c['meshes']or []))
 print('Native shadow shaders',collections.Counter(m['shader']for r in natives for c in r['chunks']for m in c['meshes']or []))
 for r in natives:
  if any(m['vrtf']!='(unset)'for c in r['chunks']for m in c['meshes']or []):print('Explicit shadow layout example',r['file']);break
if __name__=='__main__':main()
