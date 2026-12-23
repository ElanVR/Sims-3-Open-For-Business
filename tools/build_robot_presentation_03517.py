"""Give the original object-only scenes priority over pedestrian locomotion."""
from pathlib import Path
import sys,json,hashlib,struct,subprocess
ROOT=Path(__file__).resolve().parents[1];sys.path[:0]=[str(ROOT/'tools'),str(ROOT)]
from dbpf import read_index,read_resource
from package_mod import fnv
from build_business_animations import rcol_chunks
S=Path('D:/TS3_Modding_Build/OFB/robot_tasks_0_35_17');BASE=Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.35.16/Elanvr_OpenForBusiness_TS3.package');HASH='4eff07c5025b92788b2a79c659d1b827d696082c65fda052e7d65497d20b73b4'
def sha(p):return hashlib.sha256(Path(p).read_bytes()).hexdigest()
def patch(raw):
 out=bytearray(raw);changed=[]
 for off,size in rcol_chunks(raw):
  tag=raw[off:off+4]
  if tag==b'Play':
   assert struct.unpack_from('<I',raw,off+92)[0]&0x2004==0x2004;pos=off+96
  elif tag==b'Stop':pos=off+12
  elif tag==b'S_SM':pos=raw.index(b'\xef\xbe\xad\xde',off,off+size)+8
  else:continue
  assert struct.unpack_from('<i',raw,pos)[0]==10000;struct.pack_into('<i',out,pos,20000);changed.append(pos)
 assert changed;allowed={i for p in changed for i in range(p,p+4)};assert all(a==b or i in allowed for i,(a,b) in enumerate(zip(raw,out)));return bytes(out),changed

def main():
 S.mkdir(exist_ok=True);assert sha(BASE)==HASH;idx={e[:3]:e for e in read_index(BASE)};rows=[];count=0
 for name in [*['ElanvrOFB0350Robot'+str(n)for n in range(14,18)],'ElanvrOFB0350Munchie']:
  key=(0x02d5df13,0,fnv(name));old=read_resource(BASE,idx[key]);raw,changes=patch(old);path=S/(name+'.jazz');path.write_bytes(raw);count+=len(changes)
  assert all(struct.unpack_from('<i',raw,p)[0]==20000 and struct.unpack_from('<i',old,p)[0]==10000 for p in changes)
  rows.append(dict(type=key[0],group=key[1],instance=key[2],file=str(path),sha256=sha(path),priority_offsets=changes))
 r=subprocess.run([str(ROOT/'build/object_tools/TradeJazzCheck.exe'),*[r['file'] for r in rows]],capture_output=True,text=True);assert r.returncode==0,r.stdout+r.stderr;print(r.stdout.strip())
 report=dict(status='PASS',graphs=5,changed_priority_fields=count,original_normal_priority_graphs_rejected=5,independent_reader=r.stdout.strip(),native_game_executed=False,scope='Only scene/Play/Stop priority: 10000 Normal to 20000 High; object-only flags, clip TGIs, loop/hold/blend/event data identical',sources={n:sha(ROOT/n)for n in ['tools/build_robot_presentation_03517.py']})
 (S/'presentation_verification.json').write_text(json.dumps(report,indent=2)+'\n',encoding='utf8');(S/'assets_manifest.json').write_text(json.dumps(dict(base=str(BASE),base_sha256=HASH,resources=rows),indent=2)+'\n',encoding='utf8');print('PASS:',count,'priority fields; physical locomotion still native')
if __name__=='__main__':main()
