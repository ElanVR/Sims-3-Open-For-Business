"""Independent binary readback: only two salon graph body-priority flag bits differ."""
from pathlib import Path
import hashlib,json,re,struct,sys
B=Path(__file__).resolve().parents[1];O=Path('D:/TS3_Modding_Build/OFB/salon_staff_0_28_10');sys.path[:0]=[str(B),str(B/'tools')]
from dbpf import read_index,read_resource
BASELINE_SHA256='98ef08294743a540b2a2c93cc20e0cf22fe58b3aa35134d5e3bd6ebc8e26df24'
def sha(raw):return hashlib.sha256(raw).hexdigest()
def u32(raw,p):return struct.unpack_from('<I',raw,p)[0]
def h(name,bits=32):
 value=0x811c9dc5 if bits==32 else 0xcbf29ce484222325
 for c in name.lower().encode():value=((value*(0x01000193 if bits==32 else 0x100000001b3))^c)&((1<<bits)-1)
 return value
def chunks(raw):
 n=u32(raw,16);assert 0<n<10000 and 20+24*n<=len(raw)
 result=[]
 for i in range(n):
  off,size=struct.unpack_from('<II',raw,20+16*n+8*i);assert off>=20+24*n and off+size<=len(raw);result.append((off,size))
 return result
def play(raw):
 # Independent implementation of the serialized JazzPlayAnimationNode fields:
 # actor slots/suffixes, additive TGI, two UTF16 strings, closing sentinel.
 p=40;count=u32(raw,p);p+=16+16*count
 count=u32(raw,p);p+=4+8*count;assert u32(raw,p)==0xdeadbeef;p+=20
 for _ in range(2):
  count=u32(raw,p);p+=4
  if count:p+=2*count+2
  p=(p+3)&~3
 assert u32(raw,p)==0xdeadbeef;p+=4
 return dict(offset=p,flags=u32(raw,p),priority=u32(raw,p+4),actor=u32(raw,p+28)&0x0fffffff,clip=struct.unpack_from('<Q',raw,8)[0],blend=struct.unpack_from('<ff',raw,p+12))
def body_nodes(raw):
 cs=chunks(raw);roles={i:u32(raw,p+8) for i,(p,n) in enumerate(cs) if raw[p:p+4]==b'S_AD'};result=[]
 for i,(p,n) in enumerate(cs):
  if raw[p:p+4]!=b'Play':continue
  row=play(raw[p:p+n]);row.update(chunk=i,absolute_offset=p+row['offset'],role_hash=roles[row['actor']]);result.append(row)
 return result
def contract(raw,acquire_priority):
 cs=chunks(raw);p,n=cs[0];root=raw[p:p+n];d=root.index(struct.pack('<I',0xdeadbeef));assert u32(root,d+4)==9,'HoldAllPoses/unilateral must remain enabled'
 body=[r for r in body_nodes(raw) if r['role_hash'] in (h('x'),h('y'))];assert len(body)==18
 for node in body:
  effective=node['priority'] if node['flags']&4 else acquire_priority
  assert effective==15000,'Body is still at the same priority as Standing'
  assert not node['flags']&4,'Body Play must inherit driver priority like native TattooChair'
 return body
