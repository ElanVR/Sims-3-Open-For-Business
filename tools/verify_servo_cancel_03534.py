"""Audit actual cancel controllers, original exit resources and isolated return pose."""
from pathlib import Path
import sys,json,subprocess,hashlib,io
ROOT=Path(__file__).resolve().parents[1];sys.path[:0]=[str(ROOT/'tools'),str(ROOT)]
from build_servo_cancel_03534 import S,OUT,BASE,BASE_HASH,marker
from dbpf import read_index,read_resource
from clip_verify import read_clip
from verify_trade_synchronization import inspect
from verify_salon_priority_02810 import body_nodes,h
from s3py.animation import ClipResource
from s3py.helpers import FNV32
from package_mod import fnv

def sha(p):return hashlib.sha256(p.read_bytes()).hexdigest()
def main():
 assert sha(BASE)==BASE_HASH;idx={e[:3]:e for e in read_index(BASE)};rows=json.loads((S/'assets_manifest.json').read_text())['resources'];assert len(rows)==4 and sum(r.get('added',False)for r in rows)==3
 for r in rows:
  assert sha(OUT/r['file'])==r['sha256'];assert ((r['type'],r['group'],r['instance'])not in idx)==r.get('added',False)
 graph=next(r for r in rows if r['name']=='ElanvrOFB0352ServoRepair');old=inspect(read_resource(BASE,idx[graph['type'],0,graph['instance']]));new=inspect((OUT/graph['file']).read_bytes());assert set(new)==set(old)|{FNV32.hash('Cancel')}
 def plays(s):return[{k:v for k,v in p.items()if k!='node'}for p in s['plays']]
 for state in old:assert old[state]['flags']==new[state]['flags']and plays(old[state])==plays(new[state]),state
 cancel=next(r for r in rows if r.get('phase')=='Cancel');phase=new[FNV32.hash('Cancel')];p={r['actor']:r for r in phase['plays']};assert p[FNV32.hash('x')]['instance']==cancel['instance'];assert p[FNV32.hash('y')]['instance']==next(r for r in old[FNV32.hash('Loop')]['plays']if r['actor']==FNV32.hash('y'))['instance']
 clip=read_clip((OUT/cancel['file']).read_bytes());assert clip['actor']=='x'and clip['frames']==286;rc=ClipResource();rc.read(io.BytesIO((OUT/cancel['file']).read_bytes()));assert any(e.id==marker('Cancel',0)for e in rc.event_table.events)
 ready=next(r for r in rows if r.get('marker')==59990);source=read_clip(read_resource(BASE,idx[ready['type'],0,ready['source_instance']]));alias=read_clip((OUT/ready['file']).read_bytes());assert source['frames']==alias['frames']==2 and set(source['curves'])==set(alias['curves']);pose_error=0.0
 for key,keys in source['curves'].items():
  for (frame,a),(f,b)in zip(keys,alias['curves'][key]):
   assert frame==f;error=min(max(abs(x-y)for x,y in zip(a,b)),max(abs(x+y)for x,y in zip(a,b)))if len(a)==4 else max(abs(x-y)for x,y in zip(a,b));pose_error=max(pose_error,error)
 assert pose_error<.0001,pose_error
 rc=ClipResource();rc.read(io.BytesIO((OUT/ready['file']).read_bytes()));assert any(e.id==59990 for e in rc.event_table.events)
 carrier=next(r for r in rows if r['name']=='ElanvrOFB03534ServoReturn');st=inspect((OUT/carrier['file']).read_bytes());assert st[FNV32.hash('LoopBroken')]['flags']&8;assert st[FNV32.hash('LoopBroken')]['plays'][0]['instance']==ready['instance'];assert all(n['flags']&0x8000 and not n['flags']&4 for n in body_nodes((OUT/carrier['file']).read_bytes()))
 parsed=subprocess.check_output([str(ROOT/'build/object_tools/TradeJazzCheck.exe'),str(OUT/graph['file']),str(OUT/carrier['file'])],text=True);print(parsed.strip())
 water=json.loads((S/'water/verification.json').read_text());cycles=json.loads((S/'cycles/report.json').read_text());assert water['status']==cycles['status']=='PASS';assert water['assembly_sha256']==sha(ROOT/'build/Elanvr_OpenForBusiness.dll');sources=dict(water['sources']);sources.update(cycles['sources'])
 for path in [Path(__file__),ROOT/'tools/build_servo_cancel_03534.py']:sources[str(path.relative_to(ROOT))]=sha(path)
 native=Path(S/'InteractionQueue.cs').read_text();assert 'return CancelInteraction(id, ExitReason.UserCanceled);'in native
 report=dict(status='PASS',water=water,cycles=cycles,added_resources=3,replaced_non_script_resources=1,existing_clip_curves_changed=0,original_stop_frames=286,return_pose_max_serialization_delta=pose_error,native_cancel_reason='UserCanceled',independent_jazz=parsed.strip(),sources=sources,assembly_sha256=water['assembly_sha256'],native_game_executed=False)
 (S/'verification.json').write_text(json.dumps(report,indent=2)+'\n');print('Cancel gate PASS: original stop, still-broken peer, acknowledged return before exit; no existing clips changed')
if __name__=='__main__':main()
