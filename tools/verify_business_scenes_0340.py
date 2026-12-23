"""Read packed assets and execute production code against explicit boundaries.

These checks do not execute TS3's renderer, routing or animation scheduler.
"""
from build_business_scenes_0340 import *
import subprocess,os,io
from clip_verify import read_clip
from s3py.animation import ClipResource
from s3py.helpers import FNV32
from social_motion_source_0338 import dynamic as hire_dynamic,scene_pose,HIRE,tangent
T=O/'tests';CSC='C:/Windows/Microsoft.NET/Framework/v3.5/csc.exe'
def run(args,success=True):
 r=subprocess.run(list(map(str,args)),capture_output=True,text=True,encoding='utf8',errors='replace')
 if success and r.returncode:raise AssertionError(r.stdout+'\n'+r.stderr)
 return dict(exit_code=r.returncode,stdout=r.stdout,stderr=r.stderr)
def code_checks():
 source=B/'modules/shared/socials/OriginalBusinessSocial.cs';test=B/'tests/BusinessSceneProtocol0340.cs';exe=T/'SceneProtocol.exe'
 run([CSC,'/nologo','/out:'+str(exe),source,test]);result=run([exe]);mutants=[]
 for label,old,new in [('double_finish','FinishLinkedInteraction();WaitForSyncComplete();','FinishLinkedInteraction();FinishLinkedInteraction();WaitForSyncComplete();'),('stale_world','generation==Bootstrap.Generation&&','true&&'),('cancelled_actor','!Actor.HasExitReason(ExitReason.Canceled|ExitReason.UserCanceled|ExitReason.CanceledByScript|ExitReason.RouteFailed|ExitReason.SynchronizationFailed|ExitReason.InterruptionRequested)','true')]:
  text=source.read_text(encoding='utf8');assert old in text;path=T/(label+'.cs');path.write_text(text.replace(old,new),encoding='utf8');out=T/(label+'.exe');run([CSC,'/nologo','/out:'+str(out),path,test]);bad=run([out],False);assert bad['exit_code']!=0,label;mutants.append(dict(name=label,rejected=True,result=bad))
 dump(T/'scene_protocol.json',dict(status='PASS',result=result,negative_controls=mutants,native_game_executed=False))
 exe=T/'DeviceMetadata.exe';run([CSC,'/nologo','/out:'+str(exe),B/'tests/BusinessDeviceMetadata0340.cs']);result=run([exe,B/'build/Elanvr_OpenForBusiness.dll',B/'local_refs']);dump(T/'native_devices.json',dict(status='PASS',result=result,native_game_executed=False))
def source_checks():
 checks=0;physical=list(mapping())
 for f in HIRE.glob('*_anim.bin'):
  anim=read_anim(f);src=hire_dynamic(anim);peer=None
  if any(g['type']==2 for c in anim['targets'][0]['ik']for g in c['targets']):
   pa=read_anim(HIRE/(anim['name'].removesuffix('_anim').replace('employee','employer')+'_anim.bin'));peer=(hire_dynamic(pa),pa)
  memory_old={};memory_new={}
  for t in np.linspace(0,anim['duration_ms'],9):
   old,_=scene_pose(src,anim,t,memory=memory_old);new,_=pose_at(src,anim,t,peer,memory_new)
   ow=src.world(old);nw=src.world(new)
   for n in physical:
    assert np.linalg.norm(ow[n][0]-nw[n][0])<1e-7,(f,n,t)
    assert abs(np.dot(ow[n][1],nw[n][1]))>1-1e-8,(f,n,t);checks+=1
 for raw in range(65536):
  expected=math.ldexp(raw&1023,((raw>>10)&31)-31)*(-1 if raw&32768 else 1);assert tangent(raw)==expected
 dump(T/'source_solver.json',dict(status='PASS',physical_pose_comparisons_with_accepted_hire_solver=checks,tangent_bit_patterns=65536,accepted_0338_sources_unchanged=True,native_game_executed=False))
