"""Independently reproduce the salon/native priority contract on the five graphs."""
from pathlib import Path
import sys,json,hashlib,subprocess,re
ROOT=Path(__file__).resolve().parents[1];sys.path[:0]=[str(ROOT/'tools'),str(ROOT)]
from dbpf import read_index,read_resource
from package_mod import fnv
from verify_salon_priority_02810 import body_nodes,h,chunks
from build_animation_priority_03532 import S,BASE,BASE_HASH

def sha(p):return hashlib.sha256(p.read_bytes()).hexdigest()
def contract(raw,priority):
 body=[n for n in body_nodes(raw)if n['role_hash']in [h('x'),h('y')]];assert body
 for n in body:
  assert (n['priority']if n['flags']&4 else priority)==15000,'body still ties Standing'
  assert not n['flags']&4,'body must inherit native driver priority'
 return body

def main():
 assert sha(BASE)==BASE_HASH;idx={e[:3]:e for e in read_index(BASE)};m=json.loads((S/'assets_manifest.json').read_text());assert len(m['resources'])==5;proof=[];negative=[]
 for row in m['resources']:
  raw=read_resource(BASE,idx[row['type'],row['group'],row['instance']]);p=S/'assets'/row['file'];new=p.read_bytes();assert hashlib.sha256(raw).hexdigest()==row['previous_sha256']and sha(p)==row['sha256'];assert chunks(raw)==chunks(new)
  body=contract(new,15000);allowed={n['absolute_offset']for n in body};actual={i for i,(a,b)in enumerate(zip(raw,new))if a!=b};assert len(raw)==len(new)and actual==allowed==set(row['changed_offsets'])
  for offset in actual:assert raw[offset]^new[offset]==4
  for label,graph,priority in [('exact031',raw,10000),('acquire_only',raw,15000),('flags_only',new,10000)]:
   failed=False
   try:contract(graph,priority)
   except AssertionError:failed=True
   assert failed,label;negative.append(row['name']+':'+label)
  proof.append(dict(name=row['name'],body_plays=len(body),changed_offsets=sorted(actual),all_other_bytes_identical=True))
 assert sum(r['body_plays']for r in proof)==65
 # Accepted salon and primary native TattooChair have inherited body priority.
 salon=read_resource(BASE,idx[0x02d5df13,0,fnv('ElanvrOFBSalonMakeover')]);assert len(contract(salon,15000))==18
 native=ROOT/'research/animation_transitions_0_17_5/TattooChair.jazz';assert all(not n['flags']&4 for n in body_nodes(native.read_bytes()))
 primary=Path('D:/TS3_Modding_Build/OFB/salon_video_0_28_7/TattooChair.cs');assert 'AcquireStateMachine(Target.StateMachineName, AnimationPriority.kAPNormalPlus)'in primary.read_text(encoding='utf8')
 parsed=subprocess.check_output([str(ROOT/'build/object_tools/TradeJazzCheck.exe'),*[str(S/'assets'/r['file'])for r in m['resources']]],text=True);print(parsed.strip());print('PASS: 5 graphs, 65 body flags, 15 invalid priority cases rejected; CLIPs untouched')
 water=json.loads((S/'water/verification.json').read_text());cycles=json.loads((S/'cycles/report.json').read_text());assert water['status']==cycles['status']=='PASS';assembly=sha(ROOT/'build/Elanvr_OpenForBusiness.dll');assert water['assembly_sha256']==assembly
 sources=dict(water['sources']);sources.update(cycles['sources'])
 for p in [Path(__file__),ROOT/'tools/build_animation_priority_03532.py']:sources[str(p.relative_to(ROOT))]=sha(p)
 report=dict(status='PASS',graphs=proof,negative_controls=negative,salon_reference_body_plays=18,native_reference=dict(graph=str(native),sha256=sha(native),code=str(primary),code_sha256=sha(primary)),assembly_sha256=assembly,water=water,cycles=cycles,sources=sources,native_game_executed=False,clips_changed=0,independent_jazz=parsed.strip())
 (S/'verification.json').write_text(json.dumps(report,indent=2)+'\n')
if __name__=='__main__':main()