def main():
 m=json.loads((O/'priority_assets_manifest.json').read_text());stage=json.loads((O/'manifest.json').read_text());baseline=Path(stage['baseline']['package']);assert sha(baseline.read_bytes())==BASELINE_SHA256==m['baseline_sha256']
 entries=read_index(baseline);assert len(entries)==4161 and len(m['resources'])==2
 previous=json.loads((O/'baseline/current_release.json').read_text());old_package=Path(previous['package']);assert previous['version']=='0.28.9' and sha(old_package.read_bytes())==BASELINE_SHA256
 previous_manifest=json.loads((old_package.parent/'manifest.json').read_text());assert previous_manifest['resources']==4161 and previous_manifest['changed_existing_resources']==1
 source=B/'modules/services/logic/SalonAnimation.cs';text=source.read_text(encoding='utf-8');assert re.search(r'owner\.AcquireStateMachine\([^;]*,\s*AnimationPriority\.kAPNormalPlus\s*\)',text),'Runtime must acquire NormalPlus'
 assert 'Driver.UseActorBridgeOrigins=false;' in text and 'RequestState(true,"x",state' in text
 tattoo=B/'research/animation_transitions_0_17_5/TattooChair.jazz';native=tattoo.read_bytes();assert all(not r['flags']&4 for r in body_nodes(native)), 'Native TattooChair must inherit its driver priority'
 native_code=Path('D:/TS3_Modding_Build/OFB/salon_video_0_28_7/TattooChair.cs');assert 'AcquireStateMachine(Target.StateMachineName, AnimationPriority.kAPNormalPlus)' in native_code.read_text(encoding='utf-8')
 patch={};graph_proofs=[];negatives=[]
 for row in m['resources']:
  key=(row['type'],row['group'],row['instance']);entry,=[e for e in entries if e[:3]==key];raw=read_resource(baseline,entry);new=(O/row['file']).read_bytes();assert sha(raw)==row['previous_sha256']==sha((O/row['before']).read_bytes());assert sha(new)==row['sha256'] and len(raw)==len(new)==row['size']
  assert key[0]==0x02d5df13 and key[1]==0 and key[2] in (h('ElanvrOFBSalonMakeover',64),h('ElanvrOFBSalonMakeoverChild',64))
  assert chunks(raw)==chunks(new);body=contract(new,15000);before_nodes=body_nodes(raw);allowed=set()
  for node in body:
   old=next(r for r in before_nodes if r['chunk']==node['chunk']);assert old['flags']==5 and node['flags']==1
   assert all(old[k]==node[k] for k in old if k!='flags');allowed.add(node['absolute_offset'])
  actual={i for i,(a,z) in enumerate(zip(raw,new)) if a!=z};assert actual==allowed and len(actual)==18
  for i in actual:assert raw[i]^new[i]==4
  # Therefore headers, all state/DG edges, every object/Stop, blend, clip,
  # actor binding and every byte outside these36 flags are exactly preserved.
  for label,priority in [('baseline_equal_priority',10000),('acquire_only',15000)]:
   rejected=False
   try:contract(raw,priority)
   except AssertionError:rejected=True
   assert rejected,'Known invalid priority configuration accepted'
   negatives.append(dict(instance=key[2],name=label,rejected=True,graph_sha256=sha(raw),driver_priority=priority))
  patch[key]=new;graph_proofs.append(dict(type=key[0],group=key[1],instance=key[2],previous_sha256=sha(raw),sha256=sha(new),changed_offsets=sorted(actual),body_plays=18,other_bytes_equal=True,state_edges_equal=True,object_plays_equal=True,clips_bindings_equal=True))
 allrows=[];clip_rows=[]
 for entry in entries:
  key=entry[:3];raw=read_resource(baseline,entry);new=patch.get(key,raw);same=raw==new
  assert same==(key not in patch)
  record=dict(type=key[0],group=key[1],instance=key[2],baseline_sha256=sha(raw),overlay_sha256=sha(new),unchanged=same);allrows.append(record)
  if key[0]==0x6b20c4f3:
   assert same;clip_rows.append(dict(record,all_frames_and_events_identical=True,proof='whole serialized CLIP byte equality'))
 assert len(patch)==2 and len(clip_rows)>0
 report=dict(status='PASS',version='0.28.10',graphs=graph_proofs,negative_controls=negatives,resources_before=4161,resources_after=4161,changed_resources=2,unchanged_resources=4159,clips_checked=len(clip_rows),all_clip_frames_events_equal=True,clip_resources=clip_rows,all_resource_hashes=allrows,inputs={str(p):sha(p.read_bytes()) for p in (source,tattoo,native_code,Path(__file__),B/'tools/build_salon_priority_02810.py',O/'priority_assets_manifest.json',baseline,O/'baseline/current_release.json',old_package.parent/'manifest.json')},native_game_executed=False,boundaries='Independent serialized-resource reader and actual native priority contract. No C++ pose arbitration or visual render is executed. Package writer must repeat identity/hash readback for final DLL+graphs package.')
 (O/'priority_verification.json').write_text(json.dumps(report,indent=2),encoding='utf-8');print('0.28.10 priority PASS: 2 graphs/36 body flags, all CLIPs unchanged,4 negative resource cases rejected')
if __name__=='__main__':main()
