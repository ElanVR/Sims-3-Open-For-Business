"""Mipmapped BC3 swatches with independent RGBA readback and manifest hashes."""
from pathlib import Path
import sys,json,hashlib,io,struct
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B/'build/clothing_python'),str(B/'tools')]
from PIL import Image
import numpy as np
from compress_fixture_dds import encode
O=B/'local_ts3_catalog_repairs'
def main():
 m=json.loads((O/'manifest.json').read_text(encoding='utf8'));records=[];m['resources']=[r for r in m['resources']if r['type']!=0x00b2d882]
 for obj in m['objects']:
  for variant in obj['variants']:
   if not variant['png']:continue
   p=O/variant['png'];im=Image.open(p).convert('RGBA');out=p.with_suffix('.dds');data=out.read_bytes()if out.exists()and out.stat().st_mtime>=p.stat().st_mtime else encode(im);out.write_bytes(data);a=np.array(im);b=np.array(Image.open(io.BytesIO(data)).convert('RGBA'));visible=a[:,:,3]>0;error=np.abs(a[:,:,:3].astype(float)-b[:,:,:3].astype(float))[visible];alphaerror=np.abs(a[:,:,3].astype(float)-b[:,:,3].astype(float))
   if error.size and error.mean()>9:raise ValueError('RGB compression budget '+p.name)
   if alphaerror.mean()>3:raise ValueError('Alpha compression budget '+p.name)
   m['resources'].append(dict(type=0x00b2d882,group=0,instance=variant['texture'],file=out.name,sha256=hashlib.sha256(data).hexdigest(),previous_sha256=None));records.append(dict(file=out.name,size=list(im.size),rgb_error=float(error.mean())if error.size else 0,alpha_error=float(alphaerror.mean()),mips=struct.unpack_from('<I',data,28)[0]))
 (O/'manifest.json').write_text(json.dumps(m,indent=2,ensure_ascii=False),encoding='utf8');(B/'build/catalog_swatch_encoding.json').write_text(json.dumps(records,indent=2),encoding='utf8');print('Encoded',len(records),'original swatches; RGBA readback passed')
if __name__=='__main__':main()
