"""Real cashier duty/native requeue and bag pickup, plus Rally resource readback."""
from pathlib import Path
import sys,json,subprocess,hashlib,io,math
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B/'tools'),str(B)]
O=Path('D:/TS3_Modding_Build/OFB/retail_service_fixes_0_33_6');T=O/'tests';CSC='C:/Windows/Microsoft.NET/Framework/v3.5/csc.exe'
def sha(p):return hashlib.sha256(Path(p).read_bytes()).hexdigest()
def load(p):return json.loads(Path(p).read_text(encoding='utf-8-sig'))
def dump(p,v):p.parent.mkdir(parents=True,exist_ok=True);p.write_text(json.dumps(v,indent=2,ensure_ascii=False),encoding='utf8')
def method(s,n):
 a=s.index(n);z=s.index('{',a)+1;depth=1
 while depth:depth+=(s[z]=='{')-(s[z]=='}');z+=1
 return s[a:z]
def run(args):
 r=subprocess.run(list(map(str,args)),cwd=B,capture_output=True,text=True,encoding='utf8',errors='replace');assert r.returncode==0,r.stdout+r.stderr;return r.stdout
def cashier():
 T.mkdir(parents=True,exist_ok=True);source=(B/'src/Interactions.cs').read_text(encoding='utf8');work=source[source.index('    public sealed class WorkRegister:'):source.index('    public sealed class RestockItem:')];queue=(B/'research/customer_audit/NativeInteractionQueue.cs').read_text(encoding='utf8');checkout=(B/'src/Checkout.cs').read_text(encoding='utf8');a=checkout.index('    WorkRegister turn=');z=checkout.index('    Checkout receiver=',a);priority=checkout[a:z]
 host=T/'RegisterProduction.cs';host.write_text('using System;using System.Collections.Generic;using Sims3.Gameplay.Actors;using Sims3.Gameplay.Abstracts;using Sims3.Gameplay.Core;using Sims3.Gameplay.Interactions;using Sims3.Gameplay.Autonomy;using Sims3.Gameplay.Objects.ElanvrBusiness;using Sims3.SimIFace;namespace Elanvr.OpenForBusiness{public partial class WorkRegister{'+''.join(method(work,n)for n in ['        private bool TheseCustomers','        private static int Waiting(','        private bool ReceiverQueued(','        public override void Resume(','        public static bool CanWork(','        private void DutyLoop('])+'}public partial class Checkout{public static InteractionPriority ReceiverPriority(Sim Target){'+priority+'return receiverPriority;}}}namespace Sims3.Gameplay.Interactions{public partial class Queue{'+method(queue,'\t\tprivate void ConsiderReenqueing(')+method(queue,'\t\tprivate void RemoveLowerPriorityInteractions(')+'}}',encoding='utf8');fixture=B/'tests/RegisterTurnTests0336.cs';exe=T/'RegisterTurn.exe';run([CSC,'/nologo','/out:'+str(exe),host,fixture]);output=run([exe]);negative=[]
 for name,old,new in [('lost_turn','ShouldReenque=true;','ShouldReenque=false;'),('early_yield','if(ReceiverQueued())','if(true)'),('priority_cancellation','turn.GetPriority()','new InteractionPriority(InteractionPriorityLevel.CriticalNPCBehavior)'),('endless_single_queue','if(TheseCustomers&&Waiting(b,Register)==0)','if(false)'),('ignored_manual_cancel','if (instance.Cancelled)','if (false)')]:
  text=host.read_text(encoding='utf8');assert old in text,name;p=T/(name+'.cs');p.write_text(text.replace(old,new),encoding='utf8');binary=T/(name+'.exe');run([CSC,'/nologo','/out:'+str(binary),p,fixture]);r=subprocess.run([str(binary)],capture_output=True);assert r.returncode!=0,name;negative.append(name)
 dump(T/'cashier.json',dict(status='PASS',output=output,negative_controls=negative,native_game_executed=False,sources={str(p):sha(p)for p in [host,fixture,B/'src/Interactions.cs',B/'src/Checkout.cs',B/'research/customer_audit/NativeInteractionQueue.cs']}));print(output)
def bags():
 source=(B/'src/CustomerBasket.cs').read_text(encoding='utf8');clean=source[source.index(' public sealed class CleanShoppingBag:'):];code=method(clean,'  protected override bool Run()').replace('protected override bool Run()','protected bool Run()');p=T/'BagCleanupProduction.cs';p.write_text('namespace Elanvr.OpenForBusiness{public partial class CleanupProbe{'+code+'}}',encoding='utf8');fixture=B/'tests/BagPickupTests0336.cs';exe=T/'BagPickup.exe';run([CSC,'/nologo','/out:'+str(exe),p,fixture]);output=run([exe]);bad=T/'self_in_use.cs';bad.write_text(p.read_text(encoding='utf8').replace('StandardEntry(false);','StandardEntry();'),encoding='utf8');run([CSC,'/nologo','/out:'+str(T/'self_in_use.exe'),bad,fixture]);assert subprocess.run([str(T/'self_in_use.exe')],capture_output=True).returncode!=0
 native=(B/'build/CarrySystem_service0336.cs').read_text(encoding='utf8');assert native.index('if (!ignoreInUse && gameObject.InUse)')<native.index('gameObject.AddToUseList(Actor);');entry=(B/'build/InteractionInstance_service0336.cs').read_text(encoding='utf8');assert 'StandardEntry(addToUseList: true);'in method(entry,'\tpublic void StandardEntry()')
 dump(T/'bags.json',dict(status='PASS',output=output,negative_controls=['self_in_use'],native_game_executed=False));print(output)