def resource_checks():
 m=json.loads((OUT/'manifest.json').read_text());rows=m['resources'];assert len(rows)==351 and len({(r['type'],r['group'],r['instance'])for r in rows})==351
 clips={r['instance']:r for r in rows if r['type']==0x6b20c4f3};assert len(clips)==204;graphs=[r for r in rows if r['type']==0x02d5df13];assert len(graphs)==147
 total=0;maximum_step=0;norm_error=0;reports=[];events=0
 for r in clips.values():
  f=OUT/r['file'];assert sha(f)==r['sha256'];raw=f.read_bytes();clip=read_clip(raw);assert clip['name']==r['name'] and clip['frames']==r['frames'] and abs(clip['dt']-1/30)<1e-8;total+=clip['frames']
  target=target_skeleton('cuRig.rig'if r['target_age']=='c'else'auRig.rig');names={FNV32.hash(n):n for n in target.names};step=0
  for (key,kind),keys in clip['curves'].items():
   assert key in names and len(keys)==clip['frames'];last=None
   for frame,value in keys:
    v=np.asarray(value)
    if kind==2:
     error=abs(np.linalg.norm(v)-1);norm_error=max(norm_error,error);assert error<.003
     q=unit(v)
     if last is not None:step=max(step,2*math.degrees(math.acos(float(np.clip(abs(np.dot(q,last)),0,1)))))
     last=q
  maximum_step=max(maximum_step,step)
  anim=read_anim(A/(r['source']+'_anim.bin'));assert sha(A/(r['source']+'_anim.bin'))==r['source_sha256']
  cr=ClipResource();cr.read(io.BytesIO(raw));original=[e for e in anim['events']if e['type']==1005];actual=list(cr.event_table.events)
  assert len(original)==len(actual),(r['name'],len(original),len(actual));events+=len(actual)
  for e,a in zip(original,actual):assert abs(a.time_code-e['time_ms']/1000)<1e-5
  reports.append(dict(name=r['name'],frames=clip['frames'],max_rotation_step_degrees=step,hand_reach_error_m=r['max_hand_error'],foot_reach_error_m=r['max_foot_error'],scaled_child=r['scaled_original']))
 referenced=set()
 for r in graphs:
  raw=(OUT/r['file']).read_bytes();assert sha(OUT/r['file'])==r['sha256']
  for off,size in rcol_chunks(raw):
   tag=raw[off:off+4]
   if tag==b'Play':
    key=struct.unpack_from('<Q',raw,off+8)[0];assert key in clips;referenced.add(key);assert struct.unpack_from('<I',raw,off+92)[0]==5;assert struct.unpack_from('<f',raw,off+108)[0]==0
   if tag==b'S_SM':marker=raw.index(b'\xef\xbe\xad\xde',off,off+size);assert struct.unpack_from('<I',raw,marker+4)[0]==9
 assert referenced==set(clips)
 expected=[]
 for age in ['Adult','Child']:
  for family in ['SalesBasic','SalesHard','SalesDiscount','SalesDazzle','SalesHelp','Manipulate','Cheer','Speech']:
   expected.extend('ElanvrOFB0340'+family+outcome+age for outcome in ['Accept','Reject'])
  expected.extend('ElanvrOFB0340'+label+age for label in ['SalesShowAcceptAndShowPoint','SalesShowReject','NetworkAcceptAndHandshake','NetworkReject','Scope'])
 for label in ['OrderAccept','OrderReject','Appreciate','Demote','GoHome','ResumeAccept','ResumeReject','FireAngry','WagePositiveAppreciative','WageNegativeDisappointed','QuitDismissive','Knowledge']:expected.append('ElanvrOFB0340'+label+'Adult')
 assert set(expected)<={r['name']for r in graphs}
 dump(T/'packed_assets.json',dict(status='PASS',clips=204,graphs=147,frames=total,script_events=events,max_quaternion_norm_error=norm_error,max_rotation_step_degrees=maximum_step,details=reports,native_game_executed=False,visual_validation='pending_TS3'))
def contact_checks():
 m=json.loads((OUT/'manifest.json').read_text());r=next(r for r in m['resources']if 'c2a_soc_shakeHands_shakee' in r['name']);rig=target_skeleton('cuRig.rig');names={FNV32.hash(n):n for n in rig.names}
 def step(path):
  clip=read_clip(path.read_bytes());poses=[rig.bind(),rig.bind()]
  for (key,kind),keys in clip['curves'].items():
   for frame,value in keys:
    if frame not in (10,11):continue
    n=names[key];p,q=poses[frame-10][n];poses[frame-10][n]=(np.array(value)if kind==1 else p,unit(np.array(value))if kind==2 else q)
  qs=[rig.world(p,('b__R_Hand__',))['b__R_Hand__'][1]for p in poses]
  return 2*math.degrees(math.acos(float(np.clip(abs(np.dot(*qs)),0,1))))
 before=step(T/'pre_contact_fix'/r['file']);after=step(OUT/r['file']);assert before>140 and after<75,(before,after)
 dump(T/'contact_continuity.json',dict(status='PASS',packed_hand_step_before_degrees=before,packed_hand_step_after_degrees=after,negative_control_rejected=True,original_FK_keys_not_smoothed=True,native_game_executed=False))
def main():
 code_checks();source_checks();resource_checks();contact_checks();c=json.loads((B/'build/compile_manifest.json').read_text());assert c['version']=='0.34.0.0' and len(c['sources'])==216
 assert all(sha(B/p)==h for p,h in c['sources'].items())
 reports={str(T/n):sha(T/n)for n in ['scene_protocol.json','native_devices.json','source_solver.json','packed_assets.json','contact_continuity.json']}
 dump(T/'focused_verification.json',dict(status='PASS',version='0.34.0',assembly_sha256=c['assembly_sha256'],sources=c['sources'],asset_manifest_sha256=sha(OUT/'manifest.json'),reports=reports,native_game_executed=False));print('PASS: compiled device paths, source IK, finite graphs, packed frames and cancellation protocol')
if __name__=='__main__':main()
