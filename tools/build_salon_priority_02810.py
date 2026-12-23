"""Patch only x/y Play priority inheritance in frozen salon JAZZ resources."""
from pathlib import Path
import hashlib,json,struct,sys
B=Path(__file__).resolve().parents[1];O=Path('D:/TS3_Modding_Build/OFB/salon_staff_0_28_10')
sys.path[:0]=[str(B),str(B/'tools')]
from dbpf import read_index,read_resource
from build_business_animations import rcol_chunks
from build_animation_transitions_0_17_5 import play_offset
from package_mod import fnv
BASELINE_SHA256='98ef08294743a540b2a2c93cc20e0cf22fe58b3aa35134d5e3bd6ebc8e26df24'
def sha(raw):return hashlib.sha256(raw).hexdigest()
def h32(name):
 value=0x811c9dc5
 for c in name.lower().encode():value=((value*0x01000193)^c)&0xffffffff
 return value
def main():
 manifest=json.loads((O/'manifest.json').read_text());baseline=Path(manifest['baseline']['package'])
 assert manifest['version']=='0.28.10' and manifest['baseline']['version']=='0.28.9'
 assert sha(baseline.read_bytes())==manifest['baseline']['sha256']==BASELINE_SHA256
 entries=read_index(baseline);assert len(entries)==4161
 out=O/'animations';out.mkdir(exist_ok=True);before=out/'before';before.mkdir(exist_ok=True);rows=[]
 for name in ('ElanvrOFBSalonMakeover','ElanvrOFBSalonMakeoverChild'):
  key=(0x02d5df13,0,fnv(name));entry,=[e for e in entries if e[:3]==key];raw=read_resource(baseline,entry);new=bytearray(raw);chunks=rcol_chunks(raw)
  roles={i:struct.unpack_from('<I',raw,p+8)[0] for i,(p,n) in enumerate(chunks) if raw[p:p+4]==b'S_AD'};changed=[]
  for index,(p,n) in enumerate(chunks):
   node=raw[p:p+n]
   if node[:4]!=b'Play':continue
   x=play_offset(node);actor=struct.unpack_from('<I',node,x+28)[0]&0x0fffffff
   if roles[actor] not in (h32('x'),h32('y')):continue
   flags,priority=struct.unpack_from('<II',node,x);assert flags==5 and priority==10000
   struct.pack_into('<I',new,p+x,flags&~4);changed.append(dict(chunk=index,offset=p+x,actor='x' if roles[actor]==h32('x') else 'y',old_flags=flags,new_flags=flags&~4,stored_priority=priority))
  assert len(changed)==18
  path=out/(name+'.jazz');old=before/path.name;assert not path.exists() and not old.exists(),'Use a new stage; do not overwrite resources'
  old.write_bytes(raw);path.write_bytes(new)
  rows.append(dict(type=key[0],group=key[1],instance=key[2],file=path.relative_to(O).as_posix(),sha256=sha(new),size=len(new),before=old.relative_to(O).as_posix(),previous_sha256=sha(raw),body_nodes=changed))
 report=dict(version='0.28.10',candidate=True,baseline_sha256=BASELINE_SHA256,resources=rows,changed_resources=2,changed_body_plays=36,clips_changed=0,objects_changed=0,scope='Clear only OverridePriority0x4 on private salon body Play x/y; no other bytes changed',native_game_executed=False)
 (O/'priority_assets_manifest.json').write_text(json.dumps(report,indent=2),encoding='utf-8');print('0.28.10 salon priority patch: 2 graphs,36 body flag bytes; immutable baseline preserved')
if __name__=='__main__':main()
