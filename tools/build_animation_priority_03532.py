"""Apply only the accepted salon body-priority flag correction to five graphs."""
from pathlib import Path
import sys,json,hashlib,struct
ROOT=Path(__file__).resolve().parents[1];sys.path[:0]=[str(ROOT/'tools'),str(ROOT)]
from dbpf import read_index,read_resource
from package_mod import fnv
from verify_salon_priority_02810 import body_nodes,h
S=Path('D:/TS3_Modding_Build/OFB/animation_priority_0_35_32');BASE=Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.35.31/Elanvr_OpenForBusiness_TS3.package');BASE_HASH='9dde402c6a4696397b18293ed392878dc9ef16704b75ebf93a858be1f66ce2fb'
def sha(raw):return hashlib.sha256(raw).hexdigest()
def main():
 assert sha(BASE.read_bytes())==BASE_HASH;out=S/'assets';out.mkdir(exist_ok=True);idx={e[:3]:e for e in read_index(BASE)};rows=[]
 for name in ['ElanvrOFB0352ServoRepair','ElanvrOFB0352ServoFault','ElanvrOFBWorkbenchToys','ElanvrOFBWorkbenchFlowers','ElanvrOFBWorkbenchRobotics']:
  key=0x02d5df13,0,fnv(name);raw=read_resource(BASE,idx[key]);patched=bytearray(raw);body=[n for n in body_nodes(raw)if n['role_hash']in [h('x'),h('y')]]
  for n in body:
   assert n['flags']==0x8005 and n['priority']==10000;struct.pack_into('<I',patched,n['absolute_offset'],n['flags']&~4)
  file=name+'.jazz';(out/file).write_bytes(patched);rows.append(dict(name=name,type=key[0],group=0,instance=key[2],file=file,sha256=sha(patched),previous_sha256=sha(raw),changed_offsets=[n['absolute_offset']for n in body],body_plays=len(body)))
 assert sum(r['body_plays']for r in rows)==65
 (S/'assets_manifest.json').write_text(json.dumps(dict(version='0.35.32',base=str(BASE),base_sha256=BASE_HASH,resources=rows),indent=2)+'\n');print('5 Jazz graphs, 65 body flag bytes; no clips changed')
if __name__=='__main__':main()
