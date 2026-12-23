"""Preserve every stream byte; repair the native resource aliases of referenced buffers."""
from pathlib import Path
import json,sys,struct,subprocess
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B),str(B/'tools')]
from prepare_shadow_streams_0311 import O,sha,stream_contract
def main():
 report=json.loads((O/'research/stream_contract.json').read_text(encoding='utf8'));assert report['status']=='MISMATCH_CONFIRMED'
 rows=[];commands=[];lock=json.loads((O/'baseline/current_resource_lock.json').read_text(encoding='utf8'));by={(r['type'],r['group'],r['instance']):r for r in lock['resources']}
 template=B/'research/retail_0_6/native/01D10F34_18010000_0000000018D0EFEE.bin';assert sha(template)=='783a2717c594701f52034f5f476803862a44d02c9afa5caef4dbfc2aeb70c291'
 factory=O/'factory';factory.mkdir(exist_ok=True)
 for row in report['current']:
  p=B/row['path'];assert sha(p)==row['sha256'];old=p.read_bytes();new=bytearray(old);fixes=[]
  assert len(row['streams'])==1
  for s in row['streams']:
   assert s['flags']==0x50 and s['vertex_format']==0
   for name,wanted,previous in [('vertex',0x0229684b,0x01d0e6fb),('index',0x0229684f,0x01d0e70f)]:
    active=s[name];offset=20+16*active['chunk']+8;assert struct.unpack_from('<I',old,offset)[0]==active['type']==previous
    struct.pack_into('<I',new,offset,wanted);fixes.append(dict(role=name,chunk=active['chunk'],offset=offset,before=previous,after=wanted))
  k=row['key'];filename='%08X_%08X_%016X.rcol'%tuple(k);dest=O/'assets'/filename;dest.write_bytes(new)
  rows.append(dict(type=k[0],group=k[1],instance=k[2],file=str(dest.relative_to(O)),size=len(new),sha256=sha(dest),previous_path=row['path'],previous_sha256=row['sha256'],fixes=fixes))
  sourcekey=(0x01d10f34,0x18000000,k[2])if k[1]==0x18010000 else(0x01661233,0x18000001,k[2]);source=B/by[sourcekey]['path'];commands.append('|'.join([str(source),str(template),str(factory/filename),f'{k[2]:016X}',f'{k[1]:08X}']))
 assert len(rows)==490
 (O/'assets_manifest.json').write_text(json.dumps(dict(version='0.30.11',baseline_sha256=lock['package_sha256'],resources=rows,changed_shadow_buffers=980,visible_resources_changed=0),indent=2),encoding='utf8')
 # Independently exercise the corrected factory, including both distances of every model.
 t=B/'build/object_tools';subprocess.run(['C:/Windows/Microsoft.NET/Framework/v4.0.30319/csc.exe','/nologo','/reference:System.Web.Extensions.dll','/reference:System.Core.dll','/out:'+str(t/'ShadowResourceTool0311.exe')]+['/reference:'+str(t/(n+'.dll'))for n in ['s3pi.Interfaces','s3pi.Helpers','s3pi.Settings','System.Custom','s3pi.GenericRCOLResource','s3pi.RCOLChunks','s3pi.MeshChunks']]+[str(B/'tools/ShadowResourceTool0311.cs')],check=True)
 batch=O/'research/factory_commands.txt';batch.write_text('\n'.join(commands),encoding='utf8');subprocess.run([str(t/'ShadowResourceTool0311.exe'),'shadow-batch',str(batch)],check=True)
 for row in rows:assert (factory/Path(row['file']).name).read_bytes()==(O/row['file']).read_bytes(),row['file']
 p=B/'modules/core/lifecycle/Bootstrap.cs';s=p.read_text(encoding='utf8');assert s.count('0.30.10')==2;p.write_text(s.replace('0.30.10','0.30.11'),encoding='utf8')
 print(json.dumps(dict(shadows=490,active_buffer_types_repaired=980,factory_exact_reproductions=490,visible_geometry_changed=False)))
if __name__=='__main__':main()
