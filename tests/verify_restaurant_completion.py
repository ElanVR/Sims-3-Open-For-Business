"""Serialized restaurant resources and native ownership contracts. No TS3 run."""
from pathlib import Path
import io,json,hashlib,subprocess,sys,struct
import numpy as np
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B/'tools'),str(B)]
from animation_retarget import SkeletonRig,rotate,multiply
from build_business_animations import rcol_chunks
from verify_trade_synchronization import inspect
from clip_verify import read_clip
from s3py.animation import ClipResource
from s3py.helpers import FNV32
from native_animation_slots import read_slots
from dbpf import read_index,read_resource
from package_mod import fnv
O=B/'local_ts3_restaurant_completion';checks=0
def check(ok,why):
 global checks
 if not ok:raise AssertionError(why)
 checks+=1
def main():
 m=json.loads((O/'manifest.json').read_text());resources={};files={}
 for r in m['resources']:
  raw=(O/r['file']).read_bytes();key=(r['type'],r['group'],r['instance']);check(key not in resources,'Unique TGI '+r['file']);check(hashlib.sha256(raw).hexdigest()==r['sha256'],'Fresh '+r['file']);resources[key]=raw;files[key]=r['file']
 baseline=Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.16.0');old={e[:3]:read_resource(baseline/'Elanvr_OpenForBusiness_TS3.package',e)for e in read_index(baseline/'Elanvr_OpenForBusiness_TS3.package')}
 check({files[k]for k in set(resources)&set(old)}=={'Stove.rig','Stove.rslt'},'Only explicitly additive stove rig/slot resources may overlap baseline')
 prior=json.loads((baseline/'compile_manifest.json').read_text())['sources']
 for name in ['Checkout.cs','CheckoutScene.cs','CheckoutResult.cs','ShoppingBagPosture.cs','TradeAnimationSession.cs']:
  expected=prior.get('src/'+name,prior.get('src\\'+name));check(hashlib.sha256((B/'src'/name).read_bytes()).hexdigest()==expected,'Protected retail '+name)
 clips={};events={}
 for c in m['clips']:
  a=ClipResource();a.read(io.BytesIO((O/c['file']).read_bytes()));key=c['instance'];clips[key]=a
  check(a.clip.max_frame_count>=2 and abs(a.clip.frame_duration-1/30)<1e-6,'Native clock '+c['file'])
  for track in a.clip.tracks:
   for curve in [track.positions,track.orientations]:
    if curve is not None:
     for frame in curve.frames:check(np.isfinite(frame.data).all(),'Finite curve '+c['file'])
  check(not c.get('deferred_ik'),'No silently unresolved IK '+c['file']);check(c.get('max_hand_error_m',0)<.04,'Target-arm reach residual '+c['file'])
  events.setdefault(c['source'],set()).update(e.id for e in a.event_table.events)
 for v in [1,2,3]:check({160,161,170,171}<=events['o2a-industrialStove-cook-version'+str(v)],'Kitchen completion comes from original object markers')
 for suffix in ['','_bar']:
  c=next(c for c in m['clips']if c['file']=='c_elanvrOFB_soc_dropTray_droppee'+suffix+'_y.clip');check(c.get('hand_goal_reference')=='child_shoulder_scaled_reaction','Adult-only reaction scales hand gestures to actual child arm lengths')
 check({101,102,131}<=events['a2o-servingTray-serveFood-lowScale'],'Real placement event retained')
 for r in m['resources']:
  if r['type']!=0x02d5df13 or r['file']=='RestaurantTrayCarry.jazz':continue
  states=inspect(resources[r['type'],r['group'],r['instance']]);check(not states[FNV32.hash('Exit')]['plays'],'Finite scene has explicit stop '+r['file'])
  for s in states.values():
   for play in s['plays']:
    check(play['instance']in clips,'Every scheduled CLIP is present '+r['file'])
    clip=clips[play['instance']];check(FNV32.hash(clip.actor_name)==play['actor'],'Actor identity '+r['file']);check(bool(play['flags']&0x2000)==(play['actor']not in[FNV32.hash('x'),FNV32.hash('y')]),'Only objects use ObjectOnly')
  clocks=[(clips[p['instance']].clip.max_frame_count,clips[p['instance']].clip.frame_duration)for p in states[FNV32.hash('Start')]['plays']]
  check(len(set(clocks))==1,'One scene schedules all actors on same clock '+r['file'])
 carry=next(c for c in m['clips']if c.get('native_carry_ik'));native=clips[carry['instance']];check(len(native.ik_info.chains)==5,'Tray retains native carry IK metadata');check(native.ik_info.chains[1][0].slot_target_bone=='b__R_ThighTarget_slot','Carry target follows moving body');check('R_slotOffset'in carry['controller_bones'],'Carry controller emitted')
 mask=(O/'RestaurantTrayCarry.tkmk').read_bytes();check(struct.unpack_from('<Q',mask,20)[0]==fnv('Elanvr.OFB.Restaurant.Tray.RightArm'),'Private mask internal TGI matches reference')
 oldslots=read_slots((B/'local_ts3_restaurant_pass/Stove.rslt').read_bytes());newslots=read_slots((O/'Stove.rslt').read_bytes())
 for s in oldslots:
  match=next(x for x in newslots if x['name']==s['name']and x['kind']==s['kind']);check(np.allclose(s['matrix'],match['matrix']),'Existing stove slot unchanged')
 for name in ['ElanvrOFBRestaurantTrayPass','ElanvrOFBRestaurantChefRoute','ElanvrOFBRestaurantTrayRoute']:check(any(s['name']==FNV32.hash(name)for s in newslots),'Original kitchen route added '+name)
 details=[]
 for obj in m['objects']:
  label=obj['label'];rig=SkeletonRig();rig.read(io.BytesIO((O/(label+'.rig')).read_bytes()));cache={}
  def pose(bone):
   if bone.name in cache:return cache[bone.name]
   p=np.array(bone.position);q=np.array(bone.orientation)
   if bone.parent is not None:pp,qq=pose(bone.parent);p=pp+rotate(qq,p);q=multiply(qq,q)
   cache[bone.name]=(p,q);return p,q
  for bone in rig.bones:pose(bone)
  world={FNV32.hash(n):v for n,v in cache.items()};check(len(world)==len(rig.bones),'No palette hash collision')
  errors=[];faces=0
  for ext in ['modl','mlod']:
   raw=json.loads(subprocess.check_output([str(B/'build/object_tools/RestockMeshTool.exe'),'geometry',str(O/(label+'.'+ext))],text=True));faces=sum(len(mesh['indices'])//3 for mesh in raw)
   for mesh in raw:
    check(all(h in world for h in mesh['joints']),'Rig contains every serialized palette bone');skin={b['hash']:np.array(b['matrix']).reshape(4,3)for b in mesh['skin_bones']}
    for vertex in mesh['vertices']:
     p=np.array(vertex['position']);uv=np.array(vertex['uv'][0]);weights=vertex['blend_weights'];result=np.zeros(3)
     check(np.isfinite(p).all()and np.isfinite(uv).all()and np.all(uv>=0)and np.all(uv<=1),'Finite original mesh/atlas');check(abs(sum(weights)-1)<1e-5,'Packed weights normalized')
     for i,w in zip(vertex['blend_indices'],weights):
      if w<=0:continue
      h=mesh['joints'][i];mat=skin[h];bp,bq=world[h];result+=(rotate(bq,p@mat[:3]+mat[3])+bp)*w
     errors.append(float(np.linalg.norm(result-p)))
   data=json.loads(subprocess.check_output([str(B/'build/object_tools/RestockMeshTool.exe'),'inspect',str(O/(label+'.'+ext))],text=True));check(all(not mesh['flags']&0x18 for chunk in data['chunks']for mesh in chunk['meshes']if mesh['faces']>0),'No donor shadow draw flags')
  check(max(errors)<.001,'Original inverse binds retained '+label);details.append(dict(label=label,faces=faces,max_bind_error=max(errors)))
 scene=(B/'src/RestaurantServiceScenes.cs').read_text();peer=(B/'src/RestaurantPeers.cs').read_text()
 check('receiver.LinkedInteractionInstance'not in peer and 'c.Partner.LinkedInteractionInstance=this'in peer,'One reciprocal native pair link');check('StartSync(true,false,null,0,false)'in peer and 'StartSync(false,false,null,0,false)'in peer,'Both real queue heads use native sync');check('FinishLinkedInteraction(Master);WaitForSyncComplete();'in peer,'Pair completes native finish handshake');check('DoLoop(ExitReason.Default)'in peer,'Partner stays alive throughout shared graph')
 check('driver.RemoveAllEventHandlers()'in scene,'Disposed scenes release callbacks');check('CarrySystem.ExitCarry'not in scene,'No yielding native carry transition in cleanup')
 report=dict(status='PASS',checks=checks,resources=len(resources),clips=len(m['clips']),objects=details,native_game_executed=False,scope='Serialized clocks, scene event placement, actor/prop flags, carry controllers, exact slots, mesh skin and retail isolation; not runtime proof')
 (B/'build/restaurant_completion_audit.json').write_text(json.dumps(report,indent=2));print(json.dumps(report))
if __name__=='__main__':main()
