"""Change only the serialized carry actor definition to match runtime binding."""
from pathlib import Path
import hashlib,json,struct,sys
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B/'tools'),str(B)]
from build_business_animations import rcol_chunks
from s3py.helpers import FNV32
O=B/'local_ts3_clothing_animations'
def main():
 p=O/'ClothingParcelCarry.jazz';before=p.read_bytes();raw=bytearray(before);changes=0
 for offset,length in rcol_chunks(raw):
  if raw[offset:offset+4]==b'S_AD'and struct.unpack_from('<I',raw,offset+8)[0]==FNV32.hash('trashpile'):
   struct.pack_into('<I',raw,offset+8,FNV32.hash('trashbag'));changes+=1
 if changes!=1:raise ValueError('Expected one original native trashpile actor')
 p.write_bytes(raw);m=json.loads((O/'manifest.json').read_text(encoding='utf8'))
 for r in m['resources']:
  if r['file']==p.name:r['sha256']=hashlib.sha256(raw).hexdigest()
 m['carry_actor_fix']=dict(previous_sha256=hashlib.sha256(before).hexdigest(),previous_actor='trashpile',runtime_actor='trashbag',changed_actor_definitions=1,bytes_changed=sum(a!=b for a,b in zip(before,raw)),script_contract='ClothingParcel.CustomCarryGraphObjectName')
 m['exporter_sha256']['build_clothing_animations.py']=hashlib.sha256((B/'tools/build_clothing_animations.py').read_bytes()).hexdigest()
 (O/'manifest.json').write_text(json.dumps(m,indent=2),encoding='utf8');print(json.dumps(m['carry_actor_fix']))
if __name__=='__main__':main()
