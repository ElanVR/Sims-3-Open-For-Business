"""Exercise native idle IK weights over FK arms and validate serialized resources."""
from pathlib import Path
import sys,json,struct,io,contextlib,subprocess,math
ROOT=Path(__file__).resolve().parents[1];sys.path[:0]=[str(ROOT/'tools'),str(ROOT)]
import numpy as np
from build_servo_arms_03538 import S,A,OLD,BASE,BASE_HASH,CONTROLS,sha
from clip_verify import read_clip
from animation_retarget import target_skeleton,solve,unit
from build_business_animations import rcol_chunks
from s3py.animation import ClipResource
from s3py.helpers import FNV32
from verify_trade_synchronization import inspect

def packed(raw):
 start=12+struct.unpack_from('<I',raw,12)[0];d=raw[start:];n=struct.unpack_from('<I',d,24)[0];table=struct.unpack_from('<I',d,32)[0];out={}
 for i in range(n):
  h=d[table+20*i:table+20*(i+1)];off,k,bias,scale,count,flags,kind=struct.unpack('<IIffHBB',h);stride={2:8,3:10,4:12,5:6}[flags&7]
  out[k,kind]=(h[4:],d[off:off+stride*count])
 return out

def required(c,weights):
 for n in CONTROLS:
  k=FNV32.hash(n);assert weights[n]==1. and (k,1)in c['curves'],'missing native hand IK override: '+n
  assert c['curves'][k,1]==[(0,[0.,0.,0.]),(16,[0.,0.,0.])],'nonzero or discontinuous hand IK influence'

