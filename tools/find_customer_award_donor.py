"""Read-only native TS3 product-name lookup; extract only the certificate catalog."""
from pathlib import Path
import json,struct,sys
B=Path(__file__).resolve().parents[1];sys.path.insert(0,str(B));from package_mod import fnv
from dbpf import read_index,read_resource
root=Path('D:/The Sims 3 Ultimate Collection/The Sims 3/GameData/Shared/Packages');found=[];lookup=fnv('CertificateReward');indexes={}
for path in root.glob('*.package'):
 entries=read_index(path);indexes[path]=entries
 for e in entries:
  if e[0]!=0xf3a38370:continue
  raw=read_resource(path,e)
  if len(raw)<8:continue
  version,count=struct.unpack_from('<II',raw)
  if version!=1 or len(raw)!=8+count*16:continue
  for key,instance in struct.iter_unpack('<QQ',raw[8:]):
   if key==lookup:found.append((path,instance));print(path.name,hex(instance))
out=B/'research/customer_audit/native_award';out.mkdir(exist_ok=True)
for path,instance in found:
 for typ,ext in [(0x319e4f1d,'objd'),(0x02dc343f,'objk')]:
  for src,entries in sorted(indexes.items(),key=lambda pair:(pair[0].name.startswith('Delta'),pair[0].name)):
   for entry in entries:
    if entry[0]==typ and entry[2]==instance:(out/('CertificateReward.'+ext)).write_bytes(read_resource(src,entry));print(ext,src.name,entry[:3])
if found:(out/'source.json').write_text(json.dumps(dict(factory='CertificateReward',sources=[dict(path=str(p),instance=i)for p,i in found]),indent=2))
