"""Prepare price-only changes. Never rebuild approved objects/animations."""
from pathlib import Path
import json,hashlib,subprocess,sys,struct
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B),str(B/'tools')]
from dbpf import read_index,read_resource
OLD=Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.18.0/Elanvr_OpenForBusiness_TS3.package')
SHA='f156eb5aeb3590743cde0543cfac580e249808c26408e0b6507f9214cbe0450c'
def digest(p):return hashlib.sha256(p.read_bytes()).hexdigest()
def main():
 if digest(OLD)!=SHA:raise ValueError('Asset baseline changed')
 directory=B/'build/object_tools';exe=directory/'ClothingPriceTool.exe'
 subprocess.run([r'C:\Windows\Microsoft.NET\Framework\v4.0.30319\csc.exe','/nologo','/reference:System.Web.Extensions.dll',f'/reference:{directory}/s3pi.CatalogResource.dll',f'/reference:{directory}/s3pi.Interfaces.dll',f'/out:{exe}',str(B/'tools/ClothingPriceTool.cs')],check=True)
 original={e[:3]:read_resource(OLD,e)for e in read_index(OLD)};out=B/'local_ts3_clothing_catalog_0_19_0';out.mkdir(exist_ok=True);resources=[]
 manifest=json.loads((B/'local_ts3_clothing_objects/manifest.json').read_text(encoding='utf8'))
 for label in ['ClothingRack','ClothingDressRack']:
  obj=next(o for o in manifest['objects']if o['label']==label);key=(0x319e4f1d,0,obj['keys']['OBJD']);raw=original[key];source=B/'build'/(label+'_0180.objd');source.write_bytes(raw);target=out/(label+'.objd');subprocess.run([str(exe),str(source),str(target)],check=True)
  actual=target.read_bytes();changed=[n for n,(a,b)in enumerate(zip(raw,actual))if a!=b]
  if len(raw)!=len(actual)or not changed:raise ValueError('Unexpected OBJD serialization')
  offset=next((p for p in range(max(0,min(changed)-3),min(changed)+1)if raw[p:p+4]==struct.pack('<f',3000)and actual[p:p+4]==struct.pack('<f',2500)and all(p<=n<p+4 for n in changed)),None)
  if offset is None:raise ValueError('Changed fields other than the four-byte price')
  resources.append(dict(type=key[0],group=key[1],instance=key[2],file=target.name,sha256=digest(target),previous_sha256=hashlib.sha256(raw).hexdigest(),price_offset=offset,previous_price=3000,price=2500))
 (out/'manifest.json').write_text(json.dumps(dict(resources=resources,baseline_sha256=SHA),indent=2),encoding='utf8');print('Prepared two price-only catalog corrections')
if __name__=='__main__':main()
