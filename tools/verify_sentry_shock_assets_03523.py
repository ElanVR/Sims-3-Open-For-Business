"""Primary TS2 robot poses, shared clocks and unchanged flight phase payloads."""
from pathlib import Path
import sys,io,json,hashlib,struct,subprocess,re
ROOT=Path(__file__).resolve().parents[1];sys.path[:0]=[str(ROOT/'tools'),str(ROOT)]
import numpy as np
from animation_retarget import *
from social_motion_source_0338 import read_anim
from build_trade_objects import skeleton
import build_workbench_animations_0350 as motion
from verify_workbench_robot_motion_0350 import native_rig
from verify_workbench_twirl_motion_0350 import pose
from build_business_animations import rcol_chunks
from verify_trade_synchronization import inspect
from clip_verify import read_clip
from dbpf import read_index,read_resource
from package_mod import fnv
from s3py.animation import ClipResource
S=Path('D:/TS3_Modding_Build/OFB/sentry_shock_0_35_23')
def sha(p):return hashlib.sha256(Path(p).read_bytes()).hexdigest()
def main():
 m=json.loads((S/'assets_manifest.json').read_text());base=Path(m['base']);assert sha(base)==m['base_sha256'];idx={e[:3]:e for e in read_index(base)};checks=0;frames=0;maximum=0.
 for r in m['resources']:assert sha(r['file'])==r['sha256']and(r['type'],r['group'],r['instance'])not in idx;checks+=1
 oldraw=read_resource(base,idx[(0x02d5df13,0,fnv('ElanvrOFB03521SentryLift'))]);newraw=Path(m['resources'][-1]['file']).read_bytes();old,new=inspect(oldraw),inspect(newraw);oldparts=rcol_chunks(oldraw);newparts=rcol_chunks(newraw)
 for state,values in old.items():
  assert new[state]['flags']==values['flags'];checks+=1
  for a,b in zip(values['plays'],new[state]['plays']):
   pa,na=oldparts[a['node']];pb,nb=newparts[b['node']];assert na==nb
   assert oldraw[pa:pa+120]==newraw[pb:pb+120]and oldraw[pa+124:pa+na]==newraw[pb+124:pb+nb];checks+=1
 carrier=source_skeleton();source,_=skeleton(motion.BY['robothoversentry_cres'])
 for label,key in [('old',12592106132765383862),('lift',1584779380403907447)]:
  p=S/(label+'.rig');p.write_bytes(read_resource(base,idx[(0x8eaf13de,0,key)]))
 before=native_rig(S/'old.rig');lift=native_rig(S/'lift.rig')
 for phase in m['phases']:
  rows=[r for r in m['resources']if r.get('phase')==phase['phase']];assert len(rows)==2;clips={r['actor']:read_clip(Path(r['file']).read_bytes())for r in rows};assert all(c['frames']==phase['frames']and c['actor']==a for a,c in clips.items())and clips['x']['dt']==clips['robot']['dt'];checks+=1
  state=new[FNV32.hash(phase['phase'])];assert len(state['plays'])==2 and not(state['flags']&8)
  for play in state['plays']:assert play['timing_priority']==10000 and play['flags']&0x8000 and not(play['flags']&0x82)and bool(play['flags']&0x2000)==(play['actor']==FNV32.hash('robot'));checks+=1
  oa=read_anim(S/'source'/(phase['object_source']+'_anim.bin'));ca=read_anim(S/'source'/(phase['carrier_source']+'_anim.bin'))
  for frame in range(phase['frames']):
   t=int(frame*1000/30+1/6);op,_=source_pose(source,oa,min(t,oa['duration_ms']),False);expected=before.bind()
   for n,(p,q)in op.items():expected[n]=(rotate(COORDINATES,p),unit(multiply(multiply(COORDINATES,q),inverse(COORDINATES))))
   cp,_=source_pose(carrier,ca,min(t,ca['duration_ms']),False);p,q=carrier.world(cp,('root_grip',))['root_grip'];expected['OFB_attachment']=(rotate(COORDINATES,p),unit(multiply(multiply(COORDINATES,q),inverse(COORDINATES))));a=before.world(expected);b=lift.world(pose(lift,clips['robot'],frame));frames+=1
   for n in before.names:
    error=float(np.max(abs(a[n][0]-b[n][0])));maximum=max(maximum,error);checks+=1
  human=next(r for r in rows if r['actor']=='x');assert human['max_hand_error']<.001 and human['max_foot_error']<.001;checks+=1
  va=read_anim(S/'source'/(phase['victim_source']+'_anim.bin'));c=ClipResource();c.read(io.BytesIO(Path(human['file']).read_bytes()));expected_events=[int(re.search(r'^event=(\d+)',e['text'],re.M)[1])for e in va['events']if e['type']==1005];assert [e.id for e in c.event_table.events]==expected_events;checks+=1
 assert maximum<.005,maximum
 fxpack=Path('D:/The Sims 3 Ultimate Collection/The Sims 3/GameData/Shared/Packages/FullBuild0.package');entry=next(e for e in read_index(fxpack)if e[0]==0xEA5118B0);fx=read_resource(fxpack,entry)
 for name in ['r_hand_elec1','l_forearmtarget_elec1']:assert name.encode()+b'\0'in fx;checks+=1
 r=subprocess.run([str(ROOT/'build/object_tools/TradeJazzCheck.exe'),m['resources'][-1]['file']],capture_output=True,text=True);assert r.returncode==0,r.stdout+r.stderr
 report=dict(status='PASS',checks=checks,frames=frames,max_robot_world_position_error=maximum,resources=len(m['resources']),flight_phase_payloads_preserved=True,shared_phase_clocks=True,independent_jazz=r.stdout.strip(),native_fx_resource_sha256=hashlib.sha256(fx).hexdigest(),native_game_executed=False,sources={str(Path(__file__).relative_to(ROOT)):sha(__file__)},limitations=['TS2 particle emitters and skeleton-flash shader are not executed by TS3; this scene uses the installed native electric arc effects','Native simultaneous playback and effect appearance still require TS3 validation'])
 (S/'asset_verification.json').write_text(json.dumps(report,indent=2)+'\n',encoding='utf8');print(json.dumps(report,indent=2))
if __name__=='__main__':main()