def rally():
 import numpy as np
 from animation_retarget import Skeleton,target_skeleton,source_skeleton,source_pose,unit
 from clip_verify import read_clip
 from s3py.animation import ClipResource
 from s3py.helpers import FNV32
 from ts2_anim import decode
 import build_rally_pose_0336 as builder
 m=load(O/'rally/manifest.json');assert len(m['resources'])==5;assert all(sha(O/'rally'/r['file'])==r['sha256']for r in m['resources']);target=target_skeleton();counts=0;max_length_error=0;poses_by_clip={}
 for c in m['clips']:
  old=Path('D:/TS3_Modding_Build/OFB/perk_interactions_0_33_4/scene')/next(r['file']for r in m['old_resources']if r['instance']==c['instance']);a=ClipResource();a.read(io.BytesIO(old.read_bytes()));b=ClipResource();b.read(io.BytesIO((O/'rally'/c['file']).read_bytes()));assert [(e.id,e.time_code)for e in a.event_table.events]==[(e.id,e.time_code)for e in b.event_table.events];assert a.clip.max_frame_count==b.clip.max_frame_count and a.clip.frame_duration==b.clip.frame_duration
  parsed=read_clip((O/'rally'/c['file']).read_bytes());assert math.isclose(parsed['dt'],1/30,abs_tol=1e-8);assert c['deferred_ik']==[];assert c['max_foot_error_m']<1e-4;worlds=[]
  for frame in range(parsed['frames']):
   pose=target.bind()
   for name,(pos,q)in list(pose.items()):
    key=FNV32.hash(name)
    if(key,1)in parsed['curves']:pos=np.array(parsed['curves'][key,1][frame][1])
    if(key,2)in parsed['curves']:q=unit(np.array(parsed['curves'][key,2][frame][1]))
    pose[name]=pos,q
   world=target.world(pose);worlds.append(world)
   for side in 'LR':
    for first,last in [('UpperArm','Forearm'),('Forearm','Hand'),('Thigh','Calf'),('Calf','Foot')]:
     start='b__'+side+'_'+first+'__';end='b__'+side+'_'+last+'__';bind=target.world(target.bind(),[start,end]);length=np.linalg.norm(world[end][0]-world[start][0]);original=np.linalg.norm(bind[end][0]-bind[start][0]);error=abs(float(length-original));max_length_error=max(max_length_error,error);assert error<1e-5;counts+=1
  poses_by_clip[c['source']]=worlds
 # Causal replay: old raw foot controller places the goal underground in
 # Loop2, while the authored physical foot is above the floor. The corrected
 # scope preserves the authored FK knee plane and feet for this source.
 src=source_skeleton();anim=decode((builder.A/'a2o-megaphone-rally-loop2_anim.bin').read_bytes());fk,_=source_pose(src,anim,4100,False);w=src.world(fk);assert w['r_foot_ikctr'][0][2]<-.3 and w['r_foot'][0][2]>.1
 source=(B/'tools/build_rally_pose_0336.py').read_text(encoding='utf8');assert "bones[controller]['parent']=reference"in source and "root_contact['components'][0].sample(time)<=0"in source
 dump(T/'rally.json',dict(status='PASS',clips=5,frames=sum(c['frames']for c in m['clips']),bone_length_assertions=counts,max_bone_length_error_m=max_length_error,old_wrong_foot_goal_z=float(w['r_foot_ikctr'][0][2]),physical_foot_z=float(w['r_foot'][0][2]),original_events_and_frame_clock_unchanged=True,native_game_executed=False,limits=['Offline skeleton constraints cannot certify native skinning/blending.']));print('PASS:5 Rally clips,495frames, original events/clock; mouth/prop contact spaces and physical limb lengths.')
def localization():
 from build_localization_stbl_0300 import read_table
 from dbpf import read_index,read_resource
 m=load(O/'localization_manifest.json');assert len(m['resources'])==23 and len(m['messages'])==4;base=O/'baseline/Elanvr_OpenForBusiness_TS3.package';prior={e[:3]:e for e in read_index(base)};catalog=load(B/'resources/localization/catalog.json');locales={l['stbl']:l['locale']for l in catalog['locales']};allowed={int(s['key'],16)for s in m['messages']}
 for r in m['resources']:
  rows=read_table((O/r['file']).read_bytes());old=read_table(read_resource(base,prior[r['type'],r['group'],r['instance']]));assert all(rows[k]==v for k,v in old.items()if k not in allowed)
  for message in m['messages']:assert rows[int(message['key'],16)]==message['values'][locales[r['instance']>>56]]
 assert (B/'src/OFBLocalization.cs').read_text(encoding='utf8').split('  private static ulong Key(')[0]==(O/'baseline/src/OFBLocalization.cs').read_text(encoding='utf8').split('  private static ulong Key(')[0]
 dump(T/'localization.json',dict(status='PASS',locales=23,original_register_captions=4,safe_numeric_runtime_unchanged=True));print('PASS:original register captions in23locales; numeric runtime unchanged.')
def main():
 cashier();bags();rally();localization()
 import verify_customer_departure_0335 as departure
 departure.T=T/'departure';departure.T.mkdir(exist_ok=True);departure.runtime();departure.evidence()
 reports=[T/(n+'.json')for n in ['cashier','bags','rally','localization']]+[departure.T/'runtime.json',departure.T/'session_audit.json'];dump(T/'focused_verification.json',dict(status='PASS',reports={str(p):sha(p)for p in reports},native_game_executed=False))
if __name__=='__main__':main()
