"""Bring the three 0.19.0 extension graphs onto the approved finite blends.

Source is immutable installed 0.19.3. CLIPs, events and state contracts remain
byte-identical; native carry graphs are outside this patch.
"""
from pathlib import Path
import sys,json,hashlib,struct
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B),str(B/'tools')]
from dbpf import read_index,read_resource
from build_animation_transitions_0_17_5 import patch
OLD=Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.19.3/Elanvr_OpenForBusiness_TS3.package')
SHA='67e39b6cda49de0d69d0d06e741b77d9a6e4793b9943e5afe6bb92eeb830fa8b'
O=B/'local_ts3_clothing_transitions_0_19_4'
def main():
 assert hashlib.sha256(OLD.read_bytes()).hexdigest()==SHA
 old={e[:3]:read_resource(OLD,e)for e in read_index(OLD)};durations={}
 for (typ,group,key),raw in old.items():
  if typ!=0x6b20c4f3:continue
  start=12+struct.unpack_from('<I',raw,12)[0];dt,frames=struct.unpack_from('<fH',raw,start+16);durations[key]=(frames-1)*dt
 m=json.loads((B/'local_ts3_clothing_extensions/manifest.json').read_text(encoding='utf8'));rows=[];O.mkdir(exist_ok=True)
 for r in m['resources']:
  if r['type']!=0x02d5df13:continue
  raw=old[r['type'],r['group'],r['instance']];new,counts=patch(raw,durations);(O/r['file']).write_bytes(new)
  rows.append(dict(r,previous_sha256=hashlib.sha256(raw).hexdigest(),sha256=hashlib.sha256(new).hexdigest(),**counts))
 assert len(rows)==3
 (O/'manifest.json').write_text(json.dumps(dict(version='0.19.4',baseline_sha256=SHA,resources=rows,clips_changed=0,native_game_executed=False),indent=2),encoding='utf8')
 print('Clothing extension transition graphs:',len(rows))
if __name__=='__main__':main()
