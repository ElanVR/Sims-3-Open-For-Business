"""Encode only the new commercial atlases as mipmapped native BC3/DXT5.

Pillow 11 ignores pixel_format while writing DDS; load the pinned isolated
Pillow 12 encoder instead. It never changes source PNGs, other objects or rigs.
"""
import io,json,struct,sys,hashlib
from pathlib import Path
B=Path(__file__).resolve().parents[1]
sys.path.insert(0,str(B/'build/clothing_python'))
import PIL
from PIL import Image
import numpy as np
O=B/'local_ts3_shop_fixtures'
def encode(image):
 frames=[];header=None;w,h=image.size
 for level in range(max(w,h).bit_length()):
  size=(max(1,w>>level),max(1,h>>level));mip=image if level==0 else image.resize(size,Image.Resampling.LANCZOS)
  stream=io.BytesIO();mip.save(stream,format='DDS',pixel_format='DXT5');raw=stream.getvalue()
  if raw[84:88]!=b'DXT5' or len(raw)!=128+max(1,(size[0]+3)//4)*max(1,(size[1]+3)//4)*16:raise ValueError('Pinned encoder did not produce native DXT5 blocks')
  if header is None:header=bytearray(raw[:128])
  frames.append(raw[128:])
 struct.pack_into('<I',header,8,struct.unpack_from('<I',header,8)[0]|0x20000)
 struct.pack_into('<I',header,28,len(frames));struct.pack_into('<I',header,108,0x401008)
 return bytes(header)+b''.join(frames)
def main():
 if not PIL.__version__.startswith('12.'):raise RuntimeError('Install isolated Pillow==12.0.0 in build/clothing_python; do not change global Python packages')
 manifest=json.loads((O/'manifest.json').read_text(encoding='utf8'));records=[]
 for resource in manifest['resources']:
  if resource['type']!=0x00b2d882:continue
  target=O/resource['file'];source=Image.open(target.with_suffix('.png')).convert('RGBA');raw=encode(source);decoded=Image.open(io.BytesIO(raw)).convert('RGBA')
  original=np.array(source);actual=np.array(decoded);visible=original[:,:,3]>0;error=np.abs(original[:,:,:3].astype(float)-actual[:,:,:3].astype(float))[visible]
  if error.mean()>8:raise ValueError('Commercial atlas compression exceeded colour error budget')
  target.write_bytes(raw);resource['sha256']=hashlib.sha256(raw).hexdigest();records.append(dict(file=target.name,dimensions=list(source.size),bytes=len(raw),mips=struct.unpack_from('<I',raw,28)[0],mean_rgb_error=float(error.mean())))
 byfile={r['file']:r for r in manifest['resources']}
 for obj in manifest['objects']:
  for resource in obj['resources']:resource.update(byfile[resource['file']])
 manifest['texture_encoding']='Native DXT5/BC3 with full mip chains; dimensions unchanged; isolated Pillow 12.0.0 encoder.'
 (O/'manifest.json').write_text(json.dumps(manifest,indent=2,ensure_ascii=False),encoding='utf8')
 report=dict(status='PASS',pillow=PIL.__version__,textures=records,compressed_bytes=sum(r['bytes']for r in records));(B/'build/fixture_dds_audit.json').write_text(json.dumps(report,indent=2),encoding='utf8');print(json.dumps(report))
if __name__=='__main__':main()