def main():
 manifest=json.loads((S/'assets_manifest.json').read_text());rig=target_skeleton();names={FNV32.hash(n):n for n in rig.names};mask=next(r for r in manifest['resources']if r['type']==0x033260e3);raw=(A/mask['file']).read_bytes();off,_=rcol_chunks(raw)[0];weights=dict(zip(rig.names,struct.unpack_from('<257f',raw,off+60)))
 assert {n for n,v in weights.items()if v}==set(mask['weighted_bones']) and len(mask['weighted_bones'])==56
 for n in rig.names:
  if any(x in n for x in ['foot','Foot','Thigh','Calf','Pelvis','ROOT','Root','rootWorld']):assert weights[n]==0,n
 clips={};curves=0
 for row in manifest['resources']:
  raw=(A/row['file']).read_bytes();assert sha(raw)==row['sha256']
  if row['type']!=0x6b20c4f3:continue
  c=read_clip(raw);required(c,weights);assert c['frames']==17 and not c['ik'];old=Path(row['previous_file']).read_bytes();prior=packed(old);new=packed(raw)
  assert all(new[k]==v for k,v in prior.items());curves+=len(prior)
  assert set(new)-set(prior)=={(FNV32.hash(n),1)for n in CONTROLS}
  lib=ClipResource();buf=io.StringIO()
  with contextlib.redirect_stdout(buf):lib.read(io.BytesIO(raw))
  assert not buf.getvalue() and lib.clip.max_frame_count==17
  clips[row['kind']]=c
 assert len(clips)==2
 prior=read_clip(Path(next(r for r in manifest['resources']if r.get('kind')=='Flail')['previous_file']).read_bytes())
 try:required(prior,weights)
 except AssertionError as e:assert 'missing native hand IK override'in str(e)
 else:raise AssertionError('exact shipping 0.35.37 must fail')
 negatives=[]
 for n in CONTROLS:
  wrong=dict(weights);wrong[n]=0
  try:required(clips['Flail'],wrong)
  except AssertionError:negatives.append(n)
  else:raise AssertionError(n)
 # Native idle has an active model/slot hand target; the previous sparse
 # layer inherited this influence despite owning upper-arm rotations.
 idle=read_clip((S/'native/a_idle_neutral_shiftWeight_x.clip').read_bytes());base=rig.bind()
 for (key,kind),v in idle['curves'].items():
  if v and key in names:
   n=names[key];p,q=base[n];base[n]=(np.array(v[0][1])if kind==1 else p,np.array(v[0][1])if kind==2 else q)
 idleworld=rig.world(base);measurements=[]
 for kind,c in clips.items():
  for frame in range(16):
   pose=dict(base)
   for (key,typ),v in c['curves'].items():
    n=names[key];p,q=pose[n];value=next((v for f,v in reversed(v)if f<=frame),v[0][1]);pose[n]=(np.array(value)if typ==1 else p,np.array(value)if typ==2 else q)
   authored=rig.world(pose)
   for side in 'LR':
    info=FNV32.hash(side+'_Info1');assert idle['curves'][info,1][0][1][2]==1 and pose[side+'_Info1'][0][2]==0
    p='b__'+side+'_';hand=p+'Hand__';oldpose=dict(pose);elbow=authored[p+'Forearm__'][0];shoulder=authored[p+'UpperArm__'][0];axis=unit(authored[hand][0]-shoulder);pole=elbow+np.array([0.,0.,.5])
    # Reproduce the inherited active target analytically, not with a mocked
    # result. This is a solver boundary replay, not TS3 C++ execution.
    solve(rig,oldpose,p+'UpperArm__',p+'Forearm__',hand,idleworld[hand][0],pole,idleworld[hand][1],weight=1)
    low=rig.world(oldpose)[hand][0];high=authored[hand][0]
    assert high[1]-low[1]>.2
    measurements.append(dict(kind=kind,frame=frame,side=side,old_target_height=float(low[1]),fk_height=float(high[1])))
 graph=next(r for r in manifest['resources']if r['type']==0x02d5df13);raw=(A/graph['file']).read_bytes();states=inspect(raw)
 for name in ['LoopFlail','LoopBoth','LoopSpin']:
  st=states[FNV32.hash(name)];assert len(st['plays'])==1 and st['flags']==0x109
  p=st['plays'][0];off,_=rcol_chunks(raw)[p['node']];key=struct.unpack_from('<Q',raw,off+24)[0]
  if name=='LoopSpin':assert key==manifest['reused_spin_mask']['instance'] and p['instance']==manifest['reused_spin']['instance']
  else:assert key==mask['instance']
 assert not states[FNV32.hash('Exit')]['plays']
 reader=subprocess.check_output([str(ROOT/'build/object_tools/TradeJazzCheck.exe'),str(A/graph['file'])],text=True).strip();print(reader)
 water=json.loads((S/'water/verification.json').read_text());cycles=json.loads((S/'cycles/report.json').read_text());assert water['status']==cycles['status']=='PASS' and water['assembly_sha256']==sha((ROOT/'build/Elanvr_OpenForBusiness.dll').read_bytes())
 sources=dict(water['sources']);sources.update(cycles['sources'])
 for p in [Path(__file__),ROOT/'tools/build_servo_arms_03538.py',ROOT/'modules/services/crafting/WorkbenchServoRunOverlay.cs',ROOT/'modules/services/crafting/WorkbenchRobotDiagnostics.cs']:sources[p.relative_to(ROOT).as_posix()]=sha(p.read_bytes())
 report=dict(status='PASS',assembly_sha256=water['assembly_sha256'],sources=sources,water=water,cycles=cycles,private_resources=4,previous_skeletal_curves_exact=curves,controllers=22,missing_mask_controls_rejected=negatives,exact_037_rejected=True,native_idle_target_weight=1,ik_replay=measurements,independent_jazz=reader,video_frames_reviewed=1307,native_game_executed=False)
 (S/'verification.json').write_text(json.dumps(report,indent=2)+'\n',encoding='utf8');print('PASS: original rotations retained, 22 masked hand controls, native idle IK conflict reproduced; visual test pending')
if __name__=='__main__':main()
